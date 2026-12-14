using LabSpecimenManagement.MasterData.ServiceCatalog;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Controllers.MasterData;

/// <summary>L2 — Dịch vụ & Bảng giá</summary>
[RemoteService(Name = "Default")]
[Route("api/v1/service-catalog")]
[Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Default)]
public class ServiceCatalogController : LabSpecimenManagementController
{
    private readonly IServiceCatalogAppService _appService;

    public ServiceCatalogController(IServiceCatalogAppService appService)
    {
        _appService = appService;
    }

    [HttpGet]
    public virtual Task<ListResultDto<ServiceCatalogItemDto>> GetListAsync([FromQuery] GetServiceCatalogInput input)
        => _appService.GetListAsync(input);

    [HttpPost("bulk-create")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Create)]
    public virtual Task<BulkCreateServicesResultDto> BulkCreateAsync([FromBody] BulkCreateServicesInput input)
        => _appService.BulkCreateAsync(input);

    /// <summary>Phiếu khai báo / chỉnh sửa dịch vụ. Quyền Tạo (dịch vụ mới) hoặc Sửa (dịch vụ có sẵn) — kiểm trong AppService</summary>
    [HttpPost("declare")]
    public virtual Task<SaveServiceDeclarationResultDto> SaveDeclarationAsync([FromBody] SaveServiceDeclarationInput input)
        => _appService.SaveDeclarationAsync(input);

    [HttpGet("service-groups")]
    public virtual Task<ListResultDto<ServiceGroupDto>> GetServiceGroupsAsync()
        => _appService.GetServiceGroupsAsync();

    [HttpPost("service-groups")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Create)]
    public virtual Task<ServiceGroupDto> CreateServiceGroupAsync([FromBody] CreateServiceGroupInput input)
        => _appService.CreateServiceGroupAsync(input);

    [HttpPut("service-groups/{id}")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Edit)]
    public virtual Task<ServiceGroupDto> UpdateServiceGroupAsync(Guid id, [FromBody] CreateServiceGroupInput input)
        => _appService.UpdateServiceGroupAsync(id, input);

    [HttpDelete("service-groups/{id}")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Delete)]
    public virtual Task<int> DeleteServiceGroupAsync(Guid id)
        => _appService.DeleteServiceGroupAsync(id);

    [HttpPost("assign")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Edit)]
    public virtual Task<int> AssignServicesAsync([FromBody] AssignServicesInput input)
        => _appService.AssignServicesAsync(input);

    [HttpPut("{id}")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Edit)]
    public virtual Task<ServiceCatalogItemDto> UpdateAsync(Guid id, [FromBody] UpdateServiceInput input)
        => _appService.UpdateAsync(id, input);

    [HttpGet("{id}/price-versions")]
    public virtual Task<ListResultDto<ServicePriceVersionDto>> GetPriceVersionsAsync(Guid id)
        => _appService.GetPriceVersionsAsync(id);

    [HttpPost("{id}/prices")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.SetPrice)]
    public virtual Task<ServiceCatalogItemDto> SetPriceAsync(Guid id, [FromBody] SetServicePriceInput input)
        => _appService.SetPriceAsync(id, input);

    [HttpDelete("price-versions/{versionId}")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.SetPrice)]
    public virtual Task DeletePriceVersionAsync(Guid versionId)
        => _appService.DeletePriceVersionAsync(versionId);

    [HttpPost("bulk-price")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.SetPrice)]
    public virtual Task<BulkUpdatePriceResultDto> BulkUpdatePriceAsync([FromBody] BulkUpdatePriceInput input)
        => _appService.BulkUpdatePriceAsync(input);

    [HttpPost("import-prices")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Import)]
    public virtual Task<ImportServicePricesResultDto> ImportPricesAsync([FromBody] ImportServicePricesInput input)
        => _appService.ImportPricesAsync(input);

    /// <summary>Template_BangGiaDichVu (mẫu BA) — điền sẵn dịch vụ đang có, cột Thao tác A / U / D</summary>
    [HttpGet("import-template")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Import)]
    public virtual async Task<IActionResult> GetImportTemplateAsync()
    {
        var bytes = await _appService.GetImportTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_BangGiaDichVu.xlsx");
    }

    /// <summary>Xuất Excel: dịch vụ đang hiển thị đổ vào Template_BangGiaDichVu</summary>
    [HttpPost("export")]
    public virtual async Task<IActionResult> ExportAsync([FromBody] ExportServicesInput input)
    {
        var bytes = await _appService.ExportAsync(input);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BangGiaDichVu_{DateTime.Now:yyyy-MM-dd}.xlsx");
    }

    /// <summary>Kiểm tra file khai báo dịch vụ (không ghi)</summary>
    [HttpPost("import/preview")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Import)]
    public virtual Task<ServiceImportPreviewDto> PreviewImportAsync([FromBody] ImportServicesInput input)
        => _appService.PreviewImportAsync(input);

    /// <summary>Thêm / cập nhật / xóa dịch vụ theo cột Thao tác (all-or-nothing)</summary>
    [HttpPost("import")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Import)]
    public virtual Task<ServiceImportResultDto> ImportAsync([FromBody] ImportServicesInput input)
        => _appService.ImportAsync(input);

    [HttpPost("{id}/toggle-active")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Edit)]
    public virtual Task ToggleActiveAsync(Guid id)
        => _appService.ToggleActiveAsync(id);

    [HttpDelete("{id}")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Delete)]
    public virtual Task DeleteAsync(Guid id, [FromQuery] Guid? serviceGroupId = null)
        => _appService.DeleteAsync(id, serviceGroupId);

    [HttpPost("delete-many")]
    [Authorize(LabSpecimenManagementPermissions.ServiceCatalog.Delete)]
    public virtual Task<int> DeleteManyAsync([FromBody] List<Guid> ids)
        => _appService.DeleteManyAsync(ids);
}
