using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Tìm user có 1 quyền tại 1 chi nhánh — theo quyền thật, KHÔNG theo tên nhóm quyền
/// (khách hàng tự tạo nhóm quyền với tên tuỳ ý, vd "QLCL", "Nhận mẫu - Trả kết quả").
/// <para>
/// Quyền hiệu lực tại chi nhánh = quyền của các nhóm quyền được phân ở dòng chi nhánh đó + dòng "Tất cả chi nhánh"
/// (giống <see cref="UserBranchAccess.GetRoleNames"/>) + quyền riêng của user tại chi nhánh (provider "UB").
/// User thuộc nhóm admin bị loại (admin có mọi quyền nhưng không phải người làm nghiệp vụ).
/// </para>
/// </summary>
public class BranchPermissionHolderFinder : ITransientDependency
{
    private const string RoleProviderName = "R";

    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IRepository<PermissionGrant, Guid> _grantRepository;

    public BranchPermissionHolderFinder(
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IIdentityRoleRepository roleRepository,
        IRepository<PermissionGrant, Guid> grantRepository)
    {
        _assignmentRepository = assignmentRepository;
        _roleRepository = roleRepository;
        _grantRepository = grantRepository;
    }

    /// <summary>
    /// Trong <paramref name="userIds"/>, những user có quyền <paramref name="permissionName"/> tại chi nhánh.
    /// <paramref name="branchId"/> = null (dữ liệu chưa gắn chi nhánh) → xét mọi chi nhánh user được phân.
    /// </summary>
    public async Task<HashSet<Guid>> FindAsync(IEnumerable<Guid> userIds, Guid? branchId, string permissionName)
    {
        var ids = userIds.Distinct().ToList();
        var result = new HashSet<Guid>();
        if (ids.Count == 0)
        {
            return result;
        }

        var query = await _assignmentRepository.WithDetailsAsync(a => a.Roles);
        var assignments = query
            .Where(a => ids.Contains(a.UserId) && (branchId == null || a.BranchId == null || a.BranchId == branchId))
            .ToList();
        if (assignments.Count == 0)
        {
            return result;
        }

        var roleIds = assignments.SelectMany(a => a.Roles).Select(r => r.RoleId).Distinct().ToList();
        var roleNameById = roleIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _roleRepository.GetListAsync(roleIds)).ToDictionary(r => r.Id, r => r.Name);

        var roleNames = roleNameById.Values.ToList();
        var grantedRoles = roleNames.Count == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _grantRepository.GetListAsync(g =>
                    g.Name == permissionName && g.ProviderName == RoleProviderName && roleNames.Contains(g.ProviderKey)))
                .Select(g => g.ProviderKey)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Quyền riêng của user lưu theo (user, chi nhánh) — chỉ ở chi nhánh cụ thể
        var userBranchKeys = assignments
            .SelectMany(a => branchId.HasValue
                ? new[] { (a.UserId, Branch: branchId.Value) }
                : a.BranchId.HasValue ? new[] { (a.UserId, Branch: a.BranchId.Value) } : Array.Empty<(Guid UserId, Guid Branch)>())
            .Distinct()
            .ToDictionary(x => BranchUserPermissions.Compose(x.UserId, x.Branch), x => x.UserId);
        var keyList = userBranchKeys.Keys.ToList();
        var usersWithOwnGrant = keyList.Count == 0
            ? new HashSet<Guid>()
            : (await _grantRepository.GetListAsync(g =>
                g.Name == permissionName && g.ProviderName == BranchUserPermissions.ProviderName && keyList.Contains(g.ProviderKey)))
                .Select(g => userBranchKeys[g.ProviderKey])
                .ToHashSet();

        foreach (var group in assignments.GroupBy(a => a.UserId))
        {
            var userRoleNames = group.SelectMany(a => a.Roles)
                .Select(r => roleNameById.TryGetValue(r.RoleId, out var n) ? n : null)
                .Where(n => n != null)
                .ToList();

            if (userRoleNames.Any(UserBranchAssignmentManager.IsAdminRole))
            {
                continue;
            }

            var hasPermission = userRoleNames.Any(n => grantedRoles.Contains(n!))
                                || usersWithOwnGrant.Contains(group.Key);
            if (hasPermission)
            {
                result.Add(group.Key);
            }
        }

        return result;
    }
}
