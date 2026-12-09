using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Controllers.Branches;

[RemoteService(Name = "Default")]
[Route("api/v1/branches")]
[Authorize]
public class BranchController : LabSpecimenManagementController
{
    private readonly IBranchAppService _branchAppService;

    public BranchController(IBranchAppService branchAppService)
    {
        _branchAppService = branchAppService;
    }

    /// <summary>Chi nhánh user hiện tại được chọn (dropdown chi nhánh ở header). Không cần quyền quản trị.</summary>
    [HttpGet("my")]
    public virtual Task<List<BranchLookupDto>> GetMyBranchesAsync()
    {
        return _branchAppService.GetMyBranchesAsync();
    }

    [HttpGet]
    [Authorize(LabSpecimenManagementPermissions.Branches.Default)]
    public virtual Task<PagedResultDto<BranchDto>> GetListAsync([FromQuery] GetBranchesInput input)
    {
        return _branchAppService.GetListAsync(input);
    }

    [HttpGet("stats")]
    [Authorize(LabSpecimenManagementPermissions.Branches.Default)]
    public virtual Task<BranchStatsDto> GetStatsAsync()
    {
        return _branchAppService.GetStatsAsync();
    }

    /// <summary>Nhân viên đang hoạt động (mọi chi nhánh) để chọn làm giám đốc chi nhánh.</summary>
    [HttpGet("director-candidates")]
    [Authorize(LabSpecimenManagementPermissions.Branches.Default)]
    public virtual Task<List<BranchDirectorDto>> GetDirectorCandidatesAsync()
    {
        return _branchAppService.GetDirectorCandidatesAsync();
    }

    [HttpGet("{id:guid}")]
    [Authorize(LabSpecimenManagementPermissions.Branches.Default)]
    public virtual Task<BranchDto> GetAsync(Guid id)
    {
        return _branchAppService.GetAsync(id);
    }

    [HttpPost]
    [Authorize(LabSpecimenManagementPermissions.Branches.Create)]
    public virtual Task<BranchDto> CreateAsync([FromBody] CreateUpdateBranchDto input)
    {
        return _branchAppService.CreateAsync(input);
    }

    [HttpPut("{id:guid}")]
    [Authorize(LabSpecimenManagementPermissions.Branches.Edit)]
    public virtual Task<BranchDto> UpdateAsync(Guid id, [FromBody] CreateUpdateBranchDto input)
    {
        return _branchAppService.UpdateAsync(id, input);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(LabSpecimenManagementPermissions.Branches.Delete)]
    public virtual Task DeleteAsync(Guid id)
    {
        return _branchAppService.DeleteAsync(id);
    }
}
