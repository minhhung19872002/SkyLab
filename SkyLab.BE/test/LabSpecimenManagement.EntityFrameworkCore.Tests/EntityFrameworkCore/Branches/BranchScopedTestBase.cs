using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Shared;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Helper chung cho test dữ liệu tách theo chi nhánh: tạo chi nhánh / nhân viên, đổi người dùng và chi nhánh đang chọn.
/// User mặc định (FakeCurrentPrincipalAccessor) là quản trị hệ thống (dòng "Tất cả chi nhánh" + admin).
/// </summary>
public abstract class BranchScopedTestBase : LabSpecimenManagementEntityFrameworkCoreTestBase, IAsyncLifetime
{
    /// <summary>User trong FakeCurrentPrincipalAccessor.</summary>
    protected static readonly Guid CurrentUserId = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");

    protected static readonly string SomePermission = PermissionGroupConfigs.All[0].Permissions[0].PermissionName;
    protected static readonly string OtherPermission = PermissionGroupConfigs.All[0].Permissions[1].PermissionName;

    protected IRepository<Branch, Guid> BranchRepository { get; }
    protected IRepository<Department, Guid> DepartmentRepository { get; }
    protected IRepository<UserBranchAssignment, Guid> AssignmentRepository { get; }
    protected IRepository<IdentityUser, Guid> UserRepository { get; }
    protected IIdentityRoleRepository RoleRepository { get; }
    protected ICurrentBranch CurrentBranch { get; }
    protected ICurrentPrincipalAccessor PrincipalAccessor { get; }
    protected IUserBranchAccessProvider AccessProvider { get; }
    protected BranchUserPermissionManager UserPermissionManager { get; }

    protected BranchScopedTestBase()
    {
        BranchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        DepartmentRepository = GetRequiredService<IRepository<Department, Guid>>();
        AssignmentRepository = GetRequiredService<IRepository<UserBranchAssignment, Guid>>();
        UserRepository = GetRequiredService<IRepository<IdentityUser, Guid>>();
        RoleRepository = GetRequiredService<IIdentityRoleRepository>();
        CurrentBranch = GetRequiredService<ICurrentBranch>();
        PrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
        AccessProvider = GetRequiredService<IUserBranchAccessProvider>();
        UserPermissionManager = GetRequiredService<BranchUserPermissionManager>();
    }

    public virtual async Task InitializeAsync()
    {
        await EnsureCurrentUserIsAdminAsync();
        await AccessProvider.ClearUserCacheAsync(CurrentUserId);
    }

    public virtual Task DisposeAsync() => Task.CompletedTask;

    protected IDisposable AsUser(Guid userId) => PrincipalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity(
        new List<Claim> { new(AbpClaimTypes.UserId, userId.ToString()) })));

    protected IDisposable InBranch(Guid branchId) => CurrentBranch.Change(branchId);

    protected IDisposable InAllBranches() => CurrentBranch.Change(null, isAllBranches: true);

    protected static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    protected async Task<Branch> CreateBranchAsync(int sortOrder = 0, bool isActive = true)
    {
        var suffix = Suffix();
        var branch = new Branch(Guid.NewGuid(), "S" + suffix, "CN " + suffix) { SortOrder = sortOrder, IsActive = isActive };
        await WithUnitOfWorkAsync(() => BranchRepository.InsertAsync(branch, autoSave: true));
        return branch;
    }

    protected async Task<Department> CreateDepartmentAsync(Guid branchId)
    {
        var department = new Department(Guid.NewGuid(), "D" + Suffix(), "Phòng " + Suffix()) { BranchId = branchId };
        await WithUnitOfWorkAsync(() => DepartmentRepository.InsertAsync(department, autoSave: true));
        return department;
    }

    /// <summary>Nhân viên được phân công ở các chi nhánh (null = "Tất cả chi nhánh"), không nhóm quyền.</summary>
    protected async Task<IdentityUser> CreateUserAsync(params Guid?[] branchIds)
    {
        var suffix = Suffix().ToLowerInvariant();
        var user = new IdentityUser(Guid.NewGuid(), "s" + suffix, "s" + suffix + "@test.local") { Name = "NV " + suffix };
        await WithUnitOfWorkAsync(async () =>
        {
            await UserRepository.InsertAsync(user, autoSave: true);
            foreach (var branchId in branchIds)
            {
                await AssignmentRepository.InsertAsync(new UserBranchAssignment(Guid.NewGuid(), user.Id, branchId), autoSave: true);
            }
        });
        return user;
    }

    /// <summary>Nhóm quyền thuộc chi nhánh (tên ghép theo BranchRoleNames).</summary>
    protected async Task<IdentityRole> CreateBranchRoleAsync(Guid branchId, string displayName = "NV")
    {
        var role = new IdentityRole(Guid.NewGuid(), BranchRoleNames.Compose(displayName + Suffix(), branchId));
        await WithUnitOfWorkAsync(() => RoleRepository.InsertAsync(role, autoSave: true));
        return role;
    }

    protected Task<HashSet<string>> GetBranchPermissionsAsync(Guid userId, Guid branchId) =>
        WithUnitOfWorkAsync(() => UserPermissionManager.GetNamesAsync(userId, branchId));

    private async Task EnsureCurrentUserIsAdminAsync()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var admin = await RoleRepository.FindByNormalizedNameAsync(UserBranchAccess.SystemAdminRole.ToUpperInvariant());
            if (admin == null)
            {
                admin = await RoleRepository.InsertAsync(new IdentityRole(Guid.NewGuid(), UserBranchAccess.SystemAdminRole), autoSave: true);
            }

            if (await UserRepository.FindAsync(CurrentUserId) != null)
            {
                return;
            }

            await UserRepository.InsertAsync(new IdentityUser(CurrentUserId, "admin", "admin@abp.io"), autoSave: true);
            var assignment = new UserBranchAssignment(Guid.NewGuid(), CurrentUserId, null);
            assignment.SetRoles(new[] { admin.Id });
            await AssignmentRepository.InsertAsync(assignment, autoSave: true);
        });
    }
}
