using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.Branches;

[RemoteService(IsEnabled = false)]
public class BranchAppService : LabSpecimenManagementAppService, IBranchAppService
{
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IEntityValidationService _validationService;
    private readonly IUserBranchAccessProvider _branchAccessProvider;

    public BranchAppService(
        IRepository<Branch, Guid> branchRepository,
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IEntityValidationService validationService,
        IUserBranchAccessProvider branchAccessProvider)
    {
        _branchRepository = branchRepository;
        _assignmentRepository = assignmentRepository;
        _validationService = validationService;
        _branchAccessProvider = branchAccessProvider;
    }

    public async Task<PagedResultDto<BranchDto>> GetListAsync(GetBranchesInput input)
    {
        var query = await _branchRepository.GetQueryableAsync();
        var filter = input.Filter?.Trim();

        query = query
            .WhereIf(!string.IsNullOrEmpty(filter), x =>
                x.Code.Contains(filter!) || x.Name.Contains(filter!))
            .WhereIf(input.IsActive.HasValue, x => x.IsActive == input.IsActive);

        var totalCount = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<BranchDto>(totalCount, ObjectMapper.Map<List<Branch>, List<BranchDto>>(items));
    }

    public async Task<BranchDto> GetAsync(Guid id)
    {
        var branch = await _branchRepository.GetAsync(id);
        return ObjectMapper.Map<Branch, BranchDto>(branch);
    }

    public async Task<BranchDto> CreateAsync(CreateUpdateBranchDto input)
    {
        var code = input.Code.Trim();
        await ValidateCodeAsync(code, null);

        var branch = new Branch(GuidGenerator.Create(), code, input.Name.Trim());
        MapToEntity(input, branch);

        await _branchRepository.InsertAsync(branch, autoSave: true);
        return ObjectMapper.Map<Branch, BranchDto>(branch);
    }

    public async Task<BranchDto> UpdateAsync(Guid id, CreateUpdateBranchDto input)
    {
        var branch = await _branchRepository.GetAsync(id);
        var code = input.Code.Trim();
        await ValidateCodeAsync(code, id);

        branch.Code = code;
        branch.Name = input.Name.Trim();
        MapToEntity(input, branch);

        await _branchRepository.UpdateAsync(branch, autoSave: true);
        return ObjectMapper.Map<Branch, BranchDto>(branch);
    }

    /// <summary>
    /// Xoá chi nhánh = xoá mềm: không xoá dữ liệu hay phân công nào, chỉ ẩn chi nhánh để không ai vào xem được nữa
    /// (global filter ẩn dữ liệu và phân công của chi nhánh đã xoá, kể cả ở "Tất cả chi nhánh").
    /// </summary>
    public async Task DeleteAsync(Guid id)
    {
        var branch = await _branchRepository.GetAsync(id);

        var affectedUserIds = (await _assignmentRepository.GetListAsync(x => x.BranchId == id))
            .Select(x => x.UserId)
            .Distinct()
            .ToList();

        await _branchRepository.DeleteAsync(branch, autoSave: true);

        // Nhóm quyền ABP = hợp nhóm quyền các dòng phân công còn hiệu lực → bỏ phần đến từ chi nhánh vừa xoá.
        var assignmentManager = LazyServiceProvider.LazyGetRequiredService<UserBranchAssignmentManager>();
        foreach (var userId in affectedUserIds)
        {
            await assignmentManager.ResyncRolesAsync(userId);
        }

        // Cache phân công được dựng từ dữ liệu đã lọc → xoá sau khi lưu xong để không giữ chi nhánh đã xoá.
        CurrentUnitOfWork!.OnCompleted(async () =>
        {
            await _branchAccessProvider.ClearBranchCacheAsync();
            foreach (var userId in affectedUserIds)
            {
                await _branchAccessProvider.ClearUserCacheAsync(userId);
            }
        });
    }

    public async Task<List<BranchLookupDto>> GetMyBranchesAsync()
    {
        if (!CurrentUser.Id.HasValue)
        {
            return new List<BranchLookupDto>();
        }

        var access = await _branchAccessProvider.GetAsync(CurrentUser.Id.Value);
        return access.AccessibleBranches
            .Select(b => new BranchLookupDto { Id = b.Id, Code = b.Code, Name = b.Name })
            .ToList();
    }

    private Task ValidateCodeAsync(string code, Guid? excludeId)
    {
        return _validationService.ValidateUniqueAsync(
            _branchRepository,
            x => x.Code == code,
            "code",
            $"Mã chi nhánh '{code}' đã tồn tại",
            excludeId);
    }

    private static void MapToEntity(CreateUpdateBranchDto input, Branch branch)
    {
        branch.Address = input.Address?.Trim();
        branch.Phone = input.Phone?.Trim();
        branch.Email = input.Email?.Trim();
        branch.Description = input.Description?.Trim();
        branch.IsActive = input.IsActive;
        branch.SortOrder = input.SortOrder;
    }
}
