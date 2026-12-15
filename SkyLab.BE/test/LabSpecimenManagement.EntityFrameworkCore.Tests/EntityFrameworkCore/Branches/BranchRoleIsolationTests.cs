using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Employees;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.RoleManagement;
using LabSpecimenManagement.Shared;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using EntityNotFoundException = LabSpecimenManagement.Common.Exceptions.EntityNotFoundException;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Security.Claims;
using Volo.Abp.Validation;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Nhóm quyền tách theo chi nhánh: nhân viên chi nhánh A không thấy/sửa/xoá nhóm quyền của chi nhánh B,
/// "Tất cả chi nhánh" chỉ xem, tên nhóm được trùng giữa các chi nhánh, phân công chỉ dùng nhóm của đúng chi nhánh,
/// và chuyển dữ liệu cũ (nhóm dùng chung → bản sao từng chi nhánh).
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class BranchRoleIsolationTests : LabSpecimenManagementEntityFrameworkCoreTestBase, IAsyncLifetime
{
    /// <summary>User trong FakeCurrentPrincipalAccessor.</summary>
    private static readonly Guid CurrentUserId = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");

    private readonly IRoleManagementAppService _roleAppService;
    private readonly IEmployeeAppService _employeeAppService;
    private readonly UserBranchAssignmentManager _assignmentManager;
    private readonly BranchRoleSplitter _splitter;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IPermissionManager _permissionManager;
    private readonly IPermissionGrantRepository _grantRepository;
    private readonly ICurrentBranch _currentBranch;
    private readonly ICurrentPrincipalAccessor _principalAccessor;
    private readonly IUserBranchAccessProvider _accessProvider;
    private readonly IDataFilter _dataFilter;

    private static readonly string SomePermission = PermissionGroupConfigs.All[0].Permissions[0].PermissionName;
    private static readonly string OtherPermission = PermissionGroupConfigs.All[0].Permissions[1].PermissionName;

    public BranchRoleIsolationTests()
    {
        _roleAppService = GetRequiredService<IRoleManagementAppService>();
        _employeeAppService = GetRequiredService<IEmployeeAppService>();
        _assignmentManager = GetRequiredService<UserBranchAssignmentManager>();
        _splitter = GetRequiredService<BranchRoleSplitter>();
        _branchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        _departmentRepository = GetRequiredService<IRepository<Department, Guid>>();
        _assignmentRepository = GetRequiredService<IRepository<UserBranchAssignment, Guid>>();
        _userRepository = GetRequiredService<IRepository<IdentityUser, Guid>>();
        _roleRepository = GetRequiredService<IIdentityRoleRepository>();
        _userManager = GetRequiredService<IdentityUserManager>();
        _permissionManager = GetRequiredService<IPermissionManager>();
        _grantRepository = GetRequiredService<IPermissionGrantRepository>();
        _currentBranch = GetRequiredService<ICurrentBranch>();
        _principalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
        _accessProvider = GetRequiredService<IUserBranchAccessProvider>();
        _dataFilter = GetRequiredService<IDataFilter>();
    }

    public async Task InitializeAsync()
    {
        await EnsureCurrentUserIsAdminAsync();
        await _accessProvider.ClearUserCacheAsync(CurrentUserId);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    #region Helpers

    private IDisposable AsUser(Guid userId) => _principalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity(
        new List<Claim> { new(AbpClaimTypes.UserId, userId.ToString()) })));

    private IDisposable InBranch(Guid branchId) => _currentBranch.Change(branchId);

    private IDisposable InAllBranches() => _currentBranch.Change(null, isAllBranches: true);

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    /// <summary>Lỗi nhập liệu: chặn ở DTO (AbpValidationException) hoặc ở service (ValidationException).</summary>
    private static async Task ShouldFailValidationAsync(Func<Task> action)
    {
        var ex = await Should.ThrowAsync<Exception>(action);
        (ex is ValidationException or AbpValidationException).ShouldBeTrue(ex.GetType().Name);
    }

    private static GetRolesInput AllRoles(string? filter = null) => new() { MaxResultCount = 1000, Filter = filter };

    private async Task<Branch> CreateBranchAsync(bool isActive = true)
    {
        var suffix = Suffix();
        var branch = new Branch(Guid.NewGuid(), "R" + suffix, "CN " + suffix) { IsActive = isActive };
        await WithUnitOfWorkAsync(() => _branchRepository.InsertAsync(branch, autoSave: true));
        return branch;
    }

    private async Task<Department> CreateDepartmentAsync(Guid branchId)
    {
        var department = new Department(Guid.NewGuid(), "D" + Suffix(), "Phòng " + Suffix()) { BranchId = branchId };
        await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(department, autoSave: true));
        return department;
    }

    /// <summary>Nhóm quyền thuộc chi nhánh (null = nhóm dùng chung kiểu cũ / nhóm hệ thống).</summary>
    private async Task<IdentityRole> CreateRoleAsync(string displayName, Guid? branchId)
    {
        var name = branchId.HasValue ? BranchRoleNames.Compose(displayName, branchId.Value) : displayName;
        var role = new IdentityRole(Guid.NewGuid(), name);
        await WithUnitOfWorkAsync(() => _roleRepository.InsertAsync(role, autoSave: true));
        return role;
    }

    private Task<IdentityRole?> FindRoleAsync(Guid id) =>
        WithUnitOfWorkAsync(() => _roleRepository.FindAsync(id));

    private Task<IdentityRole?> FindRoleByNameAsync(string name) =>
        WithUnitOfWorkAsync(() => _roleRepository.FindByNormalizedNameAsync(name.ToUpperInvariant()));

    /// <summary>User với các dòng phân công (mỗi dòng: chi nhánh, phòng ban, nhóm quyền); đồng bộ AbpUserRoles.</summary>
    private async Task<IdentityUser> CreateUserAsync(params (Guid? BranchId, Guid? DepartmentId, IdentityRole[] Roles)[] rows)
    {
        var suffix = Suffix().ToLowerInvariant();
        var user = new IdentityUser(Guid.NewGuid(), "r" + suffix, "r" + suffix + "@test.local") { Name = "NV " + suffix };
        await WithUnitOfWorkAsync(async () =>
        {
            await _userRepository.InsertAsync(user, autoSave: true);
            foreach (var row in rows)
            {
                var assignment = new UserBranchAssignment(Guid.NewGuid(), user.Id, row.BranchId) { DepartmentId = row.DepartmentId };
                assignment.SetRoles(row.Roles.Select(r => r.Id));
                await _assignmentRepository.InsertAsync(assignment, autoSave: true);
            }

            var saved = await _userManager.GetByIdAsync(user.Id);
            foreach (var roleName in rows.SelectMany(r => r.Roles).Select(r => r.Name).Distinct())
            {
                (await _userManager.AddToRoleAsync(saved, roleName)).Succeeded.ShouldBeTrue();
            }
        });
        return user;
    }

    private Task<List<UserBranchAssignment>> GetAssignmentsAsync(Guid userId) =>
        WithUnitOfWorkAsync(() => _assignmentManager.GetListAsync(userId));

    private Task<IList<string>> GetAbpRoleNamesAsync(Guid userId) =>
        WithUnitOfWorkAsync(async () => await _userManager.GetRolesAsync(await _userManager.GetByIdAsync(userId)));

    private Task SoftDeleteBranchAsync(Guid branchId) =>
        WithUnitOfWorkAsync(() => _branchRepository.DeleteAsync(branchId, autoSave: true));

    /// <summary>Kịch bản QC: chi nhánh A, B; nhân viên A (nhóm "Giám đốc" của A) và nhóm quyền của B.</summary>
    private async Task<Scenario> CreateScenarioAsync()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var deptA = await CreateDepartmentAsync(a.Id);
        var deptB = await CreateDepartmentAsync(b.Id);
        var directorA = await CreateRoleAsync("Giám đốc", a.Id);
        var directorB = await CreateRoleAsync("Giám đốc", b.Id);
        var roleB = await CreateRoleAsync("TEST_Nhóm quyền CN B", b.Id);
        var editorA = await CreateUserAsync((a.Id, deptA.Id, new[] { directorA }));
        return new Scenario(a, b, deptA, deptB, directorA, directorB, roleB, editorA);
    }

    private sealed record Scenario(
        Branch A, Branch B, Department DeptA, Department DeptB,
        IdentityRole DirectorA, IdentityRole DirectorB, IdentityRole RoleB, IdentityUser EditorA);

    #endregion

    #region Phạm vi nhóm quyền (bug QC)

    [Fact]
    public async Task Branch_User_Only_Sees_Roles_Of_Own_Branch()
    {
        var s = await CreateScenarioAsync();

        using (AsUser(s.EditorA.Id))
        using (InBranch(s.A.Id))
        {
            var list = await _roleAppService.GetListAsync(AllRoles());
            list.Items.ShouldAllBe(r => r.BranchId == s.A.Id);
            list.TotalCount.ShouldBe(list.Items.Count);
            list.Items.ShouldNotContain(r => r.Id == s.RoleB.Id || r.Id == s.DirectorB.Id);
            list.Items.ShouldNotContain(r => r.Name == UserBranchAccess.SystemAdminRole);

            var director = list.Items.Single(r => r.Id == s.DirectorA.Id);
            director.Name.ShouldBe("Giám đốc");
            director.NormalizedName.ShouldBe("GIÁM ĐỐC");
            director.BranchName.ShouldBe(s.A.Name);
            director.UserCount.ShouldBe(1);

            (await _roleAppService.GetListAsync(AllRoles("TEST_Nhóm"))).Items
                .ShouldNotContain(r => r.Id == s.RoleB.Id);
        }

        // Chưa chọn chi nhánh (request chưa qua middleware) cũng không lộ nhóm của B
        using (AsUser(s.EditorA.Id))
        {
            (await _roleAppService.GetListAsync(AllRoles())).Items.ShouldAllBe(r => r.BranchId == s.A.Id);
        }
    }

    [Fact]
    public async Task Branch_User_Cannot_Touch_Roles_Of_Other_Branch()
    {
        var s = await CreateScenarioAsync();
        var userB = await CreateUserAsync((s.B.Id, s.DeptB.Id, new[] { s.DirectorB }));
        await WithUnitOfWorkAsync(() => _permissionManager.SetForRoleAsync(s.RoleB.Name, SomePermission, true));

        using (AsUser(s.EditorA.Id))
        using (InBranch(s.A.Id))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.GetAsync(s.RoleB.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.GetRolePermissionsAsync(s.RoleB.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.GetRoleUsersAsync(s.RoleB.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.GetAvailableUsersAsync(s.RoleB.Id, null));

            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.DeleteAsync(s.RoleB.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _roleAppService.UpdateAsync(s.RoleB.Id, new UpdateRoleInput { Name = "Đổi tên" }));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _roleAppService.UpdateRolePermissionsAsync(s.RoleB.Id, new UpdateRolePermissionsInput()));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _roleAppService.AddUserToRoleAsync(s.RoleB.Id, userB.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _roleAppService.RemoveUserFromRoleAsync(s.DirectorB.Id, userB.Id));
        }

        // Giả mạo header chi nhánh B (không được phân công) cũng bị chặn
        using (AsUser(s.EditorA.Id))
        using (InBranch(s.B.Id))
        {
            (await _roleAppService.GetListAsync(AllRoles())).Items.ShouldBeEmpty();
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.DeleteAsync(s.RoleB.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _roleAppService.CreateAsync(new CreateRoleInput { Name = "Chen ngang" }));
        }

        // Nhóm của B còn nguyên, quyền còn nguyên
        var roleB = await FindRoleAsync(s.RoleB.Id);
        roleB.ShouldNotBeNull();
        roleB!.Name.ShouldBe(s.RoleB.Name);
        (await WithUnitOfWorkAsync(() => _permissionManager.GetForRoleAsync(s.RoleB.Name, SomePermission))).IsGranted.ShouldBeTrue();
        (await GetAssignmentsAsync(userB.Id)).Single().Roles.Single().RoleId.ShouldBe(s.DirectorB.Id);
    }

    [Fact]
    public async Task Branch_User_Manages_Roles_Of_Own_Branch()
    {
        var s = await CreateScenarioAsync();
        var colleague = await CreateUserAsync((s.A.Id, s.DeptA.Id, new[] { s.DirectorA }));

        using (AsUser(s.EditorA.Id))
        using (InBranch(s.A.Id))
        {
            var created = await _roleAppService.CreateAsync(new CreateRoleInput { Name = "  Kế toán A  " });
            created.Name.ShouldBe("Kế toán A");
            created.BranchId.ShouldBe(s.A.Id);
            created.BranchName.ShouldBe(s.A.Name);

            await _roleAppService.UpdateRolePermissionsAsync(created.Id,
                new UpdateRolePermissionsInput { Permissions = new() { SomePermission } });
            await _roleAppService.AddUserToRoleAsync(created.Id, colleague.Id);

            var detail = await _roleAppService.GetAsync(created.Id);
            detail.Users.Select(u => u.Id).ShouldBe(new[] { colleague.Id });
            detail.PermissionGroups.SelectMany(g => g.Permissions).Single(p => p.Name == SomePermission).IsGranted.ShouldBeTrue();

            // Còn người dùng → không xoá được
            await Should.ThrowAsync<UserFriendlyException>(() => _roleAppService.DeleteAsync(created.Id));

            await _roleAppService.RemoveUserFromRoleAsync(created.Id, colleague.Id);
            await _roleAppService.DeleteAsync(created.Id);
            (await FindRoleAsync(created.Id)).ShouldBeNull();
        }
    }

    [Fact]
    public async Task Admin_Role_Is_Hidden_From_Branch_Users_And_Shown_To_System_Admin()
    {
        var s = await CreateScenarioAsync();
        var admin = (await FindRoleByNameAsync(UserBranchAccess.SystemAdminRole))!;

        using (AsUser(s.EditorA.Id))
        using (InBranch(s.A.Id))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.GetAsync(admin.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.DeleteAsync(admin.Id));
        }

        using (InBranch(s.A.Id))
        {
            var list = await _roleAppService.GetListAsync(AllRoles());
            var dto = list.Items.Single(r => r.Id == admin.Id);
            dto.BranchId.ShouldBeNull();
            dto.Name.ShouldBe(UserBranchAccess.SystemAdminRole);
            list.Items.ShouldContain(r => r.Id == s.DirectorA.Id);
            list.Items.ShouldNotContain(r => r.Id == s.DirectorB.Id);
        }
    }

    /// <summary>Bug QC #3: quản trị hệ thống tạo nhóm ở CN B, chuyển sang CN A vẫn thấy; nhóm dùng chung cũ hiện ở mọi CN.</summary>
    [Fact]
    public async Task System_Admin_Sees_Only_Roles_Of_Selected_Branch()
    {
        var s = await CreateScenarioAsync();
        var legacy = await CreateRoleAsync("Quyền của CHI NHÁNH TEST " + Suffix(), null);
        var newName = "TEST_Nhóm quyền CN B " + Suffix();
        await _splitter.SplitAsync();

        RoleDto created;
        using (InBranch(s.B.Id))
        {
            created = await _roleAppService.CreateAsync(new CreateRoleInput { Name = newName });
            created.BranchId.ShouldBe(s.B.Id);
            (await _roleAppService.GetListAsync(AllRoles())).Items.ShouldContain(r => r.Id == created.Id);
        }

        using (InBranch(s.A.Id))
        {
            var list = await _roleAppService.GetListAsync(AllRoles());
            list.Items.ShouldNotContain(r => r.Id == created.Id);
            list.Items.ShouldAllBe(r => r.BranchId == s.A.Id || r.BranchId == null);
            (await _roleAppService.GetListAsync(AllRoles(newName))).Items.ShouldBeEmpty();
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.GetAsync(created.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.DeleteAsync(created.Id));

            // Nhóm dùng chung cũ đã tách: mỗi CN chỉ thấy đúng bản của mình
            var legacyCopies = list.Items.Where(r => r.Name == legacy.Name).ToList();
            legacyCopies.Count.ShouldBe(1);
            legacyCopies[0].BranchId.ShouldBe(s.A.Id);
        }

        (await FindRoleAsync(legacy.Id)).ShouldBeNull();
        (await FindRoleAsync(created.Id)).ShouldNotBeNull();

        using (InAllBranches())
        {
            (await _roleAppService.GetListAsync(AllRoles())).Items
                .Single(r => r.Id == created.Id).BranchName.ShouldBe(s.B.Name);
        }
    }

    [Fact]
    public async Task All_Branches_Mode_Is_Read_Only()
    {
        var s = await CreateScenarioAsync();
        var deleted = await CreateBranchAsync();
        var roleOfDeleted = await CreateRoleAsync("Nhóm CN đã xoá", deleted.Id);
        await SoftDeleteBranchAsync(deleted.Id);

        using (InAllBranches())
        {
            var list = await _roleAppService.GetListAsync(AllRoles());
            list.Items.ShouldContain(r => r.Id == s.DirectorA.Id && r.BranchName == s.A.Name);
            list.Items.ShouldContain(r => r.Id == s.DirectorB.Id && r.BranchName == s.B.Name);
            list.Items.ShouldNotContain(r => r.Id == roleOfDeleted.Id);
            (await _roleAppService.GetAsync(s.RoleB.Id)).Name.ShouldBe("TEST_Nhóm quyền CN B");

            // Sắp xếp theo tên: cùng tên thì theo chi nhánh, không lỗi
            var sorted = await _roleAppService.GetListAsync(new GetRolesInput { MaxResultCount = 1000, Sorting = "name" });
            sorted.Items.Select(r => r.Name).ShouldBe(sorted.Items.Select(r => r.Name).OrderBy(n => n).ToList());

            var create = await Should.ThrowAsync<ValidationException>(() =>
                _roleAppService.CreateAsync(new CreateRoleInput { Name = "Không chi nhánh" }));
            create.Message.ShouldContain("chi nhánh");
            await Should.ThrowAsync<ValidationException>(() =>
                _roleAppService.UpdateAsync(s.RoleB.Id, new UpdateRoleInput { Name = "Đổi" }));
            await Should.ThrowAsync<ValidationException>(() => _roleAppService.DeleteAsync(s.RoleB.Id));
            await Should.ThrowAsync<ValidationException>(() =>
                _roleAppService.UpdateRolePermissionsAsync(s.RoleB.Id, new UpdateRolePermissionsInput()));
            await Should.ThrowAsync<ValidationException>(() =>
                _roleAppService.AddUserToRoleAsync(s.RoleB.Id, s.EditorA.Id));
        }

        (await FindRoleAsync(s.RoleB.Id)).ShouldNotBeNull();

        // Nhóm của chi nhánh đã xoá: không ai mở được
        using (InBranch(s.A.Id))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _roleAppService.GetAsync(roleOfDeleted.Id));
        }
    }

    #endregion

    #region Tên nhóm quyền

    [Fact]
    public async Task Role_Names_Are_Unique_Per_Branch_Only()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var name = "Kế toán " + Suffix();

        RoleDto inA, inB;
        using (InBranch(a.Id))
        {
            inA = await _roleAppService.CreateAsync(new CreateRoleInput { Name = name });
        }

        using (InBranch(b.Id))
        {
            inB = await _roleAppService.CreateAsync(new CreateRoleInput { Name = name });
        }

        inA.Id.ShouldNotBe(inB.Id);
        inA.Name.ShouldBe(inB.Name);
        (await FindRoleAsync(inA.Id))!.Name.ShouldBe(BranchRoleNames.Compose(name, a.Id));

        using (InBranch(a.Id))
        {
            var dup = await Should.ThrowAsync<UserFriendlyException>(() =>
                _roleAppService.CreateAsync(new CreateRoleInput { Name = name.ToUpperInvariant() }));
            dup.Message.ShouldContain("đã tồn tại");

            await Should.ThrowAsync<ValidationException>(() =>
                _roleAppService.CreateAsync(new CreateRoleInput { Name = "Admin" }));
            await ShouldFailValidationAsync(() => _roleAppService.CreateAsync(new CreateRoleInput { Name = "   " }));
            await ShouldFailValidationAsync(() => _roleAppService.CreateAsync(new CreateRoleInput { Name = new string('x', 201) }));
            await Should.ThrowAsync<ValidationException>(() =>
                _roleAppService.CreateAsync(new CreateRoleInput { Name = BranchRoleNames.Compose("Giả", b.Id) }));

            // 200 ký tự vẫn hợp lệ
            (await _roleAppService.CreateAsync(new CreateRoleInput { Name = new string('y', 200) }))
                .Name.Length.ShouldBe(200);
        }
    }

    [Fact]
    public async Task Rename_Keeps_Permissions_And_Members()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var dept = await CreateDepartmentAsync(a.Id);
        var role = await CreateRoleAsync("KTV", a.Id);
        var taken = await CreateRoleAsync("Trưởng phòng", a.Id);
        await CreateRoleAsync("Trưởng nhóm", b.Id);
        var member = await CreateUserAsync((a.Id, dept.Id, new[] { role }));
        await WithUnitOfWorkAsync(() => _permissionManager.SetForRoleAsync(role.Name, SomePermission, true));

        using (InBranch(a.Id))
        {
            var current = await _roleAppService.GetAsync(role.Id);

            await Should.ThrowAsync<UserFriendlyException>(() =>
                _roleAppService.UpdateAsync(role.Id, new UpdateRoleInput { Name = "trưởng PHÒNG" }));

            // Trùng tên với nhóm của chi nhánh khác: được
            var renamed = await _roleAppService.UpdateAsync(role.Id,
                new UpdateRoleInput { Name = "Trưởng nhóm", ConcurrencyStamp = current.ConcurrencyStamp });
            renamed.Name.ShouldBe("Trưởng nhóm");
            renamed.BranchId.ShouldBe(a.Id);
            renamed.UserCount.ShouldBe(1);

            var permissions = await _roleAppService.GetRolePermissionsAsync(role.Id);
            permissions.SelectMany(g => g.Permissions).Single(p => p.Name == SomePermission).IsGranted.ShouldBeTrue();

            // Concurrency stamp cũ → báo dữ liệu đã đổi
            await Should.ThrowAsync<UserFriendlyException>(() =>
                _roleAppService.UpdateAsync(role.Id, new UpdateRoleInput { Name = "X", ConcurrencyStamp = current.ConcurrencyStamp }));

            // Đổi tên tự đặt hậu tố của chi nhánh khác → không hợp lệ (không chuyển nhóm sang chi nhánh khác được)
            await Should.ThrowAsync<ValidationException>(() =>
                _roleAppService.UpdateAsync(role.Id, new UpdateRoleInput { Name = BranchRoleNames.Compose("KTV", b.Id) }));
        }

        var newName = BranchRoleNames.Compose("Trưởng nhóm", a.Id);
        (await FindRoleAsync(role.Id))!.Name.ShouldBe(newName);
        (await WithUnitOfWorkAsync(() => _grantRepository.GetListAsync("R", role.Name))).ShouldBeEmpty();
        (await WithUnitOfWorkAsync(() => _grantRepository.GetListAsync("R", newName))).ShouldContain(g => g.Name == SomePermission);

        // Quyền thực tế của nhân viên theo tên mới (cache đã xoá)
        (await _accessProvider.GetAsync(member.Id)).GetRoleNames(a.Id, false).ShouldBe(new[] { newName });
        (await FindRoleAsync(taken.Id))!.Name.ShouldBe(taken.Name);
    }

    #endregion

    #region Phân công nhóm quyền

    [Fact]
    public async Task Role_Members_Come_Only_From_Owner_Branch()
    {
        var s = await CreateScenarioAsync();
        var x = await CreateRoleAsync("Nhóm X", s.A.Id);
        var onlyB = await CreateUserAsync((s.B.Id, s.DeptB.Id, new[] { s.DirectorB }));
        var both = await CreateUserAsync((s.A.Id, s.DeptA.Id, new[] { s.DirectorA }), (s.B.Id, s.DeptB.Id, new[] { s.DirectorB }));

        using (InBranch(s.A.Id))
        {
            var available = (await _roleAppService.GetAvailableUsersAsync(x.Id, null)).Select(u => u.Id).ToList();
            available.ShouldContain(s.EditorA.Id);
            available.ShouldContain(both.Id);
            available.ShouldNotContain(onlyB.Id);

            await Should.ThrowAsync<ValidationException>(() => _roleAppService.AddUserToRoleAsync(x.Id, onlyB.Id));

            await _roleAppService.AddUserToRoleAsync(x.Id, both.Id);
            await Should.ThrowAsync<ValidationException>(() => _roleAppService.AddUserToRoleAsync(x.Id, both.Id));
            (await _roleAppService.GetRoleUsersAsync(x.Id)).Select(u => u.Id).ShouldBe(new[] { both.Id });
            (await _roleAppService.GetAvailableUsersAsync(x.Id, null)).ShouldNotContain(u => u.Id == both.Id);
        }

        var rows = await GetAssignmentsAsync(both.Id);
        rows.Single(r => r.BranchId == s.A.Id).Roles.Select(r => r.RoleId).ShouldBe(new[] { s.DirectorA.Id, x.Id }, ignoreOrder: true);
        rows.Single(r => r.BranchId == s.B.Id).Roles.Select(r => r.RoleId).ShouldBe(new[] { s.DirectorB.Id });
        (await GetAbpRoleNamesAsync(both.Id)).ShouldBe(new[] { s.DirectorA.Name, x.Name, s.DirectorB.Name }, ignoreOrder: true);

        // Quyền theo chi nhánh đang chọn: ở B không có nhóm X
        var access = await _accessProvider.GetAsync(both.Id);
        access.GetRoleNames(s.A.Id, false).ShouldContain(x.Name);
        access.GetRoleNames(s.B.Id, false).ShouldNotContain(x.Name);
    }

    [Fact]
    public async Task Assignment_Rows_Only_Accept_Roles_Of_Their_Branch()
    {
        var s = await CreateScenarioAsync();
        var admin = await FindRoleByNameAsync(UserBranchAccess.SystemAdminRole);
        var user = await CreateUserAsync((s.A.Id, s.DeptA.Id, new[] { s.DirectorA }));
        var editor = await _accessProvider.GetAsync(CurrentUserId);

        Task ReplaceAsync(params BranchAssignmentInput[] rows) => WithUnitOfWorkAsync(async () =>
        {
            var u = await _userRepository.GetAsync(user.Id);
            await _assignmentManager.ReplaceAsync(u, rows, editor);
        });

        BranchAssignmentInput RowA(params string[] roles) => new()
        {
            BranchId = s.A.Id, DepartmentId = s.DeptA.Id, RoleNames = roles.ToList()
        };

        // Nhóm chỉ có ở B
        var missing = await Should.ThrowAsync<ValidationException>(() => ReplaceAsync(RowA("TEST_Nhóm quyền CN B")));
        missing.Message.ShouldContain("không tồn tại");

        // Tên nội bộ của nhóm thuộc B
        await Should.ThrowAsync<ValidationException>(() => ReplaceAsync(RowA(s.DirectorB.Name)));

        // "Tất cả chi nhánh" chỉ nhận admin
        var all = await Should.ThrowAsync<ValidationException>(() => ReplaceAsync(new BranchAssignmentInput
        {
            BranchId = null, RoleNames = new() { "Giám đốc" }
        }));
        all.Message.ShouldBe(UserBranchAssignmentManager.AllBranchesAdminOnlyMessage);

        // Tên hiển thị trùng ở nhiều chi nhánh → lấy nhóm của đúng chi nhánh
        await ReplaceAsync(RowA("giám đốc"), new BranchAssignmentInput
        {
            BranchId = s.B.Id, DepartmentId = s.DeptB.Id, RoleNames = new() { "Giám đốc", "TEST_Nhóm quyền CN B" }
        });
        var rows = await GetAssignmentsAsync(user.Id);
        rows.Single(r => r.BranchId == s.A.Id).Roles.Select(r => r.RoleId).ShouldBe(new[] { s.DirectorA.Id });
        rows.Single(r => r.BranchId == s.B.Id).Roles.Select(r => r.RoleId)
            .ShouldBe(new[] { s.DirectorB.Id, s.RoleB.Id }, ignoreOrder: true);

        // admin vẫn gán được ở dòng chi nhánh và dòng "Tất cả chi nhánh"
        await ReplaceAsync(RowA("Giám đốc", admin!.Name));
        await ReplaceAsync(new BranchAssignmentInput { BranchId = null, RoleNames = new() { admin.Name } });
        (await GetAssignmentsAsync(user.Id)).Single().Roles.Single().RoleId.ShouldBe(admin.Id);
    }

    [Fact]
    public async Task Employee_Screen_Role_Lists_Follow_Branch_Scope()
    {
        var s = await CreateScenarioAsync();
        var colleague = await CreateUserAsync((s.A.Id, s.DeptA.Id, new[] { s.DirectorA }));

        using (AsUser(s.EditorA.Id))
        using (InBranch(s.A.Id))
        {
            var options = await _employeeAppService.GetAssignmentOptionsAsync();
            options.CanAssignAllBranches.ShouldBeFalse();
            options.Roles.ShouldAllBe(r => r.BranchId == s.A.Id);
            options.Roles.ShouldContain(r => r.Id == s.DirectorA.Id && r.Name == "Giám đốc");

            var roles = await _employeeAppService.GetUserRolesAsync(colleague.Id);
            roles.ShouldAllBe(r => r.BranchId == s.A.Id);
            roles.Single(r => r.Id == s.DirectorA.Id).IsAssigned.ShouldBeTrue();
            roles.Single(r => r.Id == s.DirectorA.Id).Name.ShouldBe("Giám đốc");
            roles.ShouldNotContain(r => r.Id == s.RoleB.Id);

            // Gán theo tên: chỉ tìm trong nhóm của chi nhánh đang chọn
            await Should.ThrowAsync<ValidationException>(() =>
                _employeeAppService.AddRoleToUserAsync(colleague.Id, "TEST_Nhóm quyền CN B"));
        }

        // Quản trị hệ thống: thấy nhóm của mọi chi nhánh + admin
        using (InAllBranches())
        {
            var options = await _employeeAppService.GetAssignmentOptionsAsync();
            options.Roles.ShouldContain(r => r.Id == s.DirectorA.Id && r.BranchId == s.A.Id);
            options.Roles.ShouldContain(r => r.Id == s.DirectorB.Id && r.BranchId == s.B.Id);
            options.Roles.ShouldContain(r => r.Name == UserBranchAccess.SystemAdminRole && r.BranchId == null);

            var roles = await _employeeAppService.GetUserRolesAsync(colleague.Id);
            roles.Single(r => r.Id == s.DirectorA.Id).BranchName.ShouldBe(s.A.Name);
            roles.Single(r => r.Id == s.DirectorB.Id).IsAssigned.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task Employee_Permission_Tabs_Follow_Branch_Scope()
    {
        var s = await CreateScenarioAsync();
        var roleA = await CreateRoleAsync("Quyền A " + Suffix(), s.A.Id);
        var roleB = await CreateRoleAsync("Quyền B " + Suffix(), s.B.Id);
        await WithUnitOfWorkAsync(async () =>
        {
            await _permissionManager.SetForRoleAsync(roleA.Name, SomePermission, true);
            await _permissionManager.SetForRoleAsync(roleB.Name, OtherPermission, true);
        });
        var both = await CreateUserAsync((s.A.Id, s.DeptA.Id, new[] { roleA }), (s.B.Id, s.DeptB.Id, new[] { roleB }));
        var onlyB = await CreateUserAsync((s.B.Id, s.DeptB.Id, new[] { roleB }));

        static bool Granted(UserPermissionsDto dto, string permission) =>
            dto.RolePermissions.SelectMany(g => g.Permissions).Any(p => p.Name == permission && p.IsGranted);

        using (AsUser(s.EditorA.Id))
        using (InBranch(s.A.Id))
        {
            // Quyền theo nhóm: chỉ nhóm của chi nhánh đang chọn
            var full = await _employeeAppService.GetUserFullPermissionsAsync(both.Id);
            Granted(full, SomePermission).ShouldBeTrue();
            Granted(full, OtherPermission).ShouldBeFalse();
            full.EffectivePermissions.ShouldNotContain(OtherPermission);

            // Nhân viên chỉ ở chi nhánh khác: không xem/sửa được quyền riêng
            await Should.ThrowAsync<EntityNotFoundException>(() => _employeeAppService.GetUserFullPermissionsAsync(onlyB.Id));
            await Should.ThrowAsync<EntityNotFoundException>(() => _employeeAppService.GetUserPermissionsAsync(onlyB.Id));
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                _employeeAppService.UpdateUserPermissionsAsync(onlyB.Id, new UpdateUserPermissionsInput { Permissions = new List<string> { SomePermission } }));
            (await WithUnitOfWorkAsync(() => _grantRepository.GetListAsync("U", onlyB.Id.ToString()))).ShouldBeEmpty();

            // Tự xem quyền của mình luôn được
            (await _employeeAppService.GetUserPermissionsAsync(s.EditorA.Id)).ShouldNotBeEmpty();
        }

        using (InBranch(s.B.Id))
        {
            var full = await _employeeAppService.GetUserFullPermissionsAsync(both.Id);
            Granted(full, SomePermission).ShouldBeFalse();
            Granted(full, OtherPermission).ShouldBeTrue();
        }

        using (InAllBranches())
        {
            var full = await _employeeAppService.GetUserFullPermissionsAsync(both.Id);
            Granted(full, SomePermission).ShouldBeTrue();
            Granted(full, OtherPermission).ShouldBeTrue();
        }
    }

    #endregion

    #region Chuyển dữ liệu cũ

    [Fact]
    public async Task Splitter_Clones_Shared_Roles_Per_Branch_And_Moves_Assignments()
    {
        var active = await CreateBranchAsync();
        var inactive = await CreateBranchAsync(isActive: false);
        var deleted = await CreateBranchAsync();
        var deptActive = await CreateDepartmentAsync(active.Id);
        var deptInactive = await CreateDepartmentAsync(inactive.Id);
        var admin = (await FindRoleByNameAsync(UserBranchAccess.SystemAdminRole))!;
        var keep = await CreateRoleAsync("Giữ " + Suffix(), active.Id);

        var legacyName = "Legacy " + Suffix();
        var legacy = await CreateRoleAsync(legacyName, null);
        await WithUnitOfWorkAsync(async () =>
        {
            await _permissionManager.SetForRoleAsync(legacyName, SomePermission, true);
            await _permissionManager.SetForRoleAsync(legacyName, OtherPermission, true);
        });

        var atActive = await CreateUserAsync((active.Id, deptActive.Id, new[] { legacy, keep }));
        var atBoth = await CreateUserAsync((active.Id, deptActive.Id, new[] { legacy }), (inactive.Id, deptInactive.Id, new[] { legacy }));
        var atDeleted = await CreateUserAsync((active.Id, deptActive.Id, new[] { keep }), (deleted.Id, null, new[] { legacy }));
        var allBranches = await CreateUserAsync((null, null, new[] { admin, legacy }));
        await SoftDeleteBranchAsync(deleted.Id);

        // Quyền trước khi tách
        (await _accessProvider.GetAsync(atActive.Id)).GetRoleNames(active.Id, false).ShouldContain(legacyName);

        var result = await _splitter.SplitAsync();

        result.SplitRoles.ShouldContain(legacyName);
        result.StrippedAllBranchesUsers.ShouldContain(allBranches.Id);

        // Nhóm gốc đã xoá, quyền của nhóm gốc đã dọn
        (await FindRoleAsync(legacy.Id)).ShouldBeNull();
        (await WithUnitOfWorkAsync(() => _grantRepository.GetListAsync("R", legacyName))).ShouldBeEmpty();

        // Bản sao cho chi nhánh đang hoạt động và đang ngừng, không cho chi nhánh đã xoá
        var cloneActive = (await FindRoleByNameAsync(BranchRoleNames.Compose(legacyName, active.Id)))!;
        var cloneInactive = (await FindRoleByNameAsync(BranchRoleNames.Compose(legacyName, inactive.Id)))!;
        cloneActive.ShouldNotBeNull();
        cloneInactive.ShouldNotBeNull();
        (await FindRoleByNameAsync(BranchRoleNames.Compose(legacyName, deleted.Id))).ShouldBeNull();
        foreach (var clone in new[] { cloneActive, cloneInactive })
        {
            (await WithUnitOfWorkAsync(() => _grantRepository.GetListAsync("R", clone.Name)))
                .Select(g => g.Name).ShouldBe(new[] { SomePermission, OtherPermission }, ignoreOrder: true);
        }

        // Phân công chuyển sang bản sao của đúng chi nhánh
        (await GetAssignmentsAsync(atActive.Id)).Single().Roles.Select(r => r.RoleId)
            .ShouldBe(new[] { cloneActive.Id, keep.Id }, ignoreOrder: true);
        var bothRows = await GetAssignmentsAsync(atBoth.Id);
        bothRows.Single(r => r.BranchId == active.Id).Roles.Single().RoleId.ShouldBe(cloneActive.Id);
        bothRows.Single(r => r.BranchId == inactive.Id).Roles.Single().RoleId.ShouldBe(cloneInactive.Id);
        (await GetAbpRoleNamesAsync(atBoth.Id)).ShouldBe(new[] { cloneActive.Name, cloneInactive.Name }, ignoreOrder: true);

        // Dòng tại chi nhánh đã xoá: bỏ nhóm; AbpUserRoles chỉ còn nhóm hiệu lực
        // (filter xoá mềm ẩn dòng của chi nhánh đã xoá → tắt filter để đọc)
        UserBranchAssignment deletedRow;
        using (_dataFilter.Disable<ISoftDelete>())
        {
            deletedRow = await WithUnitOfWorkAsync(async () =>
                (await _assignmentRepository.WithDetailsAsync(a => a.Roles))
                .Single(r => r.UserId == atDeleted.Id && r.BranchId == deleted.Id));
        }
        deletedRow.Roles.ShouldBeEmpty();
        (await GetAbpRoleNamesAsync(atDeleted.Id)).ShouldBe(new[] { keep.Name });

        // Dòng "Tất cả chi nhánh": chỉ còn admin
        (await GetAssignmentsAsync(allBranches.Id)).Single().Roles.Single().RoleId.ShouldBe(admin.Id);
        (await GetAbpRoleNamesAsync(allBranches.Id)).ShouldBe(new[] { admin.Name });

        // Quyền thực tế tại chi nhánh không đổi (cache đã xoá)
        var access = await _accessProvider.GetAsync(atActive.Id);
        access.GetRoleNames(active.Id, false).ShouldContain(cloneActive.Name);
        (await WithUnitOfWorkAsync(() => _permissionManager.GetForRoleAsync(cloneActive.Name, SomePermission))).IsGranted.ShouldBeTrue();

        // Hiển thị đúng tên cũ
        using (InBranch(active.Id))
        {
            var dto = (await _roleAppService.GetListAsync(AllRoles(legacyName))).Items.Single();
            dto.Id.ShouldBe(cloneActive.Id);
            dto.Name.ShouldBe(legacyName);
            dto.UserCount.ShouldBe(2);
        }

        // Chạy lại: không làm gì
        var again = await _splitter.SplitAsync();
        again.SplitRoles.ShouldBeEmpty();
        again.CreatedRoles.ShouldBe(0);
        again.MovedAssignments.ShouldBe(0);
    }

    [Fact]
    public async Task Splitter_Keeps_Admin_And_Static_Shared_Roles_Are_Split()
    {
        var branch = await CreateBranchAsync();
        var admin = (await FindRoleByNameAsync(UserBranchAccess.SystemAdminRole))!;
        var staticName = "Static " + Suffix();
        var staticRole = new IdentityRole(Guid.NewGuid(), staticName) { IsStatic = true };
        await WithUnitOfWorkAsync(() => _roleRepository.InsertAsync(staticRole, autoSave: true));

        await _splitter.SplitAsync();

        (await FindRoleAsync(admin.Id)).ShouldNotBeNull();
        (await FindRoleAsync(staticRole.Id)).ShouldBeNull();
        (await FindRoleByNameAsync(BranchRoleNames.Compose(staticName, branch.Id))).ShouldNotBeNull();
    }

    #endregion

    /// <summary>User hiện tại (FakeCurrentPrincipalAccessor) là quản trị hệ thống (dòng "Tất cả chi nhánh" + admin).</summary>
    private async Task EnsureCurrentUserIsAdminAsync()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var admin = await _roleRepository.FindByNormalizedNameAsync(UserBranchAccess.SystemAdminRole.ToUpperInvariant());
            if (admin == null)
            {
                admin = await _roleRepository.InsertAsync(new IdentityRole(Guid.NewGuid(), UserBranchAccess.SystemAdminRole), autoSave: true);
            }

            if (await _userRepository.FindAsync(CurrentUserId) != null)
            {
                return;
            }

            await _userRepository.InsertAsync(new IdentityUser(CurrentUserId, "admin", "admin@abp.io"), autoSave: true);
            var assignment = new UserBranchAssignment(Guid.NewGuid(), CurrentUserId, null);
            assignment.SetRoles(new[] { admin.Id });
            await _assignmentRepository.InsertAsync(assignment, autoSave: true);
        });
    }
}
