using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Employees;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.Shared;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;

namespace LabSpecimenManagement.RoleManagement;

[RemoteService(IsEnabled = false)]
[Authorize(LabSpecimenManagementPermissions.RoleManagement.Default)]
public class RoleManagementAppService : ApplicationService, IRoleManagementAppService
{
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IdentityRoleManager _roleManager;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IPermissionManager _permissionManager;
    private readonly IPermissionDefinitionManager _permissionDefinitionManager;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly EmployeeBranchDirectoryFactory _directoryFactory;
    private readonly UserBranchAssignmentManager _assignmentManager;
    private readonly ICurrentBranch _currentBranch;

    // Use shared permission group configs (single source of truth)
    private static List<PermissionGroupConfig> PermissionGroupConfigs => Shared.PermissionGroupConfigs.All;

    public RoleManagementAppService(
        IIdentityRoleRepository roleRepository,
        IdentityRoleManager roleManager,
        IIdentityUserRepository userRepository,
        IdentityUserManager userManager,
        IPermissionManager permissionManager,
        IPermissionDefinitionManager permissionDefinitionManager,
        IRepository<Department, Guid> departmentRepository,
        EmployeeBranchDirectoryFactory directoryFactory,
        UserBranchAssignmentManager assignmentManager,
        ICurrentBranch currentBranch)
    {
        _roleRepository = roleRepository;
        _roleManager = roleManager;
        _userRepository = userRepository;
        _userManager = userManager;
        _permissionManager = permissionManager;
        _permissionDefinitionManager = permissionDefinitionManager;
        _departmentRepository = departmentRepository;
        _directoryFactory = directoryFactory;
        _assignmentManager = assignmentManager;
        _currentBranch = currentBranch;
    }

    #region Role CRUD

    public async Task<PagedResultDto<RoleDto>> GetListAsync(GetRolesInput input)
    {
        var roles = await _roleRepository.GetListAsync();
        var allUsers = await _userRepository.GetListAsync();

        // Filter by search text
        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var filter = input.Filter.ToLowerInvariant();
            roles = roles.Where(r => r.Name.ToLowerInvariant().Contains(filter)).ToList();
        }

        // Sort (default: Id DESC - sequential GUID represents creation order)
        roles = input.Sorting?.ToLowerInvariant() switch
        {
            "name" => roles.OrderBy(r => r.Name).ToList(),
            "name desc" => roles.OrderByDescending(r => r.Name).ToList(),
            _ => roles.OrderByDescending(r => r.Id).ToList()
        };

        var totalCount = roles.Count;

        // Pagination
        var pagedRoles = roles
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        // Số nhân viên của mỗi nhóm quyền trong chi nhánh đang chọn
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor);
        var scopedRoles = allUsers
            .Where(u => directory.IsVisibleInScope(u.Id, scope))
            .Select(u => directory.GetScopedRoleNames(u.Id, scope))
            .ToList();

        var roleDtos = new List<RoleDto>();
        foreach (var role in pagedRoles)
        {
            var userCount = scopedRoles.Count(names => names.Contains(role.Name, StringComparer.OrdinalIgnoreCase));

            roleDtos.Add(new RoleDto
            {
                Id = role.Id,
                Name = role.Name,
                NormalizedName = role.NormalizedName,
                UserCount = userCount,
                IsStatic = role.IsStatic,
                IsDefault = role.IsDefault,
                IsPublic = role.IsPublic,
                ConcurrencyStamp = role.ConcurrencyStamp
            });
        }

        return new PagedResultDto<RoleDto>(totalCount, roleDtos);
    }

    public async Task<RoleDetailDto> GetAsync(Guid id)
    {
        var role = await _roleRepository.GetAsync(id);

        // Nhân viên thuộc nhóm quyền trong chi nhánh đang chọn
        var roleUsers = await GetRoleUsersInScopeAsync(role.Name, await _directoryFactory.CreateAsync());

        // Get permissions for this role
        var permissionGroups = await GetRolePermissionsInternalAsync(role.Name);

        return new RoleDetailDto
        {
            Id = role.Id,
            Name = role.Name,
            NormalizedName = role.NormalizedName,
            UserCount = roleUsers.Count,
            IsStatic = role.IsStatic,
            IsDefault = role.IsDefault,
            IsPublic = role.IsPublic,
            ConcurrencyStamp = role.ConcurrencyStamp,
            Users = roleUsers,
            PermissionGroups = permissionGroups
        };
    }

    [Authorize(LabSpecimenManagementPermissions.RoleManagement.Create)]
    public async Task<RoleDto> CreateAsync(CreateRoleInput input)
    {
        // Check if role name already exists
        var existingRole = await _roleRepository.FindByNormalizedNameAsync(input.Name.ToUpperInvariant());
        if (existingRole != null)
        {
            throw new UserFriendlyException($"Nhóm quyền '{input.Name}' đã tồn tại");
        }

        var role = new IdentityRole(GuidGenerator.Create(), input.Name)
        {
            IsDefault = input.IsDefault,
            IsPublic = input.IsPublic
        };

        await _roleManager.CreateAsync(role);

        return new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
            NormalizedName = role.NormalizedName,
            UserCount = 0,
            IsStatic = role.IsStatic,
            IsDefault = role.IsDefault,
            IsPublic = role.IsPublic,
            ConcurrencyStamp = role.ConcurrencyStamp
        };
    }

    [Authorize(LabSpecimenManagementPermissions.RoleManagement.Edit)]
    public async Task<RoleDto> UpdateAsync(Guid id, UpdateRoleInput input)
    {
        var role = await _roleRepository.GetAsync(id);
        if (role == null)
        {
            throw new UserFriendlyException("Không tìm thấy nhóm quyền");
        }

        if (role.IsStatic)
        {
            throw new UserFriendlyException("Không thể chỉnh sửa nhóm quyền hệ thống");
        }

        // Check concurrency
        if (!string.IsNullOrEmpty(input.ConcurrencyStamp) && role.ConcurrencyStamp != input.ConcurrencyStamp)
        {
            throw new UserFriendlyException("Dữ liệu đã bị thay đổi bởi người khác, vui lòng tải lại trang");
        }

        // Check if new name already exists (if changed)
        if (!role.Name.Equals(input.Name, StringComparison.OrdinalIgnoreCase))
        {
            var existingRole = await _roleRepository.FindByNormalizedNameAsync(input.Name.ToUpperInvariant());
            if (existingRole != null)
            {
                throw new UserFriendlyException($"Nhóm quyền '{input.Name}' đã tồn tại");
            }
        }

        await _roleManager.SetRoleNameAsync(role, input.Name);
        role.IsDefault = input.IsDefault;
        role.IsPublic = input.IsPublic;

        await _roleManager.UpdateAsync(role);

        // Get user count
        var allUsers = await _userRepository.GetListAsync();
        var userCount = 0;
        foreach (var user in allUsers)
        {
            var userRoles = await _userManager.GetRolesAsync(user);
            if (userRoles.Contains(role.Name))
            {
                userCount++;
            }
        }

        return new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
            NormalizedName = role.NormalizedName,
            UserCount = userCount,
            IsStatic = role.IsStatic,
            IsDefault = role.IsDefault,
            IsPublic = role.IsPublic,
            ConcurrencyStamp = role.ConcurrencyStamp
        };
    }

    [Authorize(LabSpecimenManagementPermissions.RoleManagement.Delete)]
    public async Task DeleteAsync(Guid id)
    {
        var role = await _roleRepository.GetAsync(id);
        if (role == null)
        {
            throw new UserFriendlyException("Không tìm thấy nhóm quyền");
        }

        if (role.IsStatic)
        {
            throw new UserFriendlyException("Không thể xóa nhóm quyền hệ thống");
        }

        // Check if any users are in this role
        var allUsers = await _userRepository.GetListAsync();
        foreach (var user in allUsers)
        {
            var userRoles = await _userManager.GetRolesAsync(user);
            if (userRoles.Contains(role.Name))
            {
                throw new UserFriendlyException($"Không thể xóa nhóm quyền vì còn người dùng đang sử dụng");
            }
        }

        await _roleManager.DeleteAsync(role);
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

    public async Task<List<PermissionGroupDto>> GetRolePermissionsAsync(string roleName)
    {
        return await GetRolePermissionsInternalAsync(roleName);
    }

    [Authorize(LabSpecimenManagementPermissions.RoleManagement.ManagePermissions)]
    public async Task UpdateRolePermissionsAsync(string roleName, UpdateRolePermissionsInput input)
    {
        var role = await _roleRepository.FindByNormalizedNameAsync(roleName.ToUpperInvariant());
        if (role == null)
        {
            throw new UserFriendlyException("Không tìm thấy nhóm quyền");
        }

        // Get all permissions from config
        var allPermissions = PermissionGroupConfigs
            .SelectMany(g => g.Permissions.Select(p => p.PermissionName))
            .Distinct()
            .ToList();

        // Update each permission
        foreach (var permissionName in allPermissions)
        {
            var isGranted = input.Permissions.Contains(permissionName);
            await _permissionManager.SetForRoleAsync(roleName, permissionName, isGranted);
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

    /// <summary>Nhân viên thuộc nhóm quyền trong chi nhánh đang chọn.</summary>
    public async Task<List<RoleUserDto>> GetRoleUsersAsync(Guid roleId)
    {
        var role = await _roleRepository.GetAsync(roleId);
        var directory = await _directoryFactory.CreateAsync();
        return await GetRoleUsersInScopeAsync(role.Name, directory);
    }

    /// <summary>Gán nhóm quyền cho nhân viên tại chi nhánh đang chọn.</summary>
    [Authorize(LabSpecimenManagementPermissions.RoleManagement.ManageUsers)]
    public async Task AddUserToRoleAsync(Guid roleId, Guid userId)
    {
        var role = await _roleRepository.GetAsync(roleId);
        var user = await _userRepository.GetAsync(userId);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, userId);

        await _assignmentManager.AddRoleAsync(user, role.Name, _currentBranch, directory.Editor);
    }

    /// <summary>Bỏ nhóm quyền của nhân viên tại chi nhánh đang chọn.</summary>
    [Authorize(LabSpecimenManagementPermissions.RoleManagement.ManageUsers)]
    public async Task RemoveUserFromRoleAsync(Guid roleId, Guid userId)
    {
        var role = await _roleRepository.GetAsync(roleId);
        var user = await _userRepository.GetAsync(userId);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, userId);

        await _assignmentManager.RemoveRoleAsync(user, role.Name, _currentBranch, directory.Editor);
    }

    /// <summary>Nhân viên (đang hoạt động) trong chi nhánh đang chọn chưa thuộc nhóm quyền.</summary>
    public async Task<List<RoleUserDto>> GetAvailableUsersAsync(Guid roleId, string? filter)
    {
        var role = await _roleRepository.GetAsync(roleId);
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor);

        var users = (await _userRepository.GetListAsync())
            .Where(u => u.IsActive)
            .Where(u => directory.GetAssignments(u.Id).Count > 0 && directory.IsVisibleInScope(u.Id, scope))
            .Where(u => !directory.GetScopedRoleNames(u.Id, scope).Contains(role.Name, StringComparer.OrdinalIgnoreCase));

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

    private async Task<List<RoleUserDto>> GetRoleUsersInScopeAsync(string roleName, EmployeeBranchDirectory directory)
    {
        var scope = _directoryFactory.ResolveScope(directory.Editor);
        return (await _userRepository.GetListAsync())
            .Where(u => directory.IsVisibleInScope(u.Id, scope))
            .Where(u => directory.GetScopedRoleNames(u.Id, scope).Contains(roleName, StringComparer.OrdinalIgnoreCase))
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
            throw new Common.Exceptions.EntityNotFoundException("Nhân viên", userId);
        }
    }

    #endregion
}
