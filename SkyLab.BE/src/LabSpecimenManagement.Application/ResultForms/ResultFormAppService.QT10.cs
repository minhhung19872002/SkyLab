using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.SamplingTickets;
using LabSpecimenManagement.TestRequests;
using Microsoft.Extensions.Logging;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.ResultForms;

/// <summary>
/// In kết quả theo biểu mẫu QT.10 (Phiếu kết quả thử nghiệm 2026).
/// - BM01: 1 file / mẫu (caller gọi từng nhóm mẫu).
/// - BM02: 1 file cho nhiều mẫu — trang 1 gộp thông tin mẫu, bảng kết quả lặp lại theo từng mẫu.
/// Bảng kết quả có 3 kiểu dòng: chỉ tiêu cha (gộp ô TT + tên cha), chỉ tiêu con, chỉ tiêu đơn.
/// </summary>
public partial class ResultFormAppService
{
    private const string QT10MarkerParent = "{{TestTableParent}}";
    private const string QT10MarkerChild = "{{TestTableChild}}";
    private const string QT10MarkerSingle = "{{TestTable}}";
    private static readonly Regex QT10MarkerRegex = new(@"\{\{TestTable(Parent|Child)?\}\}\s*", RegexOptions.Compiled);

    // Chỉ coi là HTML khi có thẻ định dạng thật (từ RichTextEditor) — tránh nhầm kết quả kiểu "<10 (LOD > 5)" thành thẻ HTML
    private static readonly Regex QT10HtmlTagRegex = new(
        @"</?(b|i|u|s|strike|del|ins|sub|sup|strong|em|p|br|span|div|font)\b[^>]*>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex QT10UnsafeFileCharRegex = new(@"[^\p{L}\p{N}_-]+", RegexOptions.Compiled);

    private static bool IsQT10Html(string? value) => !string.IsNullOrEmpty(value) && QT10HtmlTagRegex.IsMatch(value);

    // Xuống dòng cho đúng template: ô Chỉ tiêu (cha/con/đơn) ngắt sau "/ " (tên Việt/ tên Anh),
    // ô Phương pháp ngắt trước "(" đầu tiên (TGlab.02 ↵ (Ref...)). Cột ĐVT, Kết quả giữ nguyên.
    private static readonly HashSet<string> QT10SlashBreakKeys = new() { "{{Parameters}}", "{{ParentParameters}}", "{{SubParameters}}" };
    private const string QT10ParenBreakKey = "{{TestMethod}}";
    private const string QT10Br = "<br>";
    // Bỏ khoảng trắng dính quanh điểm ngắt (kể cả cách bởi thẻ inline) để dòng mới không thụt/thừa space
    private static readonly Regex QT10SpaceBeforeBrRegex = new(@"(?:\s|&nbsp;|&#160;)+((?:<[^>]+>)*)<br>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex QT10SpaceAfterBrRegex = new(@"<br>((?:<[^>]+>)*)(?:\s|&nbsp;|&#160;)+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex QT10SingleParagraphRegex = new(@"^<p\b[^>]*>(.*)</p>$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);
    // Ký hiệu chú thích ngắn như (a), (b), (*) — không coi là điểm ngắt
    private const int QT10MaxMarkerLength = 2;

    /// <summary>
    /// Chèn 1 điểm xuống dòng vào ô Chỉ tiêu / Phương pháp. Có điểm ngắt → trả về HTML có &lt;br&gt;
    /// (đi đường định dạng, giữ căn lề của ô); không có → trả nguyên giá trị.
    /// </summary>
    private static string ApplyQT10LineBreak(string key, string value)
    {
        var isSlash = QT10SlashBreakKeys.Contains(key);
        if (!isSlash && key != QT10ParenBreakKey) return value;
        if (string.IsNullOrWhiteSpace(value)) return value;

        // Tên từ RichTextEditor/import có thể bọc 1 lớp <p>…</p> → gỡ ra (converter cũng bỏ break cuối nên hiển thị như nhau)
        var html = value.Trim();
        var wrapped = QT10SingleParagraphRegex.Match(html);
        if (wrapped.Success && !wrapped.Groups[1].Value.Contains("<p", StringComparison.OrdinalIgnoreCase))
        {
            html = wrapped.Groups[1].Value.Trim();
        }

        // Đã có xuống dòng do người dùng nhập (nhiều đoạn, <br>, \n) → tôn trọng, không ngắt thêm
        if (html.Contains('\n')
            || html.Contains("<br", StringComparison.OrdinalIgnoreCase)
            || html.Contains("<p", StringComparison.OrdinalIgnoreCase)
            || html.Contains("<li", StringComparison.OrdinalIgnoreCase)) return value;

        if (!IsQT10Html(html)) html = EscapeQT10Html(WebUtility.HtmlDecode(html));
        var breakAt = isSlash ? FindQT10SlashBreak(html) : FindQT10ParenBreak(html);
        if (breakAt < 0) return value;

        var result = html[..breakAt] + QT10Br + html[breakAt..];
        result = QT10SpaceBeforeBrRegex.Replace(result, "$1" + QT10Br);
        result = QT10SpaceAfterBrRegex.Replace(result, QT10Br + "$1");
        return result;
    }

    private static string EscapeQT10Html(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static bool HasQT10VisibleText(string html) =>
        !string.IsNullOrWhiteSpace(HtmlToOpenXmlConverter.ConvertHtmlToPlainText(html));

    /// <summary>Vị trí ngay sau dấu "/" đầu tiên có khoảng trắng theo sau ("quả/ Cadmium", "Việt / Anh"); "mg/kg", "N/P" bỏ qua.</summary>
    private static int FindQT10SlashBreak(string html)
    {
        for (var i = 0; i < html.Length; i++)
        {
            if (html[i] == '<')
            {
                var end = html.IndexOf('>', i);
                if (end < 0) return -1;
                i = end;
                continue;
            }
            if (html[i] != '/') continue;

            // Ký tự hiển thị kế tiếp (bỏ qua thẻ) phải là khoảng trắng
            var j = i + 1;
            while (j < html.Length && html[j] == '<')
            {
                var end = html.IndexOf('>', j);
                if (end < 0) return -1;
                j = end + 1;
            }
            var followedBySpace = j < html.Length && (char.IsWhiteSpace(html[j])
                || string.Compare(html, j, "&nbsp;", 0, 6, StringComparison.OrdinalIgnoreCase) == 0
                || string.Compare(html, j, "&#160;", 0, 6, StringComparison.Ordinal) == 0);
            if (followedBySpace && HasQT10VisibleText(html[..i]) && HasQT10VisibleText(html[(i + 1)..]))
            {
                return i + 1;
            }
        }
        return -1;
    }

    /// <summary>
    /// Vị trí dấu "(" đầu tiên có chữ đứng trước; "(" trong chỉ số trên/dưới (vd ⁽ᵃ⁾)
    /// và ký hiệu ngắn kiểu "(a)", "(*)" không tính. Chỉ ngắt khi trong ngoặc là "Ref..."
    /// hoặc phần trước ngoặc là mã liền (TGlab.02); không thì -1.
    /// </summary>
    private static int FindQT10ParenBreak(string html)
    {
        var scriptDepth = 0;
        for (var i = 0; i < html.Length; i++)
        {
            if (html[i] == '<')
            {
                var end = html.IndexOf('>', i);
                if (end < 0) return -1;
                var tag = html.Substring(i + 1, end - i - 1).Trim().ToLowerInvariant();
                var closing = tag.StartsWith('/');
                var name = new string(tag.TrimStart('/').TakeWhile(char.IsLetter).ToArray());
                if (name is "sup" or "sub")
                {
                    scriptDepth = Math.Max(0, scriptDepth + (closing ? -1 : 1));
                }
                i = end;
                continue;
            }
            if (html[i] == '(' && scriptDepth == 0 && HasQT10VisibleText(html[..i]))
            {
                var close = html.IndexOf(')', i + 1);
                var inner = close > 0 ? HtmlToOpenXmlConverter.ConvertHtmlToPlainText(html[(i + 1)..close]).Trim() : null;
                if (inner != null && inner.Length <= QT10MaxMarkerLength) continue;

                // Chỉ ngắt kiểu "Mã (Ref. ...)": tên PP dạng câu mô tả "Định lượng ... (Mẫu rắn) - ..." để Word tự ngắt
                var before = HtmlToOpenXmlConverter.ConvertHtmlToPlainText(html[..i]).Trim();
                var isCode = !before.Any(char.IsWhiteSpace);
                var isRef = (inner ?? HtmlToOpenXmlConverter.ConvertHtmlToPlainText(html[(i + 1)..]).Trim())
                    .StartsWith("Ref", StringComparison.OrdinalIgnoreCase);
                return isCode || isRef ? i : -1;
            }
        }
        return -1;
    }

    private sealed class QT10ResultLine
    {
        public string? ParentName { get; set; }
        public string Name { get; set; } = "";
        public string TestMethod { get; set; } = "";
        public string Unit { get; set; } = "";
        public string Result { get; set; } = "";
    }

    /// <summary>1 dòng cấp 1 trong bảng: chỉ tiêu đơn (Children rỗng) hoặc nhóm cha + các chỉ tiêu con</summary>
    private sealed class QT10ResultItem
    {
        public int LabSortOrder { get; set; }
        public QT10ResultLine? Single { get; set; }
        public string ParentName { get; set; } = "";
        public List<QT10ResultLine> Children { get; set; } = new();
    }

    private sealed class QT10SampleBlock
    {
        public Guid SampleId { get; set; }
        public string SampleCode { get; set; } = "";
        public string SampleName { get; set; } = "";
        public List<QT10ResultItem> Items { get; set; } = new();
    }

    /// <summary>
    /// Sinh phiếu kết quả theo template QT.10-BM01 / QT.10-BM02 cho các chỉ tiêu QLCL đã duyệt.
    /// Với BM01 caller truyền chỉ tiêu của 1 mẫu; với BM02 truyền chỉ tiêu của tất cả mẫu được chọn.
    /// </summary>
    public async Task<GenerateResultFormOutput> GenerateQT10ResultFormAsync(GenerateMixedIndicatorInput input)
    {
        if (input.IndicatorIds == null || input.IndicatorIds.Count == 0)
        {
            throw new ValidationException("indicatorIds", "Vui lòng chọn ít nhất một chỉ tiêu");
        }

        var templateFileName = TemplateConstants.IsQT10CombinedTemplate(input.TemplateName)
            ? TemplateConstants.TemplateQT10_BM02
            : TemplateConstants.TemplateQT10_BM01;
        var isCombined = templateFileName == TemplateConstants.TemplateQT10_BM02;
        var templatePath = Path.Combine(_environment.WebRootPath ?? "", "templates", templateFileName);
        if (!File.Exists(templatePath))
        {
            throw new EntityNotFoundException("Template", templateFileName);
        }

        // 1. Load dữ liệu
        var qualityTask = await _qualityTaskRepository.GetAsync(input.TaskId);
        var qualityIndicators = await _qualityIndicatorRepository.GetListAsync(x => input.IndicatorIds.Contains(x.Id));
        foreach (var qi in qualityIndicators)
        {
            if (qi.QualityManagementTaskId != input.TaskId)
            {
                throw new ValidationException("indicator", "Có chỉ tiêu không thuộc công việc này");
            }
            if (qi.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
            {
                throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt", "indicator");
            }
        }

        var testRequest = await _testRequestRepository.GetAsync(qualityTask.TestRequestId);

        var labTaskIndicatorIds = qualityIndicators.Select(qi => qi.LaboratoryTaskIndicatorId).ToList();
        var labTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(x => labTaskIndicatorIds.Contains(x.Id));
        var labTaskIndicatorDict = labTaskIndicators.ToDictionary(x => x.Id);

        var labTaskIds = labTaskIndicators.Select(x => x.LaboratoryTaskId).Distinct().ToList();
        var labTasks = await _laboratoryTaskRepository.GetListAsync(x => labTaskIds.Contains(x.Id));
        var labIds = labTasks.Select(x => x.LaboratoryId).Distinct().ToList();
        var labs = labIds.Any()
            ? await Snapshot.GetListIncludingDeletedAsync<Laboratory>(x => labIds.Contains(x.Id))
            : new List<Laboratory>();
        var labSortOrderByTaskId = labTasks.ToDictionary(
            lt => lt.Id,
            lt => labs.FirstOrDefault(l => l.Id == lt.LaboratoryId)?.SortOrder ?? int.MaxValue);
        int LabSortOrderOf(LaboratoryTaskIndicator lti) => labSortOrderByTaskId.GetValueOrDefault(lti.LaboratoryTaskId, int.MaxValue);

        var sampleIndicatorIds = labTaskIndicators.Select(x => x.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(x => sampleIndicatorIds.Contains(x.Id));
        var sampleIndicatorDict = sampleIndicators.ToDictionary(x => x.Id);

        var sampleIds = sampleIndicators.Select(x => x.TestRequestSampleId).Distinct().ToList();
        var samples = (await _sampleRepository.GetListAsync(x => sampleIds.Contains(x.Id)))
            .OrderBy(s => s.SampleCode ?? "", NaturalSampleCodeComparer.Instance)
            .ToList();
        var sampleDict = samples.ToDictionary(s => s.Id);

        var indicatorIds = sampleIndicators.Select(x => x.IndicatorId).Distinct().ToList();
        var indicators = await Snapshot.GetListIncludingDeletedAsync<Indicator>(x => indicatorIds.Contains(x.Id));
        var missingParentIds = indicators
            .Where(i => i.ParentIndicatorId.HasValue)
            .Select(i => i.ParentIndicatorId!.Value)
            .Distinct()
            .Except(indicatorIds)
            .ToList();
        if (missingParentIds.Any())
        {
            indicators.AddRange(await Snapshot.GetListIncludingDeletedAsync<Indicator>(x => missingParentIds.Contains(x.Id)));
        }
        var indicatorDict = indicators.GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.First());

        var methodIds = labTaskIndicators.Where(x => x.MethodId.HasValue).Select(x => x.MethodId!.Value).Distinct().ToList();
        var methods = methodIds.Any()
            ? await Snapshot.GetListIncludingDeletedAsync<TestMethod>(x => methodIds.Contains(x.Id))
            : new List<TestMethod>();
        var methodDict = methods.ToDictionary(m => m.Id);

        var methodIndicators = methodIds.Any() && indicatorIds.Any()
            ? await _testMethodIndicatorRepository.GetListAsync(x =>
                methodIds.Contains(x.TestMethodId) && indicatorIds.Contains(x.IndicatorId))
            : new List<TestMethodIndicator>();

        string ResolveUnit(LaboratoryTaskIndicator lti)
        {
            if (!string.IsNullOrWhiteSpace(lti.Unit)) return lti.Unit!;
            if (lti.MethodId != null && sampleIndicatorDict.TryGetValue(lti.TestRequestSampleIndicatorId, out var si))
            {
                var tmi = methodIndicators.FirstOrDefault(x =>
                    x.TestMethodId == lti.MethodId && x.IndicatorId == si.IndicatorId && x.SpecimenTypeId == si.SpecimenTypeId);
                return tmi?.FormattedUnit ?? tmi?.Unit ?? "-";
            }
            return "-";
        }

        string ResolveMethod(LaboratoryTaskIndicator lti)
        {
            if (!string.IsNullOrWhiteSpace(lti.SubContractMethodName)) return lti.SubContractMethodName!;
            var method = lti.MethodId.HasValue ? methodDict.GetValueOrDefault(lti.MethodId.Value) : null;
            var formatted = SnapMethodFormattedName(lti, method);
            return !string.IsNullOrWhiteSpace(formatted) ? formatted! : SnapMethodName(lti, method);
        }

        string ResolveIndicatorName(TestRequestSampleIndicator? si, Indicator? indicator)
        {
            var formatted = SnapIndicatorFormattedName(si, indicator);
            var vietnamese = !string.IsNullOrWhiteSpace(formatted) ? formatted! : SnapIndicatorName(si, indicator);
            return CombineIndicatorLanguageName(vietnamese, indicator?.EnglishName, testRequest.ResultLanguage);
        }

        string ResolveParentName(Indicator parent)
        {
            var vietnamese = !string.IsNullOrWhiteSpace(parent.FormattedName) ? parent.FormattedName! : parent.Name;
            return CombineIndicatorLanguageName(vietnamese, parent.EnglishName, testRequest.ResultLanguage);
        }

        // 2. Dựng dữ liệu bảng kết quả theo từng mẫu
        var rows = qualityIndicators
            .Select(qi => labTaskIndicatorDict.GetValueOrDefault(qi.LaboratoryTaskIndicatorId))
            .Where(lti => lti != null)
            .Select(lti => new
            {
                Lti = lti!,
                Si = sampleIndicatorDict.GetValueOrDefault(lti!.TestRequestSampleIndicatorId)
            })
            .Where(x => x.Si != null)
            .Select(x => new
            {
                x.Lti,
                Si = x.Si!,
                Indicator = indicatorDict.GetValueOrDefault(x.Si!.IndicatorId)
            })
            .ToList();

        var blocks = new List<QT10SampleBlock>();
        foreach (var sample in samples)
        {
            var sampleRows = rows.Where(r => r.Si.TestRequestSampleId == sample.Id).ToList();
            if (!sampleRows.Any()) continue;

            QT10ResultLine ToLine(LaboratoryTaskIndicator lti, TestRequestSampleIndicator si, Indicator? indicator) => new()
            {
                Name = ResolveIndicatorName(si, indicator),
                TestMethod = ResolveMethod(lti),
                Unit = ResolveUnit(lti),
                Result = ConvertToSuperscriptDisplay(lti.Result)
            };

            var items = new List<QT10ResultItem>();

            // Chỉ tiêu con ghép dòng cha theo (chỉ tiêu cha, phương pháp) — cùng chỉ tiêu cha nhưng khác PP thì tách nhóm.
            // 1 chỉ tiêu + cùng PP có nhiều dòng cha (khác nền mẫu) → con chỉ theo dòng cùng nền mẫu (SubIndicatorParentMatcher);
            // mỗi mẫu + chỉ tiêu + PP chỉ 1 dòng cha → y hệt cách gom cũ.
            var parentMatchRows = sampleRows
                .Where(r => r.Indicator != null && r.Indicator.ParentIndicatorId == null)
                .Select(r => new SubIndicatorParentMatcher.Row(
                    r.Lti.Id, r.Si.TestRequestSampleId, r.Si.IndicatorId, null, r.Lti.MethodId, r.Si.SpecimenTypeId))
                .ToList();
            var childMatches = sampleRows
                .Where(r => r.Indicator?.ParentIndicatorId != null)
                .Select(r => new
                {
                    Row = r,
                    ParentIds = SubIndicatorParentMatcher.FindParentCandidates(
                            new SubIndicatorParentMatcher.Row(
                                r.Lti.Id, r.Si.TestRequestSampleId, r.Si.IndicatorId,
                                r.Indicator!.ParentIndicatorId, r.Lti.MethodId, r.Si.SpecimenTypeId),
                            parentMatchRows)
                        .Select(p => p.Id)
                        .ToHashSet()
                })
                .ToList();
            var handledChildIds = new HashSet<Guid>();

            foreach (var row in sampleRows
                         .Where(r => r.Indicator?.ParentIndicatorId == null)
                         .OrderBy(r => r.Indicator?.SortOrder ?? int.MaxValue))
            {
                var children = childMatches
                    .Where(m => row.Indicator != null && m.ParentIds.Contains(row.Lti.Id))
                    .Select(m => m.Row)
                    .ToList();
                if (children.Count > 0)
                {
                    handledChildIds.UnionWith(children.Select(c => c.Lti.Id));
                    items.Add(new QT10ResultItem
                    {
                        LabSortOrder = LabSortOrderOf(children.First().Lti),
                        ParentName = ResolveIndicatorName(row.Si, row.Indicator),
                        Children = children
                            .OrderBy(c => c.Indicator!.SortOrder)
                            .Select(c => ToLine(c.Lti, c.Si, c.Indicator))
                            .ToList()
                    });
                }
                else
                {
                    items.Add(new QT10ResultItem
                    {
                        LabSortOrder = LabSortOrderOf(row.Lti),
                        Single = ToLine(row.Lti, row.Si, row.Indicator)
                    });
                }
            }

            // Chỉ tiêu con mà chỉ tiêu cha không được chọn in → vẫn hiển thị nhóm theo tên chỉ tiêu cha
            foreach (var group in childMatches
                         .Select(m => m.Row)
                         .Where(c => !handledChildIds.Contains(c.Lti.Id))
                         .GroupBy(c => (ParentId: c.Indicator!.ParentIndicatorId!.Value, c.Lti.MethodId))
                         .OrderBy(g => indicatorDict.GetValueOrDefault(g.Key.ParentId)?.SortOrder ?? int.MaxValue))
            {
                var parent = indicatorDict.GetValueOrDefault(group.Key.ParentId);
                var children = group.OrderBy(c => c.Indicator!.SortOrder).ToList();
                if (parent == null)
                {
                    items.AddRange(children.Select(c => new QT10ResultItem
                    {
                        LabSortOrder = LabSortOrderOf(c.Lti),
                        Single = ToLine(c.Lti, c.Si, c.Indicator)
                    }));
                    continue;
                }

                items.Add(new QT10ResultItem
                {
                    LabSortOrder = LabSortOrderOf(children.First().Lti),
                    ParentName = ResolveParentName(parent),
                    Children = children.Select(c => ToLine(c.Lti, c.Si, c.Indicator)).ToList()
                });
            }

            blocks.Add(new QT10SampleBlock
            {
                SampleId = sample.Id,
                SampleCode = sample.SampleCode ?? "",
                SampleName = sample.SampleName ?? "",
                // Trong 1 mẫu: chỉ tiêu đi theo thứ tự phòng, cùng khoa giữ thứ tự chỉ tiêu (OrderBy ổn định)
                Items = items.OrderBy(i => i.LabSortOrder).ToList()
            });
        }

        if (blocks.Count == 0)
        {
            throw new ValidationException("indicatorIds", "Không có kết quả chỉ tiêu nào để in");
        }

        // 3. Placeholder trang 1
        var printedSampleIds = blocks.Select(b => b.SampleId).ToHashSet();
        var printedSamples = samples.Where(s => printedSampleIds.Contains(s.Id)).ToList();
        var printDate = input.PrintDate ?? DateTime.Now;
        var placeholders = new Dictionary<string, string>
        {
            { "{{ContractNo}}", testRequest.ContractNumber ?? "" },
            { "{{Customer}}", testRequest.CustomerName ?? "" },
            { "{{Address}}", BuildAddress(testRequest) },
            { "{{SampleType}}", JoinDistinct(await ResolveSpecimenTypeNamesAsync(printedSamples)) },
            { "{{SampleCode}}", BuildSampleCodeRange(printedSamples.Select(s => s.SampleCode ?? "").ToList()) },
            { "{{NameOfSample}}", JoinDistinct(printedSamples.Select(s => s.SampleName)) },
            { "{{OrchardCode}}", JoinDistinct(printedSamples.Select(s => s.OrchardCode)) },
            { "{{PackingHouseCode}}", JoinDistinct(printedSamples.Select(s => s.PackingHouseCode)) },
            { "{{TruckPlateNumber}}", JoinDistinct(printedSamples.Select(s => s.TruckPlateNumber)) },
            { "{{TrailerNumber}}", JoinDistinct(printedSamples.Select(s => s.TrailerNumber)) },
            { "{{ContainerNumber}}", JoinDistinct(printedSamples.Select(s => s.ContainerNumber)) },
            { "{{SourceOfSample}}", "" },
            { "{{SampleDescription}}", JoinDistinct(printedSamples.Select(s => s.StatusText)) },
            { "{{Quantity}}", JoinDistinct(printedSamples.Select(s => s.SampleQuantity)) },
            { "{{DateOfSampling}}", JoinDistinct(await ResolveSamplingDatesAsync(printedSamples)) },
            { "{{DateOfReceiving}}", testRequest.ContractDate?.ToString("dd/MM/yyyy") ?? "" },
            { "{{TimeOfTesting}}", CalculateTimeOfTesting(labTaskIndicators) },
            // Ngày trả kết quả = ngày bấm In KQ (= ngày tạo phiên bản báo cáo). In lại cùng phiên bản trả file đã lưu
            // nên ngày giữ nguyên; in phiên bản mới thì lấy ngày mới. Ngày ký ({{Date}}/{{Month}}/{{Year}}) giữ logic cũ.
            { "{{DateOfIssue}}", VietnamTime.FromServerTime(Clock.Now).ToString("dd/MM/yyyy") },
            { "{{Date}}", printDate.Day.ToString("D2") },
            { "{{Month}}", printDate.Month.ToString("D2") },
            { "{{Year}}", printDate.Year.ToString() },
            { "{{Note}}", input.Note ?? "" },
            { "{{VicePresident}}", await GetVicePresidentFullNameAsync(input.VicePresidentId) },
            { "{{OfficerInCharge}}", await GetOfficerInChargeNameAsync(labTaskIndicators) }
        };

        // 4. Sinh file
        var tempDir = Path.Combine(_environment.WebRootPath ?? "", "temp");
        Directory.CreateDirectory(tempDir);
        var fileLabel = isCombined
            ? testRequest.ContractNumber ?? printedSamples.FirstOrDefault()?.SampleCode ?? "unknown"
            : printedSamples.FirstOrDefault()?.SampleCode ?? "unknown";
        // Số HĐ do người dùng nhập → chỉ giữ chữ/số/-/_ (Linux chỉ cấm '/' nên không dựa vào GetInvalidFileNameChars)
        var safeLabel = QT10UnsafeFileCharRegex.Replace(fileLabel, "-").Trim('-');
        if (safeLabel.Length > 50) safeLabel = safeLabel[..50];
        if (safeLabel.Length == 0) safeLabel = "KQ";
        var fileName = $"{Guid.NewGuid():N}_KQ_{(isCombined ? "BM02" : "BM01")}_{safeLabel}.docx";
        var outputPath = Path.Combine(tempDir, fileName);

        using (var sourceStream = new FileStream(templatePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var destStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            sourceStream.CopyTo(destStream);
        }

        ProcessQT10Document(outputPath, placeholders, blocks);

        _logger.LogInformation("QT.10 result form generated ({Template}, {SampleCount} mẫu): {Path}",
            templateFileName, blocks.Count, outputPath);

        return new GenerateResultFormOutput
        {
            FileName = fileName,
            SampleCode = placeholders["{{SampleCode}}"]
        };
    }

    /// <summary>
    /// Tên chỉ tiêu theo ngôn ngữ trả kết quả của phiếu:
    /// Việt → tên Việt; Anh → tên Anh (thiếu thì tên Việt); Việt + Anh → "Tên Việt / Tên Anh" (thiếu tên Anh thì chỉ tên Việt).
    /// </summary>
    private static string CombineIndicatorLanguageName(string vietnamese, string? english, ResultLanguage language)
    {
        var hasEnglish = !string.IsNullOrWhiteSpace(english);
        var en = english?.Trim() ?? "";
        return language switch
        {
            ResultLanguage.English when hasEnglish => en,
            // Tên Việt có thẻ định dạng → cả chuỗi đi đường HTML nên tên Anh phải escape (vd "<" trong tên)
            ResultLanguage.VietnameseAndEnglish when hasEnglish => IsQT10Html(vietnamese)
                ? $"{vietnamese} / {WebUtility.HtmlEncode(en)}"
                : $"{WebUtility.HtmlDecode(vietnamese)} / {en}",
            _ => vietnamese
        };
    }

    /// <summary>
    /// Mã số mẫu cho trang 1: 1 mẫu → mã mẫu; nhiều mẫu → "mã đầu - hậu tố mã cuối" (vd 2612-0001/01 - 05).
    /// Khác tiền tố (trước dấu "/") thì ghi đủ 2 mã.
    /// </summary>
    private static string BuildSampleCodeRange(List<string> sortedCodes)
    {
        var codes = sortedCodes.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
        if (codes.Count == 0) return "";
        if (codes.Count == 1) return codes[0];

        var first = codes.First();
        var last = codes.Last();
        var firstSlash = first.LastIndexOf('/');
        var lastSlash = last.LastIndexOf('/');
        if (firstSlash > 0 && lastSlash > 0 && first[..firstSlash] == last[..lastSlash])
        {
            return $"{first} - {last[(lastSlash + 1)..]}";
        }
        return $"{first} - {last}";
    }

    private static string JoinDistinct(IEnumerable<string?> values) =>
        string.Join(", ", values
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase));

    /// <summary>Loại mẫu: snapshot trên mẫu, thiếu mới tra danh mục (kể cả đã xóa mềm)</summary>
    private async Task<List<string?>> ResolveSpecimenTypeNamesAsync(List<TestRequestSample> samples)
    {
        var missingIds = samples
            .Where(s => string.IsNullOrWhiteSpace(s.SpecimenTypeName) && s.SpecimenTypeId.HasValue)
            .Select(s => s.SpecimenTypeId!.Value)
            .Distinct()
            .ToList();
        var masterNames = missingIds.Any()
            ? (await Snapshot.GetListIncludingDeletedAsync<SpecimenType>(x => missingIds.Contains(x.Id)))
                .ToDictionary(x => x.Id, x => x.Name)
            : new Dictionary<Guid, string>();

        return samples
            .Select(s => !string.IsNullOrWhiteSpace(s.SpecimenTypeName)
                ? s.SpecimenTypeName
                : s.SpecimenTypeId.HasValue ? masterNames.GetValueOrDefault(s.SpecimenTypeId.Value) : null)
            .ToList();
    }

    /// <summary>Ngày lấy mẫu: ngày xác nhận lấy mẫu trên phiếu lấy mẫu hiện trường (nếu có)</summary>
    private async Task<List<string?>> ResolveSamplingDatesAsync(List<TestRequestSample> samples)
    {
        var sampleIds = samples.Select(s => s.Id).ToList();
        if (!sampleIds.Any()) return new List<string?>();

        var itemRepository = LazyServiceProvider.LazyGetRequiredService<IRepository<SamplingTicketItem, Guid>>();
        var items = await itemRepository.GetListAsync(x =>
            sampleIds.Contains(x.TestRequestSampleId) && x.IsTaken && x.TakenAt != null);
        var takenAtBySample = items
            .GroupBy(x => x.TestRequestSampleId)
            .ToDictionary(g => g.Key, g => g.Max(x => x.TakenAt!.Value));

        return samples
            .Select(s => takenAtBySample.TryGetValue(s.Id, out var takenAt) ? takenAt.ToString("dd/MM/yyyy") : null)
            .ToList();
    }

    private void ProcessQT10Document(string filePath, Dictionary<string, string> placeholders, List<QT10SampleBlock> blocks)
    {
        using var document = WordprocessingDocument.Open(filePath, true);
        var mainPart = document.MainDocumentPart;
        var body = mainPart?.Document?.Body;
        if (body == null || mainPart == null) return;

        ConvertFloatingTablesToInline(document);

        // Bảng kết quả = bảng có dòng chứa marker {{TestTable...}}
        var resultTable = body.Descendants<Table>()
            .Reverse()
            .FirstOrDefault(t => t.Elements<TableRow>().Any(r => GetQT10RowText(r).Contains("{{TestTable")));
        if (resultTable != null)
        {
            foreach (var para in resultTable.Descendants<Paragraph>())
            {
                MergeSplitPlaceholders(para);
            }

            // BM02: mỗi mẫu 1 bảng (có dòng "Mã mẫu / Tên mẫu" riêng). BM01: 1 bảng chứa toàn bộ dòng.
            var hasPerSampleHeader = resultTable.Elements<TableRow>()
                .Any(r => !GetQT10RowText(r).Contains("{{TestTable") && GetQT10RowText(r).Contains("{{SampleCode}}"));

            if (hasPerSampleHeader)
            {
                var templateTable = (Table)resultTable.CloneNode(true);
                OpenXmlElement insertAfter = resultTable;
                var first = true;
                foreach (var block in blocks)
                {
                    Table table;
                    if (first)
                    {
                        table = resultTable;
                        first = false;
                    }
                    else
                    {
                        // Đoạn trống giữa 2 bảng để Word không gộp 2 bảng liền nhau
                        var spacer = new Paragraph();
                        insertAfter.InsertAfterSelf(spacer);
                        table = (Table)templateTable.CloneNode(true);
                        spacer.InsertAfterSelf(table);
                    }

                    FillQT10ResultTable(table, block.Items, new Dictionary<string, string>
                    {
                        { "{{SampleCode}}", block.SampleCode },
                        { "{{NameOfSample}}", block.SampleName }
                    });
                    insertAfter = table;
                }

                if (blocks.Count == 0)
                {
                    FillQT10ResultTable(resultTable, new List<QT10ResultItem>(), new Dictionary<string, string>());
                }
            }
            else
            {
                FillQT10ResultTable(resultTable, blocks.SelectMany(b => b.Items).ToList(), new Dictionary<string, string>());
            }
        }

        ReplaceQT10Placeholders(mainPart, placeholders);
        EnsureTableCellVerticalAlignment(body);
        mainPart.Document?.Save();
    }

    /// <summary>
    /// Thay placeholder trang 1 / header / footer mà KHÔNG dồn cả đoạn vào run đầu
    /// (ReplacePlaceholdersInDocument dồn cả đoạn → mất in nghiêng và lệch vị trí xuống dòng &lt;w:br/&gt;,
    /// vd 5 dòng "Thông tin mẫu" bị dính thành 1 đoạn, đẩy ghi chú sang trang trắng).
    /// Chỉ gộp các Text khi 1 placeholder bị Word cắt ngang nhiều run.
    /// </summary>
    private static void ReplaceQT10Placeholders(MainDocumentPart mainPart, Dictionary<string, string> placeholders)
    {
        var values = placeholders.ToDictionary(p => p.Key, p => p.Value?.Trim() ?? "");
        var roots = new List<OpenXmlElement?> { mainPart.Document?.Body };
        roots.AddRange(mainPart.HeaderParts.Select(h => (OpenXmlElement?)h.Header));
        roots.AddRange(mainPart.FooterParts.Select(f => (OpenXmlElement?)f.Footer));

        foreach (var root in roots.Where(r => r != null))
        {
            ReplaceQT10PlaceholdersIn(root!, values);
        }
    }

    /// <summary>Thay placeholder trong 1 vùng (body / bảng / dòng), giữ định dạng từng run</summary>
    private static void ReplaceQT10PlaceholdersIn(OpenXmlElement root, Dictionary<string, string> values)
    {
        foreach (var para in root.Descendants<Paragraph>().ToList())
        {
            // Chỉ Text thuộc trực tiếp đoạn này (không lấy Text của đoạn lồng trong textbox)
            var texts = para.Descendants<Text>()
                .Where(t => t.Ancestors<Paragraph>().FirstOrDefault() == para)
                .ToList();
            if (!texts.Any(t => t.Text?.Contains('{') == true)) continue;

            JoinSplitQT10Placeholders(texts);

            foreach (var text in texts)
            {
                if (string.IsNullOrEmpty(text.Text) || !text.Text.Contains("{{")) continue;
                var replaced = text.Text;
                foreach (var (key, value) in values)
                {
                    replaced = replaced.Replace(key, value);
                }
                if (replaced != text.Text)
                {
                    text.Text = replaced;
                    text.Space = SpaceProcessingModeValues.Preserve;
                }
            }
        }
    }

    private static void JoinSplitQT10Placeholders(List<Text> texts)
    {
        static bool IsOpen(string s)
        {
            var open = s.LastIndexOf("{{", StringComparison.Ordinal);
            return open >= 0 && s.IndexOf("}}", open, StringComparison.Ordinal) < 0;
        }

        for (var i = 0; i < texts.Count; i++)
        {
            var current = texts[i].Text ?? "";
            var next = i + 1 < texts.Count ? texts[i + 1].Text ?? "" : "";
            // "{{X" ... "}}" hoặc "...{" + "{X}}"
            if (!IsOpen(current) && !(current.EndsWith('{') && next.StartsWith('{'))) continue;

            // Tìm Text đóng placeholder (tối đa 10 mảnh); không thấy thì để nguyên, không gộp bừa
            var combined = current;
            var end = -1;
            for (var j = i + 1; j < texts.Count && j <= i + 10; j++)
            {
                combined += texts[j].Text ?? "";
                if (!IsOpen(combined) && !combined.EndsWith('{')) { end = j; break; }
            }
            if (end < 0) continue;

            texts[i].Text = combined;
            texts[i].Space = SpaceProcessingModeValues.Preserve;
            for (var j = i + 1; j <= end; j++) texts[j].Text = "";
            i = end;
        }
    }

    private static string GetQT10RowText(TableRow row) =>
        string.Concat(row.Elements<TableCell>()
            .SelectMany(c => c.Elements<Paragraph>())
            .SelectMany(p => p.Descendants<Text>())
            .Select(t => t.Text ?? ""));

    /// <summary>
    /// Thay 3 dòng mẫu (cha / con / đơn) trong bảng kết quả bằng dữ liệu; đánh số TT lại từ 1 cho mỗi bảng.
    /// </summary>
    private void FillQT10ResultTable(Table table, List<QT10ResultItem> items, Dictionary<string, string> tableValues)
    {
        var rows = table.Elements<TableRow>().ToList();
        var parentTemplate = rows.FirstOrDefault(r => GetQT10RowText(r).Contains(QT10MarkerParent));
        var childTemplate = rows.FirstOrDefault(r => GetQT10RowText(r).Contains(QT10MarkerChild));
        var singleTemplate = rows.FirstOrDefault(r =>
        {
            var text = GetQT10RowText(r);
            return text.Contains(QT10MarkerSingle);
        });
        var firstTemplate = rows.FirstOrDefault(r => r == parentTemplate || r == childTemplate || r == singleTemplate);
        if (firstTemplate == null) return;

        RemoveParentRowHeightConstraints(table);

        // Giá trị riêng của bảng (Mã mẫu / Tên mẫu ở BM02)
        foreach (var row in rows.Where(r => r != parentTemplate && r != childTemplate && r != singleTemplate))
        {
            foreach (var text in row.Descendants<Text>())
            {
                foreach (var (key, value) in tableValues)
                {
                    if (!string.IsNullOrEmpty(text.Text) && text.Text.Contains(key))
                    {
                        text.Text = text.Text.Replace(key, value);
                    }
                }
            }
        }

        var anchor = firstTemplate.PreviousSibling<TableRow>();
        var newRows = new List<TableRow>();
        var no = 1;
        foreach (var item in items)
        {
            if (item.Single != null || parentTemplate == null || childTemplate == null)
            {
                var lines = item.Single != null
                    ? new List<QT10ResultLine> { item.Single }
                    : item.Children.Select(c => new QT10ResultLine
                    {
                        Name = $"{item.ParentName} - {c.Name}",
                        TestMethod = c.TestMethod,
                        Unit = c.Unit,
                        Result = c.Result
                    }).ToList();
                foreach (var line in lines)
                {
                    if (singleTemplate == null) break;
                    newRows.Add(CloneAndFillQT10Row(singleTemplate, new Dictionary<string, string>
                    {
                        { "{{No}}", (no++).ToString() },
                        { "{{Parameters}}", line.Name },
                        { "{{TestMethod}}", line.TestMethod },
                        { "{{Unit}}", line.Unit },
                        { "{{Result}}", line.Result }
                    }));
                }
                continue;
            }

            for (var i = 0; i < item.Children.Count; i++)
            {
                var child = item.Children[i];
                newRows.Add(CloneAndFillQT10Row(i == 0 ? parentTemplate : childTemplate, new Dictionary<string, string>
                {
                    { "{{No}}", i == 0 ? (no++).ToString() : "" },
                    { "{{ParentParameters}}", item.ParentName },
                    { "{{SubParameters}}", child.Name },
                    { "{{TestMethod}}", child.TestMethod },
                    { "{{Unit}}", child.Unit },
                    { "{{Result}}", child.Result }
                }));
            }
        }

        foreach (var templateRow in new[] { parentTemplate, childTemplate, singleTemplate })
        {
            templateRow?.Remove();
        }

        foreach (var newRow in newRows)
        {
            if (anchor != null)
            {
                anchor.InsertAfterSelf(newRow);
            }
            else
            {
                var firstRow = table.Elements<TableRow>().FirstOrDefault();
                if (firstRow != null) firstRow.InsertBeforeSelf(newRow);
                else table.AppendChild(newRow);
            }
            anchor = newRow;
        }
    }

    private TableRow CloneAndFillQT10Row(TableRow template, Dictionary<string, string> values)
    {
        var newRow = (TableRow)template.CloneNode(true);
        RemoveRowHeightConstraint(newRow);
        AllowPageBreakInRow(newRow);
        EnableTextWrappingInRow(newRow);
        // Không gọi CopyCellBordersFromTemplate: hàm đó ép viền nét đứt xám (thiết kế template QT13 cũ).
        // Template QT.10 dùng viền liền của table style (TableGrid) → giữ nguyên viền của dòng mẫu.

        foreach (var para in newRow.Descendants<Paragraph>())
        {
            MergeSplitPlaceholders(para);
        }

        values = values.ToDictionary(kv => kv.Key, kv => ApplyQT10LineBreak(kv.Key, kv.Value?.Trim() ?? ""));

        var richValues = new Dictionary<string, string>();
        foreach (var (key, raw) in values)
        {
            var value = raw?.Trim() ?? "";
            if (IsQT10Html(value) || value.Contains('\n'))
            {
                richValues[key] = value;
            }
        }

        // Giá trị thường: thay trực tiếp; bỏ marker {{TestTable...}}
        foreach (var text in newRow.Descendants<Text>().ToList())
        {
            if (string.IsNullOrEmpty(text.Text)) continue;
            var replaced = QT10MarkerRegex.Replace(text.Text, "");
            foreach (var (key, raw) in values)
            {
                if (!richValues.ContainsKey(key))
                {
                    // Giá trị thường vẫn có thể chứa entity từ RichTextEditor (&amp; &nbsp; &lt;...)
                    replaced = replaced.Replace(key, WebUtility.HtmlDecode(raw?.Trim() ?? ""));
                }
            }
            if (replaced != text.Text)
            {
                text.Text = replaced;
                text.Space = SpaceProcessingModeValues.Preserve;
            }
        }

        // Giá trị có HTML (tên định dạng, chỉ số trên/dưới) hoặc xuống dòng
        foreach (var (key, value) in richValues)
        {
            Text? target;
            while ((target = newRow.Descendants<Text>().FirstOrDefault(t => t.Text != null && t.Text.Contains(key))) != null)
            {
                if (IsQT10Html(value))
                {
                    ReplaceTextWithFormattedRuns(target, key, value);
                }
                else
                {
                    ReplaceTextWithLineBreaks(target, key, WebUtility.HtmlDecode(value));
                }

                // An toàn: nếu hàm thay không xử lý được (không có Run cha) thì thay thô để tránh lặp vô hạn
                if (target.Text != null && target.Text.Contains(key))
                {
                    target.Text = target.Text.Replace(key, IsQT10Html(value)
                        ? HtmlToOpenXmlConverter.ConvertHtmlToPlainText(value)
                        : WebUtility.HtmlDecode(value));
                }
            }
        }

        return newRow;
    }
}
