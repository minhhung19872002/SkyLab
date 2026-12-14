using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Phần chung của Create/UpdateTestRequestDto: đơn vị nhận báo cáo, xuất hóa đơn, yêu cầu KH mới, dịch vụ khác, tiêu chuẩn so sánh.
/// </summary>
public interface ITestRequestCustomerRequirementInput
{
    SampleStorageOption SampleStorage { get; set; }

    bool ReportRecipientIsOther { get; set; }
    string? ReportRecipientName { get; set; }
    string? ReportRecipientAddress { get; set; }
    string? ReportRecipientContactPerson { get; set; }
    string? ReportRecipientPhone { get; set; }
    string? ReportRecipientEmail { get; set; }

    bool InvoiceIsOther { get; set; }
    string? InvoiceCompanyName { get; set; }
    string? InvoiceTaxCode { get; set; }
    string? InvoiceContactPerson { get; set; }
    string? InvoicePhone { get; set; }
    string? InvoiceEmail { get; set; }

    bool DeliveryEmail { get; set; }
    bool DeliveryFax { get; set; }
    bool PublicResultViaQr { get; set; }
    int? SampleStorageDays { get; set; }

    List<TestRequestOtherServiceDto>? OtherServices { get; set; }
    List<TestRequestComparisonStandardDto>? ComparisonStandards { get; set; }
}

/// <summary>
/// Một dòng "Dịch vụ khác" của phiếu (dùng cho cả tạo/sửa và xem).
/// </summary>
public class TestRequestOtherServiceDto
{
    [StringLength(256)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 999_999_999_999)]
    public decimal Price { get; set; }
}

/// <summary>
/// Một tiêu chuẩn so sánh của phiếu: chọn từ danh mục (StandardId) hoặc gõ tự do (StandardId = null).
/// </summary>
public class TestRequestComparisonStandardDto
{
    public Guid? StandardId { get; set; }

    [StringLength(500)]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Lựa chọn tiêu chuẩn so sánh trên form phiếu (tiêu chuẩn đang hoạt động trong danh mục).
/// </summary>
public class ComparisonStandardOptionDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
