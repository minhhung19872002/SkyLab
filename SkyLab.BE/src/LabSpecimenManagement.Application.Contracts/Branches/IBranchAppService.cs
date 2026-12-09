using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace LabSpecimenManagement.Branches;

public interface IBranchAppService : IApplicationService
{
    Task<PagedResultDto<BranchDto>> GetListAsync(GetBranchesInput input);

    Task<BranchDto> GetAsync(Guid id);

    Task<BranchDto> CreateAsync(CreateUpdateBranchDto input);

    Task<BranchDto> UpdateAsync(Guid id, CreateUpdateBranchDto input);

    Task DeleteAsync(Guid id);

    /// <summary>Chi nhánh đang hoạt động mà user hiện tại được chọn (dropdown chi nhánh ở header).</summary>
    Task<List<BranchLookupDto>> GetMyBranchesAsync();

    /// <summary>Số liệu cho các thẻ thống kê ở màn Quản lý chi nhánh.</summary>
    Task<BranchStatsDto> GetStatsAsync();

    /// <summary>Nhân viên đang hoạt động (mọi chi nhánh) có thể chọn làm giám đốc chi nhánh.</summary>
    Task<List<BranchDirectorDto>> GetDirectorCandidatesAsync();
}
