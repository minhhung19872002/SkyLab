using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.MasterData.MeasureUnits;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Controllers.MasterData;

/// <summary>
/// Danh mục Đơn vị tính (theo chi nhánh đang làm việc)
/// </summary>
[RemoteService(Name = "Default")]
[Route("api/v1/measure-units")]
[Authorize]
public class MeasureUnitController : LabSpecimenManagementController
{
    private readonly IMeasureUnitAppService _measureUnitAppService;

    public MeasureUnitController(IMeasureUnitAppService measureUnitAppService)
    {
        _measureUnitAppService = measureUnitAppService;
    }

    [HttpGet]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual Task<PagedResultDto<MeasureUnitDto>> GetListAsync([FromQuery] MeasureUnitFilterDto input)
        => _measureUnitAppService.GetListAsync(input);

    /// <summary>
    /// ĐVT đang hoạt động cho các ô chọn ĐVT (dịch vụ, Quản lý công việc, Quản lý thử nghiệm...) — chỉ cần đăng nhập.
    /// </summary>
    [HttpGet("active")]
    public virtual Task<List<MeasureUnitLookupDto>> GetActiveAsync()
        => _measureUnitAppService.GetActiveAsync();

    [HttpGet("{id}")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual Task<MeasureUnitDto> GetAsync(Guid id)
        => _measureUnitAppService.GetAsync(id);

    [HttpPost]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    public virtual Task<MeasureUnitDto> CreateAsync([FromBody] CreateUpdateMeasureUnitDto input)
        => _measureUnitAppService.CreateAsync(input);

    [HttpPut("{id}")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Edit)]
    public virtual Task<MeasureUnitDto> UpdateAsync(Guid id, [FromBody] CreateUpdateMeasureUnitDto input)
        => _measureUnitAppService.UpdateAsync(id, input);

    [HttpDelete("{id}")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Delete)]
    public virtual Task DeleteAsync(Guid id)
        => _measureUnitAppService.DeleteAsync(id);

    [HttpPut("{id}/toggle-active")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Edit)]
    public virtual Task<MeasureUnitDto> ToggleActiveAsync(Guid id)
        => _measureUnitAppService.ToggleActiveAsync(id);
}
