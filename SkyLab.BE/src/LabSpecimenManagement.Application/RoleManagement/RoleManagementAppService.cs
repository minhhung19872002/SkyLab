using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Employees;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using IdentityRole = Volo.Abp.Identity.IdentityRole;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace LabSpecimenManagement.RoleManagement;

/// <summary>
/// Quản lý nhóm quyền. Nhóm quyền tách theo chi nhánh (xem <see cref="BranchRoleNames"/>):
/// <list type="bullet">
/// <item>Đang chọn 1 chi nhánh → chỉ thấy và thao tác nhóm của chi nhánh đó.</item>
/// <item>Đang chọn "Tất cả chi nhánh" → chỉ xem nhóm của mọi chi nhánh, không tạo/sửa/xoá.</item>
/// <item>Nhóm hệ thống (admin) → chỉ quản trị hệ thống thấy và thao tác.</item>
/// </list>
/// </summary>
[RemoteService(IsEnabled = false)]
[Authorize(LabSpecimenManagementPermissions.RoleManagement.Default)]
public class RoleManagementAppService : ApplicationService, IRoleManagementAppService
{
    private const string NameField = "name";
    private const string NoAccessMessage = "Bạn không có quyền với nhóm quyền này.";

    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IdentityRoleManager _roleManager;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IPermissionManager _permissionManager;
    private readonly EmployeeBranchDirectoryFactory _directoryFactory;
    private readonly UserBranchAssignmentManager _assignmentManager;
    private readonly IUserBranchAccessProvider _accessProvider;
    private readonly ICurrentBranch _currentBranch;

    // Use shared permission group configs (single source of truth)
    private static List<PermissionGroupConfig> PermissionGroupConfigs => Shared.PermissionGroupConfigs.All;

    public RoleManagementAppService(
        IIdentityRoleRepository roleRepository,
        IdentityRoleManager roleManager,
        IIdentityUserRepository userRepository,
        IPermissionManager permissionManager,
        EmployeeBranchDirectoryFactory directoryFactory,
        UserBranchAssignmentManager assignmentManager,
        IUserBranchAccessProvider accessProvider,
        ICurrentBranch currentBranch)
    {
        _roleRepository = roleRepository;
        _roleManager = roleManager;
        _userRepository = userRepository;
        _permissionManager = permissionManager;
        _directoryFactory = directoryFactory;
        _assignmentManager = assignmentManager;
        _accessProvider = accessProvider;
        _currentBranch = currentBranch;
    }

    #region Role CRUD

    public async Task<PagedResultDto<RoleDto>> GetListAsync(GetRolesInput input)
    {
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor);

        var roles = (await _roleRepository.GetListAsync())
            .Where(r => CanView(r, directory, scope))
            // Bug #55: loại admin trước khi đếm/phân trang để totalCount và số dòng khớp nhau.
            .Where(r => !string.Equals(r.Name, "admin", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Filter by search text (tên hiển thị)
        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var filter = input.Filter.Trim();
            roles = roles
                .Where(r => BranchRoleNames.ToDisplayName(r.Name).Contains(filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Sort (default: Id DESC - sequential GUID represents creation order)
        roles = input.Sorting?.Trim().ToLowerInvariant() switch
        {
            "name" => roles.OrderBy(r => BranchRoleNames.ToDisplayName(r.Name)).ThenBy(r => GetBranchName(r, directory)).ToList(),
            "name desc" => roles.OrderByDescending(r => BranchRoleNames.ToDisplayName(r.Name)).ThenBy(r => GetBranchName(r, directory)).ToList(),
            _ => roles.OrderByDescending(r => r.Id).ToList()
        };

        var totalCount = roles.Count;
        var pagedRoles = roles
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        // Số nhân viên của mỗi nhóm quyền trong phạm vi đang chọn
        var scopedRoleIds = (await _userRepository.GetListAsync())
            .Where(u => directory.IsVisibleInScope(u.Id, scope))
            .Select(u => directory.GetScopedRoleIds(u.Id, scope))
            .ToList();

        var roleDtos = pagedRoles
            .Select(role => Fill(new RoleDto(), role, directory, scopedRoleIds.Count(ids => ids.Contains(role.Id))))
            .ToList();

        return new PagedResultDto<RoleDto>(totalCount, roleDtos);
    }

    public async Task<RoleDetailDto> GetAsync(Guid id)
    {
        var (role, directory, scope) = await GetViewableAsync(id);

        // Nhân viên thuộc nhóm quyền trong phạm vi đang chọn
        var roleUsers = await GetRoleUsersInScopeAsync(role, directory, scope);
        var permissionGroups = await GetRolePermissionsInternalAsync(role.Name);

        var dto = Fill(new RoleDetailDto(), role, directory, roleUsers.Count);
        dto.Users = roleUsers;
        dto.PermissionGroups = permissionGroups;
        return dto;
    }

    /// <summary>Tạo nhóm quyền cho chi nhánh đang chọn (bắt buộc chọn 1 chi nhánh cụ thể).</summary>
    [Authorize(LabSpecimenManagementPermissions.RoleManagement.Create)]
    public async Task<RoleDto> CreateAsync(CreateRoleInput input)
    {
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor);
        if (scope.IsAll || !scope.BranchId.HasValue)
        {
            throw new ValidationException(BranchConsts.SelectBranchErrorField,
                "Vui lòng chọn 1 chi nhánh cụ thể để tạo nhóm quyền.");
        }

        var branchId = scope.BranchId.Value;
        if (!directory.Branches.ContainsKey(branchId) || !UserBranchAssignmentManager.CanManage(directory.Editor, branchId))
        {
            throw new AbpAuthorizationException("Bạn không có quyền với chi nhánh này.");
        }

        var displayName = NormalizeDisplayName(input.Name);
        var name = BranchRoleNames.Compose(displayName, branchId);
        await EnsureNameAvailableAsync(name, displayName, null);

        var role = new IdentityRole(GuidGenerator.Create(), name, CurrentTenant.Id)
        {
            IsDefault = input.IsDefault,
            IsPublic = input.IsPublic
        };

        (await _roleManager.CreateAsync(role)).CheckErrors();

        return Fill(new RoleDto(), role, directory, 0);
    }

    [Authorize(LabSpecimenManagementPermissions.RoleManagement.Edit)]
    public async Task<RoleDto> UpdateAsync(Guid id, UpdateRoleInput input)
    {
        var (role, directory, scope) = await GetManageableAsync(id);

        if (role.IsStatic)
        {
            throw new UserFriendlyException("Không thể chỉnh sửa nhóm quyền hệ thống");
        }

        // Check concurrency
        if (!string.IsNullOrEmpty(input.ConcurrencyStamp) && role.ConcurrencyStamp != input.ConcurrencyStamp)
        {
            throw new UserFriendlyException("Dữ liệu đã bị thay đổi bởi người khác, vui lòng tải lại trang");
        }

        var ownerBranchId = BranchRoleNames.GetBranchId(role.Name);
        if (ownerBranchId == null)
        {
            // Nhóm hệ thống chỉ có admin (static) → không tới được đây.
            throw new UserFriendlyException("Không thể chỉnh sửa nhóm quyền hệ thống");
        }

        var displayName = NormalizeDisplayName(input.Name);
        var name = BranchRoleNames.Compose(displayName, ownerBranchId.Value);
        var renamed = !string.Equals(role.Name, name, StringComparison.Ordinal);
        if (renamed)
        {
            await EnsureNameAvailableAsync(name, displayName, role.Id);
            // ABP tự đổi ProviderKey của quyền đã cấp theo tên mới.
            (await _roleManager.SetRoleNameAsync(role, name)).CheckErrors();
        }

        role.IsDefault = input.IsDefault;
        role.IsPublic = input.IsPublic;
        (await _roleManager.UpdateAsync(role)).CheckErrors();

        if (renamed)
        {
            // Cache phân công lưu tên nhóm quyền → xoá (sau khi lưu xong, tránh request khác nạp lại tên cũ)
            // để kiểm tra quyền theo tên mới ngay.
            var userIds = GetUsersHavingRole(directory, role.Id).ToList();
            async Task ClearCacheAsync()
            {
                foreach (var userId in userIds)
                {
                    await _accessProvider.ClearUserCacheAsync(userId);
                }
            }

            if (UnitOfWorkManager.Current != null)
            {
                UnitOfWorkManager.Current.OnCompleted(ClearCacheAsync);
            }
            else
            {
                await ClearCacheAsync();
            }
        }

        var userCount = (await _userRepository.GetListAsync())
            .Count(u => directory.IsVisibleInScope(u.Id, scope) && directory.GetScopedRoleIds(u.Id, scope).Contains(role.Id));

        return Fill(new RoleDto(), role, directory, userCount);
    }

    [Authorize(LabSpecimenManagementPermissions.RoleManagement.Delete)]
    public async Task DeleteAsync(Guid id)
    {
        var (role, directory, _) = await GetManageableAsync(id);

        if (role.IsStatic)
        {
            throw new UserFriendlyException("Không thể xóa nhóm quyền hệ thống");
        }

        // Còn nhân viên dùng (kể cả nhân viên mà người xoá không thấy) → không xoá.
        if (GetUsersHavingRole(directory, role.Id).Any() || await _userRepository.GetCountAsync(roleId: role.Id) > 0)
        {
            throw new UserFriendlyException("Không thể xóa nhóm quyền vì còn người dùng đang sử dụng");
        }

        (await _roleManager.DeleteAsync(role)).CheckErrors();
    }

    #endregion

    #region Permissions

    public Task<List<PermissionGroupDto>> GetAllPermissionsAsync()
    {
        var result = PermissionGroupConfigs.Select(config => new PermissionGroupDto
        {
            Name = config.Name,
            DisplayName = config.DisplayName,
            Permissions = config.Permissions.Select(p => new PermissionDto
            {
                Name = p.PermissionName,
                DisplayName = p.DisplayName,
                IsGranted = false
            }).ToList()
        }).ToList();

        return Task.FromResult(result);
    }

    public async Task<List<PermissionGroupDto>> GetRolePermissionsAsync(Guid id)
    {
        var (role, _, _) = await GetViewableAsync(id);
        return await GetRolePermissionsInternalAsync(role.Name);
    }

    [Authorize(LabSpecimenManagementPermissions.RoleManagement.ManagePermissions)]
    public async Task UpdateRolePermissionsAsync(Guid id, UpdateRolePermissionsInput input)
    {
        var (role, _, _) = await GetManageableAsync(id);

        // Get all permissions from config
        var allPermissions = PermissionGroupConfigs
            .SelectMany(g => g.Permissions.Select(p => p.PermissionName))
            .Distinct()
            .ToList();

        var granted = (input.Permissions ?? new List<string>()).ToHashSet();
        foreach (var permissionName in allPermissions)
        {
            await _permissionManager.SetForRoleAsync(role.Name, permissionName, granted.Contains(permissionName));
        }
    }

    private async Task<List<PermissionGroupDto>> GetRolePermissionsInternalAsync(string roleName)
    {
        var result = new List<PermissionGroupDto>();

        foreach (var config in PermissionGroupConfigs)
        {
            var group = new PermissionGroupDto
            {
                Name = config.Name,
                DisplayName = config.DisplayName,
                Permissions = new List<PermissionDto>()
            };

            foreach (var (permissionName, displayName) in config.Permissions)
            {
                var isGranted = await _permissionManager.GetForRoleAsync(roleName, permissionName);
                group.Permissions.Add(new PermissionDto
                {
                    Name = permissionName,
                    DisplayName = displayName,
                    IsGranted = isGranted.IsGranted
                });
            }

            result.Add(group);
        }

        return result;
    }

    #endregion

    #region Users

    /// <summary>Nhân viên thuộc nhóm quyền trong phạm vi đang chọn.</summary>
    public async Task<List<RoleUserDto>> GetRoleUsersAsync(Guid roleId)
    {
        var (role, directory, scope) = await GetViewableAsync(roleId);
        return await GetRoleUsersInScopeAsync(role, directory, scope);
    }

    /// <summary>Gán nhóm quyền cho nhân viên tại chi nhánh đang chọn.</summary>
    [Authorize(LabSpecimenManagementPermissions.RoleManagement.ManageUsers)]
    public async Task AddUserToRoleAsync(Guid roleId, Guid userId)
    {
        var (role, directory, _) = await GetManageableAsync(roleId);
        var user = await _userRepository.GetAsync(userId);
        EnsureCanAccess(directory, userId);

        await _assignmentManager.AddRoleAsync(user, role, _currentBranch, directory.Editor);
    }

    /// <summary>Bỏ nhóm quyền của nhân viên tại chi nhánh đang chọn.</summary>
    [Authorize(LabSpecimenManagementPermissions.RoleManagement.ManageUsers)]
    public async Task RemoveUserFromRoleAsync(Guid roleId, Guid userId)
    {
        var (role, directory, _) = await GetManageableAsync(roleId);
        var user = await _userRepository.GetAsync(userId);
        EnsureCanAccess(directory, userId);

        await _assignmentManager.RemoveRoleAsync(user, role, _currentBranch, directory.Editor);
    }

    /// <summary>Nhân viên (đang hoạt động) trong chi nhánh của nhóm quyền chưa thuộc nhóm quyền.</summary>
    public async Task<List<RoleUserDto>> GetAvailableUsersAsync(Guid roleId, string? filter)
    {
        var (role, directory, scope) = await GetViewableAsync(roleId);

        // Nhóm của chi nhánh chỉ gán được cho nhân viên tại chính chi nhánh đó.
        var ownerBranchId = BranchRoleNames.GetBranchId(role.Name);
        if (ownerBranchId.HasValue)
        {
            scope = new EmployeeScope(false, ownerBranchId);
        }

        var users = (await _userRepository.GetListAsync())
            .Where(u => u.IsActive)
            .Where(u => directory.GetAssignments(u.Id).Count > 0 && directory.IsVisibleInScope(u.Id, scope))
            .Where(u => !directory.GetScopedRoleIds(u.Id, scope).Contains(role.Id));

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var filterLower = filter.ToLowerInvariant();
            users = users.Where(u =>
                (u.UserName?.ToLowerInvariant().Contains(filterLower) ?? false) ||
                $"{u.Surname} {u.Name}".Trim().ToLowerInvariant().Contains(filterLower) ||
                (u.Email?.ToLowerInvariant().Contains(filterLower) ?? false));
        }

        return users
            .Select(u => ToRoleUserDto(u, directory, scope))
            .OrderBy(u => u.UserName)
            .Take(50)
            .ToList();
    }

    private async Task<List<RoleUserDto>> GetRoleUsersInScopeAsync(IdentityRole role, EmployeeBranchDirectory directory, EmployeeScope scope)
    {
        return (await _userRepository.GetListAsync())
            .Where(u => directory.IsVisibleInScope(u.Id, scope))
            .Where(u => directory.GetScopedRoleIds(u.Id, scope).Contains(role.Id))
            .Select(u => ToRoleUserDto(u, directory, scope))
            .OrderBy(u => u.UserName)
            .ToList();
    }

    private static RoleUserDto ToRoleUserDto(IdentityUser user, EmployeeBranchDirectory directory, EmployeeScope scope)
    {
        var scoped = directory.FindScoped(user.Id, scope);
        var departmentId = scoped != null ? scoped.DepartmentId : user.GetProperty<Guid?>("DepartmentId");

        return new RoleUserDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = $"{user.Surname} {user.Name}".Trim(),
            Email = user.Email,
            DepartmentId = departmentId,
            DepartmentName = directory.GetDepartmentName(departmentId),
            Position = scoped != null ? scoped.Position : user.GetProperty<string?>("Position"),
            IsActive = user.IsActive
        };
    }

    private static void EnsureCanAccess(EmployeeBranchDirectory directory, Guid userId)
    {
        if (!directory.CanAccessUser(userId))
        {
            throw new EntityNotFoundException("Nhân viên", userId);
        }
    }

    #endregion

    #region Branch scope

    /// <summary>
    /// Xem được nhóm quyền trong phạm vi đang chọn không.
    /// Nhóm hệ thống: chỉ quản trị hệ thống. Nhóm của chi nhánh đã xoá: không ai thấy.
    /// </summary>
    private static bool CanView(IdentityRole role, EmployeeBranchDirectory directory, EmployeeScope scope)
    {
        var editor = directory.Editor;
        var owner = BranchRoleNames.GetBranchId(role.Name);
        if (owner == null)
        {
            return editor.IsSystemAdmin;
        }

        if (!directory.Branches.ContainsKey(owner.Value))
        {
            return false;
        }

        var canAccessOwner = editor.CanViewAllBranches || editor.CanAccess(owner.Value);
        return canAccessOwner && (scope.IsAll || scope.BranchId == owner);
    }

    private async Task<(IdentityRole Role, EmployeeBranchDirectory Directory, EmployeeScope Scope)> GetViewableAsync(Guid id)
    {
        var role = await _roleRepository.GetAsync(id);
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor);

        if (!CanView(role, directory, scope))
        {
            throw new AbpAuthorizationException(NoAccessMessage);
        }

        return (role, directory, scope);
    }

    /// <summary>
    /// Sửa/xoá/phân quyền/gán nhân viên: nhóm của chi nhánh chỉ thao tác khi đang chọn đúng chi nhánh đó
    /// ("Tất cả chi nhánh" chỉ được xem); nhóm hệ thống chỉ quản trị hệ thống.
    /// </summary>
    private async Task<(IdentityRole Role, EmployeeBranchDirectory Directory, EmployeeScope Scope)> GetManageableAsync(Guid id)
    {
        var (role, directory, scope) = await GetViewableAsync(id);

        var owner = BranchRoleNames.GetBranchId(role.Name);
        if (owner == null)
        {
            return (role, directory, scope);
        }

        if (scope.IsAll)
        {
            throw new ValidationException(BranchConsts.SelectBranchErrorField,
                "Vui lòng chọn chi nhánh của nhóm quyền để chỉnh sửa.");
        }

        if (!UserBranchAssignmentManager.CanManage(directory.Editor, owner))
        {
            throw new AbpAuthorizationException(NoAccessMessage);
        }

        return (role, directory, scope);
    }

    /// <summary>Tên hiển thị hợp lệ: không rỗng, ≤ 200 ký tự, không trùng tên nhóm hệ thống, không mang hậu tố chi nhánh.</summary>
    private static string NormalizeDisplayName(string? name)
    {
        var displayName = (name ?? string.Empty).Trim();
        if (displayName.Length == 0)
        {
            throw new ValidationException(NameField, "Tên nhóm quyền là bắt buộc");
        }

        if (displayName.Length > BranchRoleNames.MaxDisplayNameLength)
        {
            throw new ValidationException(NameField,
                $"Tên nhóm quyền phải từ 1-{BranchRoleNames.MaxDisplayNameLength} ký tự");
        }

        if (UserBranchAssignmentManager.IsAdminRole(displayName))
        {
            throw new ValidationException(NameField, $"Tên \"{displayName}\" dành cho nhóm quyền hệ thống.");
        }

        if (!BranchRoleNames.IsSystem(displayName))
        {
            throw new ValidationException(NameField, "Tên nhóm quyền không hợp lệ.");
        }

        return displayName;
    }

    /// <summary>Tên hiển thị duy nhất trong chi nhánh (không phân biệt hoa thường).</summary>
    private async Task EnsureNameAvailableAsync(string name, string displayName, Guid? exceptRoleId)
    {
        var existing = await _roleManager.FindByNameAsync(name);
        if (existing != null && existing.Id != exceptRoleId)
        {
            throw new UserFriendlyException($"Nhóm quyền '{displayName}' đã tồn tại trong chi nhánh này");
        }
    }

    private static IEnumerable<Guid> GetUsersHavingRole(EmployeeBranchDirectory directory, Guid roleId) =>
        directory.AssignmentsByUser
            .Where(kv => kv.Value.Any(a => a.Roles.Any(r => r.RoleId == roleId)))
            .Select(kv => kv.Key);

    private static string? GetBranchName(IdentityRole role, EmployeeBranchDirectory directory)
    {
        var owner = BranchRoleNames.GetBranchId(role.Name);
        return owner.HasValue && directory.Branches.TryGetValue(owner.Value, out var branch) ? branch.Name : null;
    }

    private static T Fill<T>(T dto, IdentityRole role, EmployeeBranchDirectory directory, int userCount) where T : RoleDto
    {
        var displayName = BranchRoleNames.ToDisplayName(role.Name);
        dto.Id = role.Id;
        dto.Name = displayName;
        dto.NormalizedName = displayName.ToUpperInvariant();
        dto.UserCount = userCount;
        dto.IsStatic = role.IsStatic;
        dto.IsDefault = role.IsDefault;
        dto.IsPublic = role.IsPublic;
        dto.ConcurrencyStamp = role.ConcurrencyStamp;
        dto.BranchId = BranchRoleNames.GetBranchId(role.Name);
        dto.BranchName = GetBranchName(role, directory);
        return dto;
    }

    #endregion
}
