using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace LabSpecimenManagement.MasterData.MeasureUnits;

/// <summary>
/// Danh mục Đơn vị tính (theo chi nhánh đang làm việc)
/// </summary>
public interface IMeasureUnitAppService : IApplicationService
{
    Task<PagedResultDto<MeasureUnitDto>> GetListAsync(MeasureUnitFilterDto input);

    Task<MeasureUnitDto> GetAsync(Guid id);

    Task<MeasureUnitDto> CreateAsync(CreateUpdateMeasureUnitDto input);

    Task<MeasureUnitDto> UpdateAsync(Guid id, CreateUpdateMeasureUnitDto input);

    Task DeleteAsync(Guid id);

    Task<MeasureUnitDto> ToggleActiveAsync(Guid id);

    /// <summary>ĐVT đang hoạt động của chi nhánh (cho các ô chọn ĐVT)</summary>
    Task<List<MeasureUnitLookupDto>> GetActiveAsync();
}
