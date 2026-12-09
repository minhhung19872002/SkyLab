using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Phân công một nhân viên làm việc tại một chi nhánh, kèm phòng ban, chức vụ và
/// các nhóm quyền áp dụng riêng tại chi nhánh đó.
/// <para><see cref="BranchId"/> = null nghĩa là "Tất cả chi nhánh" (kể cả chi nhánh tạo sau này).</para>
/// </summary>
public class UserBranchAssignment : AuditedAggregateRoot<Guid>
{
    public Guid UserId { get; private set; }

    /// <summary>null = Tất cả chi nhánh.</summary>
    public Guid? BranchId { get; private set; }

    public Guid? DepartmentId { get; set; }

    public string? Position { get; set; }

    public ICollection<UserBranchAssignmentRole> Roles { get; private set; } = new List<UserBranchAssignmentRole>();

    public bool IsAllBranches => BranchId == null;

    protected UserBranchAssignment()
    {
    }

    public UserBranchAssignment(Guid id, Guid userId, Guid? branchId) : base(id)
    {
        UserId = userId;
        BranchId = branchId;
    }

    public void SetRoles(IEnumerable<Guid> roleIds)
    {
        var target = roleIds.Distinct().ToHashSet();

        foreach (var removed in Roles.Where(r => !target.Contains(r.RoleId)).ToList())
        {
            Roles.Remove(removed);
        }

        foreach (var roleId in target.Where(id => Roles.All(r => r.RoleId != id)))
        {
            Roles.Add(new UserBranchAssignmentRole(Id, roleId));
        }
    }
}
