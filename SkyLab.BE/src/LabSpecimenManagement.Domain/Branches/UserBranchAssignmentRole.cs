using System;
using Volo.Abp.Domain.Entities;

namespace LabSpecimenManagement.Branches;

/// <summary>Nhóm quyền được gán cho một dòng phân công chi nhánh.</summary>
public class UserBranchAssignmentRole : Entity
{
    public Guid AssignmentId { get; private set; }
    public Guid RoleId { get; private set; }

    protected UserBranchAssignmentRole()
    {
    }

    public UserBranchAssignmentRole(Guid assignmentId, Guid roleId)
    {
        AssignmentId = assignmentId;
        RoleId = roleId;
    }

    public override object[] GetKeys() => new object[] { AssignmentId, RoleId };
}
