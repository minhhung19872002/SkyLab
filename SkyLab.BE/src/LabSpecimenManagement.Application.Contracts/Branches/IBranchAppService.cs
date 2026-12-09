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
}
