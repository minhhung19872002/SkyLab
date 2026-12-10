using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace LabSpecimenManagement.MasterData.ServiceCatalog;

/// <summary>
/// L2 — Dịch vụ & Bảng giá
/// </summary>
public interface IServiceCatalogAppService : IApplicationService
{
    Task<ListResultDto<ServiceCatalogItemDto>> GetListAsync(GetServiceCatalogInput input);

    Task<BulkCreateServicesResultDto> BulkCreateAsync(BulkCreateServicesInput input);

    /// <summary>Phiếu khai báo / chỉnh sửa dịch vụ (chỉ tiêu × nền mẫu × phương pháp)</summary>
    Task<SaveServiceDeclarationResultDto> SaveDeclarationAsync(SaveServiceDeclarationInput input);

    Task<ListResultDto<ServiceGroupDto>> GetServiceGroupsAsync();

    Task<ServiceGroupDto> CreateServiceGroupAsync(CreateServiceGroupInput input);

    Task<ServiceGroupDto> UpdateServiceGroupAsync(Guid id, CreateServiceGroupInput input);

    /// <summary>
    /// Xóa tên dịch vụ — gỡ tên khỏi các bộ; bộ không còn tên nào khác chuyển về "Chưa thuộc dịch vụ".
    /// Trả về số bộ bị gỡ tên.
    /// </summary>
    Task<int> DeleteServiceGroupAsync(Guid id);

    /// <summary>Chuyển nhóm dịch vụ / đổi HĐ phụ cho nhiều dòng. Trả về số dòng thay đổi.</summary>
    Task<int> AssignServicesAsync(AssignServicesInput input);

    Task<ServiceCatalogItemDto> UpdateAsync(Guid id, UpdateServiceInput input);

    Task<ListResultDto<ServicePriceVersionDto>> GetPriceVersionsAsync(Guid id);

    Task<ServiceCatalogItemDto> SetPriceAsync(Guid id, SetServicePriceInput input);

    Task DeletePriceVersionAsync(Guid versionId);

    Task<BulkUpdatePriceResultDto> BulkUpdatePriceAsync(BulkUpdatePriceInput input);

    Task<ImportServicePricesResultDto> ImportPricesAsync(ImportServicePricesInput input);

    /// <summary>Template_BangGiaDichVu (mẫu BA): điền sẵn toàn bộ dịch vụ đang có, cột Thao tác trống</summary>
    Task<byte[]> GetImportTemplateAsync();

    /// <summary>Xuất Excel: dịch vụ đã chọn đổ vào Template_BangGiaDichVu (nhập lại được bằng cột Thao tác)</summary>
    Task<byte[]> ExportAsync(ExportServicesInput input);

    Task<ServiceImportPreviewDto> PreviewImportAsync(ImportServicesInput input);

    /// <summary>Thêm (A) / cập nhật (U) / xóa (D) dịch vụ theo file — còn lỗi thì không nhập dòng nào</summary>
    Task<ServiceImportResultDto> ImportAsync(ImportServicesInput input);

    Task ToggleActiveAsync(Guid id);

    /// <param name="serviceGroupId">
    /// Xóa trên thẻ tên dịch vụ này: bộ còn thuộc tên dịch vụ khác → chỉ gỡ tên này; null / tên cuối cùng → xóa (mềm) bộ.
    /// </param>
    Task DeleteAsync(Guid id, Guid? serviceGroupId = null);

    Task<int> DeleteManyAsync(List<Guid> ids);

    /// <summary>Áp giá các version đến ngày hiệu lực (worker + gọi tay)</summary>
    Task<int> ApplyDuePricesAsync();
}
