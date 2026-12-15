using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using LabSpecimenManagement.Auth;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Employees;
using LabSpecimenManagement.TemporaryAccess;
using Shouldly;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Security.Claims;
using Xunit;
using EntityNotFoundException = LabSpecimenManagement.Common.Exceptions.EntityNotFoundException;
using ValidationException = LabSpecimenManagement.Common.Exceptions.ValidationException;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Quyền riêng của nhân viên tách theo chi nhánh (provider "UB"): chỉ có hiệu lực ở chi nhánh đã cấp,
/// "Tất cả chi nhánh" = hợp quyền và chỉ xem; bỏ phân công / xoá tài khoản thì thu hồi;
/// chuyển dữ liệu cũ (provider "U", lịch trực chưa có chi nhánh) sang từng chi nhánh.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class BranchUserPermissionTests : BranchScopedTestBase
{
    private readonly IEmployeeAppService _employeeAppService;
    private readonly IAuthAppService _authAppService;
    private readonly UserBranchAssignmentManager _assignmentManager;
    private readonly BranchUserPermissionSplitter _splitter;
    private readonly BranchUserPermissionValueProvider _valueProvider;
    private readonly IPermissionDefinitionManager _permissionDefinitionManager;
    private readonly IPermissionGrantRepository _grantRepository;
    private readonly IRepository<TemporaryAccessGrant, Guid> _temporaryGrantRepository;
    private readonly IDataFilter _dataFilter;

    public BranchUserPermissionTests()
    {
        _employeeAppService = GetRequiredService<IEmployeeAppService>();
        _authAppService = GetRequiredService<IAuthAppService>();
        _assignmentManager = GetRequiredService<UserBranchAssignmentManager>();
        _splitter = GetRequiredService<BranchUserPermissionSplitter>();
        _valueProvider = GetRequiredService<BranchUserPermissionValueProvider>();
        _permissionDefinitionManager = GetRequiredService<IPermissionDefinitionManager>();
        _grantRepository = GetRequiredService<IPermissionGrantRepository>();
        _temporaryGrantRepository = GetRequiredService<IRepository<TemporaryAccessGrant, Guid>>();
        _dataFilter = GetRequiredService<IDataFilter>();
    }

    #region Helpers

    private static UpdateUserPermissionsInput Permissions(params string[] names) => new() { Permissions = names.ToList() };

    private static HashSet<string> GrantedNames(IEnumerable<LabSpecimenManagement.RoleManagement.PermissionGroupDto> groups) =>
        groups.SelectMany(g => g.Permissions).Where(p => p.IsGranted).Select(p => p.Name).ToHashSet();

    private Task GrantAsync(Guid userId, Guid branchId, params string[] names) =>
        WithUnitOfWorkAsync(() => UserPermissionManager.SetAsync(userId, branchId, names));

    private Task InsertLegacyGrantsAsync(Guid userId, params string[] names) =>
        WithUnitOfWorkAsync(async () =>
        {
            foreach (var name in names)
            {
                await _grantRepository.InsertAsync(
                    new PermissionGrant(Guid.NewGuid(), name, BranchUserPermissionSplitter.LegacyUserProviderName, userId.ToString()),
                    autoSave: true);
            }
        });

    private Task<List<PermissionGrant>> GetLegacyGrantsAsync(Guid userId) =>
        WithUnitOfWorkAsync(() => _grantRepository.GetListAsync(BranchUserPermissionSplitter.LegacyUserProviderName, userId.ToString()));

    private async Task<PermissionGrantResult> CheckAsync(Guid userId, string permission)
    {
        var definition = await _permissionDefinitionManager.GetOrNullAsync(permission);
        definition.ShouldNotBeNull();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim> { new(AbpClaimTypes.UserId, userId.ToString()) }));
        return await WithUnitOfWorkAsync(() => _valueProvider.CheckAsync(new PermissionValueCheckContext(definition, principal)));
    }

    /// <summary>Lịch trực kiểu cũ (chưa có chi nhánh) — chèn ngoài ngữ cảnh request.</summary>
    private async Task<TemporaryAccessGrant> InsertLegacyTemporaryGrantAsync(
        Guid? userId, Guid? externalUserId, GrantStatus status = GrantStatus.Active)
    {
        var grant = new TemporaryAccessGrant
        {
            EmployeeType = externalUserId.HasValue ? TemporaryEmployeeType.External : TemporaryEmployeeType.Internal,
            UserId = userId,
            ExternalUserId = externalUserId,
            EmployeeFullName = "Lịch trực cũ",
            StartDate = DateTime.Today,
            ExpiryDate = status == GrantStatus.Active ? DateTime.Today.AddDays(3) : DateTime.Today.AddDays(-3),
            SelectedModules = JsonSerializer.Serialize(new[] { "BaoGia" }),
            GrantedPermissions = JsonSerializer.Serialize(new[] { SomePermission }),
            Status = status,
        };
        await WithUnitOfWorkAsync(() => _temporaryGrantRepository.InsertAsync(grant, autoSave: true));
        (await GetTemporaryGrantsAsync(userId ?? externalUserId!.Value)).Single(g => g.Id == grant.Id).BranchId.ShouldBeNull();
        return grant;
    }

    private Task<List<TemporaryAccessGrant>> GetTemporaryGrantsAsync(Guid userId) =>
        WithUnitOfWorkAsync(async () =>
        {
            using (_dataFilter.Disable<IMultiBranch>())
            {
                return await _temporaryGrantRepository.GetListAsync(g => g.UserId == userId || g.ExternalUserId == userId);
            }
        });

    #endregion

    #region Phân quyền riêng ở Quản lý nhân viên

    [Fact]
    public async Task Personal_Permissions_Are_Saved_Per_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);

        using (InBranch(a.Id))
        {
            await _employeeAppService.UpdateUserPermissionsAsync(user.Id, Permissions(SomePermission));
        }

        using (InBranch(b.Id))
        {
            await _employeeAppService.UpdateUserPermissionsAsync(user.Id, Permissions(OtherPermission));
        }

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(new[] { SomePermission }, ignoreOrder: true);
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBe(new[] { OtherPermission }, ignoreOrder: true);
        (await WithUnitOfWorkAsync(() => _grantRepository.GetListAsync("U", user.Id.ToString()))).ShouldBeEmpty();

        using (InBranch(a.Id))
        {
            var granted = GrantedNames(await _employeeAppService.GetUserPermissionsAsync(user.Id));
            granted.ShouldContain(SomePermission);
            granted.ShouldNotContain(OtherPermission);

            var full = await _employeeAppService.GetUserFullPermissionsAsync(user.Id);
            full.EffectivePermissions.ShouldContain(SomePermission);
            full.EffectivePermissions.ShouldNotContain(OtherPermission);
        }

        // "Tất cả chi nhánh": hợp quyền riêng ở mọi chi nhánh (chỉ xem)
        using (InAllBranches())
        {
            var granted = GrantedNames(await _employeeAppService.GetUserPermissionsAsync(user.Id));
            granted.ShouldContain(SomePermission);
            granted.ShouldContain(OtherPermission);
        }

        // Bỏ hết quyền ở A không đụng tới B
        using (InBranch(a.Id))
        {
            await _employeeAppService.UpdateUserPermissionsAsync(user.Id, Permissions());
        }

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBe(new[] { OtherPermission }, ignoreOrder: true);
    }

    [Fact]
    public async Task Personal_Permissions_Cannot_Be_Edited_In_All_Branches_Mode()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);

        using (InAllBranches())
        {
            var ex = await Should.ThrowAsync<ValidationException>(() =>
                _employeeAppService.UpdateUserPermissionsAsync(user.Id, Permissions(SomePermission)));
            ex.Message.ShouldContain("chọn 1 chi nhánh cụ thể");
        }

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Personal_Permissions_Cannot_Be_Set_At_Branch_Where_Employee_Does_Not_Work()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);

        using (InBranch(b.Id))
        {
            var ex = await Should.ThrowAsync<Exception>(() =>
                _employeeAppService.UpdateUserPermissionsAsync(user.Id, Permissions(SomePermission)));
            (ex is ValidationException or EntityNotFoundException).ShouldBeTrue(ex.GetType().Name);
        }

        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Employee_With_All_Branches_Row_Can_Get_Personal_Permissions_At_Any_Branch()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync((Guid?)null);

        using (InBranch(a.Id))
        {
            await _employeeAppService.UpdateUserPermissionsAsync(user.Id, Permissions(SomePermission));
        }

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(new[] { SomePermission }, ignoreOrder: true);
    }

    #endregion

    #region Quyền hiệu lực khi đăng nhập

    [Fact]
    public async Task Permission_Checker_Uses_Personal_Permissions_Of_Current_Branch_Only()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var allRowUser = await CreateUserAsync((Guid?)null);
        await GrantAsync(user.Id, a.Id, SomePermission);
        await GrantAsync(allRowUser.Id, b.Id, SomePermission);

        using (InBranch(a.Id))
        {
            (await CheckAsync(user.Id, SomePermission)).ShouldBe(PermissionGrantResult.Granted);
            (await CheckAsync(allRowUser.Id, SomePermission)).ShouldBe(PermissionGrantResult.Undefined);
        }

        using (InBranch(b.Id))
        {
            (await CheckAsync(user.Id, SomePermission)).ShouldBe(PermissionGrantResult.Undefined);
            (await CheckAsync(allRowUser.Id, SomePermission)).ShouldBe(PermissionGrantResult.Granted);
        }

        // Nhân viên 2 chi nhánh (không có dòng "Tất cả") không xem được "Tất cả chi nhánh" → không có quyền riêng nào
        using (InAllBranches())
        {
            (await CheckAsync(user.Id, SomePermission)).ShouldBe(PermissionGrantResult.Undefined);
            (await CheckAsync(allRowUser.Id, SomePermission)).ShouldBe(PermissionGrantResult.Granted);
        }

        // Chi nhánh không được vào → bỏ qua dù có dữ liệu
        var c = await CreateBranchAsync();
        await GrantAsync(user.Id, c.Id, OtherPermission);
        using (InBranch(c.Id))
        {
            (await CheckAsync(user.Id, OtherPermission)).ShouldBe(PermissionGrantResult.Undefined);
        }
    }

    [Fact]
    public async Task Current_User_Permissions_Follow_Selected_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        await GrantAsync(user.Id, a.Id, SomePermission);
        await GrantAsync(user.Id, b.Id, OtherPermission);

        using (AsUser(user.Id))
        {
            using (InBranch(a.Id))
            {
                var dto = await _authAppService.GetCurrentUserAsync();
                dto.Permissions.ShouldContain(SomePermission);
                dto.Permissions.ShouldNotContain(OtherPermission);
            }

            using (InBranch(b.Id))
            {
                var dto = await _authAppService.GetCurrentUserAsync();
                dto.Permissions.ShouldContain(OtherPermission);
                dto.Permissions.ShouldNotContain(SomePermission);
            }
        }
    }

    #endregion

    #region Bỏ phân công / xoá tài khoản

    [Fact]
    public async Task Removing_Branch_Assignment_Revokes_Personal_And_Temporary_Permissions_There()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var deptA = await CreateDepartmentAsync(a.Id);
        var roleA = await CreateBranchRoleAsync(a.Id);
        var user = await CreateUserAsync(a.Id, b.Id);
        await GrantAsync(user.Id, a.Id, SomePermission);
        await GrantAsync(user.Id, b.Id, SomePermission, OtherPermission);

        var grantA = await InsertLegacyTemporaryGrantAsync(user.Id, null);
        var grantB = await InsertLegacyTemporaryGrantAsync(user.Id, null);
        await WithUnitOfWorkAsync(async () =>
        {
            using (_dataFilter.Disable<IMultiBranch>())
            {
                var ga = await _temporaryGrantRepository.GetAsync(grantA.Id);
                ga.BranchId = a.Id;
                var gb = await _temporaryGrantRepository.GetAsync(grantB.Id);
                gb.BranchId = b.Id;
                await _temporaryGrantRepository.UpdateManyAsync(new[] { ga, gb }, autoSave: true);
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            var editor = await AccessProvider.GetAsync(CurrentUserId);
            var saved = await UserRepository.GetAsync(user.Id);
            await _assignmentManager.ReplaceAsync(saved,
                new List<BranchAssignmentInput> { new() { BranchId = a.Id, DepartmentId = deptA.Id, RoleNames = { roleA.Name } } }, editor);
        });

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(new[] { SomePermission }, ignoreOrder: true);
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBeEmpty();

        var grants = await GetTemporaryGrantsAsync(user.Id);
        grants.Single(g => g.Id == grantA.Id).Status.ShouldBe(GrantStatus.Active);
        grants.Single(g => g.Id == grantB.Id).Status.ShouldBe(GrantStatus.Expired);
    }

    [Fact]
    public async Task Changing_To_All_Branches_Row_Keeps_Personal_Permissions()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);
        await GrantAsync(user.Id, a.Id, SomePermission);

        await WithUnitOfWorkAsync(async () =>
        {
            var editor = await AccessProvider.GetAsync(CurrentUserId);
            var saved = await UserRepository.GetAsync(user.Id);
            await _assignmentManager.ReplaceAsync(saved, new List<BranchAssignmentInput> { new() { BranchId = null, RoleNames = { UserBranchAccess.SystemAdminRole } } }, editor);
        });

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(new[] { SomePermission }, ignoreOrder: true);
    }

    [Fact]
    public async Task Deleting_Employee_Revokes_Personal_Permissions_At_Every_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        await GrantAsync(user.Id, a.Id, SomePermission);
        await GrantAsync(user.Id, b.Id, OtherPermission);

        using (InBranch(a.Id))
        {
            await _employeeAppService.DeleteAsync(user.Id);
        }

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Branch_Editor_Removing_Employee_Only_Revokes_Own_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var editor = await CreateUserAsync(a.Id);
        var user = await CreateUserAsync(a.Id, b.Id);
        await GrantAsync(user.Id, a.Id, SomePermission);
        await GrantAsync(user.Id, b.Id, OtherPermission);

        using (AsUser(editor.Id))
        using (InBranch(a.Id))
        {
            await _employeeAppService.DeleteAsync(user.Id);
        }

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBe(new[] { OtherPermission }, ignoreOrder: true);
        (await WithUnitOfWorkAsync(() => UserRepository.FindAsync(user.Id))).ShouldNotBeNull();
    }

    #endregion

    #region Chuyển dữ liệu cũ

    [Fact]
    public async Task Splitter_Copies_Legacy_Personal_Permissions_To_Each_Assigned_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var c = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        await GrantAsync(user.Id, a.Id, SomePermission); // đã có sẵn → không nhân đôi
        await InsertLegacyGrantsAsync(user.Id, SomePermission, OtherPermission);

        var result = await _splitter.SplitAsync();

        result.SkippedUsers.ShouldNotContain(user.Id);
        (await GetLegacyGrantsAsync(user.Id)).ShouldBeEmpty();
        (await WithUnitOfWorkAsync(() => UserPermissionManager.GetGrantsAsync(user.Id, a.Id)))
            .Select(g => g.Name).ShouldBe(new[] { SomePermission, OtherPermission }, ignoreOrder: true);
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBe(new[] { SomePermission, OtherPermission }, ignoreOrder: true);
        (await GetBranchPermissionsAsync(user.Id, c.Id)).ShouldBeEmpty();

        // Chạy lại: không đổi gì
        await _splitter.SplitAsync();
        (await WithUnitOfWorkAsync(() => UserPermissionManager.GetGrantsAsync(user.Id, a.Id))).Count.ShouldBe(2);
        (await GetBranchPermissionsAsync(user.Id, b.Id)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Splitter_Copies_All_Branches_Row_To_Every_Branch_Including_Inactive()
    {
        var a = await CreateBranchAsync();
        var inactive = await CreateBranchAsync(isActive: false);
        var deleted = await CreateBranchAsync();
        await WithUnitOfWorkAsync(() => BranchRepository.DeleteAsync(deleted.Id, autoSave: true));
        var user = await CreateUserAsync((Guid?)null);
        await InsertLegacyGrantsAsync(user.Id, SomePermission);

        await _splitter.SplitAsync();

        (await GetLegacyGrantsAsync(user.Id)).ShouldBeEmpty();
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldContain(SomePermission);
        (await GetBranchPermissionsAsync(user.Id, inactive.Id)).ShouldContain(SomePermission);
        (await GetBranchPermissionsAsync(user.Id, deleted.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Splitter_Keeps_Legacy_Permissions_Of_Unassigned_User()
    {
        await CreateBranchAsync();
        var user = await CreateUserAsync();
        await InsertLegacyGrantsAsync(user.Id, SomePermission);

        var result = await _splitter.SplitAsync();

        result.SkippedUsers.ShouldContain(user.Id);
        (await GetLegacyGrantsAsync(user.Id)).Select(g => g.Name).ShouldBe(new[] { SomePermission });
    }

    [Fact]
    public async Task Splitter_Assigns_And_Clones_Legacy_Temporary_Grants()
    {
        var first = await CreateBranchAsync(sortOrder: -1000);
        var second = await CreateBranchAsync(sortOrder: -999);
        var user = await CreateUserAsync(second.Id, first.Id);
        var active = await InsertLegacyTemporaryGrantAsync(user.Id, null);
        var expired = await InsertLegacyTemporaryGrantAsync(user.Id, null, GrantStatus.Expired);

        await _splitter.SplitAsync();

        var grants = await GetTemporaryGrantsAsync(user.Id);
        grants.ShouldAllBe(g => g.BranchId != null);

        // Còn hiệu lực: bản gốc ở chi nhánh đầu tiên, bản sao ở chi nhánh còn lại (giữ nguyên nội dung)
        var original = grants.Single(g => g.Id == active.Id);
        original.BranchId.ShouldBe(first.Id);
        original.BranchName.ShouldBe(first.Name);
        original.BranchCode.ShouldBe(first.Code);
        var clone = grants.Single(g => g.Id != active.Id && g.Id != expired.Id);
        clone.BranchId.ShouldBe(second.Id);
        clone.BranchName.ShouldBe(second.Name);
        clone.Status.ShouldBe(GrantStatus.Active);
        clone.SelectedModules.ShouldBe(original.SelectedModules);
        clone.GrantedPermissions.ShouldBe(original.GrantedPermissions);
        clone.ExpiryDate.ShouldBe(original.ExpiryDate);

        // Đã hết hạn: chỉ gán chi nhánh, không nhân bản
        grants.Single(g => g.Id == expired.Id).BranchId.ShouldBe(first.Id);
        grants.Count.ShouldBe(3);

        // Chạy lại: không nhân bản thêm
        await _splitter.SplitAsync();
        (await GetTemporaryGrantsAsync(user.Id)).Count.ShouldBe(3);
    }

    [Fact]
    public async Task Splitter_Assigns_Unassigned_External_Account_To_A_Branch()
    {
        await CreateBranchAsync();
        var external = await CreateUserAsync();
        var grant = await InsertLegacyTemporaryGrantAsync(null, external.Id);
        await InsertLegacyGrantsAsync(external.Id, SomePermission);

        var result = await _splitter.SplitAsync();

        result.SkippedUsers.ShouldNotContain(external.Id);
        var assignments = await WithUnitOfWorkAsync(() => AssignmentRepository.GetListAsync(x => x.UserId == external.Id));
        var assignment = assignments.ShouldHaveSingleItem();
        assignment.BranchId.ShouldNotBeNull();
        assignment.Roles.ShouldBeEmpty();

        var saved = (await GetTemporaryGrantsAsync(external.Id)).ShouldHaveSingleItem();
        saved.Id.ShouldBe(grant.Id);
        saved.BranchId.ShouldBe(assignment.BranchId);
        (await GetBranchPermissionsAsync(external.Id, assignment.BranchId!.Value)).ShouldContain(SomePermission);
        (await GetLegacyGrantsAsync(external.Id)).ShouldBeEmpty();
    }

    #endregion
}
