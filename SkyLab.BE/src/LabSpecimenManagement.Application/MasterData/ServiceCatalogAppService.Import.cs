using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LabSpecimenManagement.MasterData.ServiceCatalog;
using Volo.Abp;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Nhập / xuất Excel Template_BangGiaDichVu (L2, mẫu BA). Mỗi dòng = 1 tên dịch vụ của 1 bộ
/// (Tên dịch vụ + Nền mẫu + Chỉ tiêu [+ Chỉ tiêu phụ] + Tên phương pháp).
/// Cột Thao tác (thêm sau 8 cột BA): A = thêm, U = cập nhật, D = xóa, trống = bỏ qua.
/// BA 07/12 (giống nhóm chỉ tiêu P1): 1 bộ PP + Nền + CT thuộc được nhiều tên dịch vụ, dùng chung 1 ĐVT / 1 đơn giá / 1 HĐ phụ
/// → file xuất mỗi tên 1 dòng. "Đã có" = bộ đang thuộc tên trên dòng (không phân biệt hoa thường, bỏ khoảng trắng thừa).
/// A: chưa có bộ → tạo; bộ đã có ở tên khác → thêm tên (ĐVT / giá / HĐ phụ phải giống bộ); đã có ở tên này → bỏ qua.
/// U: sửa ĐVT / giá / HĐ phụ của bộ (áp cho mọi tên). D: gỡ tên khỏi bộ, gỡ hết tên → xóa bộ.
/// Cùng file D tên cũ + A / U tên mới = chuyển bộ (giữ mã DV, lịch sử giá, định mức); D + A cùng 1 tên → lỗi.
/// Các dòng cùng bộ khác ĐVT / giá / HĐ phụ → lỗi. Còn lỗi → không nhập dòng nào.
/// </summary>
public partial class ServiceCatalogAppService
{
    private const string ImportDataSheetName = "Data";
    private const string ImportValidationSheetName = "_Validation";
    private const string AnySpecimenTypeLabel = "Mọi nền mẫu";
    private const string ImportPriceNote = "Import Excel";
    private const string NoUnit = "-";
    private const int MaxImportErrorsInMessage = 5;

    private static readonly Regex ImportNameWithCode = new(@"^(.*)\[([^\[\]]+)\]\s*$", RegexOptions.Compiled);
    private static readonly StringComparer ImportNameComparer = StringComparer.Create(new CultureInfo("vi-VN"), true);

    // ───────────────────────── File mẫu ─────────────────────────

    public async Task<byte[]> GetImportTemplateAsync()
        => await BuildServiceWorkbookAsync(null);

    public async Task<byte[]> ExportAsync(ExportServicesInput input)
        => await BuildServiceWorkbookAsync(input?.ServiceIds?.ToHashSet());

    /// <summary>
    /// Ghi Template_BangGiaDichVu (mẫu BA, sheet "Data" + sheet ẩn "_Validation") điền sẵn dịch vụ, thêm cột Thao tác cuối (để trống).
    /// File mẫu và Xuất Excel dùng chung → sửa rồi nhập lại được.
    /// </summary>
    private async Task<byte[]> BuildServiceWorkbookAsync(HashSet<Guid>? serviceIds)
    {
        var ctx = await LoadImportContextAsync();
        var services = serviceIds == null ? ctx.Services : ctx.Services.Where(s => serviceIds.Contains(s.Id)).ToList();
        var subRowIds = SubRowsFollowingParent(ctx);
        // Mỗi tên dịch vụ của bộ 1 dòng (bộ chưa có tên → 1 dòng để trống tên)
        var rows = (await BuildDtosAsync(services, Clock.Now))
            .SelectMany(d =>
            {
                var names = new List<string?>();
                if (d.ServiceGroupName != null)
                {
                    names.Add(d.ServiceGroupName);
                }
                names.AddRange(d.ExtraServiceGroups.Select(g => g.Name));
                return names.Count == 0 ? new List<(ServiceCatalogItemDto Dto, string? Name)> { (d, null) } : names.Select(n => (Dto: d, Name: n)).ToList();
            })
            .Select(x =>
            {
                var d = x.Dto;
                var (indicator, sub) = IndicatorLabels(ctx, d.IndicatorId);
                return new
                {
                    Dto = d,
                    GroupName = x.Name,
                    Specimen = d.SpecimenTypeId.HasValue ? ctx.Specimens.LabelOf(d.SpecimenTypeId.Value) : AnySpecimenTypeLabel,
                    Indicator = indicator,
                    Sub = sub,
                    Method = ctx.Methods.LabelOf(d.TestMethodId),
                };
            })
            .OrderBy(x => x.GroupName == null)
            .ThenBy(x => x.GroupName ?? "", ImportNameComparer)
            .ThenBy(x => x.Specimen, ImportNameComparer)
            .ThenBy(x => x.Indicator, ImportNameComparer)
            .ThenBy(x => x.Sub ?? "", ImportNameComparer)
            .ThenBy(x => x.Method, ImportNameComparer)
            .ToList();

        using var workbook = new XLWorkbook();
        var ws = workbook.AddWorksheet(ImportDataSheetName);
        var validation = workbook.AddWorksheet(ImportValidationSheetName);
        validation.Visibility = XLWorksheetVisibility.Hidden;
        validation.Cell(1, 1).Value = "Y";
        validation.Cell(2, 1).Value = "N";
        validation.Cell(1, 2).Value = "A";
        validation.Cell(2, 2).Value = "U";
        validation.Cell(3, 2).Value = "D";

        // Thứ tự + độ rộng cột theo file BA; cột I Thao tác thêm cho nhập A / U / D
        var headers = new (string Title, double Width)[]
        {
            ("Tên dịch vụ", 65),
            ("Nền mẫu", 37.7109375),
            ("Chỉ tiêu", 71.140625),
            ("Chỉ tiêu phụ", 21.7109375),
            ("Tên phương pháp", 40.140625),
            ("Đơn vị tính", 54.5703125),
            ("Đơn giá", 10.140625),
            ("Hợp đồng phụ", 15.85546875),
            ("Thao tác", 10),
        };
        for (var c = 0; c < headers.Length; c++)
        {
            ws.Cell(1, c + 1).Value = headers[c].Title;
            ws.Column(c + 1).Width = headers[c].Width;
        }
        ws.Cell(1, 9).CreateComment().AddText(
            "A = thêm, U = cập nhật, D = xóa, trống = bỏ qua dòng.\n" +
            "Bắt buộc: Tên dịch vụ, Nền mẫu, Chỉ tiêu, Tên phương pháp.\n" +
            "1 bộ Nền + Chỉ tiêu + Phương pháp thuộc được nhiều tên dịch vụ (mỗi tên 1 dòng), dùng chung 1 ĐVT / 1 đơn giá / 1 HĐ phụ.\n" +
            "ĐVT: chọn trong danh mục Đơn vị tính (giữ nguyên ĐVT đang có của bộ / của phương pháp vẫn được).\n" +
            "A: ĐVT trống = ĐVT của phương pháp, Đơn giá trống = Chờ định giá, HĐ phụ trống = N. " +
            "Bộ đã có ở tên khác = thêm tên trên dòng (ĐVT / giá / HĐ phụ để trống hoặc ghi giống).\n" +
            "U: ô trống = giữ nguyên, áp cho mọi tên của bộ. Giá mới áp dụng từ hôm nay.\n" +
            "D: gỡ tên trên dòng khỏi bộ; gỡ hết tên = xóa bộ.\n" +
            "Chuyển bộ sang tên khác: dòng D ở tên cũ + dòng A ở tên mới (U nếu đổi luôn ĐVT / giá / HĐ phụ) — giữ mã DV.");

        var row = 2;
        foreach (var x in rows)
        {
            ws.Cell(row, 1).Value = x.GroupName ?? "";
            ws.Cell(row, 2).Value = x.Specimen;
            ws.Cell(row, 3).Value = x.Indicator;
            ws.Cell(row, 4).Value = x.Sub ?? "";
            ws.Cell(row, 5).Value = x.Method;
            ws.Cell(row, 6).Value = x.Dto.Unit ?? "";
            // Chỉ tiêu phụ có dòng cha cùng PP + nền mẫu: giá chỉ ở cha → để trống
            if (x.Dto.PriceAtDate.HasValue && !subRowIds.Contains(x.Dto.Id))
            {
                ws.Cell(row, 7).Value = x.Dto.PriceAtDate.Value;
            }
            ws.Cell(row, 8).Value = x.Dto.IsSubcontract ? "Y" : "N";
            row++;
        }

        // Bảng Excel tự giãn khi gõ thêm dòng (cần ít nhất 1 dòng dữ liệu)
        var lastRow = Math.Max(2, row - 1);
        var table = ws.Range(1, 1, lastRow, headers.Length).CreateTable("Table1");
        table.Theme = XLTableTheme.None;
        table.ShowRowStripes = true;
        table.ShowAutoFilter = true;

        ws.Range("H2:H1048576").CreateDataValidation().List($"{ImportValidationSheetName}!$A$1:$A$2", true);
        ws.Range("I2:I1048576").CreateDataValidation().List($"{ImportValidationSheetName}!$B$1:$B$3", true);

        // Cột ĐVT: dropdown danh mục ĐVT của chi nhánh (chỉ cảnh báo — ĐVT đang có ngoài danh mục vẫn ghi lại được)
        var unitNames = ctx.UnitCatalog.Names.OrderBy(n => n, ImportNameComparer).ToList();
        if (unitNames.Count > 0)
        {
            for (var i = 0; i < unitNames.Count; i++)
            {
                validation.Cell(i + 1, 3).SetValue(unitNames[i]);
            }
            var unitValidation = ws.Range("F2:F1048576").CreateDataValidation();
            unitValidation.List($"{ImportValidationSheetName}!$C$1:$C${unitNames.Count}", true);
            unitValidation.IgnoreBlanks = true;
            unitValidation.ErrorStyle = XLErrorStyle.Warning;
            unitValidation.ErrorTitle = "Đơn vị tính";
            unitValidation.ErrorMessage = "ĐVT không có trong danh mục Đơn vị tính — chỉ được giữ nguyên ĐVT đang có của bộ / của phương pháp.";
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Dòng chỉ tiêu phụ có dòng chỉ tiêu cha cùng phương pháp + nền mẫu (BA 15/12: giá chỉ ở cha, con đi kèm cha) —
    /// cùng quy tắc với màn Bảng giá và danh sách chọn chỉ tiêu khi tạo phiếu.
    /// </summary>
    private static HashSet<Guid> SubRowsFollowingParent(ServiceImportContext ctx)
    {
        var rowKeys = ctx.Services.Select(s => (s.IndicatorId, s.TestMethodId, s.SpecimenTypeId)).ToHashSet();
        return ctx.Services
            .Where(s => ctx.Indicators.Contains(s.IndicatorId)
                        && ctx.Indicators.Get(s.IndicatorId).ParentIndicatorId is Guid parentId
                        && rowKeys.Contains((parentId, s.TestMethodId, s.SpecimenTypeId)))
            .Select(s => s.Id)
            .ToHashSet();
    }

    /// <summary>Nhãn ghi file: chỉ tiêu phụ → (chỉ tiêu cha, chỉ tiêu phụ); chỉ tiêu thường → (chỉ tiêu, null)</summary>
    private static (string Indicator, string? Sub) IndicatorLabels(ServiceImportContext ctx, Guid indicatorId)
    {
        var indicator = ctx.Indicators.Get(indicatorId);
        if (indicator.ParentIndicatorId is Guid parentId && ctx.Indicators.Contains(parentId) && ctx.SubIndicators.TryGetValue(parentId, out var children))
        {
            return (ParentLabel(ctx, parentId), children.LabelOf(indicatorId));
        }
        return (ParentLabel(ctx, indicatorId), null);
    }

    /// <summary>Chỉ tiêu cấp trên cùng: nhãn so với các chỉ tiêu cấp trên cùng (ít phải kèm [Mã] hơn)</summary>
    private static string ParentLabel(ServiceImportContext ctx, Guid indicatorId)
    {
        var label = ctx.TopIndicators.LabelOf(indicatorId);
        return label != "" ? label : ctx.Indicators.LabelOf(indicatorId);
    }

    // ───────────────────────── Xem trước / nhập ─────────────────────────

    public async Task<ServiceImportPreviewDto> PreviewImportAsync(ImportServicesInput input)
        => (await AnalyzeServiceImportAsync(input)).Preview;

    public async Task<ServiceImportResultDto> ImportAsync(ImportServicesInput input)
    {
        var analysis = await AnalyzeServiceImportAsync(input);
        var preview = analysis.Preview;
        if (preview.FileError != null)
        {
            throw new UserFriendlyException(preview.FileError);
        }

        var errors = preview.Rows
            .Where(r => r.Result == ServiceImportRowResult.Error)
            .Select(r => $"Dòng {r.Line}: {string.Join(", ", r.Errors)}")
            .ToList();
        if (errors.Count > 0)
        {
            var more = errors.Count > MaxImportErrorsInMessage ? $" (và {errors.Count - MaxImportErrorsInMessage} dòng lỗi khác)" : "";
            throw new UserFriendlyException($"File còn lỗi, chưa nhập: {string.Join("; ", errors.Take(MaxImportErrorsInMessage))}{more}");
        }
        if (analysis.Plans.Count == 0)
        {
            throw new UserFriendlyException("Không có dòng nào cần thêm / cập nhật / xóa (cột Thao tác trống hoặc dữ liệu không đổi)");
        }

        var ctx = analysis.Context;
        var today = _priceManager.Today;

        // 1. Tên dịch vụ mới (DB sinh mã NDV)
        var groupIdByKey = ctx.Groups.ToDictionary(kv => kv.Key, kv => kv.Value.Id);
        var newGroupCount = 0;
        foreach (var name in preview.NewServiceGroupNames)
        {
            var group = await _serviceGroupRepository.InsertAsync(new ServiceGroup(GuidGenerator.Create(), null, name), autoSave: true);
            groupIdByKey[ImportKey(name)] = group.Id;
            newGroupCount++;
        }
        Guid GroupIdOf(ServiceImportGroupRef g) => g.Id ?? groupIdByKey[ImportKey(g.Name)];

        // 2. Xóa (mềm) bộ bị gỡ hết tên — phiếu cũ giữ snapshot tên / giá
        var deletes = analysis.Plans.Where(p => p.IsDelete).Select(p => p.Existing!).ToList();
        if (deletes.Count > 0)
        {
            await _membershipManager.RemoveAllLinksAsync(deletes.Select(s => s.Id));
            await _serviceRepository.DeleteManyAsync(deletes, autoSave: true);
        }

        // 3. Thêm mới (tên đầu = tên chính, các tên sau = tên thêm)
        var sortOrders = ctx.Services
            .GroupBy(s => s.TestMethodId)
            .ToDictionary(g => g.Key, g => g.Max(s => s.SortOrder));
        var created = new List<(ServiceImportPlan Plan, TestMethodIndicator Service)>();
        foreach (var plan in analysis.Plans.Where(p => p.Existing == null))
        {
            var method = ctx.Methods.Get(plan.TestMethodId);
            var unit = ResolveImportUnit(ctx, plan.Unit, method, existing: null);
            var order = sortOrders.GetValueOrDefault(plan.TestMethodId) + 1;
            sortOrders[plan.TestMethodId] = order;
            created.Add((plan, new TestMethodIndicator(
                GuidGenerator.Create(),
                plan.TestMethodId,
                plan.IndicatorId,
                plan.UnitPrice,
                plan.SpecimenTypeId,
                unit?.Name,
                unit?.FormattedName)
            {
                SortOrder = order,
                ServiceGroupId = GroupIdOf(plan.Groups![0]),
                IsSubcontract = plan.IsSubcontract ?? false,
            }));
        }
        if (created.Count > 0)
        {
            var services = created.Select(c => c.Service).ToList();
            await _serviceRepository.InsertManyAsync(services, autoSave: true);
            await _versionRepository.InsertManyAsync(services
                .Where(s => s.UnitPrice.HasValue)
                .Select(s => new ServicePriceVersion(GuidGenerator.Create(), s.Id, s.UnitPrice!.Value, null, today, "Tạo dịch vụ")), autoSave: true);
            foreach (var (plan, service) in created.Where(c => c.Plan.Groups!.Count > 1))
            {
                await _membershipManager.SetGroupsAsync(service, plan.Groups!.Select(GroupIdOf), Array.Empty<ServiceGroupLink>());
            }

            // Chỉ tiêu đã có phương pháp → bỏ cờ "cần thiết lập phương pháp"
            var setupIndicatorIds = services
                .Where(s => ctx.Methods.Get(s.TestMethodId).Name != "-")
                .Select(s => s.IndicatorId)
                .ToHashSet();
            var indicators = ctx.Indicators.All.Where(i => i.NeedsMethodSetup && setupIndicatorIds.Contains(i.Id)).ToList();
            foreach (var indicator in indicators)
            {
                indicator.NeedsMethodSetup = false;
            }
            if (indicators.Count > 0)
            {
                await _indicatorRepository.UpdateManyAsync(indicators, autoSave: true);
            }
        }

        // 4. Bộ đã có: tên dịch vụ (thêm / gỡ / gán) + ĐVT / HĐ phụ / giá (giá → phiên bản giá mới từ hôm nay)
        var updates = analysis.Plans.Where(p => p.Existing != null && !p.IsDelete).ToList();
        var versionsByService = await _priceManager.GetVersionsAsync(updates.Select(p => p.Existing!.Id).ToList());
        foreach (var plan in updates)
        {
            var service = plan.Existing!;
            var method = ctx.Methods.Get(service.TestMethodId);
            if (plan.Groups != null)
            {
                await _membershipManager.SetGroupsAsync(service, plan.Groups.Select(GroupIdOf), ctx.Links);
            }
            if (plan.Unit != null && plan.Unit != service.Unit)
            {
                var unit = ResolveImportUnit(ctx, plan.Unit, method, service)!;
                service.Unit = unit.Name;
                service.FormattedUnit = unit.FormattedName;
            }
            if (plan.IsSubcontract.HasValue && plan.IsSubcontract.Value != service.IsSubcontract)
            {
                service.IsSubcontract = plan.IsSubcontract.Value;
                if (!service.IsSubcontract)
                {
                    service.SubcontractorId = null;
                }
            }
            await _serviceRepository.UpdateAsync(service, autoSave: true);

            if (plan.PriceChanged)
            {
                var versions = versionsByService.GetValueOrDefault(service.Id) ?? new List<ServicePriceVersion>();
                var turnaroundDays = ServicePriceManager.ResolveAt(versions, today)?.TurnaroundDays ?? service.TurnaroundDays;
                await _priceManager.SetPriceAsync(service, plan.UnitPrice!.Value, turnaroundDays, today, ImportPriceNote, versions);
            }
        }

        return new ServiceImportResultDto
        {
            CreatedCount = preview.CreateCount,
            UpdatedCount = preview.UpdateCount,
            AddedGroupCount = preview.AddGroupCount,
            RemovedGroupCount = preview.RemoveGroupCount,
            DeletedCount = preview.DeleteCount,
            SkippedCount = preview.SkipCount,
            SameCount = preview.SameCount,
            NewServiceGroupCount = newGroupCount,
        };
    }

    private async Task<ServiceImportAnalysis> AnalyzeServiceImportAsync(ImportServicesInput input)
    {
        var preview = new ServiceImportPreviewDto();
        var ctx = await LoadImportContextAsync();
        var analysis = new ServiceImportAnalysis(preview, ctx);

        var rows = (input.Rows ?? new List<ServiceImportRowInput>())
            .Where(r => !IsBlankImportRow(r))
            .OrderBy(r => r.Line)
            .ToList();
        if (rows.Count == 0)
        {
            preview.FileError = $"File không có dòng dữ liệu (sheet \"{ImportDataSheetName}\")";
            return analysis;
        }

        var existingByKey = ctx.Services.ToDictionary(s => (s.TestMethodId, s.IndicatorId, s.SpecimenTypeId));
        var versionsByService = await _priceManager.GetVersionsAsync(ctx.Services.Select(s => s.Id).ToList());
        var today = _priceManager.Today;
        var newGroups = new Dictionary<string, string>();
        var items = new List<ServiceImportItem>();

        foreach (var r in rows)
        {
            var dto = new ServiceImportRowDto
            {
                Line = r.Line,
                ServiceGroupName = CleanText(r.ServiceGroupName),
                TestMethodName = CleanText(r.TestMethodName),
                SpecimenTypeName = CleanText(r.SpecimenTypeName),
                IndicatorName = CleanText(r.IndicatorName),
                SubIndicatorName = CleanText(r.SubIndicatorName),
                Unit = CleanText(r.Unit),
            };
            preview.Rows.Add(dto);

            var action = ParseAction(r.Action);
            dto.Action = action ?? CleanText(r.Action);
            if (string.IsNullOrWhiteSpace(r.Action))
            {
                Skip(dto, "Không có thao tác (cột Thao tác trống)");
                continue;
            }
            if (action == null)
            {
                dto.Errors.Add($"Thao tác \"{dto.Action}\" không hợp lệ (chỉ A / U / D)");
            }

            // Bắt buộc + tra danh mục
            if (dto.ServiceGroupName == null)
            {
                dto.Errors.Add("Thiếu Tên dịch vụ");
            }
            var methodId = Resolve(ctx.Methods, dto.TestMethodName, "Phương pháp", dto.Errors);
            Guid? specimenTypeId = null;
            var specimenOk = true;
            if (dto.SpecimenTypeName == null)
            {
                dto.Errors.Add("Thiếu Nền mẫu");
                specimenOk = false;
            }
            else if (ImportKey(dto.SpecimenTypeName) != ImportKey(AnySpecimenTypeLabel))
            {
                specimenTypeId = Resolve(ctx.Specimens, dto.SpecimenTypeName, "Nền mẫu", dto.Errors);
                specimenOk = specimenTypeId.HasValue;
            }
            var indicatorId = ResolveIndicator(ctx, dto.IndicatorName, dto.SubIndicatorName, dto.Errors);

            // A / U mới cần ĐVT, giá, HĐ phụ (D bỏ qua 3 cột này)
            if (action is "A" or "U")
            {
                if (!string.IsNullOrWhiteSpace(r.UnitPrice))
                {
                    dto.UnitPrice = ParseImportDecimal(r.UnitPrice);
                    if (dto.UnitPrice is null or < 0)
                    {
                        dto.Errors.Add($"Đơn giá \"{r.UnitPrice!.Trim()}\" không hợp lệ (số ≥ 0)");
                    }
                }
                if (!string.IsNullOrWhiteSpace(r.Subcontract))
                {
                    dto.IsSubcontract = ParseYesNo(r.Subcontract);
                    if (dto.IsSubcontract == null)
                    {
                        dto.Errors.Add($"Hợp đồng phụ \"{r.Subcontract!.Trim()}\" không hợp lệ (Y / N)");
                    }
                }
            }
            else
            {
                dto.Unit = null;
            }

            if (dto.Errors.Count > 0 || action == null || !methodId.HasValue || !indicatorId.HasValue || !specimenOk)
            {
                continue;
            }

            // ĐVT phải có trong danh mục ĐVT của chi nhánh; ĐVT đang có của bộ / ĐVT của PP (snapshot,
            // kể cả ngoài danh mục — vd. "-") ghi lại thì giữ nguyên. Chuẩn hoá về đúng chữ đang lưu / trong danh mục.
            if (dto.Unit != null)
            {
                var key = (methodId.Value, indicatorId.Value, specimenTypeId);
                var existingUnit = existingByKey.GetValueOrDefault(key);
                var method = ctx.Methods.Get(methodId.Value);
                var resolvedUnit = ctx.UnitCatalog.TryResolve(dto.Unit,
                    existingUnit == null ? null : MeasureUnitValue.Stored(existingUnit.Unit, existingUnit.FormattedUnit),
                    MeasureUnitValue.Stored(method.Unit, method.FormattedUnit))?.Name;
                if (resolvedUnit == null)
                {
                    dto.Errors.Add(MeasureUnitCatalog.NotInCatalogMessage(dto.Unit));
                    continue;
                }
                dto.Unit = resolvedUnit;
            }
            items.Add(new ServiceImportItem(dto, (methodId.Value, indicatorId.Value, specimenTypeId), action));
        }

        // Xét theo từng bộ PP + Nền + CT: 1 bộ thuộc được nhiều tên dịch vụ nhưng chỉ có 1 ĐVT / 1 đơn giá / 1 HĐ phụ (BA 07/12)
        foreach (var combo in items.GroupBy(i => i.Key))
        {
            var list = combo.OrderBy(i => i.Dto.Line).ToList();
            var existing = existingByKey.GetValueOrDefault(combo.Key);
            var members = existing == null ? new List<ServiceGroup>() : MemberGroups(ctx, existing);
            decimal? oldPrice = null;
            if (existing != null)
            {
                var versions = versionsByService.GetValueOrDefault(existing.Id) ?? new List<ServicePriceVersion>();
                oldPrice = ServicePriceManager.ResolveAt(versions, today)?.UnitPrice ?? existing.UnitPrice;
                var currentNames = members.Count > 0 ? string.Join(", ", members.Select(m => m.Name)) : null;
                foreach (var item in list)
                {
                    item.Dto.ServiceCode = existing.ServiceCode;
                    item.Dto.OldUnit = existing.Unit;
                    item.Dto.OldPrice = oldPrice;
                    item.Dto.OldIsSubcontract = existing.IsSubcontract;
                    item.Dto.CurrentServiceGroupNames = currentNames;
                }
            }

            if (AddComboConflictErrors(list))
            {
                continue;
            }

            var plan = PlanCombo(list, existing, members, oldPrice, ctx, newGroups);
            // Còn dòng lỗi trong bộ → không nhập bộ này (cả file cũng không nhập)
            if (plan != null && list.All(i => i.Dto.Errors.Count == 0))
            {
                analysis.Plans.Add(plan);
            }
        }

        foreach (var dto in preview.Rows.Where(d => d.Errors.Count > 0))
        {
            dto.Result = ServiceImportRowResult.Error;
            dto.Message = null;
            dto.NewServiceGroup = false;
        }

        // Tên dịch vụ mới chỉ tính từ dòng hợp lệ
        preview.NewServiceGroupNames = preview.Rows
            .Where(d => d.NewServiceGroup)
            .Select(d => newGroups[ImportKey(d.ServiceGroupName)])
            .Distinct()
            .OrderBy(n => n, ImportNameComparer)
            .ToList();

        preview.CreateCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.Create);
        preview.UpdateCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.Update);
        preview.AddGroupCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.AddGroup);
        preview.RemoveGroupCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.RemoveGroup);
        preview.SameCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.Same);
        preview.DeleteCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.Delete);
        preview.SkipCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.Skip);
        preview.ErrorCount = preview.Rows.Count(d => d.Result == ServiceImportRowResult.Error);
        preview.EmptiedServiceGroupNames = FindEmptiedServiceGroups(ctx, analysis.Plans);
        return analysis;
    }

    /// <summary>
    /// Các dòng cùng 1 bộ PP + Nền + CT mâu thuẫn nhau → lỗi (trả về true):
    /// dòng A / U khác ĐVT / đơn giá / HĐ phụ (ô trống không tính); cùng tên dịch vụ nhưng khác thao tác (vd. vừa D vừa A).
    /// D tên này + A tên khác = chuyển bộ sang tên khác → hợp lệ.
    /// </summary>
    private static bool AddComboConflictErrors(List<ServiceImportItem> list)
    {
        if (list.Count < 2)
        {
            return false;
        }
        string Others(ServiceImportItem self, IEnumerable<ServiceImportItem> pool)
            => string.Join(", ", pool.Where(i => i != self).Select(i => i.Dto.Line));

        // ĐVT / giá / HĐ phụ chỉ xét dòng A / U (dòng D chỉ gỡ tên, giá trị trên dòng D không dùng)
        var valueRows = list.Where(i => i.Action != "D").ToList();
        var diffs = new List<string>();
        if (valueRows.Select(i => i.Unit).OfType<string>().Distinct(StringComparer.Ordinal).Count() > 1)
        {
            diffs.Add("ĐVT");
        }
        if (valueRows.Where(i => i.UnitPrice.HasValue).Select(i => RoundPrice(i.UnitPrice)).Distinct().Count() > 1)
        {
            diffs.Add("Đơn giá");
        }
        if (valueRows.Where(i => i.IsSubcontract.HasValue).Select(i => i.IsSubcontract).Distinct().Count() > 1)
        {
            diffs.Add("HĐ phụ");
        }
        if (diffs.Count > 0)
        {
            foreach (var item in valueRows)
            {
                item.Dto.Errors.Add($"Cùng bộ Nền mẫu + Chỉ tiêu + Phương pháp với dòng {Others(item, list)} nhưng khác {string.Join(" / ", diffs)} — " +
                                    "1 bộ chỉ có 1 ĐVT, 1 đơn giá, 1 HĐ phụ (dù thuộc nhiều tên dịch vụ); để trống hoặc ghi giống nhau");
            }
            return true;
        }

        var clashes = list
            .GroupBy(i => i.NameKey)
            .Where(g => g.Select(i => i.Action).Distinct().Count() > 1)
            .SelectMany(g => g)
            .ToList();
        if (clashes.Count == 0)
        {
            return false;
        }
        var clashLines = string.Join(", ", clashes.Select(i => i.Dto.Line));
        foreach (var item in list)
        {
            item.Dto.Errors.Add(clashes.Contains(item)
                ? $"Trùng Tên dịch vụ + bộ Nền mẫu + Chỉ tiêu + Phương pháp với dòng {Others(item, clashes.Where(c => c.NameKey == item.NameKey))} nhưng khác Thao tác"
                : $"Cùng bộ Nền mẫu + Chỉ tiêu + Phương pháp với dòng lỗi {clashLines}");
        }
        return true;
    }

    /// <summary>Các dòng cùng tên dịch vụ (cùng thao tác) → giữ dòng đầu, dòng sau bỏ qua (giá trị vẫn gộp vào bộ).</summary>
    private static List<ServiceImportItem> DedupeByServiceGroup(List<ServiceImportItem> list)
    {
        var firsts = new Dictionary<string, ServiceImportItem>();
        foreach (var item in list)
        {
            if (firsts.TryGetValue(item.NameKey, out var first))
            {
                Skip(item.Dto, $"Trùng Tên dịch vụ + bộ với dòng {first.Dto.Line} — chỉ nhập 1 lần");
                continue;
            }
            firsts[item.NameKey] = item;
        }
        return firsts.Values.OrderBy(i => i.Dto.Line).ToList();
    }

    /// <summary>
    /// A / U của 1 bộ. Chưa có bộ: A đầu tiên tạo, A tên khác thêm tên; U không làm gì.
    /// Đã có: U ở tên bộ đang thuộc → sửa ĐVT / giá / HĐ phụ (dùng chung mọi tên); A tên đang thuộc → bỏ qua;
    /// A tên khác → thêm tên (ĐVT / giá / HĐ phụ ghi trên dòng phải giống bộ, trừ khi bộ chưa có tên nào → A gán tên + sửa luôn).
    /// </summary>
    /// <summary>
    /// Kế hoạch cho 1 bộ: chỉ D → gỡ tên / xóa; chỉ A / U → thêm tên / sửa giá trị;
    /// D tên cũ + A / U tên khác → gỡ tên cũ rồi thêm tên mới (chuyển bộ), bộ giữ mã DV, giá, định mức.
    /// </summary>
    private static ServiceImportPlan? PlanCombo(List<ServiceImportItem> list, TestMethodIndicator? existing,
        List<ServiceGroup> members, decimal? oldPrice, ServiceImportContext ctx, Dictionary<string, string> newGroups)
    {
        var removeRows = list.Where(i => i.Action == "D").ToList();
        var valueRows = list.Where(i => i.Action != "D").ToList();
        if (removeRows.Count == 0)
        {
            return PlanAddOrUpdate(list, existing, members, oldPrice, ctx, newGroups);
        }
        if (valueRows.Count == 0)
        {
            return PlanRemoval(list, existing, members);
        }

        var removal = PlanRemoval(removeRows, existing, members);
        if (existing == null || removal == null)
        {
            // Không gỡ được tên nào (bộ chưa có / tên trên dòng D không phải tên của bộ) → chỉ còn A / U
            return PlanAddOrUpdate(valueRows, existing, members, oldPrice, ctx, newGroups);
        }

        var removedKeys = removeRows
            .Where(i => i.Dto.Result is ServiceImportRowResult.RemoveGroup or ServiceImportRowResult.Delete)
            .Select(i => i.NameKey)
            .ToHashSet();
        var remaining = members.Where(m => !removedKeys.Contains(ImportKey(m.Name))).ToList();
        var movingFrom = remaining.Count == 0
            ? QuoteNames(members.Where(m => removedKeys.Contains(ImportKey(m.Name))).Select(m => m.Name))
            : null;
        var upsert = PlanAddOrUpdate(valueRows, existing, remaining, oldPrice, ctx, newGroups, movingFrom);
        var finalGroups = upsert?.Groups ?? remaining.Select(m => new ServiceImportGroupRef(m.Id, m.Name)).ToList();
        if (finalGroups.Count == 0)
        {
            var errorRow = valueRows.FirstOrDefault(i => i.Dto.Errors.Count > 0);
            if (errorRow != null)
            {
                // Tên mới đang lỗi (file không nhập được) → không báo "xóa bộ", chỉ trỏ tới dòng lỗi
                foreach (var item in removeRows.Where(i => i.Dto.Result is ServiceImportRowResult.RemoveGroup or ServiceImportRowResult.Delete))
                {
                    item.Dto.Result = ServiceImportRowResult.RemoveGroup;
                    item.Dto.Message = $"Gỡ tên \"{item.Dto.ServiceGroupName}\" để chuyển sang tên mới — sửa lỗi ở dòng {errorRow.Dto.Line}";
                }
                return null;
            }
            // Gỡ hết tên, không thêm được tên nào → xóa bộ như chỉ có D
            return removal;
        }

        var code = existing.ServiceCode;
        var finalNames = QuoteNames(finalGroups.Select(g => g.Name));
        foreach (var item in removeRows.Where(i => i.Dto.Result is ServiceImportRowResult.RemoveGroup or ServiceImportRowResult.Delete))
        {
            item.Dto.Result = ServiceImportRowResult.RemoveGroup;
            item.Dto.Message = $"Gỡ tên \"{item.Dto.ServiceGroupName}\" — bộ ({code}) còn ở dịch vụ {finalNames}";
        }
        return new ServiceImportPlan(list[0].Dto.Line, existing)
        {
            Groups = finalGroups,
            Unit = upsert?.Unit,
            UnitPrice = upsert?.UnitPrice,
            PriceChanged = upsert?.PriceChanged ?? false,
            IsSubcontract = upsert?.IsSubcontract,
        };
    }

    /// <param name="movingFrom">
    /// Khác null = bộ đang chuyển: cùng file gỡ (D) mọi tên cũ (tên nối sẵn) → dòng A tên mới phải khớp ĐVT / giá / HĐ phụ
    /// đang có (không lấy dòng A làm giá trị mới như bộ chưa thuộc tên nào); dòng U tên mới = chuyển sang tên đó + sửa giá trị.
    /// </param>
    private static ServiceImportPlan? PlanAddOrUpdate(List<ServiceImportItem> list, TestMethodIndicator? existing,
        List<ServiceGroup> members, decimal? oldPrice, ServiceImportContext ctx, Dictionary<string, string> newGroups,
        string? movingFrom = null)
    {
        var moving = movingFrom != null;
        var memberKeys = members.Select(m => ImportKey(m.Name)).ToHashSet();
        var memberNames = moving ? movingFrom! : QuoteNames(members.Select(m => m.Name));

        // Dòng quyết định ĐVT / giá / HĐ phụ của bộ (kể cả dòng trùng tên — đã kiểm không mâu thuẫn)
        var providers = list
            .Where(i => i.Action == "U" ? moving || memberKeys.Contains(i.NameKey) : members.Count == 0 && !moving)
            .ToList();
        var unit = providers.Select(i => i.Unit).FirstOrDefault(v => v != null);
        var price = providers.Select(i => i.UnitPrice).FirstOrDefault(v => v.HasValue);
        var subcontract = providers.Select(i => i.IsSubcontract).FirstOrDefault(v => v.HasValue);
        var unique = DedupeByServiceGroup(list);

        if (existing == null)
        {
            ServiceImportItem? creator = null;
            var groups = new List<ServiceImportGroupRef>();
            foreach (var item in unique)
            {
                if (item.Action == "U")
                {
                    Skip(item.Dto, "Chưa có dịch vụ này — U không làm gì");
                    continue;
                }
                groups.Add(GroupRefOf(ctx, newGroups, item));
                if (creator == null)
                {
                    creator = item;
                    continue;
                }
                item.Dto.Result = ServiceImportRowResult.AddGroup;
                item.Dto.Message = $"Thêm tên dịch vụ cho bộ tạo ở dòng {creator.Dto.Line} (dùng chung ĐVT / giá / HĐ phụ)";
            }
            if (creator == null)
            {
                return null;
            }

            var (methodId, indicatorId, specimenTypeId) = creator.Key;
            var method = ctx.Methods.Get(methodId);
            // ĐVT trống → ĐVT của PP; PP cũng không có (vd. nhà thầu phụ) → "-" (BA 05/12)
            creator.Dto.Unit = unit ?? (string.IsNullOrWhiteSpace(method.Unit) ? NoUnit : method.Unit);
            creator.Dto.UnitPrice = price;
            creator.Dto.IsSubcontract = subcontract ?? false;
            creator.Dto.Result = ServiceImportRowResult.Create;
            creator.Dto.Message = price.HasValue ? null : "Chưa có giá → Chờ định giá";
            return new ServiceImportPlan(creator.Dto.Line, null)
            {
                TestMethodId = methodId,
                IndicatorId = indicatorId,
                SpecimenTypeId = specimenTypeId,
                Groups = groups,
                Unit = creator.Dto.Unit,
                UnitPrice = price,
                IsSubcontract = creator.Dto.IsSubcontract,
            };
        }

        var code = existing.ServiceCode;
        var changes = new List<string>();
        var unitChanged = unit != null && unit != existing.Unit;
        if (unitChanged)
        {
            changes.Add($"ĐVT {existing.Unit ?? "(trống)"} → {unit}");
        }
        var priceChanged = price.HasValue && RoundPrice(price) != RoundPrice(oldPrice);
        if (priceChanged)
        {
            changes.Add($"giá {FormatImportPrice(oldPrice)} → {FormatImportPrice(price)}");
        }
        var subcontractChanged = subcontract.HasValue && subcontract.Value != existing.IsSubcontract;
        if (subcontractChanged)
        {
            changes.Add($"HĐ phụ {YesNo(existing.IsSubcontract)} → {YesNo(subcontract!.Value)}");
        }
        // Giá trị của bộ sau khi nhập — dòng A thêm tên phải khớp
        var effectiveUnit = unitChanged ? unit : existing.Unit;
        var effectivePrice = price ?? oldPrice;
        var effectiveSubcontract = subcontract ?? existing.IsSubcontract;

        var finalGroups = members.Select(m => new ServiceImportGroupRef(m.Id, m.Name)).ToList();
        var added = false;
        ServiceImportItem? valueRow = null;
        foreach (var item in unique)
        {
            var inMembers = memberKeys.Contains(item.NameKey);
            if (item.Action == "U" && moving)
            {
                // Chuyển bộ: dòng U đầu tiên mang giá trị mới, các dòng U khác chỉ thêm tên
                finalGroups.Add(GroupRefOf(ctx, newGroups, item));
                added = true;
                if (valueRow == null)
                {
                    valueRow = item;
                }
                else
                {
                    item.Dto.Result = ServiceImportRowResult.AddGroup;
                    item.Dto.Message = $"Thêm tên dịch vụ cho bộ ({code}) — ĐVT / giá / HĐ phụ theo dòng {valueRow.Dto.Line}";
                }
                continue;
            }
            if (item.Action == "U")
            {
                if (!inMembers)
                {
                    Skip(item.Dto, members.Count == 0
                        ? $"Bộ ({code}) chưa thuộc tên dịch vụ nào — U không làm gì (gán tên thì để A)"
                        : $"Bộ ({code}) đang thuộc dịch vụ {memberNames}, không có tên trên dòng — U không làm gì (thêm tên thì để A)");
                }
                else if (valueRow == null)
                {
                    valueRow = item;
                }
                else
                {
                    item.Dto.Result = ServiceImportRowResult.Same;
                    item.Dto.Message = $"Bộ dùng chung ĐVT / giá / HĐ phụ cho mọi tên dịch vụ — cập nhật ở dòng {valueRow.Dto.Line}";
                }
                continue;
            }

            if (inMembers)
            {
                Skip(item.Dto, $"Đã có ({code}) — không thêm. Muốn sửa giá / ĐVT / HĐ phụ thì để U");
                continue;
            }
            if (members.Count > 0 || moving)
            {
                var mismatches = new List<string>();
                if (item.Unit != null && item.Unit != effectiveUnit)
                {
                    mismatches.Add($"ĐVT \"{effectiveUnit ?? "(trống)"}\"");
                }
                if (item.UnitPrice.HasValue && RoundPrice(item.UnitPrice) != RoundPrice(effectivePrice))
                {
                    mismatches.Add($"đơn giá {FormatImportPrice(effectivePrice)}");
                }
                if (item.IsSubcontract.HasValue && item.IsSubcontract.Value != effectiveSubcontract)
                {
                    mismatches.Add($"HĐ phụ {YesNo(effectiveSubcontract)}");
                }
                if (mismatches.Count > 0)
                {
                    item.Dto.Errors.Add($"Bộ đã có ({code}) ở dịch vụ {memberNames} với {string.Join(", ", mismatches)} — " +
                                        "1 bộ dùng chung 1 ĐVT / 1 đơn giá / 1 HĐ phụ cho mọi tên dịch vụ. " +
                                        "Để trống hoặc ghi giống; muốn đổi thì thêm dòng U ở tên đang có");
                    continue;
                }
            }

            finalGroups.Add(GroupRefOf(ctx, newGroups, item));
            added = true;
            if (members.Count == 0 && valueRow == null && !moving)
            {
                // Bộ chưa thuộc tên nào → dòng A đầu tiên gán tên + sửa ĐVT / giá / HĐ phụ
                valueRow = item;
                continue;
            }
            item.Dto.Result = ServiceImportRowResult.AddGroup;
            item.Dto.Message = moving
                ? $"Chuyển bộ ({code}) từ dịch vụ {memberNames} sang tên \"{item.Dto.ServiceGroupName}\" (giữ ĐVT / giá / HĐ phụ)"
                : members.Count > 0
                    ? $"Bộ đã có ({code}) ở dịch vụ {memberNames} → thêm tên \"{item.Dto.ServiceGroupName}\" (dùng chung ĐVT / giá / HĐ phụ)"
                    : $"Thêm tên dịch vụ cho bộ ({code}) — gán tên ở dòng {valueRow!.Dto.Line}";
        }

        if (valueRow != null)
        {
            var messages = new List<string>();
            if (moving)
            {
                messages.Add($"chuyển từ dịch vụ {memberNames} sang \"{valueRow.Dto.ServiceGroupName}\"");
            }
            else if (valueRow.Action == "A")
            {
                messages.Add($"gán vào dịch vụ \"{valueRow.Dto.ServiceGroupName}\"");
            }
            messages.AddRange(changes);
            if (messages.Count == 0)
            {
                valueRow.Dto.Result = ServiceImportRowResult.Same;
                valueRow.Dto.Message = $"Đã có ({code}) — không có gì thay đổi";
            }
            else
            {
                valueRow.Dto.Result = ServiceImportRowResult.Update;
                valueRow.Dto.Message = string.Join("; ", messages);
            }
        }

        if (!added && !unitChanged && !priceChanged && !subcontractChanged)
        {
            return null;
        }
        return new ServiceImportPlan(list[0].Dto.Line, existing)
        {
            Groups = added ? finalGroups : null,
            Unit = unitChanged ? unit : null,
            UnitPrice = price,
            PriceChanged = priceChanged,
            IsSubcontract = subcontractChanged ? subcontract : null,
        };
    }

    /// <summary>
    /// D của 1 bộ: gỡ tên trên dòng khỏi bộ (bộ, mã DV, giá, định mức giữ nguyên);
    /// gỡ hết mọi tên của bộ → xóa (mềm) bộ. Tên trên dòng không phải tên của bộ → không làm gì.
    /// </summary>
    private static ServiceImportPlan? PlanRemoval(List<ServiceImportItem> list, TestMethodIndicator? existing, List<ServiceGroup> members)
    {
        var unique = DedupeByServiceGroup(list);
        if (existing == null)
        {
            foreach (var item in unique)
            {
                Skip(item.Dto, "Chưa có dịch vụ này — D không làm gì");
            }
            return null;
        }

        var code = existing.ServiceCode;
        var targets = new List<ServiceImportItem>();
        foreach (var item in unique)
        {
            if (members.Any(m => ImportKey(m.Name) == item.NameKey))
            {
                targets.Add(item);
                continue;
            }
            Skip(item.Dto, members.Count == 0
                ? $"Bộ ({code}) chưa thuộc tên dịch vụ nào — D không làm gì"
                : $"Bộ ({code}) đang thuộc dịch vụ {QuoteNames(members.Select(m => m.Name))}, không có tên trên dòng — D không làm gì");
        }
        if (targets.Count == 0)
        {
            return null;
        }

        var targetKeys = targets.Select(t => t.NameKey).ToHashSet();
        var remaining = members.Where(m => !targetKeys.Contains(ImportKey(m.Name))).ToList();
        if (remaining.Count == 0)
        {
            var last = targets[^1];
            foreach (var item in targets)
            {
                if (item == last)
                {
                    item.Dto.Result = ServiceImportRowResult.Delete;
                    item.Dto.Message = members.Count > 1 ? $"Gỡ hết tên dịch vụ → xóa bộ ({code})" : null;
                }
                else
                {
                    item.Dto.Result = ServiceImportRowResult.RemoveGroup;
                    item.Dto.Message = $"Gỡ tên \"{item.Dto.ServiceGroupName}\" (dòng {last.Dto.Line} gỡ tên cuối → xóa bộ {code})";
                }
            }
            return new ServiceImportPlan(list[0].Dto.Line, existing) { IsDelete = true };
        }

        var remainingNames = QuoteNames(remaining.Select(m => m.Name));
        foreach (var item in targets)
        {
            item.Dto.Result = ServiceImportRowResult.RemoveGroup;
            item.Dto.Message = $"Gỡ tên \"{item.Dto.ServiceGroupName}\" — bộ ({code}) vẫn còn ở dịch vụ {remainingNames}";
        }
        return new ServiceImportPlan(list[0].Dto.Line, existing)
        {
            Groups = remaining.Select(m => new ServiceImportGroupRef(m.Id, m.Name)).ToList(),
        };
    }

    /// <summary>Tên dịch vụ đang có bộ nhưng sau khi nhập không còn bộ nào (gỡ / xóa hết) — vẫn giữ tên, chỉ cảnh báo</summary>
    private static List<string> FindEmptiedServiceGroups(ServiceImportContext ctx, List<ServiceImportPlan> plans)
    {
        var counts = new Dictionary<Guid, int>();
        foreach (var service in ctx.Services)
        {
            foreach (var group in MemberGroups(ctx, service))
            {
                counts[group.Id] = counts.GetValueOrDefault(group.Id) + 1;
            }
        }
        var before = counts.Keys.ToList();

        foreach (var plan in plans)
        {
            if (plan.Existing != null && (plan.IsDelete || plan.Groups != null))
            {
                foreach (var group in MemberGroups(ctx, plan.Existing))
                {
                    counts[group.Id]--;
                }
            }
            if (!plan.IsDelete && plan.Groups != null)
            {
                foreach (var id in plan.Groups.Where(g => g.Id.HasValue).Select(g => g.Id!.Value))
                {
                    counts[id] = counts.GetValueOrDefault(id) + 1;
                }
            }
        }

        return before
            .Where(id => counts[id] <= 0)
            .Select(id => ctx.GroupsById[id].Name)
            .OrderBy(n => n, ImportNameComparer)
            .ToList();
    }

    /// <summary>Tên dịch vụ (còn tồn tại) của bộ: tên chính trước, rồi các tên thêm theo thứ tự gắn.</summary>
    private static List<ServiceGroup> MemberGroups(ServiceImportContext ctx, TestMethodIndicator service)
        => ServiceGroupMembershipManager
            .GroupIdsOf(service, ctx.ExtraGroups.GetValueOrDefault(service.Id))
            .Select(id => ctx.GroupsById.GetValueOrDefault(id))
            .OfType<ServiceGroup>()
            .ToList();

    /// <summary>Tên dịch vụ trên dòng: đã có → theo Id; chưa có → ghi nhận để tạo (giữ cách viết của dòng đầu tiên).</summary>
    private static ServiceImportGroupRef GroupRefOf(ServiceImportContext ctx, Dictionary<string, string> newGroups, ServiceImportItem item)
    {
        if (ctx.Groups.TryGetValue(item.NameKey, out var group))
        {
            return new ServiceImportGroupRef(group.Id, group.Name);
        }
        newGroups.TryAdd(item.NameKey, item.Dto.ServiceGroupName!);
        item.Dto.NewServiceGroup = true;
        return new ServiceImportGroupRef(null, item.Dto.ServiceGroupName!);
    }

    private static string QuoteNames(IEnumerable<string> names) => string.Join(", ", names.Select(n => $"\"{n}\""));

    private static string YesNo(bool value) => value ? "Y" : "N";

    /// <summary>Cột giá lưu 2 chữ số thập phân → so sánh sau khi làm tròn</summary>
    private static decimal? RoundPrice(decimal? value) => value.HasValue ? Math.Round(value.Value, 2) : null;

    private static string FormatImportPrice(decimal? value)
        => value.HasValue ? value.Value.ToString("#,0.##", CultureInfo.GetCultureInfo("vi-VN")) : "Chờ định giá";

    private async Task<ServiceImportContext> LoadImportContextAsync()
    {
        var services = await _serviceRepository.GetListAsync();
        var methods = await _testMethodRepository.GetListAsync();
        var indicators = await _indicatorRepository.GetListAsync();
        var specimens = await _specimenTypeRepository.GetListAsync();
        var groups = await _serviceGroupRepository.GetListAsync();

        // Dịch vụ của chỉ tiêu / phương pháp đã xóa không còn hiển thị → không tính là "đã có"
        var methodIds = methods.Select(m => m.Id).ToHashSet();
        var indicatorIds = indicators.Select(i => i.Id).ToHashSet();
        services = services.Where(s => methodIds.Contains(s.TestMethodId) && indicatorIds.Contains(s.IndicatorId)).ToList();

        var serviceIds = services.Select(s => s.Id).ToHashSet();
        var linkQuery = await _membershipManager.GetLinkQueryableAsync();
        var links = (await AsyncExecuter.ToListAsync(linkQuery.OrderBy(l => l.CreationTime).ThenBy(l => l.Id)))
            .Where(l => serviceIds.Contains(l.TestMethodIndicatorId))
            .ToList();

        return new ServiceImportContext
        {
            Services = services,
            Links = links,
            ExtraGroups = ServiceGroupMembershipManager.ToExtraMap(links),
            Methods = new ImportLookup<TestMethod>(methods, m => m.Id, m => m.Name, m => m.Code, m => m.IsActive),
            Indicators = new ImportLookup<Indicator>(indicators, i => i.Id, i => i.Name, i => i.Code, i => i.IsActive),
            TopIndicators = new ImportLookup<Indicator>(indicators.Where(i => i.ParentIndicatorId == null), i => i.Id, i => i.Name, i => i.Code, i => i.IsActive),
            SubIndicators = indicators
                .Where(i => i.ParentIndicatorId.HasValue)
                .GroupBy(i => i.ParentIndicatorId!.Value)
                .ToDictionary(g => g.Key, g => new ImportLookup<Indicator>(g, i => i.Id, i => i.Name, i => i.Code, i => i.IsActive)),
            Specimens = new ImportLookup<SpecimenType>(specimens, s => s.Id, s => s.Name, s => s.Code, s => s.IsActive),
            Groups = groups.GroupBy(g => ImportKey(g.Name)).ToDictionary(g => g.Key, g => g.First()),
            GroupsById = groups.ToDictionary(g => g.Id),
            UnitCatalog = await MeasureUnits.GetAsync(),
        };
    }

    private static Guid? Resolve<T>(ImportLookup<T> lookup, string? text, string label, List<string> errors)
    {
        if (text == null)
        {
            errors.Add($"Thiếu {label}");
            return null;
        }

        var (id, ambiguous) = lookup.Find(text);
        if (id.HasValue)
        {
            return id;
        }
        errors.Add(ambiguous
            ? $"{label} \"{text}\" trùng tên trong danh mục — ghi dạng Tên [Mã]"
            : $"{label} \"{text}\" không có trong danh mục");
        return null;
    }

    /// <summary>
    /// Chỉ tiêu (+ Chỉ tiêu phụ): ưu tiên chỉ tiêu cấp trên cùng, không thấy thì tra toàn danh mục (file cũ ghi thẳng tên chỉ tiêu con);
    /// có Chỉ tiêu phụ → tra trong các chỉ tiêu con của chỉ tiêu đó.
    /// </summary>
    private static Guid? ResolveIndicator(ServiceImportContext ctx, string? name, string? subName, List<string> errors)
    {
        if (name == null)
        {
            errors.Add("Thiếu Chỉ tiêu");
            return null;
        }

        var (id, ambiguous) = ctx.TopIndicators.Find(name);
        if (!id.HasValue && !ambiguous)
        {
            (id, ambiguous) = ctx.Indicators.Find(name);
        }
        if (!id.HasValue)
        {
            errors.Add(ambiguous
                ? $"Chỉ tiêu \"{name}\" trùng tên trong danh mục — ghi dạng Tên [Mã]"
                : $"Chỉ tiêu \"{name}\" không có trong danh mục");
            return null;
        }
        if (subName == null)
        {
            return id;
        }

        if (!ctx.SubIndicators.TryGetValue(id.Value, out var children))
        {
            errors.Add($"Chỉ tiêu \"{name}\" không có chỉ tiêu phụ");
            return null;
        }
        var (subId, subAmbiguous) = children.Find(subName);
        if (!subId.HasValue)
        {
            errors.Add(subAmbiguous
                ? $"Chỉ tiêu phụ \"{subName}\" trùng tên trong chỉ tiêu \"{name}\" — ghi dạng Tên [Mã]"
                : $"Chỉ tiêu \"{name}\" không có chỉ tiêu phụ \"{subName}\"");
        }
        return subId;
    }

    /// <summary>
    /// ĐVT (chữ thường, đã kiểm tra ở bước đọc file) → kèm bản có định dạng: đúng ĐVT đang có của bộ / của PP
    /// thì lấy bản đang lưu, chọn trong danh mục thì lấy bản định dạng của danh mục (ô Excel "m3" → "m³").
    /// Trống → ĐVT của PP.
    /// </summary>
    private static MeasureUnitValue? ResolveImportUnit(ServiceImportContext ctx, string? unit, TestMethod method,
        TestMethodIndicator? existing)
    {
        var methodUnit = MeasureUnitValue.Stored(method.Unit, method.FormattedUnit);
        if (MeasureUnitText.TextKey(unit).Length == 0)
        {
            return methodUnit;
        }
        return ctx.UnitCatalog.TryResolve(unit,
                   existing == null ? null : MeasureUnitValue.Stored(existing.Unit, existing.FormattedUnit),
                   methodUnit)
               ?? new MeasureUnitValue(unit!, MeasureUnitText.ToHtml(unit!));
    }

    private static void Skip(ServiceImportRowDto dto, string message)
    {
        dto.Result = ServiceImportRowResult.Skip;
        dto.Message = message;
    }

    private static bool IsBlankImportRow(ServiceImportRowInput r)
        => string.IsNullOrWhiteSpace(r.Action) && string.IsNullOrWhiteSpace(r.ServiceGroupName)
           && string.IsNullOrWhiteSpace(r.TestMethodName) && string.IsNullOrWhiteSpace(r.SpecimenTypeName)
           && string.IsNullOrWhiteSpace(r.IndicatorName) && string.IsNullOrWhiteSpace(r.SubIndicatorName)
           && string.IsNullOrWhiteSpace(r.Unit)
           && string.IsNullOrWhiteSpace(r.UnitPrice) && string.IsNullOrWhiteSpace(r.Subcontract);

    private static string? ParseAction(string? value) => ImportKey(value) switch
    {
        "a" or "add" => "A",
        "u" or "update" => "U",
        "d" or "delete" => "D",
        _ => null,
    };

    private static bool? ParseYesNo(string? value) => ImportKey(value) switch
    {
        "y" or "yes" or "có" or "x" or "1" or "true" => true,
        "n" or "no" or "không" or "0" or "false" => false,
        _ => null,
    };

    /// <summary>Giữ nguyên cách viết (NFC, bỏ khoảng trắng thừa); ô trống → null</summary>
    private static string? CleanText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        var text = value.Normalize(NormalizationForm.FormC).Replace(' ', ' ');
        return Regex.Replace(text.Trim(), @"\s+", " ");
    }

    /// <summary>Khóa so khớp: như <see cref="CleanText"/> và không phân biệt hoa thường</summary>
    private static string ImportKey(string? value) => CleanText(value)?.ToLowerInvariant() ?? "";

    private static decimal? ParseImportDecimal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        // Bỏ đơn vị tiền gõ kèm: "500.000 đ", "500000 VNĐ", "500.000₫"
        var text = Regex.Replace(value, @"(?i)vn[dđ]|[đ₫]|\s", "");
        if (text == "")
        {
            return null;
        }

        // Ô chữ kiểu vi-VN "500.000" / "1.234.500,5": dấu chấm là phân cách nghìn (không đọc thành 500)
        if (ViThousandsNumber.IsMatch(text))
        {
            return decimal.TryParse(text, NumberStyles.Number, new CultureInfo("vi-VN"), out var viNumber) ? viNumber : null;
        }
        // "500,000" / "1,234.5" kiểu Anh-Mỹ (giá tiền: nhóm 3 số sau dấu phẩy là phân cách nghìn)
        if (EnThousandsNumber.IsMatch(text))
        {
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var enNumber) ? enNumber : null;
        }
        // "1,5" → thập phân kiểu vi-VN
        if (text.Contains(',') && !text.Contains('.'))
        {
            return decimal.TryParse(text, NumberStyles.Number, new CultureInfo("vi-VN"), out var viDecimal) ? viDecimal : null;
        }

        // Ô số Excel (FE gửi dạng 500000 / 1234.5 / 1E+06)
        return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    private static readonly Regex ViThousandsNumber = new(@"^-?\d{1,3}(\.\d{3})+(,\d+)?$", RegexOptions.Compiled);
    private static readonly Regex EnThousandsNumber = new(@"^-?\d{1,3}(,\d{3})+(\.\d+)?$", RegexOptions.Compiled);

    // ───────────────────────── Kiểu nội bộ ─────────────────────────

    private sealed class ServiceImportContext
    {
        public List<TestMethodIndicator> Services { get; init; } = new();
        /// <summary>Link tên thêm của các bộ (theo thứ tự gắn)</summary>
        public List<ServiceGroupLink> Links { get; init; } = new();
        /// <summary>Tên thêm (không gồm tên chính) theo Id bộ</summary>
        public Dictionary<Guid, List<Guid>> ExtraGroups { get; init; } = new();
        public ImportLookup<TestMethod> Methods { get; init; } = null!;
        public ImportLookup<Indicator> Indicators { get; init; } = null!;
        /// <summary>Chỉ tiêu cấp trên cùng (không phải chỉ tiêu phụ)</summary>
        public ImportLookup<Indicator> TopIndicators { get; init; } = null!;
        /// <summary>Chỉ tiêu phụ theo Id chỉ tiêu cha</summary>
        public Dictionary<Guid, ImportLookup<Indicator>> SubIndicators { get; init; } = new();
        public ImportLookup<SpecimenType> Specimens { get; init; } = null!;
        /// <summary>Tên dịch vụ theo khóa so khớp</summary>
        public Dictionary<string, ServiceGroup> Groups { get; init; } = new();
        public Dictionary<Guid, ServiceGroup> GroupsById { get; init; } = new();
        /// <summary>Danh mục ĐVT đang hoạt động của chi nhánh</summary>
        public MeasureUnitCatalog UnitCatalog { get; init; } = null!;
    }

    private sealed class ServiceImportAnalysis
    {
        public ServiceImportAnalysis(ServiceImportPreviewDto preview, ServiceImportContext context)
        {
            Preview = preview;
            Context = context;
        }

        public ServiceImportPreviewDto Preview { get; }
        public ServiceImportContext Context { get; }
        /// <summary>Mỗi bộ PP + Nền + CT có thay đổi = 1 kế hoạch</summary>
        public List<ServiceImportPlan> Plans { get; } = new();
    }

    /// <summary>1 dòng hợp lệ có thao tác, kèm giá trị gốc trên file (trước khi điền mặc định)</summary>
    private sealed class ServiceImportItem
    {
        public ServiceImportItem(ServiceImportRowDto dto, (Guid TestMethodId, Guid IndicatorId, Guid? SpecimenTypeId) key, string action)
        {
            Dto = dto;
            Key = key;
            Action = action;
            NameKey = ImportKey(dto.ServiceGroupName);
            Unit = dto.Unit;
            UnitPrice = dto.UnitPrice;
            IsSubcontract = dto.IsSubcontract;
        }

        public ServiceImportRowDto Dto { get; }
        public (Guid TestMethodId, Guid IndicatorId, Guid? SpecimenTypeId) Key { get; }
        /// <summary>A / U / D</summary>
        public string Action { get; }
        public string NameKey { get; }
        public string? Unit { get; }
        public decimal? UnitPrice { get; }
        public bool? IsSubcontract { get; }
    }

    /// <summary>Tên dịch vụ đích: Id khi đã có, null = tên mới (tạo lúc nhập)</summary>
    private sealed record ServiceImportGroupRef(Guid? Id, string Name);

    private sealed class ServiceImportPlan
    {
        public ServiceImportPlan(int line, TestMethodIndicator? existing)
        {
            Line = line;
            Existing = existing;
        }

        public int Line { get; }
        /// <summary>null = tạo bộ mới</summary>
        public TestMethodIndicator? Existing { get; }
        public Guid TestMethodId { get; init; }
        public Guid IndicatorId { get; init; }
        public Guid? SpecimenTypeId { get; init; }
        /// <summary>Gỡ hết tên → xóa (mềm) bộ</summary>
        public bool IsDelete { get; init; }
        /// <summary>Tên dịch vụ của bộ sau khi nhập (tên đầu = tên chính); null = không đổi</summary>
        public List<ServiceImportGroupRef>? Groups { get; init; }
        /// <summary>Tạo mới: ĐVT của bộ. Bộ đã có: chỉ có khi đổi.</summary>
        public string? Unit { get; init; }
        public decimal? UnitPrice { get; init; }
        public bool PriceChanged { get; init; }
        /// <summary>Tạo mới: HĐ phụ của bộ. Bộ đã có: chỉ có khi đổi.</summary>
        public bool? IsSubcontract { get; init; }
    }

    /// <summary>
    /// Tra danh mục theo "Tên [Mã]", tên (nếu duy nhất) hoặc mã. Nhãn trên file mẫu: tên, trùng tên thì kèm [Mã].
    /// </summary>
    private sealed class ImportLookup<T>
    {
        private readonly Dictionary<Guid, T> _byId;
        private readonly Dictionary<Guid, string> _labels;
        private readonly Dictionary<string, List<Guid>> _byName;
        private readonly Dictionary<string, List<Guid>> _byCode;
        private readonly Func<T, bool> _isActive;

        /// <param name="isActive">
        /// Trùng tên giữa bản đang dùng và bản Ngừng (vd. sau xử lý trùng chỉ tiêu / phương pháp, bản Ngừng giữ nguyên tên)
        /// → tên trơn trỏ về bản đang dùng; bản Ngừng chỉ chọn được bằng "Tên [Mã]".
        /// </param>
        public ImportLookup(IEnumerable<T> items, Func<T, Guid> id, Func<T, string?> name, Func<T, string?> code, Func<T, bool> isActive)
        {
            var list = items.ToList();
            _isActive = isActive;
            _byId = list.ToDictionary(id);
            _byName = list.GroupBy(i => ImportKey(name(i))).Where(g => g.Key != "").ToDictionary(g => g.Key, g => g.Select(id).ToList());
            _byCode = list.GroupBy(i => ImportKey(code(i))).Where(g => g.Key != "").ToDictionary(g => g.Key, g => g.Select(id).ToList());
            _labels = list.ToDictionary(id, i =>
            {
                var n = CleanText(name(i)) ?? "";
                var c = CleanText(code(i));
                var ownsName = _byName.TryGetValue(ImportKey(n), out var same) && PickByName(same) == id(i);
                return (n == "" || !ownsName) && c != null ? $"{n} [{c}]".Trim() : n;
            });
            Labels = _labels.Values.Where(l => l != "").Distinct().OrderBy(l => l, ImportNameComparer).ToList();
        }

        public List<string> Labels { get; }

        public IEnumerable<T> All => _byId.Values;

        public T Get(Guid id) => _byId[id];

        public bool Contains(Guid id) => _byId.ContainsKey(id);

        public string LabelOf(Guid id) => _labels.GetValueOrDefault(id) ?? "";

        public (Guid? Id, bool Ambiguous) Find(string text)
        {
            var match = ImportNameWithCode.Match(text);
            if (match.Success && _byCode.TryGetValue(ImportKey(match.Groups[2].Value), out var byBracket) && byBracket.Count == 1)
            {
                return (byBracket[0], false);
            }
            if (_byName.TryGetValue(ImportKey(text), out var byName))
            {
                var picked = PickByName(byName);
                return picked.HasValue ? (picked, false) : (null, true);
            }
            if (_byCode.TryGetValue(ImportKey(text), out var byCode) && byCode.Count == 1)
            {
                return (byCode[0], false);
            }
            return (null, false);
        }

        /// <summary>1 bản → bản đó; nhiều bản cùng tên → bản đang dùng duy nhất; còn lại (≥ 2 bản đang dùng / toàn bản Ngừng) → mơ hồ.</summary>
        private Guid? PickByName(List<Guid> ids)
        {
            if (ids.Count == 1)
            {
                return ids[0];
            }
            var active = ids.Where(x => _isActive(_byId[x])).ToList();
            return active.Count == 1 ? active[0] : null;
        }
    }
}
