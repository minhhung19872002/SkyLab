using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.TemporaryAccess;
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
    private readonly BranchUserPermissionManager _userPermissionManager;
    private readonly IRepository<TemporaryAccessGrant, Guid> _temporaryGrantRepository;

    public UserBranchAssignmentManager(
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<Branch, Guid> branchRepository,
        IRepository<Department, Guid> departmentRepository,
        IIdentityRoleRepository roleRepository,
        IdentityUserManager userManager,
        IDataFilter<IMultiBranch> branchFilter,
        BranchUserPermissionManager userPermissionManager,
        IRepository<TemporaryAccessGrant, Guid> temporaryGrantRepository)
    {
        _assignmentRepository = assignmentRepository;
        _branchRepository = branchRepository;
        _departmentRepository = departmentRepository;
        _roleRepository = roleRepository;
        _userManager = userManager;
        _branchFilter = branchFilter;
        _userPermissionManager = userPermissionManager;
        _temporaryGrantRepository = temporaryGrantRepository;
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
        var roleNameById = roles.ToDictionary(r => r.Id, r => r.Name);

        var directedBranches = await GetDirectedBranchesAsync(user.Id);
        var directedIds = directedBranches.Select(b => b.Id).ToHashSet();

        var resolvedRoles = await ValidateRowsAsync(rows, editor, roles, directedIds);

        var preserved = existing.Where(a => !CanManage(editor, a.BranchId)).ToList();
        var finalBranchKeys = rows.Select(r => r.BranchId).Concat(preserved.Select(p => p.BranchId)).ToList();

        ValidateDirectorRows(rows, preserved, existing, directedBranches);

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
                var newHasAdmin = resolvedRoles[row].Any(r => IsAdminRole(r.Name));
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
        var removedRows = existing.Where(e =>
            CanManage(editor, e.BranchId) && rows.All(r => r.BranchId != e.BranchId)).ToList();
        foreach (var removed in removedRows)
        {
            await _assignmentRepository.DeleteAsync(removed);
        }

        if (removedRows.Count > 0)
        {
            await RevokeBranchPermissionsAsync(user.Id, finalBranchKeys);
        }

        foreach (var row in rows)
        {
            var assignment = existing.FirstOrDefault(e => e.BranchId == row.BranchId);
            var isNew = assignment == null;
            assignment ??= new UserBranchAssignment(GuidGenerator.Create(), user.Id, row.BranchId);

            assignment.DepartmentId = row.DepartmentId;
            assignment.Position = string.IsNullOrWhiteSpace(row.Position) ? null : row.Position.Trim();
            assignment.SetRoles(resolvedRoles[row].Select(r => r.Id));

            if (isNew)
            {
                await _assignmentRepository.InsertAsync(assignment);
            }
            else
            {
                await _assignmentRepository.UpdateAsync(assignment);
            }
        }

        var allRoleNames = rows.SelectMany(r => resolvedRoles[r].Select(role => role.Name))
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
        var (assignment, all) = await FindScopedAssignmentAsync(user.Id, scope, editor);
        var role = await FindRoleAsync(roleName, assignment.BranchId);
        await AddRoleAsync(user, role, assignment, all, editor);
    }

    /// <inheritdoc cref="AddRoleAsync(IdentityUser,string,ICurrentBranch,UserBranchAccess)"/>
    public async Task AddRoleAsync(IdentityUser user, IdentityRole role, ICurrentBranch scope, UserBranchAccess editor)
    {
        var (assignment, all) = await FindScopedAssignmentAsync(user.Id, scope, editor);
        await AddRoleAsync(user, role, assignment, all, editor);
    }

    private async Task AddRoleAsync(
        IdentityUser user, IdentityRole role, UserBranchAssignment assignment, List<UserBranchAssignment> all, UserBranchAccess editor)
    {
        if (IsAdminRole(role.Name) && !editor.IsSystemAdmin)
        {
            throw new ValidationException(FieldName, "Chỉ quản trị hệ thống mới được gán/bỏ nhóm quyền admin.");
        }

        EnsureRoleFitsRow(role, assignment.BranchId);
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
        var (assignment, all) = await FindScopedAssignmentAsync(user.Id, scope, editor);
        var role = await FindRoleAsync(roleName, assignment.BranchId);
        await RemoveRoleAsync(user, role, assignment, all, editor);
    }

    /// <inheritdoc cref="RemoveRoleAsync(IdentityUser,string,ICurrentBranch,UserBranchAccess)"/>
    public async Task RemoveRoleAsync(IdentityUser user, IdentityRole role, ICurrentBranch scope, UserBranchAccess editor)
    {
        var (assignment, all) = await FindScopedAssignmentAsync(user.Id, scope, editor);
        await RemoveRoleAsync(user, role, assignment, all, editor);
    }

    private async Task RemoveRoleAsync(
        IdentityUser user, IdentityRole role, UserBranchAssignment assignment, List<UserBranchAssignment> all, UserBranchAccess editor)
    {
        if (IsAdminRole(role.Name) && !editor.IsSystemAdmin)
        {
            throw new ValidationException(FieldName, "Chỉ quản trị hệ thống mới được gán/bỏ nhóm quyền admin.");
        }

        if (assignment.Roles.All(r => r.RoleId != role.Id))
        {
            throw new ValidationException("role", "Người dùng không thuộc nhóm quyền này.");
        }

        var isDirectorRow = assignment.BranchId.HasValue
                            && (await GetDirectedBranchesAsync(user.Id)).Any(b => b.Id == assignment.BranchId);
        if (assignment.Roles.Count <= 1 && !isDirectorRow)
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

    /// <summary>
    /// Xoá 1 dòng phân công (không đồng bộ nhóm quyền; dùng khi xoá hẳn tài khoản),
    /// kèm quyền riêng của nhân viên tại chi nhánh đó (dòng "Tất cả chi nhánh" → mọi chi nhánh).
    /// </summary>
    public async Task DeleteAssignmentAsync(UserBranchAssignment assignment)
    {
        await _assignmentRepository.DeleteAsync(assignment);
        if (assignment.BranchId.HasValue)
        {
            await _userPermissionManager.DeleteForBranchAsync(assignment.UserId, assignment.BranchId.Value);
        }
        else
        {
            await _userPermissionManager.DeleteForUserAsync(assignment.UserId);
        }
    }

    /// <summary>Xoá hẳn tài khoản: bỏ quyền riêng ở mọi chi nhánh, kết thúc lịch trực còn hiệu lực.</summary>
    public Task RevokeAllBranchPermissionsAsync(Guid userId) => RevokeBranchPermissionsAsync(userId, Array.Empty<Guid?>());

    /// <summary>
    /// Nhân viên không còn làm ở chi nhánh nào thì quyền riêng và lịch trực còn hiệu lực tại chi nhánh đó cũng bỏ,
    /// tránh tự có lại quyền cũ khi được phân công lại.
    /// </summary>
    /// <param name="remainingBranchKeys">Các dòng phân công còn lại (null = "Tất cả chi nhánh" → vẫn vào được mọi chi nhánh).</param>
    private async Task RevokeBranchPermissionsAsync(Guid userId, IReadOnlyCollection<Guid?> remainingBranchKeys)
    {
        if (remainingBranchKeys.Contains(null))
        {
            return;
        }

        var keep = remainingBranchKeys.Select(id => id!.Value).ToHashSet();
        await _userPermissionManager.DeleteForUserAsync(userId, keep);

        using (_branchFilter.Disable())
        {
            var orphaned = await _temporaryGrantRepository.GetListAsync(g =>
                g.Status == GrantStatus.Active
                && (g.UserId == userId || g.ExternalUserId == userId)
                && g.BranchId != null
                && !keep.Contains(g.BranchId!.Value));
            foreach (var grant in orphaned)
            {
                grant.Status = GrantStatus.Expired;
                await _temporaryGrantRepository.UpdateAsync(grant);
            }
        }
    }

    /// <summary>Chi nhánh (chưa xoá) mà user đang là giám đốc.</summary>
    public Task<List<Branch>> GetDirectedBranchesAsync(Guid userId) =>
        _branchRepository.GetListAsync(b => b.DirectorUserId == userId);

    public static string DirectorLockedMessage(string branchName) =>
        $"Đang là giám đốc chi nhánh {branchName}, đổi giám đốc ở Quản lý chi nhánh trước.";

    /// <summary>
    /// Đặt <paramref name="director"/> làm giám đốc của <paramref name="branch"/> (gán <c>branch.DirectorUserId</c>, chưa lưu branch).
    /// - Giám đốc cũ: giữ phân công tại chi nhánh, chỉ bỏ chức vụ "Giám đốc chi nhánh".
    /// - Giám đốc mới có phân công "Tất cả chi nhánh": không thêm dòng nào.
    /// - Đã có dòng tại chi nhánh: chỉ đổi chức vụ (giữ phòng ban, nhóm quyền).
    /// - Chưa có: thêm dòng tại chi nhánh, phòng ban "Ban Giám đốc" (tự tạo nếu chưa có), chưa có nhóm quyền.
    /// </summary>
    public async Task AssignBranchDirectorAsync(Branch branch, IdentityUser director)
    {
        var previousId = branch.DirectorUserId;
        if (previousId.HasValue && previousId.Value != director.Id)
        {
            var oldRow = await _assignmentRepository.FirstOrDefaultAsync(a =>
                a.UserId == previousId.Value && a.BranchId == branch.Id);
            if (oldRow != null && oldRow.Position == BranchConsts.DirectorPosition)
            {
                oldRow.Position = null;
                await _assignmentRepository.UpdateAsync(oldRow);
            }
        }

        branch.DirectorUserId = director.Id;

        var assignments = await GetListAsync(director.Id);
        if (assignments.Any(a => a.BranchId == null))
        {
            return;
        }

        var row = assignments.FirstOrDefault(a => a.BranchId == branch.Id);
        if (row != null)
        {
            if (row.Position != BranchConsts.DirectorPosition)
            {
                row.Position = BranchConsts.DirectorPosition;
                await _assignmentRepository.UpdateAsync(row);
            }

            return;
        }

        var department = await EnsureDirectorDepartmentAsync(branch.Id);
        row = new UserBranchAssignment(GuidGenerator.Create(), director.Id, branch.Id)
        {
            DepartmentId = department.Id,
            Position = BranchConsts.DirectorPosition
        };
        await _assignmentRepository.InsertAsync(row);

        if (assignments.Count == 0)
        {
            // Nhân viên chưa có phân công nào (vd. vừa tạo): đây là phân công chính.
            director.SetProperty("DepartmentId", department.Id);
            director.SetProperty("Position", BranchConsts.DirectorPosition);
            (await _userManager.UpdateAsync(director)).CheckErrors();
        }
    }

    /// <summary>Phòng ban "Ban Giám đốc" của chi nhánh (tìm theo tên, rồi theo mã); chưa có thì tạo.</summary>
    public async Task<Department> EnsureDirectorDepartmentAsync(Guid branchId)
    {
        using (_branchFilter.Disable())
        {
            var departments = await _departmentRepository.GetListAsync(d => d.BranchId == branchId);
            var existing = departments
                               .OrderByDescending(d => d.IsActive)
                               .FirstOrDefault(d => string.Equals(d.Name.Trim(), BranchConsts.DirectorDepartmentName,
                                   StringComparison.OrdinalIgnoreCase))
                           ?? departments
                               .OrderByDescending(d => d.IsActive)
                               .FirstOrDefault(d => string.Equals(d.Code.Trim(), BranchConsts.DirectorDepartmentCode,
                                   StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                return existing;
            }

            var department = new Department(GuidGenerator.Create(), BranchConsts.DirectorDepartmentCode,
                BranchConsts.DirectorDepartmentName)
            {
                BranchId = branchId
            };
            return await _departmentRepository.InsertAsync(department, autoSave: true);
        }
    }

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

    private async Task<Dictionary<BranchAssignmentInput, List<IdentityRole>>> ValidateRowsAsync(
        IReadOnlyList<BranchAssignmentInput> rows,
        UserBranchAccess editor,
        IReadOnlyList<IdentityRole> roles,
        IReadOnlySet<Guid> directedBranchIds)
    {
        var resolved = new Dictionary<BranchAssignmentInput, List<IdentityRole>>();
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

            // Dòng của giám đốc chi nhánh được phép chưa có nhóm quyền (cấp sau ở màn Nhân viên).
            var isDirectorRow = row.BranchId.HasValue && directedBranchIds.Contains(row.BranchId.Value);
            if (row.RoleNames.Count == 0 && !isDirectorRow)
            {
                throw new ValidationException(FieldName, $"Chi nhánh {label}: chọn ít nhất 1 nhóm quyền.");
            }

            var rowRoles = new List<IdentityRole>();
            foreach (var name in row.RoleNames)
            {
                var role = ResolveRole(roles, row.BranchId, name);
                if (role == null)
                {
                    throw new ValidationException(FieldName, row.BranchId == null && !IsAdminRole(name)
                        ? AllBranchesAdminOnlyMessage
                        : $"Chi nhánh {label}: nhóm quyền \"{BranchRoleNames.ToDisplayName(name)}\" không tồn tại.");
                }

                if (row.BranchId == null && !IsAdminRole(role.Name))
                {
                    throw new ValidationException(FieldName, AllBranchesAdminOnlyMessage);
                }

                if (rowRoles.All(r => r.Id != role.Id))
                {
                    rowRoles.Add(role);
                }
            }

            resolved[row] = rowRoles;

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

        return resolved;
    }

    /// <summary>
    /// Chức vụ "Giám đốc chi nhánh" chỉ gán qua Quản lý chi nhánh:
    /// không được bỏ phân công / đổi chức vụ của giám đốc, không được tự đặt chức vụ này ở chi nhánh khác
    /// (dòng đã mang sẵn chức vụ này từ trước thì giữ nguyên được).
    /// </summary>
    private static void ValidateDirectorRows(
        IReadOnlyList<BranchAssignmentInput> rows,
        IReadOnlyList<UserBranchAssignment> preserved,
        IReadOnlyList<UserBranchAssignment> existing,
        IReadOnlyList<Branch> directedBranches)
    {
        var finalRows = rows.Select(r => (r.BranchId, Position: r.Position?.Trim()))
            .Concat(preserved.Select(p => (p.BranchId, Position: p.Position?.Trim())))
            .ToList();
        var hasAllBranches = finalRows.Any(r => r.BranchId == null);

        foreach (var branch in directedBranches)
        {
            if (hasAllBranches)
            {
                continue;
            }

            var row = finalRows.FirstOrDefault(r => r.BranchId == branch.Id);
            if (row == default || row.Position != BranchConsts.DirectorPosition)
            {
                throw new ValidationException(FieldName, DirectorLockedMessage(branch.Name));
            }
        }

        var directedIds = directedBranches.Select(b => b.Id).ToHashSet();
        var unchangedDirectorBranches = existing
            .Where(a => a.Position?.Trim() == BranchConsts.DirectorPosition)
            .Select(a => a.BranchId)
            .ToHashSet();
        if (rows.Any(r => r.Position?.Trim() == BranchConsts.DirectorPosition
                          && (r.BranchId == null || !directedIds.Contains(r.BranchId.Value))
                          && !unchangedDirectorBranches.Contains(r.BranchId)))
        {
            throw new ValidationException(FieldName,
                $"Chức vụ \"{BranchConsts.DirectorPosition}\" chỉ gán ở màn Quản lý chi nhánh.");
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

    private async Task<IdentityRole> FindRoleAsync(string roleName, Guid? branchId)
    {
        var role = ResolveRole(await _roleRepository.GetListAsync(), branchId, roleName);
        if (role == null)
        {
            throw new ValidationException("role", "Không tìm thấy nhóm quyền.");
        }

        return role;
    }

    /// <summary>
    /// Tìm nhóm quyền theo tên (tên hiển thị hoặc tên nội bộ) trong phạm vi dòng phân công tại
    /// <paramref name="branchId"/> (null = "Tất cả chi nhánh"): nhóm của chi nhánh đó, hoặc nhóm hệ thống.
    /// </summary>
    public static IdentityRole? ResolveRole(IEnumerable<IdentityRole> roles, Guid? branchId, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        name = name.Trim();
        var list = roles as IReadOnlyCollection<IdentityRole> ?? roles.ToList();
        if (branchId.HasValue)
        {
            var composed = BranchRoleNames.Compose(name, branchId.Value);
            var own = list.FirstOrDefault(r => string.Equals(r.Name, composed, StringComparison.OrdinalIgnoreCase));
            if (own != null)
            {
                return own;
            }
        }

        var exact = list.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
        return exact != null && BranchRoleNames.BelongsTo(exact.Name, branchId) ? exact : null;
    }

    /// <summary>Dòng chi nhánh chỉ dùng nhóm của chi nhánh đó (hoặc admin); dòng "Tất cả chi nhánh" chỉ dùng admin.</summary>
    private static void EnsureRoleFitsRow(IdentityRole role, Guid? branchId)
    {
        if (branchId == null && !IsAdminRole(role.Name))
        {
            throw new ValidationException("role", AllBranchesAdminOnlyMessage);
        }

        if (!BranchRoleNames.BelongsTo(role.Name, branchId))
        {
            throw new ValidationException("role", "Nhóm quyền không thuộc chi nhánh của phân công này.");
        }
    }

    public const string AllBranchesAdminOnlyMessage = "Dòng \"Tất cả chi nhánh\" chỉ được gán nhóm quyền admin.";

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
