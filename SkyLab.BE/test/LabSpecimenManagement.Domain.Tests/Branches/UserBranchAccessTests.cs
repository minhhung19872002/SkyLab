using System;
using System.Collections.Generic;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.Branches;

public class UserBranchAccessTests
{
    private static readonly BranchInfo Hcm = new() { Id = Guid.NewGuid(), Code = "HCM", Name = "Hồ Chí Minh", SortOrder = 1 };
    private static readonly BranchInfo Dlk = new() { Id = Guid.NewGuid(), Code = "DLK", Name = "Đắk Lắk", SortOrder = 2 };
    private static readonly BranchInfo Hn = new() { Id = Guid.NewGuid(), Code = "HN", Name = "Hà Nội", SortOrder = 3 };
    private static readonly List<BranchInfo> ActiveBranches = new() { Hcm, Dlk, Hn };

    private static UserBranchAssignmentInfo Row(Guid? branchId, params string[] roles) =>
        new() { BranchId = branchId, RoleNames = new List<string>(roles) };

    [Fact]
    public void Staff_Sees_Only_Assigned_Branches_And_Branch_Roles()
    {
        var access = new UserBranchAccess(new[] { Row(Hcm.Id, "KTV"), Row(Dlk.Id, "QA") }, ActiveBranches);

        access.CanViewAllBranches.ShouldBeFalse();
        access.AccessibleBranches.ShouldBe(new[] { Hcm, Dlk });
        access.CanAccess(Hn.Id).ShouldBeFalse();
        access.GetRoleNames(Hcm.Id, false).ShouldBe(new[] { "KTV" });
        access.GetRoleNames(Dlk.Id, false).ShouldBe(new[] { "QA" });
        access.GetRoleNames(Hn.Id, false).ShouldBeEmpty();
        access.GetRoleNames(null, true).ShouldBeEmpty();
        access.ResolveDefault().ShouldBe((Hcm.Id, false));
    }

    [Fact]
    public void All_Branches_Row_Grants_All_Mode_And_Applies_At_Every_Branch()
    {
        var access = new UserBranchAccess(new[] { Row(null, "Viewer"), Row(Dlk.Id, "QA") }, ActiveBranches);

        access.CanViewAllBranches.ShouldBeTrue();
        access.IsSystemAdmin.ShouldBeFalse();
        access.AccessibleBranches.Count.ShouldBe(3);
        access.GetRoleNames(Hn.Id, false).ShouldBe(new[] { "Viewer" });
        access.GetRoleNames(Dlk.Id, false).ShouldBe(new[] { "Viewer", "QA" }, ignoreOrder: true);
        access.GetRoleNames(null, true).ShouldBe(new[] { "Viewer", "QA" }, ignoreOrder: true);
        access.ResolveDefault().ShouldBe(((Guid?)null, true));
    }

    [Fact]
    public void Admin_Role_At_Any_Branch_Can_View_All()
    {
        var access = new UserBranchAccess(new[] { Row(Hcm.Id, "admin") }, ActiveBranches);

        access.IsSystemAdmin.ShouldBeTrue();
        access.CanViewAllBranches.ShouldBeTrue();
        access.CanAccess(Hn.Id).ShouldBeTrue();
    }

    [Fact]
    public void Inactive_Branch_Is_Not_Accessible()
    {
        var access = new UserBranchAccess(new[] { Row(Hn.Id, "KTV") }, new List<BranchInfo> { Hcm, Dlk });

        access.AccessibleBranches.ShouldBeEmpty();
        access.GetRoleNames(Hn.Id, false).ShouldBeEmpty();
        access.ResolveDefault().ShouldBe(((Guid?)null, false));
    }

    [Fact]
    public void User_Without_Assignment_Has_No_Branch_And_No_Roles()
    {
        var access = new UserBranchAccess(Array.Empty<UserBranchAssignmentInfo>(), ActiveBranches);

        access.AccessibleBranches.ShouldBeEmpty();
        access.CanViewAllBranches.ShouldBeFalse();
        access.GetRoleNames(Hcm.Id, false).ShouldBeEmpty();
    }
}
