using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using LabSpecimenManagement.Files;

namespace LabSpecimenManagement.TestRequests;

public class CreateTestRequestDto : ITestRequestCustomerRequirementInput
{
    #region Liên kết báo giá

    /// <summary>
    /// Mã báo giá (nếu tạo từ báo giá)
    /// </summary>
    public Guid? QuotationId { get; set; }

    #endregion

    #region Thông tin hợp đồng

    [StringLength(100)]
    public string? ContractNumber { get; set; }

    public DateTime? ContractDate { get; set; }

    public bool SentToAccounting { get; set; }

    public bool PaymentReceived { get; set; }

    public bool SentToDepartment { get; set; }

    public bool ResultReturned { get; set; }

    [Required]
    [StringLength(256)]
    public string CustomerName { get; set; } = string.Empty;

    [StringLength(20)]
    public string? ProvinceCode { get; set; }

    [StringLength(100)]
    public string? Province { get; set; }

    [StringLength(20)]
    public string? DistrictCode { get; set; }

    [StringLength(100)]
    public string? District { get; set; }

    [StringLength(20)]
    public string? WardCode { get; set; }

    [StringLength(100)]
    public string? Ward { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(50)]
    public string? TaxCode { get; set; }

    [StringLength(256)]
    public string? ContactPerson { get; set; }

    [Phone]
    [StringLength(50)]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(50)]
    public string? Fax { get; set; }

    #endregion

    #region Thông tin còn lại

    public int TotalSampleCount { get; set; }

    #endregion

    #region Phương pháp thử nghiệm

    public bool MethodWestHighlandInstitute { get; set; }

    public bool MethodCustomer { get; set; }

    [StringLength(500)]
    public string? MethodCustomerDetail { get; set; }

    public ResultLanguage ResultLanguage { get; set; } = ResultLanguage.Vietnamese;

    [StringLength(50)]
    public string? ResultCopyCount { get; set; }

    public bool SeparatePassedResults { get; set; }

    [StringLength(500)]
    public string? ConformityDeclaration { get; set; }

    [StringLength(1000)]
    public string? OtherRequirements { get; set; }

    [StringLength(256)]
    public string? SubContract { get; set; }

    public SamplingRequirement SamplingRequirement { get; set; } = SamplingRequirement.CustomerSampling;

    public SamplingMethod SamplingMethod { get; set; } = SamplingMethod.DirectReceipt;

    public bool DeliveryDirectPickup { get; set; }

    public bool DeliveryPostal { get; set; }

    public bool ReturnStoredSample { get; set; }

    public bool SampleTypeService { get; set; }

    public bool SampleTypeContract { get; set; }

    public bool SampleTypeTask { get; set; }

    public bool SampleTypeSubContract { get; set; }

    public bool SampleTypeSurveillance { get; set; }

    public DateTime? ResultDeliveryDate { get; set; }

    public SampleStorageOption SampleStorage { get; set; } = SampleStorageOption.No;

    public decimal TotalCost { get; set; }

    [StringLength(500)]
    public string? TotalCostInWords { get; set; }

    [StringLength(100)]
    public string? ReceiptNumber { get; set; }

    public Guid? SupervisorId { get; set; }

    public Guid? DirectorId { get; set; }

    [StringLength(1000)]
    public string? ChangeRequest { get; set; }

    public bool AgreeTerms { get; set; }

    #endregion

    #region Đơn vị nhận báo cáo KQ / Thông tin xuất hóa đơn / Yêu cầu KH

    /// <summary>false = "Như trên" (dùng thông tin khách hàng), true = "Khác"</summary>
    public bool ReportRecipientIsOther { get; set; }

    [StringLength(256)]
    public string? ReportRecipientName { get; set; }

    [StringLength(500)]
    public string? ReportRecipientAddress { get; set; }

    [StringLength(256)]
    public string? ReportRecipientContactPerson { get; set; }

    [StringLength(50)]
    public string? ReportRecipientPhone { get; set; }

    [StringLength(256)]
    public string? ReportRecipientEmail { get; set; }

    /// <summary>false = "Như trên" (dùng thông tin khách hàng), true = "Khác"</summary>
    public bool InvoiceIsOther { get; set; }

    [StringLength(256)]
    public string? InvoiceCompanyName { get; set; }

    [StringLength(50)]
    public string? InvoiceTaxCode { get; set; }

    [StringLength(256)]
    public string? InvoiceContactPerson { get; set; }

    [StringLength(50)]
    public string? InvoicePhone { get; set; }

    [StringLength(256)]
    public string? InvoiceEmail { get; set; }

    public bool DeliveryEmail { get; set; }

    public bool DeliveryFax { get; set; }

    public bool PublicResultViaQr { get; set; }

    /// <summary>Thời gian lưu mẫu (ngày), chỉ dùng khi Lưu mẫu = Có</summary>
    [Range(1, 3650)]
    public int? SampleStorageDays { get; set; }

    /// <summary>Dịch vụ khác (null = không gửi → coi như không có)</summary>
    public List<TestRequestOtherServiceDto>? OtherServices { get; set; }

    /// <summary>Tiêu chuẩn so sánh (null = không gửi → coi như không có)</summary>
    public List<TestRequestComparisonStandardDto>? ComparisonStandards { get; set; }

    #endregion

    #region Legacy fields

    [Required]
    public DateTime RequestDate { get; set; } = DateTime.Now;

    [StringLength(2000)]
    public string? Notes { get; set; }

    public DateTime? ExpectedCompletionDate { get; set; }

    [StringLength(256)]
    public string? Subcontractor { get; set; }

    #endregion

    #region Collections

    public List<CreateTestRequestSampleDto> Samples { get; set; } = new();

    #endregion
}

public class CreateTestRequestSampleDto : ISampleExtraInfo
{
    public int SortOrder { get; set; }

    [Required]
    [StringLength(50)]
    public string SampleCode { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string SampleName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? SamplingAddress { get; set; }

    [StringLength(100)]
    public string? SampleQuantity { get; set; }

    public SampleStatus Status { get; set; } = SampleStatus.Normal;

    [StringLength(256)]
    public string? StatusText { get; set; }

    [StringLength(100)]
    public string? ProcessingStatus { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [StringLength(256)]
    public string? StorageLocation { get; set; }

    /// <summary>
    /// Loại mẫu ID
    /// </summary>
    public Guid? SpecimenTypeId { get; set; }

    /// <summary>
    /// Loại mẫu Name - sẽ được resolve thành ID ở backend
    /// Nếu không tồn tại sẽ tạo mới (case-insensitive)
    /// </summary>
    [StringLength(100)]
    public string? SpecimenTypeName { get; set; }

    public List<CreateTestRequestSampleIndicatorDto> Indicators { get; set; } = new();

    /// <summary>
    /// Danh sách hình ảnh đính kèm (đã upload trước đó)
    /// </summary>
    public List<AttachmentInputDto>? Attachments { get; set; }

    /// <summary>
    /// Mẫu chung - Mẫu có chỉ tiêu ở cả Lab Vi Sinh và Lab Hóa
    /// Khi true, Lab Vi Sinh sẽ xử lý trước, sau đó gửi mẫu cho Lab Hóa
    /// </summary>
    public bool IsSharedSample { get; set; }

    /// <summary>Số mẫu lấy (bắt buộc trên form; nguồn khác không gửi → mẫu mới = 1)</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Số mẫu lấy phải là số nguyên lớn hơn 0")]
    public int? TakenSampleCount { get; set; }

    /// <summary>Mã vùng trồng / Orchard Code</summary>
    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? OrchardCode { get; set; }

    /// <summary>Mã đóng gói / Packing house Code</summary>
    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? PackingHouseCode { get; set; }

    /// <summary>Biển số xe / Truck plate number</summary>
    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? TruckPlateNumber { get; set; }

    /// <summary>Số rơ-moóc / Trailer number</summary>
    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? TrailerNumber { get; set; }

    /// <summary>Số container / Container number</summary>
    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? ContainerNumber { get; set; }
}

public class CreateTestRequestSampleIndicatorDto
{
    [Required]
    public Guid IndicatorId { get; set; }

    /// <summary>
    /// Phương pháp thử
    /// </summary>
    public Guid? TestMethodId { get; set; }

    /// <summary>
    /// Nền mẫu ID - để phân biệt giá của cùng indicator+method ở các nền mẫu khác nhau
    /// </summary>
    public Guid? SpecimenTypeId { get; set; }

    /// <summary>
    /// Phòng thực hiện
    /// </summary>
    public Guid? LaboratoryId { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal? OriginalUnitPrice { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Ngày chuyển giao
    /// </summary>
    public DateTime? TransferDate { get; set; }

    /// <summary>
    /// Ngày yêu cầu hoàn thành
    /// </summary>
    public DateTime? RequestDate { get; set; }

    /// <summary>
    /// Đã gửi phòng
    /// </summary>
    public bool SentToDepartment { get; set; }

    /// <summary>
    /// Hợp đồng phụ (snapshot từ TestMethodIndicator)
    /// </summary>
    public bool IsSubcontract { get; set; }

    /// <summary>
    /// Tên chỉ tiêu trên phiếu (admin sửa, hoặc mang từ báo giá; không đổi master). Null = tên danh mục.
    /// </summary>
    public string? IndicatorName { get; set; }

    /// <summary>
    /// Tên chỉ tiêu có định dạng (HTML) trên phiếu
    /// </summary>
    public string? IndicatorFormattedName { get; set; }
}

/// <summary>
/// DTO for deserializing sample changes from JSON in change history
/// </summary>
public class SampleChangeDto : ISampleExtraInfo
{
    public Guid? Id { get; set; }
    public string? SampleCode { get; set; }
    public string? SampleName { get; set; }
    public string? SamplingAddress { get; set; }
    public string? SampleQuantity { get; set; }
    public string? StatusText { get; set; }
    public string? ProcessingStatus { get; set; }
    public string? Notes { get; set; }
    public string? StorageLocation { get; set; }
    public Guid? SpecimenTypeId { get; set; }
    public string? SpecimenTypeName { get; set; }
    public bool IsSharedSample { get; set; }
    public int? TakenSampleCount { get; set; }
    public string? OrchardCode { get; set; }
    public string? PackingHouseCode { get; set; }
    public string? TruckPlateNumber { get; set; }
    public string? TrailerNumber { get; set; }
    public string? ContainerNumber { get; set; }
    public List<IndicatorChangeDto>? Indicators { get; set; }
    public List<AttachmentChangeDto>? Attachments { get; set; }
}

/// <summary>
/// DTO for deserializing attachment changes from JSON in change history
/// </summary>
public class AttachmentChangeDto
{
    public string FileId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
}

/// <summary>
/// DTO for deserializing indicator changes from JSON in change history
/// </summary>
public class IndicatorChangeDto
{
    public Guid? Id { get; set; }
    public Guid IndicatorId { get; set; }
    public Guid? TestMethodId { get; set; }
    public Guid? SpecimenTypeId { get; set; }
    public Guid? LaboratoryId { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal? OriginalUnitPrice { get; set; }
    public string? Notes { get; set; }
    public bool IsSubcontract { get; set; }
}
