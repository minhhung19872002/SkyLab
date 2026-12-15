using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Employees;
using LabSpecimenManagement.MasterData;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Giám đốc chi nhánh (người đại diện pháp luật): gán khi tạo/sửa chi nhánh, đổi giám đốc,
/// tạo nhân viên mới làm giám đốc, và các chặn ở màn Nhân viên.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class BranchDirectorTests : LabSpecimenManagementEntityFrameworkCoreTestBase, IAsyncLifetime
{
    /// <summary>User trong FakeCurrentPrincipalAccessor.</summary>
    private static readonly Guid CurrentUserId = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");

    private readonly IBranchAppService _branchAppService;
    private readonly IEmployeeAppService _employeeAppService;
    private readonly UserBranchAssignmentManager _assignmentManager;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IDataFilter<IMultiBranch> _branchFilter;

    private static readonly UserBranchAccess AdminEditor = new(
        new List<UserBranchAssignmentInfo>
        {
            new() { BranchId = null, RoleNames = new List<string> { UserBranchAccess.SystemAdminRole } }
        },
        new List<BranchInfo>());

    public BranchDirectorTests()
    {
        _branchAppService = GetRequiredService<IBranchAppService>();
        _employeeAppService = GetRequiredService<IEmployeeAppService>();
        _assignmentManager = GetRequiredService<UserBranchAssignmentManager>();
        _branchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        _departmentRepository = GetRequiredService<IRepository<Department, Guid>>();
        _assignmentRepository = GetRequiredService<IRepository<UserBranchAssignment, Guid>>();
        _userRepository = GetRequiredService<IRepository<IdentityUser, Guid>>();
        _roleRepository = GetRequiredService<IIdentityRoleRepository>();
        _branchFilter = GetRequiredService<IDataFilter<IMultiBranch>>();
        _principalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
        _branchAccessProvider = GetRequiredService<IUserBranchAccessProvider>();
    }

    private readonly ICurrentPrincipalAccessor _principalAccessor;
    private readonly IUserBranchAccessProvider _branchAccessProvider;

    /// <summary>Mặc định user hiện tại là quản trị hệ thống (quản lý được mọi chi nhánh).</summary>
    public async Task InitializeAsync()
    {
        await EnsureCurrentUserIsAdminAsync();
        await _branchAccessProvider.ClearUserCacheAsync(CurrentUserId);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Chạy như 1 user khác (vd. nhân viên chỉ thuộc 1 chi nhánh).</summary>
    private IDisposable AsUser(Guid userId) => _principalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity(
        new List<Claim> { new(AbpClaimTypes.UserId, userId.ToString()) })));

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private async Task<Branch> CreateBranchAsync()
    {
        var suffix = Suffix();
        var branch = new Branch(Guid.NewGuid(), "B" + suffix, "Chi nhánh " + suffix);
        await WithUnitOfWorkAsync(() => _branchRepository.InsertAsync(branch, autoSave: true));
        return branch;
    }

    private async Task<Department> CreateDepartmentAsync(Guid branchId, string name = "Phòng thử nghiệm", string? code = null)
    {
        var department = new Department(Guid.NewGuid(), code ?? "D" + Suffix(), name) { BranchId = branchId };
        await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(department, autoSave: true));
        return department;
    }

    private async Task<string> EnsureRoleAsync(string name)
    {
        await WithUnitOfWorkAsync(async () =>
        {
            if (await _roleRepository.FindByNormalizedNameAsync(name.ToUpperInvariant()) == null)
            {
                await _roleRepository.InsertAsync(new IdentityRole(Guid.NewGuid(), name), autoSave: true);
            }
        });
        return name;
    }

    /// <summary>User có sẵn, phân công tại các chi nhánh/phòng ban cho trước (mỗi dòng 1 nhóm quyền).</summary>
    private async Task<IdentityUser> CreateUserAsync(params (Guid? BranchId, Guid? DepartmentId, string? Position)[] rows)
    {
        var role = await EnsureRoleAsync("nhanvien");
        var suffix = Suffix().ToLowerInvariant();
        var user = new IdentityUser(Guid.NewGuid(), "u" + suffix, suffix + "@test.local") { Name = "Nhân viên " + suffix };
        await WithUnitOfWorkAsync(async () =>
        {
            await _userRepository.InsertAsync(user, autoSave: true);
            var roleId = (await _roleRepository.FindByNormalizedNameAsync(role.ToUpperInvariant()))!.Id;
            foreach (var row in rows)
            {
                var assignment = new UserBranchAssignment(Guid.NewGuid(), user.Id, row.BranchId)
                {
                    DepartmentId = row.DepartmentId,
                    Position = row.Position
                };
                assignment.SetRoles(new[] { roleId });
                await _assignmentRepository.InsertAsync(assignment, autoSave: true);
            }
        });
        return user;
    }

    private static CreateUpdateBranchDto BranchInput(Branch? branch = null, Guid? directorId = null) => new()
    {
        Code = branch?.Code ?? "N" + Suffix(),
        Name = branch?.Name ?? "Chi nhánh mới",
        Address = "1 Lê Lợi",
        Province = "Hải Phòng",
        TaxCode = "0101234567",
        IsActive = true,
        DirectorUserId = directorId
    };

    private Task<List<UserBranchAssignment>> GetAssignmentsAsync(Guid userId) =>
        WithUnitOfWorkAsync(() => _assignmentManager.GetListAsync(userId));

    private Task<List<Department>> GetDepartmentsAsync(Guid branchId) =>
        WithUnitOfWorkAsync(async () =>
        {
            using (_branchFilter.Disable())
            {
                return await _departmentRepository.GetListAsync(d => d.BranchId == branchId);
            }
        });

    [Fact]
    public async Task Create_Branch_With_Existing_Employee_Adds_Director_Row_In_New_Director_Department()
    {
        var home = await CreateBranchAsync();
        var homeDept = await CreateDepartmentAsync(home.Id);
        var user = await CreateUserAsync((home.Id, homeDept.Id, "Nhân viên"));

        var created = await _branchAppService.CreateAsync(BranchInput(directorId: user.Id));

        created.DirectorUserId.ShouldBe(user.Id);
        created.Province.ShouldBe("Hải Phòng");
        created.TaxCode.ShouldBe("0101234567");
        created.Director.ShouldNotBeNull();
        created.Director!.UserName.ShouldBe(user.UserName);
        created.EmployeeCount.ShouldBe(1);

        var departments = await GetDepartmentsAsync(created.Id);
        departments.Count.ShouldBe(1);
        departments[0].Name.ShouldBe(BranchConsts.DirectorDepartmentName);
        departments[0].Code.ShouldBe(BranchConsts.DirectorDepartmentCode);

        var rows = await GetAssignmentsAsync(user.Id);
        rows.Count.ShouldBe(2);
        var directorRow = rows.Single(r => r.BranchId == created.Id);
        directorRow.DepartmentId.ShouldBe(departments[0].Id);
        directorRow.Position.ShouldBe(BranchConsts.DirectorPosition);
        directorRow.Roles.ShouldBeEmpty();

        // Phân công cũ giữ nguyên
        var homeRow = rows.Single(r => r.BranchId == home.Id);
        homeRow.Position.ShouldBe("Nhân viên");
        homeRow.Roles.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Change_Director_Keeps_Old_Assignment_Without_Position_And_Reuses_Department()
    {
        var branch = await CreateBranchAsync();
        var first = await CreateUserAsync();
        var second = await CreateUserAsync();

        await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, first.Id));
        var updated = await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, second.Id));

        updated.DirectorUserId.ShouldBe(second.Id);
        updated.EmployeeCount.ShouldBe(2);

        var oldRow = (await GetAssignmentsAsync(first.Id)).Single();
        oldRow.BranchId.ShouldBe(branch.Id);
        oldRow.Position.ShouldBeNull();

        var newRow = (await GetAssignmentsAsync(second.Id)).Single();
        newRow.Position.ShouldBe(BranchConsts.DirectorPosition);

        // Phòng "Ban Giám đốc" tạo 1 lần, lần sau dùng lại
        (await GetDepartmentsAsync(branch.Id)).Count.ShouldBe(1);
        newRow.DepartmentId.ShouldBe(oldRow.DepartmentId);
    }

    [Fact]
    public async Task Director_Already_Working_At_Branch_Only_Gets_Position_Changed()
    {
        var branch = await CreateBranchAsync();
        var dept = await CreateDepartmentAsync(branch.Id);
        var user = await CreateUserAsync((branch.Id, dept.Id, "Trưởng phòng"));

        await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, user.Id));

        var row = (await GetAssignmentsAsync(user.Id)).Single();
        row.DepartmentId.ShouldBe(dept.Id);
        row.Position.ShouldBe(BranchConsts.DirectorPosition);
        row.Roles.Count.ShouldBe(1);
        (await GetDepartmentsAsync(branch.Id)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Director_With_All_Branches_Assignment_Gets_No_New_Row_And_Is_Not_Counted()
    {
        var branch = await CreateBranchAsync();
        var user = await CreateUserAsync((null, null, null));

        var updated = await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, user.Id));

        updated.DirectorUserId.ShouldBe(user.Id);
        updated.Director!.IsAllBranches.ShouldBeTrue();
        updated.EmployeeCount.ShouldBe(0);
        (await GetAssignmentsAsync(user.Id)).Single().BranchId.ShouldBeNull();
        (await GetDepartmentsAsync(branch.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Existing_Department_Named_Ban_Giam_Doc_Is_Reused()
    {
        var branch = await CreateBranchAsync();
        var existing = await CreateDepartmentAsync(branch.Id, "ban giám đốc", "BGD01");
        var user = await CreateUserAsync();

        await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, user.Id));

        (await GetAssignmentsAsync(user.Id)).Single().DepartmentId.ShouldBe(existing.Id);
        (await GetDepartmentsAsync(branch.Id)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Create_Branch_With_New_Employee_As_Director()
    {
        var suffix = Suffix().ToLowerInvariant();
        var input = BranchInput();
        input.NewDirector = new CreateEmployeeDto
        {
            Username = "gd" + suffix,
            FullName = "Nguyễn Văn " + suffix,
            Email = "gd" + suffix + "@test.local",
            Phone = "0900000000",
            IsActive = true,
            UseManualPassword = true,
            Password = "Abc@12345",
            ConfirmPassword = "Abc@12345"
        };

        var created = await _branchAppService.CreateAsync(input);

        created.Director.ShouldNotBeNull();
        created.Director!.UserName.ShouldBe("gd" + suffix);
        created.Director.FullName.ShouldBe("Nguyễn Văn " + suffix);
        created.Director.Phone.ShouldBe("0900000000");

        var row = (await GetAssignmentsAsync(created.DirectorUserId!.Value)).Single();
        row.BranchId.ShouldBe(created.Id);
        row.Position.ShouldBe(BranchConsts.DirectorPosition);
    }

    [Fact]
    public async Task Director_Is_Required_And_Must_Be_Active()
    {
        var none = await Should.ThrowAsync<ValidationException>(() => _branchAppService.CreateAsync(BranchInput()));
        none.Message.ShouldContain("người đại diện pháp luật");

        var user = await CreateUserAsync();
        var both = BranchInput(directorId: user.Id);
        both.NewDirector = new CreateEmployeeDto { Username = "x", FullName = "x", Email = "x@test.local" };
        await Should.ThrowAsync<ValidationException>(() => _branchAppService.CreateAsync(both));

        var inactive = await CreateUserAsync();
        await WithUnitOfWorkAsync(async () =>
        {
            var u = await _userRepository.GetAsync(inactive.Id);
            u.SetIsActive(false);
            await _userRepository.UpdateAsync(u, autoSave: true);
        });
        await Should.ThrowAsync<ValidationException>(() =>
            _branchAppService.CreateAsync(BranchInput(directorId: inactive.Id)));

        await Should.ThrowAsync<ValidationException>(() =>
            _branchAppService.CreateAsync(BranchInput(directorId: Guid.NewGuid())));
    }

    [Fact]
    public async Task Stats_Count_Branches_Without_Director()
    {
        var before = await _branchAppService.GetStatsAsync();
        var withoutDirector = await CreateBranchAsync();
        var user = await CreateUserAsync();
        await _branchAppService.CreateAsync(BranchInput(directorId: user.Id));

        var after = await _branchAppService.GetStatsAsync();
        after.Total.ShouldBe(before.Total + 2);
        after.WithoutDirector.ShouldBe(before.WithoutDirector + 1);
        withoutDirector.DirectorUserId.ShouldBeNull();
    }

    [Fact]
    public async Task Candidates_Are_Active_Employees_With_Their_Assignments()
    {
        var branch = await CreateBranchAsync();
        var dept = await CreateDepartmentAsync(branch.Id, "Phòng Hoá");
        var active = await CreateUserAsync((branch.Id, dept.Id, "Thử nghiệm viên"));
        var inactive = await CreateUserAsync();
        await WithUnitOfWorkAsync(async () =>
        {
            var u = await _userRepository.GetAsync(inactive.Id);
            u.SetIsActive(false);
            await _userRepository.UpdateAsync(u, autoSave: true);
        });

        var candidates = await _branchAppService.GetDirectorCandidatesAsync();

        candidates.ShouldNotContain(c => c.Id == inactive.Id);
        var candidate = candidates.Single(c => c.Id == active.Id);
        var assignment = candidate.Assignments.Single();
        assignment.BranchName.ShouldBe(branch.Name);
        assignment.DepartmentName.ShouldBe("Phòng Hoá");
        assignment.Position.ShouldBe("Thử nghiệm viên");
    }

    [Fact]
    public async Task Employee_Form_Cannot_Remove_Or_Change_Director_Assignment()
    {
        var home = await CreateBranchAsync();
        var homeDept = await CreateDepartmentAsync(home.Id);
        var branch = await CreateBranchAsync();
        var user = await CreateUserAsync((home.Id, homeDept.Id, "Nhân viên"));
        await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, user.Id));
        var directorDeptId = (await GetAssignmentsAsync(user.Id)).Single(r => r.BranchId == branch.Id).DepartmentId;
        var role = await EnsureRoleAsync("nhanvien");

        BranchAssignmentInput HomeRow() => new()
        {
            BranchId = home.Id, DepartmentId = homeDept.Id, Position = "Nhân viên", RoleNames = new() { role }
        };

        Task ReplaceAsync(params BranchAssignmentInput[] rows) => WithUnitOfWorkAsync(async () =>
        {
            var u = await _userRepository.GetAsync(user.Id);
            await _assignmentManager.ReplaceAsync(u, rows, AdminEditor);
        });

        // Bỏ dòng tại chi nhánh đang làm giám đốc
        var removed = await Should.ThrowAsync<ValidationException>(() => ReplaceAsync(HomeRow()));
        removed.Message.ShouldContain(branch.Name);
        removed.Message.ShouldContain("Quản lý chi nhánh");

        // Đổi chức vụ
        await Should.ThrowAsync<ValidationException>(() => ReplaceAsync(HomeRow(), new BranchAssignmentInput
        {
            BranchId = branch.Id, DepartmentId = directorDeptId, Position = "Trưởng phòng", RoleNames = new() { role }
        }));

        // Tự đặt chức vụ giám đốc ở chi nhánh khác
        var homeAsDirector = HomeRow();
        homeAsDirector.Position = BranchConsts.DirectorPosition;
        await Should.ThrowAsync<ValidationException>(() => ReplaceAsync(homeAsDirector, new BranchAssignmentInput
        {
            BranchId = branch.Id, DepartmentId = directorDeptId, Position = BranchConsts.DirectorPosition
        }));

        // Giữ nguyên dòng giám đốc (chưa có nhóm quyền) → hợp lệ
        await ReplaceAsync(HomeRow(), new BranchAssignmentInput
        {
            BranchId = branch.Id, DepartmentId = directorDeptId, Position = BranchConsts.DirectorPosition
        });

        // Chuyển sang "Tất cả chi nhánh" (dòng này chỉ nhận nhóm admin) → vẫn là giám đốc, hợp lệ
        await ReplaceAsync(new BranchAssignmentInput
        {
            BranchId = null, RoleNames = new() { await EnsureRoleAsync(UserBranchAccess.SystemAdminRole) }
        });
        (await GetAssignmentsAsync(user.Id)).Single().BranchId.ShouldBeNull();
    }

    [Fact]
    public async Task Director_Account_Cannot_Be_Deactivated_Or_Deleted()
    {
        await EnsureCurrentUserIsAdminAsync();
        var branch = await CreateBranchAsync();
        var user = await CreateUserAsync();
        await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, user.Id));

        var toggle = await Should.ThrowAsync<ValidationException>(() => _employeeAppService.ToggleActiveAsync(user.Id, false));
        toggle.Message.ShouldContain(branch.Name);

        await Should.ThrowAsync<ValidationException>(() =>
            _employeeAppService.UpdateAsync(user.Id, new UpdateEmployeeDto { IsActive = false }));

        await Should.ThrowAsync<ValidationException>(() => _employeeAppService.DeleteAsync(user.Id));

        // Đổi giám đốc xong thì khoá được
        var other = await CreateUserAsync();
        await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, other.Id));
        var dto = await _employeeAppService.ToggleActiveAsync(user.Id, false);
        dto.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task Employee_Dto_Marks_Director_Assignment()
    {
        await EnsureCurrentUserIsAdminAsync();
        var branch = await CreateBranchAsync();
        var user = await CreateUserAsync();
        await _branchAppService.UpdateAsync(branch.Id, BranchInput(branch, user.Id));

        var dto = await _employeeAppService.GetAsync(user.Id);
        var assignment = dto.BranchAssignments.Single();
        assignment.IsBranchDirector.ShouldBeTrue();
        assignment.Position.ShouldBe(BranchConsts.DirectorPosition);
    }

    private static GetBranchesInput AllRows() => new() { Limit = 1000 };

    [Fact]
    public async Task Branch_Scoped_User_Only_Sees_And_Edits_Own_Branches()
    {
        var own = await CreateBranchAsync();
        var other = await CreateBranchAsync();
        var inactiveOwn = await CreateBranchAsync();
        await WithUnitOfWorkAsync(async () =>
        {
            var b = await _branchRepository.GetAsync(inactiveOwn.Id);
            b.IsActive = false;
            await _branchRepository.UpdateAsync(b, autoSave: true);
        });
        var editor = await CreateUserAsync((own.Id, null, null), (inactiveOwn.Id, null, null));

        using (AsUser(editor.Id))
        {
            var list = await _branchAppService.GetListAsync(AllRows());
            list.Items.Select(b => b.Id).ShouldBe(new[] { own.Id, inactiveOwn.Id }, ignoreOrder: true);
            list.TotalCount.ShouldBe(2);

            // Lọc theo từ khoá vẫn trong phạm vi
            (await _branchAppService.GetListAsync(new GetBranchesInput { Filter = other.Code, Limit = 1000 }))
                .TotalCount.ShouldBe(0);

            var stats = await _branchAppService.GetStatsAsync();
            stats.Total.ShouldBe(2);
            stats.Active.ShouldBe(1);
            stats.Inactive.ShouldBe(1);
            stats.WithoutDirector.ShouldBe(2);

            (await _branchAppService.GetAsync(own.Id)).Id.ShouldBe(own.Id);
            await Should.ThrowAsync<AbpAuthorizationException>(() => _branchAppService.GetAsync(other.Id));

            // Sửa chi nhánh của mình (tự làm giám đốc) được, chi nhánh khác bị chặn
            var updated = await _branchAppService.UpdateAsync(own.Id, BranchInput(own, editor.Id));
            updated.DirectorUserId.ShouldBe(editor.Id);
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _branchAppService.UpdateAsync(other.Id, BranchInput(other, editor.Id)));
        }

        (await _branchRepository.GetAsync(other.Id)).DirectorUserId.ShouldBeNull();
    }

    [Fact]
    public async Task Branch_Scoped_User_Cannot_Create_Or_Delete_Branches()
    {
        var own = await CreateBranchAsync();
        var editor = await CreateUserAsync((own.Id, null, null));

        using (AsUser(editor.Id))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                _branchAppService.CreateAsync(BranchInput(directorId: editor.Id)));
            await Should.ThrowAsync<AbpAuthorizationException>(() => _branchAppService.DeleteAsync(own.Id));
        }

        (await _branchRepository.FindAsync(own.Id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Branch_Scoped_User_Picks_Director_Only_From_Own_Branch_Employees()
    {
        var own = await CreateBranchAsync();
        var other = await CreateBranchAsync();
        var otherDept = await CreateDepartmentAsync(other.Id, "Phòng khác");
        var editor = await CreateUserAsync((own.Id, null, null));
        var colleague = await CreateUserAsync((own.Id, null, "Nhân viên"), (other.Id, otherDept.Id, "Trưởng phòng"));
        var outsider = await CreateUserAsync((other.Id, otherDept.Id, null));
        var allBranches = await CreateUserAsync((null, null, null));

        // Giám đốc hiện tại là người ngoài phạm vi → vẫn giữ nguyên được khi sửa
        await _branchAppService.UpdateAsync(own.Id, BranchInput(own, allBranches.Id));

        using (AsUser(editor.Id))
        {
            var candidates = await _branchAppService.GetDirectorCandidatesAsync();
            candidates.Select(c => c.Id).ShouldBe(new[] { editor.Id, colleague.Id }, ignoreOrder: true);

            // Không lộ phân công tại chi nhánh khác
            var colleagueRow = candidates.Single(c => c.Id == colleague.Id).Assignments.Single();
            colleagueRow.BranchId.ShouldBe(own.Id);

            var current = await _branchAppService.GetAsync(own.Id);
            current.Director!.Id.ShouldBe(allBranches.Id);
            current.Director.IsAllBranches.ShouldBeTrue();

            await _branchAppService.UpdateAsync(own.Id, BranchInput(own, allBranches.Id));

            var picked = await Should.ThrowAsync<ValidationException>(() =>
                _branchAppService.UpdateAsync(own.Id, BranchInput(own, outsider.Id)));
            picked.Message.ShouldContain("chi nhánh bạn quản lý");

            (await _branchAppService.UpdateAsync(own.Id, BranchInput(own, colleague.Id)))
                .DirectorUserId.ShouldBe(colleague.Id);
        }
    }

    [Fact]
    public async Task All_Branches_User_Manages_Every_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var editor = await CreateUserAsync((null, null, null));
        var outsider = await CreateUserAsync((b.Id, null, null));

        using (AsUser(editor.Id))
        {
            var ids = (await _branchAppService.GetListAsync(AllRows())).Items.Select(x => x.Id).ToList();
            ids.ShouldContain(a.Id);
            ids.ShouldContain(b.Id);
            (await _branchAppService.GetDirectorCandidatesAsync()).ShouldContain(c => c.Id == outsider.Id);
            await _branchAppService.UpdateAsync(a.Id, BranchInput(a, outsider.Id));
            await _branchAppService.DeleteAsync(b.Id);
        }

        (await _branchRepository.FindAsync(b.Id)).ShouldBeNull();
    }

    /// <summary>User hiện tại (FakeCurrentPrincipalAccessor) là quản trị hệ thống để gọi được EmployeeAppService.</summary>
    private async Task EnsureCurrentUserIsAdminAsync()
    {
        var admin = await EnsureRoleAsync(UserBranchAccess.SystemAdminRole);
        await WithUnitOfWorkAsync(async () =>
        {
            if (await _userRepository.FindAsync(CurrentUserId) != null)
            {
                return;
            }

            await _userRepository.InsertAsync(new IdentityUser(CurrentUserId, "admin", "admin@abp.io"), autoSave: true);
            var assignment = new UserBranchAssignment(Guid.NewGuid(), CurrentUserId, null);
            assignment.SetRoles(new[] { (await _roleRepository.FindByNormalizedNameAsync(admin.ToUpperInvariant()))!.Id });
            await _assignmentRepository.InsertAsync(assignment, autoSave: true);
        });
    }
}
