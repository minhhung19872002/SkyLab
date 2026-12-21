using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.ResultForms;

/// <summary>
/// In phiếu yêu cầu thử nghiệm theo biểu mẫu QT.06-BM.02 (2026) — nút "In phiếu TN" và "Xem trước".
/// - Mục 4: bảng danh sách mẫu (1 dòng / mẫu).
/// - Mục 5.1: bảng chỉ tiêu lặp lại theo từng mẫu, có tổng tiền riêng mỗi mẫu.
/// - Mục 5.2: bảng dịch vụ khác.
/// Hệ thống chưa quản lý VAT → các ô "đã bao gồm VAT" dùng chính số tổng (BA chốt tạm).
/// Chỉ tiêu KH huỷ / bị từ chối vẫn in đủ dòng + đơn giá; tổng tiền thì loại ra (IsExcludedFromCost).
/// </summary>
public partial class ResultFormAppService
{
    private const string QT06MarkerSampleRow = "{{TestRequestTable}}";
    private const string QT06MarkerSampleIndicatorTable = "{{SampleIndicatorTable}}";
    private const string QT06MarkerSubRow = "{{SubTable}}";
    private const string QT06MarkerOtherServiceRow = "{{OtherServiceTable}}";

    /// <summary>Dữ liệu chung của phiếu, dựng từ entity (In phiếu TN) hoặc từ form chưa lưu (Xem trước)</summary>
    private sealed class QT06FormInfo
    {
        public string ContractNumber { get; init; } = "";
        public DateTime? ContractDate { get; init; }
        public string CustomerName { get; init; } = "";
        public string Address { get; init; } = "";
        public string? TaxCode { get; init; }
        public string? Phone { get; init; }
        public string? Fax { get; init; }
        public string? Email { get; init; }
        public string? ContactPerson { get; init; }

        public bool ReportRecipientIsOther { get; init; }
        public string? ReportRecipientName { get; init; }
        public string? ReportRecipientAddress { get; init; }
        public string? ReportRecipientContactPerson { get; init; }
        public string? ReportRecipientPhone { get; init; }
        public string? ReportRecipientEmail { get; init; }

        public bool InvoiceIsOther { get; init; }
        public string? InvoiceCompanyName { get; init; }
        public string? InvoiceTaxCode { get; init; }
        public string? InvoiceContactPerson { get; init; }
        public string? InvoicePhone { get; init; }
        public string? InvoiceEmail { get; init; }

        public bool DeliveryDirectPickup { get; init; }
        public bool DeliveryPostal { get; init; }
        public bool DeliveryEmail { get; init; }
        public bool DeliveryFax { get; init; }
        public ResultLanguage ResultLanguage { get; init; }
        public string CompareStandard { get; init; } = "";
        public bool PublicResultViaQr { get; init; }
        public SampleStorageOption SampleStorage { get; init; }
        public int? SampleStorageDays { get; init; }
        public bool ReturnStoredSample { get; init; }
        public DateTime? ResultDeliveryDate { get; init; }
        public string SubContractInfo { get; init; } = "";
        public string? OtherRequirements { get; init; }

        /// <summary>Mẫu nhiệm vụ: không thu tiền → mọi ô tổng = 0</summary>
        public bool IsTask { get; init; }
        /// <summary>Tổng phiếu (chỉ tiêu tính tiền + dịch vụ khác)</summary>
        public decimal TotalCost { get; init; }
        public List<(string Name, decimal Price)> OtherServices { get; init; } = new();
    }

    private async Task<QT06FormInfo> BuildQT06FormInfoAsync(TestRequest testRequest)
    {
        var otherServiceRepository = LazyServiceProvider.LazyGetRequiredService<IRepository<TestRequestOtherService, Guid>>();
        var comparisonStandardRepository = LazyServiceProvider.LazyGetRequiredService<IRepository<TestRequestComparisonStandard, Guid>>();
        var otherServices = (await otherServiceRepository.GetListAsync(x => x.TestRequestId == testRequest.Id))
            .OrderBy(x => x.SortOrder)
            .Select(x => (x.Name, x.Price))
            .ToList();
        var comparisonStandards = (await comparisonStandardRepository.GetListAsync(x => x.TestRequestId == testRequest.Id))
            .OrderBy(x => x.SortOrder)
            .Select(x => x.Name)
            .ToList();

        return new QT06FormInfo
        {
            ContractNumber = testRequest.ContractNumber ?? "",
            ContractDate = testRequest.ContractDate,
            CustomerName = testRequest.CustomerName,
            Address = ComposeQT06Address(testRequest.Address, testRequest.Ward, testRequest.District, testRequest.Province),
            TaxCode = testRequest.TaxCode,
            Phone = testRequest.Phone,
            Fax = testRequest.Fax,
            Email = testRequest.Email,
            ContactPerson = testRequest.ContactPerson,
            ReportRecipientIsOther = testRequest.ReportRecipientIsOther,
            ReportRecipientName = testRequest.ReportRecipientName,
            ReportRecipientAddress = testRequest.ReportRecipientAddress,
            ReportRecipientContactPerson = testRequest.ReportRecipientContactPerson,
            ReportRecipientPhone = testRequest.ReportRecipientPhone,
            ReportRecipientEmail = testRequest.ReportRecipientEmail,
            InvoiceIsOther = testRequest.InvoiceIsOther,
            InvoiceCompanyName = testRequest.InvoiceCompanyName,
            InvoiceTaxCode = testRequest.InvoiceTaxCode,
            InvoiceContactPerson = testRequest.InvoiceContactPerson,
            InvoicePhone = testRequest.InvoicePhone,
            InvoiceEmail = testRequest.InvoiceEmail,
            DeliveryDirectPickup = testRequest.DeliveryDirectPickup,
            DeliveryPostal = testRequest.DeliveryPostal,
            DeliveryEmail = testRequest.DeliveryEmail,
            DeliveryFax = testRequest.DeliveryFax,
            ResultLanguage = testRequest.ResultLanguage,
            CompareStandard = comparisonStandards.Any()
                ? JoinDistinct(comparisonStandards)
                : testRequest.ConformityDeclaration ?? "",
            PublicResultViaQr = testRequest.PublicResultViaQr,
            SampleStorage = testRequest.SampleStorage,
            SampleStorageDays = testRequest.SampleStorageDays,
            ReturnStoredSample = testRequest.ReturnStoredSample,
            ResultDeliveryDate = testRequest.ResultDeliveryDate,
            SubContractInfo = FirstNonEmpty(testRequest.Subcontractor, testRequest.SubContract),
            OtherRequirements = testRequest.OtherRequirements,
            IsTask = testRequest.SampleTypeTask,
            TotalCost = testRequest.TotalCost,
            OtherServices = otherServices
        };
    }

    private static QT06FormInfo BuildQT06FormInfo(PreviewTestRequestFormInput input)
    {
        var comparisonStandards = (input.ComparisonStandards ?? new List<TestRequestComparisonStandardDto>())
            .Select(x => x.Name)
            .ToList();

        return new QT06FormInfo
        {
            ContractNumber = input.ContractNumber ?? "",
            ContractDate = input.ContractDate,
            CustomerName = input.CustomerName,
            Address = ComposeQT06Address(input.Address, input.Ward, input.District, input.Province),
            TaxCode = input.TaxCode,
            Phone = input.Phone,
            Fax = input.Fax,
            Email = input.Email,
            ContactPerson = input.ContactPerson,
            ReportRecipientIsOther = input.ReportRecipientIsOther,
            ReportRecipientName = input.ReportRecipientName,
            ReportRecipientAddress = input.ReportRecipientAddress,
            ReportRecipientContactPerson = input.ReportRecipientContactPerson,
            ReportRecipientPhone = input.ReportRecipientPhone,
            ReportRecipientEmail = input.ReportRecipientEmail,
            InvoiceIsOther = input.InvoiceIsOther,
            InvoiceCompanyName = input.InvoiceCompanyName,
            InvoiceTaxCode = input.InvoiceTaxCode,
            InvoiceContactPerson = input.InvoiceContactPerson,
            InvoicePhone = input.InvoicePhone,
            InvoiceEmail = input.InvoiceEmail,
            DeliveryDirectPickup = input.DeliveryDirectPickup,
            DeliveryPostal = input.DeliveryPostal,
            DeliveryEmail = input.DeliveryEmail,
            DeliveryFax = input.DeliveryFax,
            ResultLanguage = input.ResultLanguage,
            CompareStandard = comparisonStandards.Any()
                ? JoinDistinct(comparisonStandards)
                : input.ConformityDeclaration ?? "",
            PublicResultViaQr = input.PublicResultViaQr,
            SampleStorage = input.SampleStorage,
            SampleStorageDays = input.SampleStorageDays,
            ReturnStoredSample = input.ReturnStoredSample,
            ResultDeliveryDate = input.ResultDeliveryDate,
            SubContractInfo = FirstNonEmpty(input.Subcontractor, input.SubContract),
            OtherRequirements = input.OtherRequirements,
            IsTask = input.SampleTypeTask,
            TotalCost = input.TotalCost,
            OtherServices = (input.OtherServices ?? new List<TestRequestOtherServiceDto>())
                .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                .Select(x => (x.Name.Trim(), x.Price))
                .ToList()
        };
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? "";

    /// <summary>
    /// Template mới chỉ có 1 ô địa chỉ → nối số nhà/đường + phường/xã + quận + tỉnh;
    /// bỏ phần đã có sẵn trong chuỗi địa chỉ người dùng gõ để không bị lặp.
    /// </summary>
    private static string ComposeQT06Address(string? address, string? ward, string? district, string? province)
    {
        var parts = new List<string>();
        var baseAddress = address?.Trim() ?? "";
        if (baseAddress.Length > 0) parts.Add(baseAddress);

        foreach (var part in new[]
                 {
                     LowercaseAdministrativePrefix(ward?.Trim(), "Phường", "Xã"),
                     LowercaseAdministrativePrefix(district?.Trim(), "Quận"),
                     LowercaseAdministrativePrefix(province?.Trim(), "Tỉnh", "Thành phố")
                 })
        {
            if (string.IsNullOrWhiteSpace(part)) continue;
            if (baseAddress.Contains(part, StringComparison.OrdinalIgnoreCase)) continue;
            parts.Add(part);
        }

        return string.Join(", ", parts);
    }

    private static string FormatQT06Money(decimal value) => value.ToString("N0");

    private static string FormatQT06Date(DateTime? value) =>
        value?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";

    private Dictionary<string, string> BuildQT06Placeholders(QT06FormInfo info, int sampleCount)
    {
        static string Cb(bool value) => TemplateConstants.GetCheckbox(value);

        var otherServiceTotal = info.IsTask ? 0 : info.OtherServices.Sum(x => x.Price);
        var totalAmount = info.IsTask ? 0 : info.TotalCost;
        var storing = info.SampleStorage == SampleStorageOption.Yes;
        var currentUserName = $"{_currentUser.SurName} {_currentUser.Name}".Trim();

        return new Dictionary<string, string>
        {
            // 1. Khách hàng
            { "{{ContractNo}}", info.ContractNumber },
            { "{{Customer}}", info.CustomerName },
            { "{{Address}}", info.Address },
            { "{{TaxNo}}", info.TaxCode ?? "" },
            { "{{PhoneNumber}}", info.Phone ?? "" },
            { "{{Fax}}", info.Fax ?? "" },
            { "{{Email}}", info.Email ?? "" },
            { "{{ContactPerson}}", info.ContactPerson ?? "" },
            { "{{ContactMobile}}", info.Phone ?? "" },
            { "{{ContactEmail}}", info.Email ?? "" },

            // 2. Đơn vị nhận báo cáo
            { "{{CB_Receiver_Same}}", Cb(!info.ReportRecipientIsOther) },
            { "{{CB_Receiver_Other}}", Cb(info.ReportRecipientIsOther) },
            { "{{ReceiverName}}", info.ReportRecipientIsOther ? info.ReportRecipientName ?? "" : "" },
            { "{{ReceiverAddress}}", info.ReportRecipientIsOther ? info.ReportRecipientAddress ?? "" : "" },
            { "{{ReceiverContactPerson}}", info.ReportRecipientIsOther ? info.ReportRecipientContactPerson ?? "" : "" },
            { "{{ReceiverMobile}}", info.ReportRecipientIsOther ? info.ReportRecipientPhone ?? "" : "" },
            { "{{ReceiverEmail}}", info.ReportRecipientIsOther ? info.ReportRecipientEmail ?? "" : "" },

            // 3. Đơn vị xuất hoá đơn
            { "{{CB_Billing_Same}}", Cb(!info.InvoiceIsOther) },
            { "{{CB_Billing_Other}}", Cb(info.InvoiceIsOther) },
            { "{{BillingPayer}}", info.InvoiceIsOther ? info.InvoiceCompanyName ?? "" : "" },
            { "{{BillingTaxNo}}", info.InvoiceIsOther ? info.InvoiceTaxCode ?? "" : "" },
            { "{{BillingContactPerson}}", info.InvoiceIsOther ? info.InvoiceContactPerson ?? "" : "" },
            { "{{BillingMobile}}", info.InvoiceIsOther ? info.InvoicePhone ?? "" : "" },
            { "{{BillingEmail}}", info.InvoiceIsOther ? info.InvoiceEmail ?? "" : "" },

            // 4. Mẫu
            { "{{SampleTotal}}", sampleCount.ToString(CultureInfo.InvariantCulture) },
            { "{{DateOfReceiving}}", FormatQT06Date(info.ContractDate) },

            // 5. Chi phí (chưa quản lý VAT → "đã gồm VAT" = số tổng)
            { "{{OtherServiceTotal}}", FormatQT06Money(otherServiceTotal) },
            { "{{OtherServiceTotalWithVAT}}", FormatQT06Money(otherServiceTotal) },
            { "{{TotalAmount}}", FormatQT06Money(totalAmount) },
            { "{{TotalAmountWithVAT}}", FormatQT06Money(totalAmount) },

            // 6. Yêu cầu của khách hàng
            { "{{CB_Delivery_Direct}}", Cb(info.DeliveryDirectPickup) },
            { "{{CB_Delivery_Post}}", Cb(info.DeliveryPostal) },
            { "{{CB_Delivery_Email}}", Cb(info.DeliveryEmail) },
            { "{{CB_Delivery_Fax}}", Cb(info.DeliveryFax) },
            { "{{CB_Report_VN}}", Cb(info.ResultLanguage == ResultLanguage.Vietnamese) },
            { "{{CB_Report_EN}}", Cb(info.ResultLanguage == ResultLanguage.English) },
            { "{{CB_Report_Both}}", Cb(info.ResultLanguage == ResultLanguage.VietnameseAndEnglish) },
            { "{{CompareStandard}}", info.CompareStandard },
            { "{{CB_PublicQR_Yes}}", Cb(info.PublicResultViaQr) },
            { "{{CB_PublicQR_No}}", Cb(!info.PublicResultViaQr) },
            { "{{CB_Save_Yes}}", Cb(storing) },
            { "{{CB_Save_No}}", Cb(!storing) },
            { "{{TimeToSaveSample}}", storing && info.SampleStorageDays > 0 ? $"{info.SampleStorageDays} ngày" : "" },
            { "{{CB_ReturnSample_Yes}}", Cb(info.ReturnStoredSample) },
            { "{{CB_ReturnSample_No}}", Cb(!info.ReturnStoredSample) },
            { "{{DateReceiving}}", FormatQT06Date(info.ResultDeliveryDate) },
            { "{{SubContractInfo}}", info.SubContractInfo },
            { "{{OtherRequirements}}", info.OtherRequirements ?? "" },

            // Ký nhận
            { "{{SampleSender}}", info.ContactPerson ?? "" },
            { "{{SampleReceiver}}", string.IsNullOrWhiteSpace(currentUserName) ? _currentUser.UserName ?? "" : currentUserName }
        };
    }

    /// <summary>Loại mẫu cho bản xem trước: theo loại mẫu của các chỉ tiêu đã chọn</summary>
    private async Task<Dictionary<Guid, string>> GetSpecimenTypeNameDictAsync(IEnumerable<Guid?> specimenTypeIds)
    {
        var ids = specimenTypeIds.Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        if (!ids.Any()) return new Dictionary<Guid, string>();
        return (await Snapshot.GetListIncludingDeletedAsync<SpecimenType>(x => ids.Contains(x.Id)))
            .ToDictionary(x => x.Id, x => x.Name);
    }

    private void ProcessQT06Document(
        string filePath,
        Dictionary<string, string> placeholders,
        List<TestRequestSampleTableRow> samples,
        QT06FormInfo info)
    {
        using var document = WordprocessingDocument.Open(filePath, true);
        var mainPart = document.MainDocumentPart;
        var body = mainPart?.Document?.Body;
        if (body == null || mainPart == null) return;

        ConvertFloatingTablesToInline(document);

        FillQT06SampleListTable(body, samples);
        FillQT06SampleIndicatorTables(body, samples, info.IsTask);
        FillQT06OtherServiceTable(body, info.OtherServices);

        ReplaceQT10Placeholders(mainPart, placeholders);
        EnsureTableCellVerticalAlignment(body);
        mainPart.Document?.Save();
    }

    private static Table? FindQT06Table(Body body, string marker) =>
        body.Descendants<Table>()
            .FirstOrDefault(t => t.Elements<TableRow>().Any(r => GetQT10RowText(r).Contains(marker)));

    /// <summary>Thay dòng mẫu (chứa marker) bằng các dòng dữ liệu, chèn đúng vị trí dòng mẫu</summary>
    private void ReplaceQT06TemplateRow(Table table, string marker, IEnumerable<Dictionary<string, string>> rowValues)
    {
        var templateRow = table.Elements<TableRow>().FirstOrDefault(r => GetQT10RowText(r).Contains(marker));
        if (templateRow == null) return;

        RemoveParentRowHeightConstraints(table);

        OpenXmlElement anchor = templateRow;
        foreach (var values in rowValues)
        {
            // Marker trong template dạng "{{Marker}} {{No}}" → bỏ cả khoảng trắng theo sau (thay trước marker trần)
            var row = CloneAndFillQT10Row(templateRow, new Dictionary<string, string>(values) { [marker + " "] = "", [marker] = "" });
            RemoveTrailingEmptyParagraphs(row);
            anchor.InsertAfterSelf(row);
            anchor = row;
        }
        templateRow.Remove();
    }

    /// <summary>
    /// Template để sẵn các đoạn trống trong ô (chỗ viết tay) → khi đã điền dữ liệu thì bỏ để dòng không cao thừa.
    /// Mỗi ô giữ lại ít nhất 1 đoạn.
    /// </summary>
    private static void RemoveTrailingEmptyParagraphs(TableRow row)
    {
        foreach (var cell in row.Elements<TableCell>())
        {
            var paragraphs = cell.Elements<Paragraph>().ToList();
            for (var i = paragraphs.Count - 1; i > 0; i--)
            {
                var p = paragraphs[i];
                if (!string.IsNullOrWhiteSpace(p.InnerText) || p.Descendants<Drawing>().Any()) break;
                p.Remove();
            }
        }
    }

    /// <summary>Mục 4: danh sách mẫu</summary>
    private void FillQT06SampleListTable(Body body, List<TestRequestSampleTableRow> samples)
    {
        var table = FindQT06Table(body, QT06MarkerSampleRow);
        if (table == null) return;

        ReplaceQT06TemplateRow(table, QT06MarkerSampleRow, samples.Select(s => new Dictionary<string, string>
        {
            { "{{No}}", s.No.ToString(CultureInfo.InvariantCulture) },
            { "{{SampleCode}}", s.SampleCode },
            { "{{NameOfSample}}", s.SampleName },
            { "{{SampleType}}", s.SampleType },
            // BA chốt 2026-12-21: "Thông tin mẫu" = 5 dòng chữ cố định trong template, điền mã sau dấu ":"
            // (bỏ lượng mẫu). Template cũ còn {{SampleInfo}} thì xoá trắng.
            { "{{OrchardCode}}", s.OrchardCode },
            { "{{PackingHouseCode}}", s.PackingHouseCode },
            { "{{TruckPlateNumber}}", s.TruckPlateNumber },
            { "{{TrailerNumber}}", s.TrailerNumber },
            { "{{ContainerNumber}}", s.ContainerNumber },
            { "{{SampleInfo}}", "" }
        }));
    }

    /// <summary>Mục 5.1: mỗi mẫu 1 bảng chỉ tiêu (clone nguyên bảng mẫu), tổng tiền riêng từng mẫu</summary>
    private void FillQT06SampleIndicatorTables(Body body, List<TestRequestSampleTableRow> samples, bool isTask)
    {
        var templateTable = FindQT06Table(body, QT06MarkerSampleIndicatorTable);
        if (templateTable == null) return;

        var pristine = (Table)templateTable.CloneNode(true);
        OpenXmlElement insertAfter = templateTable;
        var blocks = samples.Any() ? samples : new List<TestRequestSampleTableRow> { new() };

        for (var i = 0; i < blocks.Count; i++)
        {
            var sample = blocks[i];
            Table table;
            if (i == 0)
            {
                table = templateTable;
            }
            else
            {
                // Đoạn trống giữa 2 bảng để Word không gộp 2 bảng liền nhau
                var spacer = new Paragraph();
                insertAfter.InsertAfterSelf(spacer);
                table = (Table)pristine.CloneNode(true);
                spacer.InsertAfterSelf(table);
            }

            ReplaceQT06TemplateRow(table, QT06MarkerSubRow, sample.IndicatorDetails.Select(d => new Dictionary<string, string>
            {
                { "{{SubNo}}", d.No.ToString(CultureInfo.InvariantCulture) },
                { "{{SubIndicator}}", d.IndicatorFormattedName ?? d.IndicatorName },
                { "{{TestMethod}}", d.TestMethodFormattedName ?? d.TestMethodName },
                { "{{SubPrice}}", d.UnitPrice }
            }));

            ReplaceQT10PlaceholdersIn(table, new Dictionary<string, string>
            {
                { QT06MarkerSampleIndicatorTable, "" },
                { "{{SampleCode}}", sample.SampleCode },
                { "{{SampleDescription}}", sample.SampleInfo },
                { "{{SampleTotalPrice}}", FormatQT06Money(isTask ? 0 : sample.TotalPrice) }
            });
            insertAfter = table;
        }
    }

    /// <summary>Mục 5.2: dịch vụ khác</summary>
    private void FillQT06OtherServiceTable(Body body, List<(string Name, decimal Price)> otherServices)
    {
        var table = FindQT06Table(body, QT06MarkerOtherServiceRow);
        if (table == null) return;

        ReplaceQT06TemplateRow(table, QT06MarkerOtherServiceRow, otherServices.Select((s, index) => new Dictionary<string, string>
        {
            { "{{OtherServiceNo}}", (index + 1).ToString(CultureInfo.InvariantCulture) },
            { "{{OtherServiceName}}", s.Name },
            { "{{OtherServicePrice}}", FormatQT06Money(s.Price) }
        }));
    }
}
