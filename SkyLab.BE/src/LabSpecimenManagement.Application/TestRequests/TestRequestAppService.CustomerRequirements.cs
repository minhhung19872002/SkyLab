using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.MasterData;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Đơn vị nhận báo cáo KQ, thông tin xuất hóa đơn, yêu cầu KH (email/fax/QR/lưu mẫu),
/// dịch vụ khác và tiêu chuẩn so sánh của phiếu yêu cầu.
/// </summary>
public partial class TestRequestAppService
{
    private const int MaxOtherServices = 100;
    private const int MaxComparisonStandards = 100;

    private IRepository<TestRequestOtherService, Guid> OtherServiceRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<TestRequestOtherService, Guid>>();

    private IRepository<TestRequestComparisonStandard, Guid> ComparisonStandardRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<TestRequestComparisonStandard, Guid>>();

    private IRepository<Standard, Guid> StandardRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<Standard, Guid>>();

    /// <summary>
    /// Danh sách tiêu chuẩn (đang hoạt động) để chọn làm tiêu chuẩn so sánh trên form phiếu.
    /// Không yêu cầu quyền Dữ liệu chủ — chỉ cần quyền xem phiếu.
    /// </summary>
    public async Task<List<ComparisonStandardOptionDto>> GetComparisonStandardOptionsAsync()
    {
        var query = (await StandardRepository.GetQueryableAsync())
            .Where(s => s.IsActive)
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Name)
            .Select(s => new ComparisonStandardOptionDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name
            });

        return await AsyncExecuter.ToListAsync(query);
    }

    /// <summary>
    /// Chuẩn hoá + kiểm tra phần yêu cầu KH trước khi lưu.
    /// - "Như trên" → xoá trắng thông tin đơn vị nhận / xuất hoá đơn riêng.
    /// - "Khác" → bắt buộc tên + địa chỉ (báo cáo), đơn vị thanh toán + MST (hoá đơn).
    /// - Không lưu mẫu → bỏ số ngày lưu mẫu.
    /// - Dịch vụ khác: bỏ dòng trống hoàn toàn; có giá mà không có tên → lỗi.
    /// - Tiêu chuẩn so sánh: bỏ dòng rỗng, loại trùng (theo StandardId hoặc tên, không phân biệt hoa thường).
    /// </summary>
    private static void NormalizeAndValidateCustomerRequirements(ITestRequestCustomerRequirementInput input)
    {
        var errors = new Dictionary<string, string>();

        if (input.ReportRecipientIsOther)
        {
            input.ReportRecipientName = NormalizeOptionalText(input.ReportRecipientName);
            input.ReportRecipientAddress = NormalizeOptionalText(input.ReportRecipientAddress);
            input.ReportRecipientContactPerson = NormalizeOptionalText(input.ReportRecipientContactPerson);
            input.ReportRecipientPhone = NormalizeOptionalText(input.ReportRecipientPhone);
            input.ReportRecipientEmail = NormalizeOptionalText(input.ReportRecipientEmail);

            if (input.ReportRecipientName == null)
                errors["reportRecipientName"] = "Vui lòng nhập tên đơn vị nhận báo cáo";
            if (input.ReportRecipientAddress == null)
                errors["reportRecipientAddress"] = "Vui lòng nhập địa chỉ đơn vị nhận báo cáo";
        }
        else
        {
            input.ReportRecipientName = null;
            input.ReportRecipientAddress = null;
            input.ReportRecipientContactPerson = null;
            input.ReportRecipientPhone = null;
            input.ReportRecipientEmail = null;
        }

        if (input.InvoiceIsOther)
        {
            input.InvoiceCompanyName = NormalizeOptionalText(input.InvoiceCompanyName);
            input.InvoiceTaxCode = NormalizeOptionalText(input.InvoiceTaxCode);
            input.InvoiceContactPerson = NormalizeOptionalText(input.InvoiceContactPerson);
            input.InvoicePhone = NormalizeOptionalText(input.InvoicePhone);
            input.InvoiceEmail = NormalizeOptionalText(input.InvoiceEmail);

            if (input.InvoiceCompanyName == null)
                errors["invoiceCompanyName"] = "Vui lòng nhập đơn vị thanh toán";
            if (input.InvoiceTaxCode == null)
                errors["invoiceTaxCode"] = "Vui lòng nhập mã số thuế xuất hóa đơn";
        }
        else
        {
            input.InvoiceCompanyName = null;
            input.InvoiceTaxCode = null;
            input.InvoiceContactPerson = null;
            input.InvoicePhone = null;
            input.InvoiceEmail = null;
        }

        if (input.SampleStorage != SampleStorageOption.Yes || input.SampleStorageDays is <= 0)
        {
            input.SampleStorageDays = null;
        }
        else if (input.SampleStorageDays > 3650)
        {
            errors["sampleStorageDays"] = "Số ngày lưu mẫu tối đa 3650 ngày";
        }

        if (input.OtherServices != null)
        {
            var services = new List<TestRequestOtherServiceDto>();
            foreach (var service in input.OtherServices.Where(s => s != null))
            {
                var name = NormalizeOptionalText(service.Name);
                if (name == null && service.Price == 0)
                {
                    continue; // dòng trống
                }
                if (name == null)
                {
                    errors["otherServices"] = "Dịch vụ khác: có dòng nhập giá nhưng chưa nhập tên dịch vụ";
                    continue;
                }
                if (service.Price < 0)
                {
                    errors["otherServices"] = "Dịch vụ khác: giá không được âm";
                    continue;
                }
                services.Add(new TestRequestOtherServiceDto { Name = name, Price = service.Price });
            }
            if (services.Count > MaxOtherServices)
            {
                errors["otherServices"] = $"Dịch vụ khác: tối đa {MaxOtherServices} dòng";
            }
            input.OtherServices = services;
        }

        if (input.ComparisonStandards != null)
        {
            var standards = new List<TestRequestComparisonStandardDto>();
            var seenIds = new HashSet<Guid>();
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var standard in input.ComparisonStandards.Where(s => s != null))
            {
                var name = NormalizeOptionalText(standard.Name);
                if (name == null)
                {
                    continue;
                }
                if (standard.StandardId.HasValue && !seenIds.Add(standard.StandardId.Value))
                {
                    continue;
                }
                if (!seenNames.Add(name))
                {
                    continue;
                }
                standards.Add(new TestRequestComparisonStandardDto { StandardId = standard.StandardId, Name = name });
            }
            if (standards.Count > MaxComparisonStandards)
            {
                errors["comparisonStandards"] = $"Tiêu chuẩn so sánh: tối đa {MaxComparisonStandards} tiêu chuẩn";
            }
            input.ComparisonStandards = standards;
        }

        if (errors.Count > 0)
        {
            throw new TestRequestValidationException(errors);
        }
    }

    /// <summary>
    /// Gán các field đơn của phần yêu cầu KH vào entity (gọi sau Normalize).
    /// OtherServiceCost tính lại từ danh sách dịch vụ; nếu input không gửi danh sách (null) thì giữ nguyên.
    /// </summary>
    private static void ApplyCustomerRequirementFields(TestRequest entity, ITestRequestCustomerRequirementInput input)
    {
        entity.ReportRecipientIsOther = input.ReportRecipientIsOther;
        entity.ReportRecipientName = input.ReportRecipientName;
        entity.ReportRecipientAddress = input.ReportRecipientAddress;
        entity.ReportRecipientContactPerson = input.ReportRecipientContactPerson;
        entity.ReportRecipientPhone = input.ReportRecipientPhone;
        entity.ReportRecipientEmail = input.ReportRecipientEmail;

        entity.InvoiceIsOther = input.InvoiceIsOther;
        entity.InvoiceCompanyName = input.InvoiceCompanyName;
        entity.InvoiceTaxCode = input.InvoiceTaxCode;
        entity.InvoiceContactPerson = input.InvoiceContactPerson;
        entity.InvoicePhone = input.InvoicePhone;
        entity.InvoiceEmail = input.InvoiceEmail;

        entity.DeliveryEmail = input.DeliveryEmail;
        entity.DeliveryFax = input.DeliveryFax;
        entity.PublicResultViaQr = input.PublicResultViaQr;
        entity.SampleStorageDays = input.SampleStorageDays;

        if (input.OtherServices != null)
        {
            entity.OtherServiceCost = input.OtherServices.Sum(s => s.Price);
        }
    }

    /// <summary>
    /// Ghi lại danh sách dịch vụ khác / tiêu chuẩn so sánh của phiếu (xoá hết rồi thêm lại theo thứ tự).
    /// Danh sách null = giữ nguyên (client cũ / nháp offline cũ không gửi field này).
    /// </summary>
    private async Task ReplaceCustomerRequirementChildrenAsync(TestRequest entity, ITestRequestCustomerRequirementInput input)
    {
        if (input.OtherServices != null)
        {
            await OtherServiceRepository.DeleteAsync(s => s.TestRequestId == entity.Id, autoSave: true);

            var sortOrder = 0;
            var rows = input.OtherServices
                .Select(s => new TestRequestOtherService(GuidGenerator.Create(), entity.Id, sortOrder++, s.Name, s.Price)
                {
                    BranchId = entity.BranchId
                })
                .ToList();
            if (rows.Count > 0)
            {
                await OtherServiceRepository.InsertManyAsync(rows, autoSave: true);
            }
        }

        if (input.ComparisonStandards != null)
        {
            await ComparisonStandardRepository.DeleteAsync(s => s.TestRequestId == entity.Id, autoSave: true);

            // StandardId không còn trong danh mục (đã xoá / khác chi nhánh) → giữ tên, bỏ liên kết
            var requestedIds = input.ComparisonStandards
                .Where(s => s.StandardId.HasValue)
                .Select(s => s.StandardId!.Value)
                .Distinct()
                .ToList();
            var existingIds = new HashSet<Guid>();
            if (requestedIds.Count > 0)
            {
                var standardQuery = (await StandardRepository.GetQueryableAsync())
                    .Where(s => requestedIds.Contains(s.Id))
                    .Select(s => s.Id);
                existingIds = (await AsyncExecuter.ToListAsync(standardQuery)).ToHashSet();
            }

            var sortOrder = 0;
            var rows = input.ComparisonStandards
                .Select(s => new TestRequestComparisonStandard(
                    GuidGenerator.Create(),
                    entity.Id,
                    sortOrder++,
                    s.StandardId.HasValue && existingIds.Contains(s.StandardId.Value) ? s.StandardId : null,
                    s.Name)
                {
                    BranchId = entity.BranchId
                })
                .ToList();
            if (rows.Count > 0)
            {
                await ComparisonStandardRepository.InsertManyAsync(rows, autoSave: true);
            }
        }
    }

    /// <summary>
    /// Nạp danh sách dịch vụ khác / tiêu chuẩn so sánh vào DTO (màn chi tiết / sửa phiếu).
    /// </summary>
    private async Task LoadCustomerRequirementChildrenAsync(TestRequestDto dto)
    {
        var services = await OtherServiceRepository.GetListAsync(s => s.TestRequestId == dto.Id);
        dto.OtherServices = services
            .OrderBy(s => s.SortOrder)
            .Select(s => new TestRequestOtherServiceDto { Name = s.Name, Price = s.Price })
            .ToList();

        var standards = await ComparisonStandardRepository.GetListAsync(s => s.TestRequestId == dto.Id);
        dto.ComparisonStandards = standards
            .OrderBy(s => s.SortOrder)
            .Select(s => new TestRequestComparisonStandardDto { StandardId = s.StandardId, Name = s.Name })
            .ToList();
    }
}
