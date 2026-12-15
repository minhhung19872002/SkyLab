using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Employees;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace LabSpecimenManagement.Branches;

[RemoteService(IsEnabled = false)]
public class BranchAppService : LabSpecimenManagementAppService, IBranchAppService
{
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IDataFilter<IMultiBranch> _branchFilter;
    private readonly IEntityValidationService _validationService;
    private readonly IUserBranchAccessProvider _branchAccessProvider;
    private readonly UserBranchAssignmentManager _assignmentManager;

    public BranchAppService(
        IRepository<Branch, Guid> branchRepository,
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<IdentityUser, Guid> userRepository,
        IRepository<Department, Guid> departmentRepository,
        IDataFilter<IMultiBranch> branchFilter,
        IEntityValidationService validationService,
        IUserBranchAccessProvider branchAccessProvider,
        UserBranchAssignmentManager assignmentManager)
    {
        _branchRepository = branchRepository;
        _assignmentRepository = assignmentRepository;
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _branchFilter = branchFilter;
        _validationService = validationService;
        _branchAccessProvider = branchAccessProvider;
        _assignmentManager = assignmentManager;
    }

    public async Task<PagedResultDto<BranchDto>> GetListAsync(GetBranchesInput input)
    {
        var editor = await GetEditorAccessAsync();
        var manageableIds = GetManageableBranchIds(editor);
        var query = await _branchRepository.GetQueryableAsync();
        var filter = input.Filter?.Trim().ToLower();

        query = query
            .WhereIf(manageableIds != null, x => manageableIds!.Contains(x.Id))
            .WhereIf(!string.IsNullOrEmpty(filter), x =>
                x.Code.ToLower().Contains(filter!) || x.Name.ToLower().Contains(filter!))
            .WhereIf(input.IsActive.HasValue, x => x.IsActive == input.IsActive);

        var totalCount = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<BranchDto>(totalCount, await MapToDtosAsync(items, editor));
    }

    public async Task<BranchDto> GetAsync(Guid id)
    {
        var editor = await GetEditorAccessAsync();
        EnsureCanManage(editor, id);
        var branch = await _branchRepository.GetAsync(id);
        return (await MapToDtosAsync(new List<Branch> { branch }, editor))[0];
    }

    public async Task<BranchStatsDto> GetStatsAsync()
    {
        var manageableIds = GetManageableBranchIds(await GetEditorAccessAsync());
        var branches = manageableIds == null
            ? await _branchRepository.GetListAsync()
            : await _branchRepository.GetListAsync(b => manageableIds.Contains(b.Id));
        var existingDirectorIds = await GetExistingUserIdsAsync(branches
            .Where(b => b.DirectorUserId.HasValue)
            .Select(b => b.DirectorUserId!.Value));

        return new BranchStatsDto
        {
            Total = branches.Count,
            Active = branches.Count(b => b.IsActive),
            Inactive = branches.Count(b => !b.IsActive),
            WithoutDirector = branches.Count(b =>
                !b.DirectorUserId.HasValue || !existingDirectorIds.Contains(b.DirectorUserId.Value))
        };
    }

    public async Task<List<BranchDirectorDto>> GetDirectorCandidatesAsync()
    {
        var editor = await GetEditorAccessAsync();
        var candidateIds = await GetDirectorCandidateIdsAsync(editor);
        var users = candidateIds == null
            ? await _userRepository.GetListAsync(u => u.IsActive)
            : await _userRepository.GetListAsync(u => u.IsActive && candidateIds.Contains(u.Id));
        var people = await BuildPeopleAsync(users, editor);
        return users
            .Select(u => people[u.Id])
            .OrderBy(p => p.FullName)
            .ThenBy(p => p.UserName)
            .ToList();
    }

    public async Task<BranchDto> CreateAsync(CreateUpdateBranchDto input)
    {
        EnsureCanManageAll(await GetEditorAccessAsync(), "Chỉ quản trị toàn hệ thống mới được thêm chi nhánh.");
        var code = input.Code.Trim();
        await ValidateCodeAsync(code, null);
        var existingDirector = await ValidateDirectorInputAsync(input, null);

        var branch = new Branch(GuidGenerator.Create(), code, input.Name.Trim());
        MapToEntity(input, branch);
        if (input.SortOrder <= 0)
        {
            // Form không cho nhập thứ tự → chi nhánh mới xếp sau cùng. Để 0 thì chi nhánh mới chen lên trước
            // chi nhánh có sẵn, làm đổi chi nhánh mặc định lúc đăng nhập của nhân viên được phân công nhiều chi nhánh.
            branch.SortOrder = await GetNextSortOrderAsync();
        }
        await _branchRepository.InsertAsync(branch, autoSave: true);

        await AssignDirectorAsync(branch, input, existingDirector);
        await _branchRepository.UpdateAsync(branch, autoSave: true);

        return await GetAsync(branch.Id);
    }

    public async Task<BranchDto> UpdateAsync(Guid id, CreateUpdateBranchDto input)
    {
        EnsureCanManage(await GetEditorAccessAsync(), id);
        var branch = await _branchRepository.GetAsync(id);
        var code = input.Code.Trim();
        await ValidateCodeAsync(code, id);
        var existingDirector = await ValidateDirectorInputAsync(input, branch.DirectorUserId);

        branch.Code = code;
        branch.Name = input.Name.Trim();
        MapToEntity(input, branch);

        await AssignDirectorAsync(branch, input, existingDirector);
        await _branchRepository.UpdateAsync(branch, autoSave: true);

        return await GetAsync(branch.Id);
    }

    /// <summary>
    /// Xoá chi nhánh = xoá mềm: không xoá dữ liệu hay phân công nào, chỉ ẩn chi nhánh để không ai vào xem được nữa
    /// (global filter ẩn dữ liệu và phân công của chi nhánh đã xoá, kể cả ở "Tất cả chi nhánh").
    /// </summary>
    public async Task DeleteAsync(Guid id)
    {
        EnsureCanManageAll(await GetEditorAccessAsync(), "Chỉ quản trị toàn hệ thống mới được xoá chi nhánh.");
        var branch = await _branchRepository.GetAsync(id);

        var affectedUserIds = (await _assignmentRepository.GetListAsync(x => x.BranchId == id))
            .Select(x => x.UserId)
            .Distinct()
            .ToList();

        await _branchRepository.DeleteAsync(branch, autoSave: true);

        // Nhóm quyền ABP = hợp nhóm quyền các dòng phân công còn hiệu lực → bỏ phần đến từ chi nhánh vừa xoá.
        foreach (var userId in affectedUserIds)
        {
            await _assignmentManager.ResyncRolesAsync(userId);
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

    /// <summary>
    /// Bắt buộc đúng 1 trong: chọn nhân viên có sẵn / tạo nhân viên mới.
    /// Trả về nhân viên được chọn (null khi tạo mới).
    /// </summary>
    private async Task<IdentityUser?> ValidateDirectorInputAsync(CreateUpdateBranchDto input, Guid? currentDirectorId)
    {
        if (input.DirectorUserId.HasValue == (input.NewDirector != null))
        {
            throw new ValidationException(BranchConsts.DirectorField,
                "Vui lòng chọn 1 người đại diện pháp luật (giám đốc chi nhánh).");
        }

        if (input.NewDirector != null)
        {
            if (!await AuthorizationService.IsGrantedAsync(LabSpecimenManagementPermissions.Users.Create))
            {
                throw new AbpAuthorizationException("Bạn không có quyền tạo nhân viên mới.");
            }

            if (!input.NewDirector.IsActive)
            {
                throw new ValidationException(BranchConsts.DirectorField,
                    "Giám đốc chi nhánh phải là tài khoản đang hoạt động.");
            }

            return null;
        }

        var user = await _userRepository.FindAsync(input.DirectorUserId!.Value);
        if (user == null)
        {
            throw new ValidationException(BranchConsts.DirectorField, "Nhân viên được chọn không còn tồn tại.");
        }

        // Giám đốc hiện tại được giữ nguyên dù tài khoản đang khoá (dữ liệu cũ); đổi sang người khác thì phải đang hoạt động.
        if (!user.IsActive && user.Id != currentDirectorId)
        {
            throw new ValidationException(BranchConsts.DirectorField,
                "Giám đốc chi nhánh phải là nhân viên đang hoạt động.");
        }

        if (user.Id != currentDirectorId)
        {
            var candidateIds = await GetDirectorCandidateIdsAsync(await GetEditorAccessAsync());
            if (candidateIds != null && !candidateIds.Contains(user.Id))
            {
                throw new ValidationException(BranchConsts.DirectorField,
                    "Chỉ được chọn nhân viên thuộc chi nhánh bạn quản lý.");
            }
        }

        return user;
    }

    /// <summary>Phân công chi nhánh của user hiện tại; null = không có user (job nền / test) → xem như quản trị hệ thống.</summary>
    private async Task<UserBranchAccess?> GetEditorAccessAsync()
    {
        return CurrentUser.Id.HasValue ? await _branchAccessProvider.GetAsync(CurrentUser.Id.Value) : null;
    }

    /// <summary>
    /// Chi nhánh user được quản lý: null = mọi chi nhánh (admin / có phân công "Tất cả chi nhánh");
    /// còn lại chỉ các chi nhánh được phân công (kể cả chi nhánh đang ngừng hoạt động).
    /// </summary>
    private static HashSet<Guid>? GetManageableBranchIds(UserBranchAccess? editor)
    {
        if (editor == null || editor.CanViewAllBranches)
        {
            return null;
        }

        return editor.Assignments
            .Where(a => a.BranchId.HasValue)
            .Select(a => a.BranchId!.Value)
            .ToHashSet();
    }

    private static void EnsureCanManage(UserBranchAccess? editor, Guid branchId)
    {
        var manageableIds = GetManageableBranchIds(editor);
        if (manageableIds != null && !manageableIds.Contains(branchId))
        {
            throw new AbpAuthorizationException("Bạn không có quyền với chi nhánh này.");
        }
    }

    /// <summary>Thêm / xoá chi nhánh là việc cấp hệ thống: chỉ admin hoặc user có phân công "Tất cả chi nhánh".</summary>
    private static void EnsureCanManageAll(UserBranchAccess? editor, string message)
    {
        if (GetManageableBranchIds(editor) != null)
        {
            throw new AbpAuthorizationException(message);
        }
    }

    /// <summary>
    /// Nhân viên được chọn làm giám đốc: null = mọi nhân viên; user chỉ quản lý chi nhánh cụ thể thì chỉ thấy
    /// nhân viên có phân công tại chi nhánh đó và không có dòng "Tất cả chi nhánh" (giống màn Nhân viên).
    /// </summary>
    private async Task<HashSet<Guid>?> GetDirectorCandidateIdsAsync(UserBranchAccess? editor)
    {
        var manageableIds = GetManageableBranchIds(editor);
        if (manageableIds == null)
        {
            return null;
        }

        var assignments = await _assignmentRepository.GetListAsync(a =>
            a.BranchId == null || manageableIds.Contains(a.BranchId.Value));
        var allBranchUserIds = assignments.Where(a => a.BranchId == null).Select(a => a.UserId).ToHashSet();

        return assignments
            .Where(a => a.BranchId.HasValue && !allBranchUserIds.Contains(a.UserId))
            .Select(a => a.UserId)
            .ToHashSet();
    }

    private async Task AssignDirectorAsync(Branch branch, CreateUpdateBranchDto input, IdentityUser? existingDirector)
    {
        var director = existingDirector;
        if (director == null)
        {
            var accountFactory = LazyServiceProvider.LazyGetRequiredService<EmployeeAccountFactory>();
            var newDirector = input.NewDirector!;
            var (user, password) = await accountFactory.CreateAsync(newDirector);
            director = user;

            // Chỉ gửi email khi chi nhánh + tài khoản đã lưu thành công.
            CurrentUnitOfWork!.OnCompleted(() => accountFactory.SendWelcomeEmailAsync(newDirector, password));
        }

        await _assignmentManager.AssignBranchDirectorAsync(branch, director);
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
        branch.Address = input.Address.Trim();
        branch.Province = NullIfEmpty(input.Province);
        branch.Phone = NullIfEmpty(input.Phone);
        branch.Email = NullIfEmpty(input.Email);
        branch.TaxCode = NullIfEmpty(input.TaxCode);
        branch.Description = NullIfEmpty(input.Description);
        branch.IsActive = input.IsActive;
        branch.SortOrder = input.SortOrder;
    }

    /// <summary>Thứ tự kế tiếp = lớn nhất trong các chi nhánh (kể cả đã xoá, để thứ tự không bị trùng khi khôi phục) + 1.</summary>
    private async Task<int> GetNextSortOrderAsync()
    {
        using (DataFilter.Disable<ISoftDelete>())
        {
            var query = await _branchRepository.GetQueryableAsync();
            var max = await AsyncExecuter.MaxAsync(query.Select(b => (int?)b.SortOrder));
            return (max ?? 0) + 1;
        }
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<List<BranchDto>> MapToDtosAsync(List<Branch> branches, UserBranchAccess? editor)
    {
        var dtos = ObjectMapper.Map<List<Branch>, List<BranchDto>>(branches);
        if (branches.Count == 0)
        {
            return dtos;
        }

        var directorIds = branches.Where(b => b.DirectorUserId.HasValue)
            .Select(b => b.DirectorUserId!.Value)
            .Distinct()
            .ToList();
        var directors = directorIds.Count == 0
            ? new List<IdentityUser>()
            : await _userRepository.GetListAsync(u => directorIds.Contains(u.Id));
        var people = await BuildPeopleAsync(directors, editor);

        var counts = await CountEmployeesAsync(branches.Select(b => b.Id).ToList());

        foreach (var dto in dtos)
        {
            dto.Director = dto.DirectorUserId.HasValue ? people.GetValueOrDefault(dto.DirectorUserId.Value) : null;
            dto.EmployeeCount = counts.GetValueOrDefault(dto.Id);
        }

        return dtos;
    }

    /// <summary>Số nhân viên (chưa xoá) có phân công cụ thể tại từng chi nhánh.</summary>
    private async Task<Dictionary<Guid, int>> CountEmployeesAsync(List<Guid> branchIds)
    {
        var assignments = await _assignmentRepository.GetQueryableAsync();
        var users = await _userRepository.GetQueryableAsync();

        var rows = await AsyncExecuter.ToListAsync(
            from a in assignments
            join u in users on a.UserId equals u.Id
            where a.BranchId != null && branchIds.Contains(a.BranchId.Value)
            group a by a.BranchId!.Value
            into g
            select new { BranchId = g.Key, Count = g.Select(x => x.UserId).Distinct().Count() });

        return rows.ToDictionary(r => r.BranchId, r => r.Count);
    }

    private async Task<HashSet<Guid>> GetExistingUserIdsAsync(IEnumerable<Guid> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var query = await _userRepository.GetQueryableAsync();
        return (await AsyncExecuter.ToListAsync(query.Where(u => ids.Contains(u.Id)).Select(u => u.Id))).ToHashSet();
    }

    /// <summary>
    /// Thông tin nhân viên kèm phân công hiện tại (chi nhánh, phòng ban, chức vụ), theo Id.
    /// User chỉ quản lý chi nhánh cụ thể không thấy phân công tại chi nhánh khác.
    /// </summary>
    private async Task<Dictionary<Guid, BranchDirectorDto>> BuildPeopleAsync(List<IdentityUser> users, UserBranchAccess? editor)
    {
        if (users.Count == 0)
        {
            return new Dictionary<Guid, BranchDirectorDto>();
        }

        var userIds = users.Select(u => u.Id).ToList();
        var assignments = await _assignmentRepository.GetListAsync(a => userIds.Contains(a.UserId));
        var branches = (await _branchRepository.GetListAsync()).ToDictionary(b => b.Id);
        var manageableIds = GetManageableBranchIds(editor);

        var departmentIds = assignments.Where(a => a.DepartmentId.HasValue)
            .Select(a => a.DepartmentId!.Value)
            .Distinct()
            .ToList();
        Dictionary<Guid, string> departmentNames;
        using (_branchFilter.Disable())
        {
            departmentNames = departmentIds.Count == 0
                ? new Dictionary<Guid, string>()
                : (await _departmentRepository.GetListAsync(d => departmentIds.Contains(d.Id)))
                .ToDictionary(d => d.Id, d => d.Name);
        }

        var assignmentsByUser = assignments
            // Bỏ phân công tại chi nhánh đã xoá.
            .Where(a => a.BranchId == null || branches.ContainsKey(a.BranchId.Value))
            .Where(a => manageableIds == null || a.BranchId == null || manageableIds.Contains(a.BranchId.Value))
            .GroupBy(a => a.UserId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return users.ToDictionary(u => u.Id, u =>
        {
            var rows = assignmentsByUser.GetValueOrDefault(u.Id) ?? new List<UserBranchAssignment>();
            var fullName = $"{u.Surname} {u.Name}".Trim();
            return new BranchDirectorDto
            {
                Id = u.Id,
                FullName = string.IsNullOrEmpty(fullName) ? u.UserName : fullName,
                UserName = u.UserName,
                Email = u.Email,
                Phone = u.PhoneNumber,
                IsActive = u.IsActive,
                IsAllBranches = rows.Any(a => a.BranchId == null),
                Assignments = rows
                    .OrderBy(a => a.BranchId.HasValue)
                    .ThenBy(a => a.BranchId.HasValue ? branches[a.BranchId.Value].SortOrder : 0)
                    .ThenBy(a => a.BranchId.HasValue ? branches[a.BranchId.Value].Name : string.Empty)
                    .Select(a => new BranchDirectorAssignmentDto
                    {
                        BranchId = a.BranchId,
                        BranchName = a.BranchId.HasValue
                            ? branches[a.BranchId.Value].Name
                            : BranchConsts.AllBranchesDisplayName,
                        DepartmentName = a.DepartmentId.HasValue
                            ? departmentNames.GetValueOrDefault(a.DepartmentId.Value)
                            : null,
                        Position = a.Position
                    })
                    .ToList()
            };
        });
    }
}
