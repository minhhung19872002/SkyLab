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
        access.ResolveDefault().ShouldBe(((Guid?)null, false));
        access.ResolveDefault(Hcm.Id.ToString()).ShouldBe(((Guid?)null, false));
        access.ResolveDefault(BranchConsts.AllBranchesValue).ShouldBe(((Guid?)null, false));
    }

    // Bug 403: GĐ chi nhánh mới có dòng trống (không nhóm quyền) ở chi nhánh xếp trước,
    // nhóm quyền nằm ở chi nhánh xếp sau → mặc định phải là chi nhánh có nhóm quyền.
    [Fact]
    public void Default_Skips_Branches_Without_Roles()
    {
        var access = new UserBranchAccess(new[] { Row(Hcm.Id), Row(Dlk.Id, "QA") }, ActiveBranches);

        access.AccessibleBranches.ShouldBe(new[] { Hcm, Dlk });
        access.ResolveDefault().ShouldBe((Dlk.Id, false));
    }

    [Fact]
    public void Default_Falls_Back_To_First_Branch_When_No_Branch_Has_Roles()
    {
        var access = new UserBranchAccess(new[] { Row(Dlk.Id), Row(Hn.Id) }, ActiveBranches);

        access.ResolveDefault().ShouldBe((Dlk.Id, false));
    }

    [Fact]
    public void Preferred_Branch_Is_Used_When_Still_Valid()
    {
        var access = new UserBranchAccess(new[] { Row(Hcm.Id, "KTV"), Row(Dlk.Id, "QA") }, ActiveBranches);

        access.ResolveDefault(Dlk.Id.ToString()).ShouldBe((Dlk.Id, false));
        access.ResolveDefault($"  {Dlk.Id.ToString().ToUpperInvariant()} ").ShouldBe((Dlk.Id, false));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("khong-phai-guid")]
    [InlineData("all")] // nhân viên thường không được xem tất cả
    [InlineData("ALL")]
    public void Invalid_Preferred_Falls_Back_To_Default(string preferred)
    {
        var access = new UserBranchAccess(new[] { Row(Hcm.Id, "KTV"), Row(Dlk.Id, "QA") }, ActiveBranches);

        access.ResolveDefault(preferred).ShouldBe((Hcm.Id, false));
    }

    [Fact]
    public void Preferred_Branch_Is_Ignored_When_Not_Assigned_Inactive_Or_Without_Roles()
    {
        var inactive = new BranchInfo { Id = Guid.NewGuid(), Code = "OFF", Name = "Ngừng hoạt động", SortOrder = 0 };
        var access = new UserBranchAccess(
            new[] { Row(Hcm.Id), Row(Dlk.Id, "QA"), Row(inactive.Id, "QA") },
            ActiveBranches);

        access.ResolveDefault(Hn.Id.ToString()).ShouldBe((Dlk.Id, false));        // không được phân công
        access.ResolveDefault(inactive.Id.ToString()).ShouldBe((Dlk.Id, false));  // chi nhánh ngừng hoạt động / đã xoá
        access.ResolveDefault(Hcm.Id.ToString()).ShouldBe((Dlk.Id, false));       // có dòng nhưng không có nhóm quyền
    }

    [Fact]
    public void Preferred_Branch_Without_Roles_Is_Not_Used_Even_When_No_Branch_Has_Roles()
    {
        var access = new UserBranchAccess(new[] { Row(Hcm.Id), Row(Dlk.Id) }, ActiveBranches);

        // Không chi nhánh nào có nhóm quyền → về chi nhánh đầu như cũ
        access.ResolveDefault(Dlk.Id.ToString()).ShouldBe((Hcm.Id, false));
    }

    [Fact]
    public void All_Branches_User_Can_Prefer_Specific_Branch_Or_All()
    {
        var access = new UserBranchAccess(new[] { Row(null, "Viewer"), Row(Dlk.Id, "QA") }, ActiveBranches);

        access.ResolveDefault(Hn.Id.ToString()).ShouldBe((Hn.Id, false)); // nhóm quyền dòng "Tất cả" áp dụng ở mọi chi nhánh
        access.ResolveDefault("all").ShouldBe(((Guid?)null, true));
        access.ResolveDefault(Guid.NewGuid().ToString()).ShouldBe(((Guid?)null, true)); // chi nhánh không tồn tại
    }

    [Fact]
    public void Admin_At_Branch_Without_Roles_Falls_Back_To_All()
    {
        // admin nằm ở dòng HCM → ở HN không có nhóm quyền nào → không dùng HN, về "Tất cả chi nhánh"
        var access = new UserBranchAccess(new[] { Row(Hcm.Id, "admin") }, ActiveBranches);

        access.ResolveDefault(Hn.Id.ToString()).ShouldBe(((Guid?)null, true));
        access.ResolveDefault(Hcm.Id.ToString()).ShouldBe((Hcm.Id, false));
    }
}
