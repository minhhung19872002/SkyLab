using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using IdentityRole = Volo.Abp.Identity.IdentityRole;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace LabSpecimenManagement.Branches;

/// <summary>Một dòng phân công chi nhánh gửi lên khi tạo/sửa nhân viên.</summary>
public class BranchAssignmentInput
{
    /// <summary>null = Tất cả chi nhánh.</summary>
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Position { get; set; }
    public List<string> RoleNames { get; set; } = new();
}

/// <summary>
/// Quản lý phân công chi nhánh của nhân viên:
/// kiểm tra hợp lệ, giữ nguyên các dòng người sửa không có quyền quản lý,
/// và đồng bộ bảng nhóm quyền ABP (AbpUserRoles = hợp nhóm quyền của mọi dòng).
/// </summary>
public class UserBranchAssignmentManager : DomainService
{
    public const string FieldName = "branchAssignments";

    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IDataFilter<IMultiBranch> _branchFilter;

    public UserBranchAssignmentManager(
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<Branch, Guid> branchRepository,
        IRepository<Department, Guid> departmentRepository,
        IIdentityRoleRepository roleRepository,
        IdentityUserManager userManager,
        IDataFilter<IMultiBranch> branchFilter)
    {
        _assignmentRepository = assignmentRepository;
        _branchRepository = branchRepository;
        _departmentRepository = departmentRepository;
        _roleRepository = roleRepository;
        _userManager = userManager;
        _branchFilter = branchFilter;
    }

    public async Task<List<UserBranchAssignment>> GetListAsync(Guid userId)
    {
        var query = await _assignmentRepository.WithDetailsAsync(a => a.Roles);
        return query.Where(a => a.UserId == userId).ToList();
    }

    public async Task<List<UserBranchAssignment>> GetAllAsync()
    {
        var query = await _assignmentRepository.WithDetailsAsync(a => a.Roles);
        return query.ToList();
    }

    /// <summary>
    /// Thay toàn bộ phân công của <paramref name="user"/> bằng <paramref name="rows"/>.
    /// Các dòng hiện có tại chi nhánh mà người sửa không quản lý được giữ nguyên.
    /// </summary>
    public async Task ReplaceAsync(IdentityUser user, IReadOnlyList<BranchAssignmentInput> rows, UserBranchAccess editor)
    {
        rows ??= Array.Empty<BranchAssignmentInput>();
        var existing = await GetListAsync(user.Id);
        var roles = await _roleRepository.GetListAsync();
        var roleByName = roles.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
        var roleNameById = roles.ToDictionary(r => r.Id, r => r.Name);

        await ValidateRowsAsync(rows, editor, roleByName);

        var preserved = existing.Where(a => !CanManage(editor, a.BranchId)).ToList();
        var finalBranchKeys = rows.Select(r => r.BranchId).Concat(preserved.Select(p => p.BranchId)).ToList();

        if (finalBranchKeys.Count == 0)
        {
            throw new ValidationException(FieldName, "Nhân viên phải được phân công ít nhất 1 chi nhánh.");
        }

        if (finalBranchKeys.Contains(null) && finalBranchKeys.Count > 1)
        {
            throw new ValidationException(FieldName,
                "Dòng \"Tất cả chi nhánh\" phải là phân công duy nhất của nhân viên.");
        }

        // Chỉ quản trị hệ thống mới được thêm/bớt nhóm quyền admin.
        if (!editor.IsSystemAdmin)
        {
            foreach (var row in rows)
            {
                var old = existing.FirstOrDefault(e => e.BranchId == row.BranchId);
                var oldHasAdmin = old != null && old.Roles.Any(r =>
                    roleNameById.TryGetValue(r.RoleId, out var n) && IsAdminRole(n));
                var newHasAdmin = row.RoleNames.Any(IsAdminRole);
                if (oldHasAdmin != newHasAdmin)
                {
                    throw new ValidationException(FieldName, "Chỉ quản trị hệ thống mới được gán/bỏ nhóm quyền admin.");
                }
            }

            foreach (var removed in existing.Where(e =>
                         CanManage(editor, e.BranchId) && rows.All(r => r.BranchId != e.BranchId)))
            {
                if (removed.Roles.Any(r => roleNameById.TryGetValue(r.RoleId, out var n) && IsAdminRole(n)))
                {
                    throw new ValidationException(FieldName, "Chỉ quản trị hệ thống mới được gán/bỏ nhóm quyền admin.");
                }
            }
        }

        // Xoá các dòng quản lý được nhưng không còn trong danh sách mới.
        foreach (var removed in existing.Where(e =>
                     CanManage(editor, e.BranchId) && rows.All(r => r.BranchId != e.BranchId)).ToList())
        {
            await _assignmentRepository.DeleteAsync(removed);
        }

        foreach (var row in rows)
        {
            var assignment = existing.FirstOrDefault(e => e.BranchId == row.BranchId);
            var isNew = assignment == null;
            assignment ??= new UserBranchAssignment(GuidGenerator.Create(), user.Id, row.BranchId);

            assignment.DepartmentId = row.DepartmentId;
            assignment.Position = string.IsNullOrWhiteSpace(row.Position) ? null : row.Position.Trim();
            assignment.SetRoles(row.RoleNames.Select(n => roleByName[n].Id));

            if (isNew)
            {
                await _assignmentRepository.InsertAsync(assignment);
            }
            else
            {
                await _assignmentRepository.UpdateAsync(assignment);
            }
        }

        var allRoleNames = rows.SelectMany(r => r.RoleNames.Select(n => roleByName[n].Name))
            .Concat(preserved.SelectMany(p => p.Roles)
                .Where(r => roleNameById.ContainsKey(r.RoleId))
                .Select(r => roleNameById[r.RoleId]));

        var primary = rows.FirstOrDefault();
        await SyncUserAsync(user, allRoleNames,
            primary?.DepartmentId ?? preserved.FirstOrDefault()?.DepartmentId,
            primary != null ? primary.Position : preserved.FirstOrDefault()?.Position);
    }

    /// <summary>
    /// Thêm nhóm quyền cho user trong ngữ cảnh chi nhánh đang chọn
    /// (dòng của chi nhánh đó, nếu không có thì dòng "Tất cả chi nhánh").
    /// </summary>
    public async Task AddRoleAsync(IdentityUser user, string roleName, ICurrentBranch scope, UserBranchAccess editor)
    {
        var role = await FindRoleAsync(roleName);
        if (IsAdminRole(role.Name) && !editor.IsSystemAdmin)
        {
            throw new ValidationException(FieldName, "Chỉ quản trị hệ thống mới được gán/bỏ nhóm quyền admin.");
        }

        var (assignment, all) = await FindScopedAssignmentAsync(user.Id, scope, editor);
        if (assignment.Roles.Any(r => r.RoleId == role.Id))
        {
            throw new ValidationException("role", "Người dùng đã thuộc nhóm quyền này.");
        }

        assignment.SetRoles(assignment.Roles.Select(r => r.RoleId).Append(role.Id));
        await _assignmentRepository.UpdateAsync(assignment);
        await SyncRolesAsync(user, all);
    }

    /// <summary>Bỏ nhóm quyền của user trong ngữ cảnh chi nhánh đang chọn.</summary>
    public async Task RemoveRoleAsync(IdentityUser user, string roleName, ICurrentBranch scope, UserBranchAccess editor)
    {
        var role = await FindRoleAsync(roleName);
        if (IsAdminRole(role.Name) && !editor.IsSystemAdmin)
        {
            throw new ValidationException(FieldName, "Chỉ quản trị hệ thống mới được gán/bỏ nhóm quyền admin.");
        }

        var (assignment, all) = await FindScopedAssignmentAsync(user.Id, scope, editor);
        if (assignment.Roles.All(r => r.RoleId != role.Id))
        {
            throw new ValidationException("role", "Người dùng không thuộc nhóm quyền này.");
        }

        if (assignment.Roles.Count <= 1)
        {
            throw new ValidationException("role",
                "Mỗi chi nhánh phải có ít nhất 1 nhóm quyền. Hãy sửa phân công tại màn hình Nhân viên.");
        }

        assignment.SetRoles(assignment.Roles.Select(r => r.RoleId).Where(id => id != role.Id));
        await _assignmentRepository.UpdateAsync(assignment);
        await SyncRolesAsync(user, all);
    }

    /// <summary>
    /// Đồng bộ lại bảng nhóm quyền ABP theo các dòng phân công đang hiệu lực
    /// (vd. sau khi xoá chi nhánh, dòng phân công tại chi nhánh đó không còn hiệu lực).
    /// </summary>
    public async Task ResyncRolesAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return;
        }

        await SyncRolesAsync(user, await GetListAsync(userId));
    }

    /// <summary>Xoá 1 dòng phân công (không đồng bộ nhóm quyền; dùng khi xoá hẳn tài khoản).</summary>
    public Task DeleteAssignmentAsync(UserBranchAssignment assignment) => _assignmentRepository.DeleteAsync(assignment);

    /// <summary>Người sửa có quản lý được dòng phân công tại <paramref name="branchId"/> (null = tất cả) không.</summary>
    public static bool CanManage(UserBranchAccess editor, Guid? branchId)
    {
        if (editor.CanViewAllBranches)
        {
            return true;
        }

        return branchId.HasValue && editor.CanAccess(branchId.Value);
    }

    public static bool IsAdminRole(string? roleName) =>
        string.Equals(roleName, UserBranchAccess.SystemAdminRole, StringComparison.OrdinalIgnoreCase);

    private async Task ValidateRowsAsync(
        IReadOnlyList<BranchAssignmentInput> rows,
        UserBranchAccess editor,
        IReadOnlyDictionary<string, IdentityRole> roleByName)
    {
        if (rows.GroupBy(r => r.BranchId).Any(g => g.Count() > 1))
        {
            throw new ValidationException(FieldName, "Mỗi chi nhánh chỉ được phân công 1 lần.");
        }

        var branchIds = rows.Where(r => r.BranchId.HasValue).Select(r => r.BranchId!.Value).ToList();
        var branches = branchIds.Count == 0
            ? new Dictionary<Guid, Branch>()
            : (await _branchRepository.GetListAsync(b => branchIds.Contains(b.Id))).ToDictionary(b => b.Id);

        var departmentIds = rows.Where(r => r.DepartmentId.HasValue).Select(r => r.DepartmentId!.Value).ToList();
        Dictionary<Guid, Department> departments;
        using (_branchFilter.Disable())
        {
            departments = departmentIds.Count == 0
                ? new Dictionary<Guid, Department>()
                : (await _departmentRepository.GetListAsync(d => departmentIds.Contains(d.Id))).ToDictionary(d => d.Id);
        }

        foreach (var row in rows)
        {
            row.RoleNames = (row.RoleNames ?? new List<string>())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string label;
            if (row.BranchId == null)
            {
                label = "Tất cả chi nhánh";
                if (!editor.CanViewAllBranches)
                {
                    throw new ValidationException(FieldName,
                        "Bạn không có quyền phân công \"Tất cả chi nhánh\".");
                }
            }
            else
            {
                if (!branches.TryGetValue(row.BranchId.Value, out var branch))
                {
                    throw new ValidationException(FieldName, "Chi nhánh không tồn tại.");
                }

                label = branch.Name;
                if (!CanManage(editor, branch.Id))
                {
                    throw new ValidationException(FieldName, $"Bạn không có quyền phân công tại chi nhánh {label}.");
                }
            }

            if (row.RoleNames.Count == 0)
            {
                throw new ValidationException(FieldName, $"Chi nhánh {label}: chọn ít nhất 1 nhóm quyền.");
            }

            var unknown = row.RoleNames.FirstOrDefault(n => !roleByName.ContainsKey(n));
            if (unknown != null)
            {
                throw new ValidationException(FieldName, $"Nhóm quyền \"{unknown}\" không tồn tại.");
            }

            if (row.BranchId.HasValue)
            {
                if (!row.DepartmentId.HasValue)
                {
                    throw new ValidationException(FieldName, $"Chi nhánh {label}: chọn phòng ban.");
                }

                if (!departments.TryGetValue(row.DepartmentId.Value, out var department)
                    || department.BranchId != row.BranchId)
                {
                    throw new ValidationException(FieldName,
                        $"Chi nhánh {label}: phòng ban không thuộc chi nhánh này.");
                }
            }
            else if (row.DepartmentId.HasValue && !departments.ContainsKey(row.DepartmentId.Value))
            {
                throw new ValidationException(FieldName, "Phòng ban không tồn tại.");
            }
        }
    }

    private async Task<(UserBranchAssignment Assignment, List<UserBranchAssignment> All)> FindScopedAssignmentAsync(Guid userId, ICurrentBranch scope, UserBranchAccess editor)
    {
        var assignments = await GetListAsync(userId);

        UserBranchAssignment? assignment;
        if (scope.IsAllBranches)
        {
            assignment = assignments.FirstOrDefault(a => a.BranchId == null);
            if (assignment == null)
            {
                throw new ValidationException(BranchConsts.SelectBranchErrorField,
                    "Vui lòng chọn 1 chi nhánh cụ thể để phân quyền cho nhân viên này.");
            }
        }
        else if (scope.Id.HasValue)
        {
            assignment = assignments.FirstOrDefault(a => a.BranchId == scope.Id)
                         ?? assignments.FirstOrDefault(a => a.BranchId == null);
            if (assignment == null)
            {
                throw new ValidationException(FieldName, "Nhân viên chưa được phân công tại chi nhánh này.");
            }
        }
        else
        {
            throw new ValidationException(BranchConsts.SelectBranchErrorField,
                "Vui lòng chọn 1 chi nhánh cụ thể.");
        }

        if (!CanManage(editor, assignment.BranchId))
        {
            throw new ValidationException(FieldName, "Bạn không có quyền phân quyền cho phân công này.");
        }

        return (assignment, assignments);
    }

    private async Task<IdentityRole> FindRoleAsync(string roleName)
    {
        var role = await _roleRepository.FindByNormalizedNameAsync(roleName.ToUpperInvariant());
        if (role == null)
        {
            throw new ValidationException("role", "Không tìm thấy nhóm quyền.");
        }

        return role;
    }

    private async Task SyncRolesAsync(IdentityUser user, IEnumerable<UserBranchAssignment> assignments)
    {
        var roleIds = assignments.SelectMany(a => a.Roles).Select(r => r.RoleId).Distinct().ToList();
        var names = roleIds.Count == 0
            ? new List<string>()
            : (await _roleRepository.GetListAsync(roleIds)).Select(r => r.Name).ToList();

        (await _userManager.SetRolesAsync(user, names)).CheckErrors();
    }

    private async Task SyncUserAsync(IdentityUser user, IEnumerable<string> roleNames, Guid? departmentId, string? position)
    {
        (await _userManager.SetRolesAsync(user, roleNames.Distinct(StringComparer.OrdinalIgnoreCase))).CheckErrors();

        // Giữ ExtraProperties cho các chỗ đọc cũ (fallback).
        user.SetProperty("DepartmentId", departmentId);
        user.SetProperty("Position", position);
        (await _userManager.UpdateAsync(user)).CheckErrors();
    }
}
