using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Email;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.Shared;
using LabSpecimenManagement.TemporaryAccess;
using RolePermissionGroupDto = LabSpecimenManagement.RoleManagement.PermissionGroupDto;
using RolePermissionDto = LabSpecimenManagement.RoleManagement.PermissionDto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using IdentityUser = Volo.Abp.Identity.IdentityUser;
using EntityNotFoundException = LabSpecimenManagement.Common.Exceptions.EntityNotFoundException;

namespace LabSpecimenManagement.Employees;

[RemoteService(IsEnabled = false)]
[Authorize(LabSpecimenManagementPermissions.Users.Default)]
public class EmployeeAppService : ApplicationService, IEmployeeAppService
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IEmailService _emailService;
    private readonly IPermissionManager _permissionManager;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly IRepository<TemporaryAccessGrant, Guid> _grantRepository;
    private readonly EmployeeBranchDirectoryFactory _directoryFactory;
    private readonly UserBranchAssignmentManager _assignmentManager;
    private readonly ICurrentBranch _currentBranch;
    private readonly IDataFilter<IMultiBranch> _branchFilter;
    private readonly EmployeeAccountFactory _accountFactory;

    public EmployeeAppService(
        IIdentityUserRepository userRepository,
        IdentityUserManager userManager,
        IRepository<Department, Guid> departmentRepository,
        IIdentityRoleRepository roleRepository,
        IEmailService emailService,
        IPermissionManager permissionManager,
        IPermissionGrantRepository permissionGrantRepository,
        IRepository<TemporaryAccessGrant, Guid> grantRepository,
        EmployeeBranchDirectoryFactory directoryFactory,
        UserBranchAssignmentManager assignmentManager,
        ICurrentBranch currentBranch,
        IDataFilter<IMultiBranch> branchFilter,
        EmployeeAccountFactory accountFactory)
    {
        _userRepository = userRepository;
        _userManager = userManager;
        _departmentRepository = departmentRepository;
        _roleRepository = roleRepository;
        _emailService = emailService;
        _permissionManager = permissionManager;
        _permissionGrantRepository = permissionGrantRepository;
        _grantRepository = grantRepository;
        _directoryFactory = directoryFactory;
        _assignmentManager = assignmentManager;
        _currentBranch = currentBranch;
        _branchFilter = branchFilter;
        _accountFactory = accountFactory;
    }

    #region Danh sách / thống kê theo chi nhánh

    public async Task<PagedResultDto<EmployeeDto>> GetListAsync(GetEmployeesInput input)
    {
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor, input.BranchId);

        var usersList = (await GetVisibleUsersAsync(directory, scope, input.Filter, input.IsActive)).ToList();

        // Phòng ban: theo dòng phân công trong phạm vi (xem tất cả: phòng ban ở bất kỳ chi nhánh nào)
        if (input.DepartmentId.HasValue)
        {
            usersList = usersList.Where(u => scope.IsAll
                    ? directory.GetAssignments(u.Id).Any(a => a.DepartmentId == input.DepartmentId)
                      || (directory.GetAssignments(u.Id).Count == 0 && u.GetProperty<Guid?>("DepartmentId") == input.DepartmentId)
                    : directory.FindScoped(u.Id, scope)?.DepartmentId == input.DepartmentId)
                .ToList();
        }

        // Nhóm quyền: nhóm quyền hiệu lực trong phạm vi
        if (!string.IsNullOrEmpty(input.Role))
        {
            usersList = usersList
                .Where(u => directory.GetScopedRoleNames(u.Id, scope).Contains(input.Role, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        var totalCount = usersList.Count;

        var sorting = input.Sorting ?? AppConstants.DefaultEmployeeSorting;
        if (sorting.Contains(SortingFields.CreationTime, StringComparison.OrdinalIgnoreCase))
        {
            usersList = sorting.Contains(AppConstants.SortDescending, StringComparison.OrdinalIgnoreCase)
                ? usersList.OrderByDescending(u => u.CreationTime).ToList()
                : usersList.OrderBy(u => u.CreationTime).ToList();
        }
        else if (sorting.Contains("UserName", StringComparison.OrdinalIgnoreCase))
        {
            usersList = sorting.Contains(AppConstants.SortDescending, StringComparison.OrdinalIgnoreCase)
                ? usersList.OrderByDescending(u => u.UserName).ToList()
                : usersList.OrderBy(u => u.UserName).ToList();
        }

        var dtos = usersList
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(u => MapToDto(u, directory, scope))
            .ToList();

        return new PagedResultDto<EmployeeDto>(totalCount, dtos);
    }

    /// <summary>
    /// View "Theo chi nhánh": mỗi chi nhánh (trong phạm vi) 1 nhóm; nhân viên làm nhiều chi nhánh xuất hiện ở nhiều nhóm.
    /// Nhóm "Toàn hệ thống" (dòng "Tất cả chi nhánh") chỉ quản trị hệ thống thấy.
    /// </summary>
    public async Task<List<EmployeeBranchGroupDto>> GetListByBranchAsync(GetEmployeesByBranchInput input)
    {
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor);
        var users = (await GetVisibleUsersAsync(directory, scope, input.Filter, input.IsActive))
            .OrderBy(u => u.UserName)
            .ToList();

        var groups = new List<EmployeeBranchGroupDto>();

        if (directory.Editor.IsSystemAdmin)
        {
            var systemWide = users.Where(u => directory.HasAllBranchesRow(u.Id)).ToList();
            if (systemWide.Count > 0)
            {
                groups.Add(new EmployeeBranchGroupDto
                {
                    BranchId = null,
                    BranchName = BranchConsts.SystemWideGroupName,
                    IsAllBranches = true,
                    Employees = systemWide.Select(u => MapToMember(u, directory, directory.GetAssignments(u.Id).First(a => a.BranchId == null))).ToList()
                });
            }
        }

        var branches = scope.IsAll
            ? directory.Editor.AccessibleBranches
            : directory.ActiveBranches.Where(b => b.Id == scope.BranchId).ToList();

        foreach (var branch in branches)
        {
            var members = users
                .Select(u => (User: u, Row: directory.GetAssignments(u.Id).FirstOrDefault(a => a.BranchId == branch.Id)))
                .Where(x => x.Row != null)
                .Select(x => MapToMember(x.User, directory, x.Row!))
                .ToList();

            groups.Add(new EmployeeBranchGroupDto
            {
                BranchId = branch.Id,
                BranchCode = branch.Code,
                BranchName = branch.Name,
                IsAllBranches = false,
                Employees = members
            });
        }

        if (scope.IsAll && directory.Editor.CanViewAllBranches)
        {
            var unassigned = users.Where(u => directory.GetAssignments(u.Id).Count == 0).ToList();
            if (unassigned.Count > 0)
            {
                groups.Add(new EmployeeBranchGroupDto
                {
                    BranchId = null,
                    BranchName = BranchConsts.UnassignedGroupName,
                    IsAllBranches = false,
                    Employees = unassigned.Select(u => MapToMember(u, directory, null)).ToList()
                });
            }
        }

        return groups;
    }

    public async Task<EmployeeStatsDto> GetStatsAsync(GetEmployeeStatsInput input)
    {
        var directory = await _directoryFactory.CreateAsync();
        var scope = _directoryFactory.ResolveScope(directory.Editor);
        var users = (await GetVisibleUsersAsync(directory, scope, input.Filter, null)).ToList();

        return new EmployeeStatsDto
        {
            Total = users.Count,
            Active = users.Count(u => u.IsActive),
            Inactive = users.Count(u => !u.IsActive),
            MultiBranch = users.Count(u => directory.IsMultiBranch(u.Id)),
            Temporary = users.Count(u => u.GetProperty<DateTime?>("AccountExpirationDate").HasValue)
        };
    }

    /// <summary>Chi nhánh / phòng ban / nhóm quyền mà người dùng hiện tại được phép gán.</summary>
    public async Task<EmployeeAssignmentOptionsDto> GetAssignmentOptionsAsync()
    {
        var editor = await _directoryFactory.GetEditorAccessAsync();
        var branches = editor.AccessibleBranches;
        var branchIds = branches.Select(b => b.Id).ToList();

        List<Department> departments;
        using (_branchFilter.Disable())
        {
            departments = await _departmentRepository.GetListAsync(d => d.IsActive && d.BranchId != null && branchIds.Contains(d.BranchId.Value));
        }

        // Nhóm của các chi nhánh được phép gán + nhóm hệ thống (admin, chỉ quản trị hệ thống).
        var branchIdSet = branchIds.ToHashSet();
        var roles = (await _roleRepository.GetListAsync())
            .Where(r =>
            {
                var owner = BranchRoleNames.GetBranchId(r.Name);
                return owner.HasValue ? branchIdSet.Contains(owner.Value) : editor.IsSystemAdmin;
            })
            .ToList();

        return new EmployeeAssignmentOptionsDto
        {
            CanAssignAllBranches = editor.CanViewAllBranches,
            Branches = branches.Select(b => new AssignmentBranchOptionDto { Id = b.Id, Code = b.Code, Name = b.Name }).ToList(),
            Departments = departments
                .OrderBy(d => d.SortOrder).ThenBy(d => d.Name)
                .Select(d => new AssignmentDepartmentOptionDto { Id = d.Id, Name = d.Name, BranchId = d.BranchId })
                .ToList(),
            Roles = roles
                .Select(r => new AssignmentRoleOptionDto
                {
                    Id = r.Id,
                    Name = BranchRoleNames.ToDisplayName(r.Name),
                    BranchId = BranchRoleNames.GetBranchId(r.Name)
                })
                .OrderBy(r => r.Name)
                .ToList()
        };
    }

    private async Task<IEnumerable<IdentityUser>> GetVisibleUsersAsync(
        EmployeeBranchDirectory directory, EmployeeScope scope, string? filter, bool? isActive)
    {
        var allUsers = await _userRepository.GetListAsync();

        // Loại tài khoản tự tạo bởi "Lịch trực" (TemporaryAccessGrant với nhân viên bên ngoài)
        var externalUserIds = (await _grantRepository.GetListAsync(g => g.ExternalUserId.HasValue))
            .Select(g => g.ExternalUserId!.Value)
            .ToHashSet();

        var users = allUsers
            .Where(u => !externalUserIds.Contains(u.Id))
            .Where(u => directory.IsVisibleInScope(u.Id, scope));

        if (!string.IsNullOrWhiteSpace(filter))
        {
            users = users.WhereContainsIgnoreCase(
                filter,
                u => u.UserName,
                u => u.Name,
                u => u.Surname,
                u => u.Email,
                u => u.PhoneNumber,
                u => $"{u.Surname} {u.Name}"
            );
        }

        if (isActive.HasValue)
        {
            users = users.Where(u => u.IsActive == isActive.Value);
        }

        return users;
    }

    #endregion

    public async Task<EmployeeDto> GetAsync(Guid id)
    {
        var user = await _userRepository.GetAsync(id);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, id);

        return MapToDto(user, directory, _directoryFactory.ResolveScope(directory.Editor));
    }

    [Authorize(LabSpecimenManagementPermissions.Users.Create)]
    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto input)
    {
        var assignments = BuildAssignmentInputs(input.BranchAssignments);
        if (assignments.Count == 0)
        {
            throw new ValidationException(UserBranchAssignmentManager.FieldName,
                "Vui lòng phân công nhân viên cho ít nhất 1 chi nhánh.");
        }

        var editor = await _directoryFactory.GetEditorAccessAsync();
        var (user, password) = await _accountFactory.CreateAsync(input);

        // Phân công chi nhánh (kiểm tra hợp lệ + đồng bộ nhóm quyền). Lỗi → rollback cả user (cùng UoW).
        await _assignmentManager.ReplaceAsync(user, assignments, editor);
        await CurrentUnitOfWork!.SaveChangesAsync();

        await _accountFactory.SendWelcomeEmailAsync(input, password);

        return await MapToDtoAsync(user);
    }

    [Authorize(LabSpecimenManagementPermissions.Users.Edit)]
    public async Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeDto input)
    {
        var user = await _userRepository.GetAsync(id);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, id);

        if (!string.IsNullOrEmpty(input.FullName))
        {
            var nameParts = input.FullName.Trim().Split(' ', 2);
            user.Surname = nameParts.Length > 1 ? nameParts[0] : string.Empty;
            user.Name = nameParts.Length > 1 ? nameParts[1] : nameParts[0];
        }

        if (!string.IsNullOrEmpty(input.Email))
        {
            await _userManager.SetEmailAsync(user, input.Email);
        }

        if (input.Phone != null)
        {
            user.SetPhoneNumber(input.Phone, false);
        }

        if (input.IsActive.HasValue)
        {
            if (!input.IsActive.Value && user.IsActive)
            {
                await EnsureNotBranchDirectorAsync(user.Id);
            }

            user.SetIsActive(input.IsActive.Value);
        }

        if (input.BranchAssignments == null)
        {
            // Client cũ: chỉ cập nhật thông tin dự phòng (phân công chi nhánh giữ nguyên).
            if (input.DepartmentId.HasValue)
            {
                user.SetProperty("DepartmentId", input.DepartmentId.Value);
            }

            if (input.Position != null)
            {
                user.SetProperty("Position", input.Position);
            }
        }

        // Update account expiration
        if (input.IsTemporaryAccount.HasValue)
        {
            if (input.IsTemporaryAccount.Value)
            {
                // Set expiration date
                if (input.AccountExpirationDate.HasValue)
                {
                    user.SetProperty("AccountExpirationDate", VietnamTime.EndOfDayToServerTime(input.AccountExpirationDate.Value));
                }
                else
                {
                    throw new ValidationException("accountExpirationDate", "Vui lòng chọn ngày hết hạn cho tài khoản tạm thời");
                }
            }
            else
            {
                // Remove expiration (make permanent)
                user.RemoveProperty("AccountExpirationDate");
            }
        }
        else if (input.AccountExpirationDate.HasValue)
        {
            // Update expiration date only
            var expirationDate = VietnamTime.EndOfDayToServerTime(input.AccountExpirationDate.Value);
            if (expirationDate <= DateTime.Now)
            {
                throw new ValidationException("accountExpirationDate", "Ngày hết hạn phải lớn hơn ngày hiện tại");
            }
            user.SetProperty("AccountExpirationDate", expirationDate);
        }

        if (input.BranchAssignments != null)
        {
            await _assignmentManager.ReplaceAsync(user, BuildAssignmentInputs(input.BranchAssignments), directory.Editor);
        }
        else
        {
            (await _userManager.UpdateAsync(user)).CheckErrors();
        }

        // M4: sync denormalized employee fields on active temporary access grants
        var grantsQuery = await _grantRepository.GetQueryableAsync();
        var activeGrants = await AsyncExecuter.ToListAsync(
            grantsQuery.Where(g => g.UserId == id && g.Status == GrantStatus.Active));
        if (activeGrants.Count > 0)
        {
            var fullName = $"{user.Surname} {user.Name}".Trim();
            foreach (var grant in activeGrants)
            {
                grant.EmployeeFullName = fullName;
                grant.EmployeeEmail = user.Email;
            }
            await _grantRepository.UpdateManyAsync(activeGrants, autoSave: true);
        }

        await CurrentUnitOfWork!.SaveChangesAsync();
        return await MapToDtoAsync(user);
    }

    /// <summary>
    /// Xoá nhân viên. Nếu nhân viên còn làm ở chi nhánh người xoá không quản lý
    /// thì chỉ gỡ phân công tại các chi nhánh người xoá quản lý (tài khoản dùng chung được giữ lại).
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.Users.Delete)]
    public async Task DeleteAsync(Guid id)
    {
        var user = await _userRepository.GetAsync(id);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, id);

        if (CurrentUser.Id == id)
        {
            throw new ValidationException("user", "Không thể tự xoá tài khoản của chính mình.");
        }

        await EnsureNotBranchDirectorAsync(id);

        var rows = directory.GetAssignments(id);
        var foreignRows = rows.Where(a => !UserBranchAssignmentManager.CanManage(directory.Editor, a.BranchId)).ToList();

        if (foreignRows.Count > 0)
        {
            var keep = foreignRows.Select(a => new BranchAssignmentInput
            {
                BranchId = a.BranchId,
                DepartmentId = a.DepartmentId,
                Position = a.Position,
                RoleNames = directory.GetRoleNames(a)
            }).ToList();

            // Chỉ gửi các dòng "không quản lý được" → các dòng quản lý được bị gỡ, các dòng kia giữ nguyên.
            await _assignmentManager.ReplaceAsync(user, Array.Empty<BranchAssignmentInput>(), directory.Editor);
            Logger.LogInformation("Gỡ {Count} phân công chi nhánh của {User}; giữ {Kept} phân công ở chi nhánh khác.",
                rows.Count - keep.Count, user.UserName, keep.Count);
            return;
        }

        if (rows.Any(a => a.Roles.Any(r => UserBranchAssignmentManager.IsAdminRole(directory.RoleNames.GetValueOrDefault(r.RoleId))))
            && !directory.Editor.IsSystemAdmin)
        {
            throw new ValidationException("user", "Chỉ quản trị hệ thống mới được xoá tài khoản quản trị.");
        }

        foreach (var row in rows)
        {
            await _assignmentManager.DeleteAssignmentAsync(row);
        }

        (await _userManager.DeleteAsync(user)).CheckErrors();
    }

    [Authorize(LabSpecimenManagementPermissions.Users.Edit)]
    public async Task<EmployeeDto> ToggleActiveAsync(Guid id, bool isActive)
    {
        var user = await _userRepository.GetAsync(id);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, id);

        if (!isActive && user.IsActive)
        {
            await EnsureNotBranchDirectorAsync(id);
        }

        user.SetIsActive(isActive);
        (await _userManager.UpdateAsync(user)).CheckErrors();

        return MapToDto(user, directory, _directoryFactory.ResolveScope(directory.Editor));
    }

    [Authorize(LabSpecimenManagementPermissions.Users.Edit)]
    public async Task<ResetPasswordResultDto> ResetPasswordAsync(Guid id, ResetPasswordDto input)
    {
        var user = await _userRepository.GetAsync(id);
        EnsureCanAccess(await _directoryFactory.CreateAsync(), id);

        // Determine password based on mode
        string newPassword;
        if (input.UseManualPassword)
        {
            // Validate manual password
            if (string.IsNullOrEmpty(input.Password))
            {
                throw new ValidationException("password", "Vui lòng nhập mật khẩu");
            }
            if (input.Password != input.ConfirmPassword)
            {
                throw new ValidationException("confirmPassword", "Mật khẩu xác nhận không khớp");
            }
            newPassword = input.Password;
        }
        else
        {
            // Auto-generate password
            newPassword = EmployeeAccountFactory.GenerateRandomPassword();
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

        if (!result.Succeeded)
        {
            throw new ValidationException("password", string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        // Send password reset email (only for auto-generated password)
        if (!input.UseManualPassword)
        {
            var fullName = $"{user.Surname} {user.Name}".Trim();
            if (string.IsNullOrWhiteSpace(fullName))
            {
                fullName = user.UserName ?? "User";
            }

            try
            {
                await _emailService.SendPasswordResetEmailAsync(
                    user.Email!,
                    fullName,
                    user.UserName!,
                    newPassword
                );
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Failed to send password reset email to {Email}", user.Email);
                // Don't throw - password was reset successfully, just email failed
            }
        }

        return new ResetPasswordResultDto { Password = newPassword };
    }

    private static List<BranchAssignmentInput> BuildAssignmentInputs(IEnumerable<EmployeeBranchAssignmentInputDto>? rows) =>
        (rows ?? Enumerable.Empty<EmployeeBranchAssignmentInputDto>())
        .Select(r => new BranchAssignmentInput
        {
            BranchId = r.BranchId,
            DepartmentId = r.DepartmentId,
            Position = r.Position,
            RoleNames = r.RoleNames?.ToList() ?? new List<string>()
        })
        .ToList();

    private static void EnsureCanAccess(EmployeeBranchDirectory directory, Guid userId)
    {
        if (!directory.CanAccessUser(userId))
        {
            throw new EntityNotFoundException("Nhân viên", userId);
        }
    }

    private async Task<EmployeeDto> MapToDtoAsync(IdentityUser user)
    {
        var directory = await _directoryFactory.CreateAsync();
        return MapToDto(user, directory, _directoryFactory.ResolveScope(directory.Editor));
    }

    /// <summary>
    /// Phòng ban/chức vụ/nhóm quyền ở cấp gốc phản ánh phạm vi đang xem;
    /// <see cref="EmployeeDto.BranchAssignments"/> chứa toàn bộ phân công.
    /// </summary>
    private static EmployeeDto MapToDto(IdentityUser user, EmployeeBranchDirectory directory, EmployeeScope scope)
    {
        var scoped = directory.FindScoped(user.Id, scope);
        var departmentId = scoped != null ? scoped.DepartmentId : user.GetProperty<Guid?>("DepartmentId");
        var position = scoped != null ? scoped.Position : user.GetProperty<string?>("Position");
        var rolesList = directory.GetScopedRoleNames(user.Id, scope);

        var fullName = $"{user.Surname} {user.Name}".Trim();

#pragma warning disable CS0618 // Type or member is obsolete - Role kept for backward compatibility
        return new EmployeeDto
        {
            Id = user.Id,
            Username = user.UserName ?? string.Empty,
            FullName = string.IsNullOrWhiteSpace(fullName) ? user.UserName ?? string.Empty : fullName,
            Email = user.Email ?? string.Empty,
            Phone = user.PhoneNumber,
            Role = rolesList.FirstOrDefault(), // @deprecated - kept for backward compatibility
            Roles = rolesList,
            Department = directory.GetDepartmentName(departmentId),
            DepartmentId = departmentId,
            Position = position,
            IsActive = user.IsActive,
            CreatedAt = user.CreationTime,
            LastLogin = user.GetProperty<DateTime?>("LastLoginTime"),
            AccountExpirationDate = user.GetProperty<DateTime?>("AccountExpirationDate"),
            BranchAssignments = directory.Ordered(directory.GetAssignments(user.Id)).Select(directory.ToDto).ToList(),
            BranchCount = directory.GetBranchCount(user.Id),
            IsMultiBranch = directory.IsMultiBranch(user.Id)
        };
#pragma warning restore CS0618
    }

    private static EmployeeBranchMemberDto MapToMember(IdentityUser user, EmployeeBranchDirectory directory, UserBranchAssignment? row)
    {
        var fullName = $"{user.Surname} {user.Name}".Trim();
        var expiration = user.GetProperty<DateTime?>("AccountExpirationDate");
        var departmentId = row != null ? row.DepartmentId : user.GetProperty<Guid?>("DepartmentId");

        return new EmployeeBranchMemberDto
        {
            Id = user.Id,
            Username = user.UserName ?? string.Empty,
            FullName = string.IsNullOrWhiteSpace(fullName) ? user.UserName ?? string.Empty : fullName,
            Email = user.Email ?? string.Empty,
            Phone = user.PhoneNumber,
            IsActive = user.IsActive,
            AccountExpirationDate = expiration,
            IsExpired = expiration.HasValue && expiration.Value < DateTime.Now,
            DepartmentId = departmentId,
            DepartmentName = directory.GetDepartmentName(departmentId),
            Position = row != null ? row.Position : user.GetProperty<string?>("Position"),
            RoleNames = row != null ? directory.GetRoleNames(row) : new List<string>(),
            BranchCount = directory.GetBranchCount(user.Id),
            IsMultiBranch = directory.IsMultiBranch(user.Id)
        };
    }

    /// <summary>Giám đốc chi nhánh không được khoá/xoá: phải đổi giám đốc ở Quản lý chi nhánh trước.</summary>
    private async Task EnsureNotBranchDirectorAsync(Guid userId)
    {
        var directed = await _assignmentManager.GetDirectedBranchesAsync(userId);
        if (directed.Count > 0)
        {
            throw new ValidationException("user",
                $"Nhân viên đang là giám đốc chi nhánh {string.Join(", ", directed.Select(b => b.Name))}. " +
                "Đổi giám đốc ở Quản lý chi nhánh trước.");
        }
    }

    /// <summary>
    /// Deactivate all accounts that have expired.
    /// Called by background job.
    /// </summary>
    public async Task<int> DeactivateExpiredAccountsAsync()
    {
        var allUsers = await _userRepository.GetListAsync();
        var now = DateTime.Now;
        var deactivatedCount = 0;

        foreach (var user in allUsers)
        {
            if (!user.IsActive) continue;

            var expirationDate = user.GetProperty<DateTime?>("AccountExpirationDate");
            if (expirationDate.HasValue && expirationDate.Value <= now)
            {
                user.SetIsActive(false);
                await _userManager.UpdateAsync(user);
                deactivatedCount++;
                Logger.LogInformation("Deactivated expired account: {Username} (expired at {ExpirationDate})",
                    user.UserName, expirationDate.Value);
            }
        }

        return deactivatedCount;
    }

    /// <summary>
    /// Check if a user's account has expired.
    /// Returns true if expired, false if still valid or no expiration set.
    /// </summary>
    public async Task<bool> IsAccountExpiredAsync(Guid userId)
    {
        var user = await _userRepository.GetAsync(userId);
        var expirationDate = user.GetProperty<DateTime?>("AccountExpirationDate");

        if (!expirationDate.HasValue) return false;

        var isExpired = expirationDate.Value <= DateTime.Now;

        // Auto-deactivate if expired
        if (isExpired && user.IsActive)
        {
            user.SetIsActive(false);
            await _userManager.UpdateAsync(user);
            Logger.LogInformation("Auto-deactivated expired account on access check: {Username}", user.UserName);
        }

        return isExpired;
    }

    #region User Permissions Management

    /// <summary>
    /// Get all available permissions (same as role management)
    /// </summary>
    public Task<List<RolePermissionGroupDto>> GetAllPermissionsAsync()
    {
        var result = PermissionGroupConfigs.All.Select(config => new RolePermissionGroupDto
        {
            Name = config.Name,
            DisplayName = config.DisplayName,
            Permissions = config.Permissions.Select(p => new RolePermissionDto
            {
                Name = p.PermissionName,
                DisplayName = p.DisplayName,
                IsGranted = false
            }).ToList()
        }).ToList();

        return Task.FromResult(result);
    }

    /// <summary>
    /// Get user's individual permissions (Quyền User)
    /// Only returns permissions granted directly to user (provider "U"), not from roles
    /// </summary>
    public async Task<List<RolePermissionGroupDto>> GetUserPermissionsAsync(Guid userId)
    {
        var user = await _userRepository.GetAsync(userId);
        if (user == null)
        {
            throw new UserFriendlyException("Không tìm thấy người dùng");
        }

        EnsureCanAccess(await _directoryFactory.CreateAsync(), userId);

        // Query database directly for user-specific permission grants (provider "U" only)
        // This ensures we only get permissions stored in AbpPermissionGrants table with ProviderName = "U"
        var userPermissionGrants = await _permissionGrantRepository.GetListAsync(
            UserPermissionValueProvider.ProviderName, // "U"
            userId.ToString()
        );
        var grantedUserPermissions = new HashSet<string>(
            userPermissionGrants.Select(p => p.Name)
        );

        var result = new List<RolePermissionGroupDto>();

        foreach (var config in PermissionGroupConfigs.All)
        {
            var group = new RolePermissionGroupDto
            {
                Name = config.Name,
                DisplayName = config.DisplayName,
                Permissions = new List<RolePermissionDto>()
            };

            foreach (var (permissionName, displayName) in config.Permissions)
            {
                // Check if this permission is granted directly to user (not from roles)
                var isGranted = grantedUserPermissions.Contains(permissionName);
                group.Permissions.Add(new RolePermissionDto
                {
                    Name = permissionName,
                    DisplayName = displayName,
                    IsGranted = isGranted
                });
            }

            result.Add(group);
        }

        return result;
    }

    /// <summary>
    /// Update user's individual permissions (Quyền User)
    /// Uses direct DB insert/delete via IPermissionGrantRepository to avoid
    /// IPermissionManager.SetForUserAsync silently ignoring unregistered permissions.
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.Users.ManageRoles)]
    public async Task UpdateUserPermissionsAsync(Guid userId, UpdateUserPermissionsInput input)
    {
        var user = await _userRepository.GetAsync(userId);
        if (user == null)
        {
            throw new UserFriendlyException("Không tìm thấy người dùng");
        }

        EnsureCanAccess(await _directoryFactory.CreateAsync(), userId);

        var providerKey = userId.ToString();
        var providerName = UserPermissionValueProvider.ProviderName; // "U"

        // Get current U-level grants from DB
        var existingGrants = await _permissionGrantRepository.GetListAsync(providerName, providerKey);
        var existingGrantNames = existingGrants.Select(g => g.Name).ToHashSet();
        var inputPermissions = new HashSet<string>(input.Permissions ?? Enumerable.Empty<string>());

        // 1. Delete grants that are NOT in the input (permissions removed by user)
        foreach (var grant in existingGrants)
        {
            if (!inputPermissions.Contains(grant.Name))
            {
                await _permissionGrantRepository.DeleteAsync(grant);
            }
        }

        // 2. Insert new grants that don't exist in DB (permissions added by user)
        foreach (var permName in inputPermissions)
        {
            if (!existingGrantNames.Contains(permName))
            {
                var newGrant = new Volo.Abp.PermissionManagement.PermissionGrant(
                    GuidGenerator.Create(),
                    permName,
                    providerName,
                    providerKey,
                    CurrentTenant.Id
                );
                await _permissionGrantRepository.InsertAsync(newGrant);
            }
        }
    }

    /// <summary>
    /// Get user's full permission info including role permissions
    /// </summary>
    public async Task<UserPermissionsDto> GetUserFullPermissionsAsync(Guid userId)
    {
        var user = await _userRepository.GetAsync(userId);
        if (user == null)
        {
            throw new UserFriendlyException("Không tìm thấy người dùng");
        }

        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, userId);

        var fullName = $"{user.Surname} {user.Name}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            fullName = user.UserName ?? string.Empty;
        }

        var result = new UserPermissionsDto
        {
            UserId = userId,
            FullName = fullName,
            UserPermissions = new List<RolePermissionGroupDto>(),
            RolePermissions = new List<RolePermissionGroupDto>(),
            EffectivePermissions = new List<string>()
        };

        // Nhóm quyền hiệu lực trong phạm vi đang chọn (chi nhánh đang chọn + dòng "Tất cả chi nhánh"),
        // không lấy AbpUserRoles vì đó là hợp nhóm của mọi chi nhánh.
        var scopedRoleIds = directory.GetScopedRoleIds(userId, _directoryFactory.ResolveScope(directory.Editor));
        var userRoles = scopedRoleIds.Count == 0
            ? new List<string>()
            : (await _roleRepository.GetListAsync()).Where(r => scopedRoleIds.Contains(r.Id)).Select(r => r.Name).ToList();

        // Collect all role permissions
        var rolePermissionSet = new HashSet<string>();
        foreach (var roleName in userRoles)
        {
            var rolePermissions = await _permissionManager.GetAllForRoleAsync(roleName);
            foreach (var perm in rolePermissions.Where(p => p.IsGranted))
            {
                rolePermissionSet.Add(perm.Name);
            }
        }

        var userGrantNames = (await _permissionGrantRepository.GetListAsync(UserPermissionValueProvider.ProviderName, userId.ToString()))
            .Select(g => g.Name)
            .ToHashSet();

        // Build permission groups
        foreach (var config in PermissionGroupConfigs.All)
        {
            var userGroup = new RolePermissionGroupDto
            {
                Name = config.Name,
                DisplayName = config.DisplayName,
                Permissions = new List<RolePermissionDto>()
            };

            var roleGroup = new RolePermissionGroupDto
            {
                Name = config.Name,
                DisplayName = config.DisplayName,
                Permissions = new List<RolePermissionDto>()
            };

            foreach (var (permissionName, displayName) in config.Permissions)
            {
                // Quyền riêng của user (chỉ grant "U"; IPermissionManager.GetAsync tính cả quyền từ nhóm
                // của mọi chi nhánh qua AbpUserRoles nên không dùng)
                var isUserGranted = userGrantNames.Contains(permissionName);
                userGroup.Permissions.Add(new RolePermissionDto
                {
                    Name = permissionName,
                    DisplayName = displayName,
                    IsGranted = isUserGranted
                });

                // Get role permission (combined from all roles)
                var isRoleGranted = rolePermissionSet.Contains(permissionName);
                roleGroup.Permissions.Add(new RolePermissionDto
                {
                    Name = permissionName,
                    DisplayName = displayName,
                    IsGranted = isRoleGranted
                });

                // Effective permission = user permission OR role permission
                if (isUserGranted || isRoleGranted)
                {
                    result.EffectivePermissions.Add(permissionName);
                }
            }

            result.UserPermissions.Add(userGroup);
            result.RolePermissions.Add(roleGroup);
        }

        return result;
    }

    #endregion


    #region User Roles Management

    /// <summary>
    /// Danh sách nhóm quyền + trạng thái gán của nhân viên trong chi nhánh đang chọn.
    /// </summary>
    public async Task<List<UserRoleDto>> GetUserRolesAsync(Guid userId)
    {
        await _userRepository.GetAsync(userId);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, userId);

        var scope = _directoryFactory.ResolveScope(directory.Editor);
        var userRoleIds = directory.GetScopedRoleIds(userId, scope);
        var editor = directory.Editor;

        // Chỉ nhóm thuộc phạm vi đang chọn: nhóm của chi nhánh đang chọn (hoặc các chi nhánh truy cập được
        // khi xem tất cả) + nhóm hệ thống (với quản trị hệ thống, hoặc nhân viên đang có nhóm đó).
        var roles = (await _roleRepository.GetListAsync())
            .Where(r =>
            {
                var owner = BranchRoleNames.GetBranchId(r.Name);
                if (owner == null)
                {
                    return editor.IsSystemAdmin || userRoleIds.Contains(r.Id);
                }

                if (!directory.Branches.ContainsKey(owner.Value)
                    || !(editor.CanViewAllBranches || editor.CanAccess(owner.Value)))
                {
                    return false;
                }

                return scope.IsAll || scope.BranchId == owner;
            })
            .OrderBy(r => BranchRoleNames.ToDisplayName(r.Name))
            .ToList();

        var result = new List<UserRoleDto>();
        foreach (var role in roles)
        {
            // Count permissions for this role
            var rolePermissions = await _permissionManager.GetAllForRoleAsync(role.Name);
            var permissionCount = rolePermissions.Count(p => p.IsGranted);
            var owner = BranchRoleNames.GetBranchId(role.Name);

            result.Add(new UserRoleDto
            {
                Id = role.Id,
                Name = BranchRoleNames.ToDisplayName(role.Name),
                PermissionCount = permissionCount,
                IsAssigned = userRoleIds.Contains(role.Id),
                IsStatic = role.IsStatic,
                BranchId = owner,
                BranchName = owner.HasValue && directory.Branches.TryGetValue(owner.Value, out var branch) ? branch.Name : null
            });
        }

        return result;
    }

    /// <summary>
    /// Gán nhóm quyền cho nhân viên tại chi nhánh đang chọn.
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.Users.ManageRoles)]
    public async Task AddRoleToUserAsync(Guid userId, string roleName)
    {
        var user = await _userRepository.GetAsync(userId);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, userId);

        await _assignmentManager.AddRoleAsync(user, roleName, _currentBranch, directory.Editor);
    }

    /// <summary>
    /// Bỏ nhóm quyền của nhân viên tại chi nhánh đang chọn.
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.Users.ManageRoles)]
    public async Task RemoveRoleFromUserAsync(Guid userId, string roleName)
    {
        var user = await _userRepository.GetAsync(userId);
        var directory = await _directoryFactory.CreateAsync();
        EnsureCanAccess(directory, userId);

        await _assignmentManager.RemoveRoleAsync(user, roleName, _currentBranch, directory.Editor);
    }

    #endregion
}
