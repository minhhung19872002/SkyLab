using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace LabSpecimenManagement.Branches;

/// <summary>Phòng ban / chức vụ / nhóm quyền của 1 user tại 1 chi nhánh.</summary>
public class UserBranchProfile
{
    public Guid UserId { get; set; }

    /// <summary>User có làm việc tại chi nhánh (có dòng của chi nhánh hoặc dòng "Tất cả chi nhánh").</summary>
    public bool IsMember { get; set; }

    public Guid? DepartmentId { get; set; }
    public string? Position { get; set; }
    /// <summary>Tên hiển thị của nhóm quyền (đã bỏ hậu tố chi nhánh).</summary>
    public IReadOnlyList<string> RoleNames { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Đọc phòng ban/chức vụ/nhóm quyền của user theo chi nhánh (thay cho ExtraProperties "DepartmentId"/"Position"
/// vốn chỉ có 1 giá trị cho mọi chi nhánh).
/// <para>
/// Chi nhánh xét: tham số <c>branchId</c>, nếu không có thì chi nhánh đang chọn.
/// Khi không xác định được chi nhánh (đang xem "Tất cả chi nhánh", job nền) → lấy dòng phân công đầu tiên,
/// mọi user đều được coi là thành viên.
/// </para>
/// </summary>
public class UserBranchProfileProvider : ITransientDependency
{
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly ICurrentBranch _currentBranch;

    public UserBranchProfileProvider(
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<Branch, Guid> branchRepository,
        IIdentityRoleRepository roleRepository,
        ICurrentBranch currentBranch)
    {
        _assignmentRepository = assignmentRepository;
        _branchRepository = branchRepository;
        _roleRepository = roleRepository;
        _currentBranch = currentBranch;
    }

    /// <summary>Chi nhánh đang chọn (null khi xem tất cả / chưa có ngữ cảnh).</summary>
    public Guid? CurrentBranchId => _currentBranch.IsResolved && !_currentBranch.IsAllBranches ? _currentBranch.Id : null;

    public async Task<UserBranchProfile> GetAsync(IdentityUser user, Guid? branchId = null)
    {
        var result = await GetManyAsync(new[] { user }, branchId);
        return result[user.Id];
    }

    public async Task<Dictionary<Guid, UserBranchProfile>> GetManyAsync(IEnumerable<IdentityUser> users, Guid? branchId = null)
    {
        var userList = users.DistinctBy(u => u.Id).ToList();
        var userIds = userList.Select(u => u.Id).ToList();
        var targetBranch = branchId ?? CurrentBranchId;

        var query = await _assignmentRepository.WithDetailsAsync(a => a.Roles);
        var assignments = userIds.Count == 0
            ? new List<UserBranchAssignment>()
            : query.Where(a => userIds.Contains(a.UserId)).ToList();

        var roleIds = assignments.SelectMany(a => a.Roles).Select(r => r.RoleId).Distinct().ToList();
        var roleNames = roleIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _roleRepository.GetListAsync(roleIds)).ToDictionary(r => r.Id, r => BranchRoleNames.ToDisplayName(r.Name));

        var branchOrder = targetBranch.HasValue
            ? new Dictionary<Guid, int>()
            : (await _branchRepository.GetListAsync()).ToDictionary(b => b.Id, b => b.SortOrder);

        var byUser = assignments.GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.ToList());
        var result = new Dictionary<Guid, UserBranchProfile>();

        foreach (var user in userList)
        {
            result[user.Id] = byUser.TryGetValue(user.Id, out var rows)
                ? Build(user.Id, rows, targetBranch, roleNames, branchOrder)
                : new UserBranchProfile
                {
                    // Chưa được phân công: dùng thông tin cũ, chỉ coi là thành viên khi không xét chi nhánh cụ thể.
                    UserId = user.Id,
                    IsMember = !targetBranch.HasValue,
                    DepartmentId = user.GetProperty<Guid?>("DepartmentId"),
                    Position = user.GetProperty<string?>("Position")
                };
        }

        return result;
    }

    private static UserBranchProfile Build(
        Guid userId,
        List<UserBranchAssignment> rows,
        Guid? targetBranch,
        IReadOnlyDictionary<Guid, string> roleNames,
        IReadOnlyDictionary<Guid, int> branchOrder)
    {
        List<UserBranchAssignment> effective;
        UserBranchAssignment? primary;

        if (targetBranch.HasValue)
        {
            effective = rows.Where(a => a.BranchId == null || a.BranchId == targetBranch).ToList();
            primary = rows.FirstOrDefault(a => a.BranchId == targetBranch) ?? rows.FirstOrDefault(a => a.BranchId == null);
        }
        else
        {
            effective = rows;
            primary = rows
                .OrderBy(a => a.BranchId.HasValue ? 0 : 1)
                .ThenBy(a => a.BranchId.HasValue && branchOrder.TryGetValue(a.BranchId.Value, out var o) ? o : int.MaxValue)
                .First();
        }

        return new UserBranchProfile
        {
            UserId = userId,
            IsMember = primary != null,
            DepartmentId = primary?.DepartmentId,
            Position = primary?.Position,
            RoleNames = effective.SelectMany(a => a.Roles)
                .Where(r => roleNames.ContainsKey(r.RoleId))
                .Select(r => roleNames[r.RoleId])
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
    }
}
