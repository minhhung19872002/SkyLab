using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.BackgroundJobs;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.TemporaryAccess;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;
using ValidationException = LabSpecimenManagement.Common.Exceptions.ValidationException;
using VoloEntityNotFoundException = Volo.Abp.Domain.Entities.EntityNotFoundException;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Lịch trực (cấp quyền tạm thời) thuộc 1 chi nhánh: chỉ cấp / sửa / thu hồi ở chi nhánh đang chọn,
/// quyền tạm thời chỉ có hiệu lực ở chi nhánh đó, "Tất cả chi nhánh" chỉ xem.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class TemporaryAccessBranchTests : BranchScopedTestBase
{
    private const string QuoteModule = "BaoGia";
    private const string RequestModule = "PhieuYeuCau";

    private static readonly List<string> QuotePermissions = TemporaryAccessPermissionMapper.GetPermissionsForModule(QuoteModule);
    private static readonly List<string> RequestPermissions = TemporaryAccessPermissionMapper.GetPermissionsForModule(RequestModule);

    private readonly ITemporaryAccessGrantAppService _appService;
    private readonly TemporaryAccessGrantExpirationJob _job;
    private readonly IRepository<TemporaryAccessGrant, Guid> _grantRepository;
    private readonly IDataFilter _dataFilter;
    private readonly FakeNotificationHubService _hub;

    public TemporaryAccessBranchTests()
    {
        _appService = GetRequiredService<ITemporaryAccessGrantAppService>();
        _job = GetRequiredService<TemporaryAccessGrantExpirationJob>();
        _grantRepository = GetRequiredService<IRepository<TemporaryAccessGrant, Guid>>();
        _dataFilter = GetRequiredService<IDataFilter>();
        _hub = GetRequiredService<FakeNotificationHubService>();
    }

    #region Helpers

    private static CreateTemporaryAccessGrantDto Internal(Guid userId, params string[] modules) => new()
    {
        EmployeeType = TemporaryEmployeeType.Internal,
        UserId = userId,
        StartDate = VietnamTime.Today,
        ExpiryDate = VietnamTime.Today.AddDays(2),
        SelectedModules = modules.ToList(),
    };

    private static UpdateTemporaryAccessGrantDto Update(params string[] modules) => new()
    {
        StartDate = VietnamTime.Today,
        ExpiryDate = VietnamTime.Today.AddDays(3),
        SelectedModules = modules.ToList(),
    };

    private async Task<TemporaryAccessGrantDto> CreateInAsync(Guid branchId, CreateTemporaryAccessGrantDto input)
    {
        using (InBranch(branchId))
        {
            return await _appService.CreateAsync(input);
        }
    }

    private async Task ExpireInAsync(Guid branchId, Guid grantId)
    {
        using (InBranch(branchId))
        {
            await _appService.ExpireAsync(grantId);
        }
    }

    private Task<TemporaryAccessGrant> GetGrantAsync(Guid id) =>
        WithUnitOfWorkAsync(async () =>
        {
            using (_dataFilter.Disable<IMultiBranch>())
            {
                return await _grantRepository.GetAsync(id);
            }
        });

    /// <summary>Đẩy ngày hết hạn về quá khứ để job quét được.</summary>
    private Task MakeOverdueAsync(Guid id) =>
        WithUnitOfWorkAsync(async () =>
        {
            using (_dataFilter.Disable<IMultiBranch>())
            {
                var grant = await _grantRepository.GetAsync(id);
                grant.ExpiryDate = DateTime.Now.AddMinutes(-5);
                await _grantRepository.UpdateAsync(grant, autoSave: true);
            }
        });

    #endregion

    #region Cấp lịch trực

    [Fact]
    public async Task Create_Requires_A_Specific_Branch()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);

        using (InAllBranches())
        {
            var ex = await Should.ThrowAsync<ValidationException>(() => _appService.CreateAsync(Internal(user.Id, QuoteModule)));
            ex.Message.ShouldContain("chọn 1 chi nhánh cụ thể");
        }

        // Không có ngữ cảnh chi nhánh (job, gọi nội bộ) cũng không được cấp
        await Should.ThrowAsync<ValidationException>(() => _appService.CreateAsync(Internal(user.Id, QuoteModule)));

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Create_Rejects_Employee_Not_Working_At_Current_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);
        var allRowUser = await CreateUserAsync((Guid?)null);

        var ex = await Should.ThrowAsync<UserFriendlyException>(() => CreateInAsync(b.Id, Internal(user.Id, QuoteModule)));
        ex.Message.ShouldContain("chưa được phân công tại chi nhánh này");
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBeEmpty();

        // Dòng "Tất cả chi nhánh" làm được ở mọi chi nhánh
        var dto = await CreateInAsync(b.Id, Internal(allRowUser.Id, QuoteModule));
        dto.BranchId.ShouldBe(b.Id);
    }

    [Fact]
    public async Task Create_Grants_Permissions_Only_At_Current_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);

        var dto = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));

        dto.BranchId.ShouldBe(a.Id);
        dto.BranchName.ShouldBe(a.Name);
        dto.BranchCode.ShouldBe(a.Code);
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task External_Account_Is_Assigned_To_Current_Branch_Without_Roles()
    {
        var a = await CreateBranchAsync();
        var username = "ctv" + Suffix().ToLowerInvariant();

        var dto = await CreateInAsync(a.Id, new CreateTemporaryAccessGrantDto
        {
            EmployeeType = TemporaryEmployeeType.External,
            ExternalUsername = username,
            ExternalFullName = "Cộng tác viên",
            ExternalPassword = "Abc@123",
            ExternalConfirmPassword = "Abc@123",
            StartDate = VietnamTime.Today,
            ExpiryDate = VietnamTime.Today.AddDays(1),
            SelectedModules = new List<string> { QuoteModule },
        });

        dto.BranchId.ShouldBe(a.Id);
        var externalId = dto.ExternalUserId!.Value;
        var assignment = (await WithUnitOfWorkAsync(() => AssignmentRepository.GetListAsync(x => x.UserId == externalId)))
            .ShouldHaveSingleItem();
        assignment.BranchId.ShouldBe(a.Id);
        assignment.Roles.ShouldBeEmpty();
        (await GetBranchPermissionsAsync(externalId, a.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);

        // Thu hồi: khoá tài khoản, gỡ quyền, báo đăng xuất
        await ExpireInAsync(a.Id, dto.Id);

        (await GetBranchPermissionsAsync(externalId, a.Id)).ShouldBeEmpty();
        (await WithUnitOfWorkAsync(() => UserRepository.GetAsync(externalId))).IsActive.ShouldBeFalse();
        _hub.ExpiredAccounts.ShouldContain(externalId);
    }

    #endregion

    #region Xem danh sách

    [Fact]
    public async Task List_Stats_And_Get_Are_Scoped_To_Current_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var grantA = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));
        var grantB = await CreateInAsync(b.Id, Internal(user.Id, QuoteModule));
        var filter = new TemporaryAccessGrantPagedRequestDto { Filter = user.Name, MaxResultCount = 100 };

        using (InBranch(a.Id))
        {
            var list = await _appService.GetListAsync(filter);
            list.TotalCount.ShouldBe(1);
            list.Items.Single().Id.ShouldBe(grantA.Id);

            var stats = await _appService.GetStatsAsync();
            stats.Total.ShouldBe(1);
            stats.Active.ShouldBe(1);

            (await _appService.GetAsync(grantA.Id)).BranchId.ShouldBe(a.Id);
            await Should.ThrowAsync<VoloEntityNotFoundException>(() => _appService.GetAsync(grantB.Id));
        }

        using (InAllBranches())
        {
            var list = await _appService.GetListAsync(filter);
            list.Items.Select(x => x.Id).ShouldBe(new[] { grantA.Id, grantB.Id }, ignoreOrder: true);
            list.Items.Single(x => x.Id == grantB.Id).BranchName.ShouldBe(b.Name);
        }
    }

    #endregion

    #region Sửa / thu hồi

    [Fact]
    public async Task Update_And_Expire_Are_Blocked_In_All_Branches_Mode()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);
        var grant = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));

        using (InAllBranches())
        {
            await Should.ThrowAsync<ValidationException>(() => _appService.UpdateAsync(grant.Id, Update(RequestModule)));
            await Should.ThrowAsync<ValidationException>(() => _appService.ExpireAsync(grant.Id));
        }

        (await GetGrantAsync(grant.Id)).Status.ShouldBe(GrantStatus.Active);
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);
    }

    [Fact]
    public async Task Grant_Of_Another_Branch_Cannot_Be_Updated_Or_Expired()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var grant = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));

        using (InBranch(b.Id))
        {
            await Should.ThrowAsync<VoloEntityNotFoundException>(() => _appService.UpdateAsync(grant.Id, Update(RequestModule)));
            await Should.ThrowAsync<VoloEntityNotFoundException>(() => _appService.ExpireAsync(grant.Id));
        }

        (await GetGrantAsync(grant.Id)).Status.ShouldBe(GrantStatus.Active);
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Update_Changes_Permissions_Only_At_Grant_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var grantA = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));
        await CreateInAsync(b.Id, Internal(user.Id, QuoteModule));

        using (InBranch(a.Id))
        {
            await _appService.UpdateAsync(grantA.Id, Update(RequestModule));
        }

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(RequestPermissions, ignoreOrder: true);
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);
    }

    [Fact]
    public async Task Expire_Revokes_Only_At_Grant_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var grantA = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));
        var grantB = await CreateInAsync(b.Id, Internal(user.Id, QuoteModule));

        await ExpireInAsync(a.Id, grantA.Id);

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);
        (await GetGrantAsync(grantA.Id)).Status.ShouldBe(GrantStatus.Expired);
        (await GetGrantAsync(grantB.Id)).Status.ShouldBe(GrantStatus.Active);

        // Thu hồi lần 2 → báo lỗi, không đụng gì thêm
        await Should.ThrowAsync<UserFriendlyException>(() => ExpireInAsync(a.Id, grantA.Id));
    }

    [Fact]
    public async Task Overlapping_Grants_In_Same_Branch_Keep_Permissions_Until_The_Last_Expires()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);
        var first = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));
        var second = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));

        await ExpireInAsync(a.Id, first.Id);
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);

        await ExpireInAsync(a.Id, second.Id);
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Personal_Permission_Survives_Grant_Expiry()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);
        var personal = QuotePermissions[0];
        await WithUnitOfWorkAsync(() => UserPermissionManager.SetAsync(user.Id, a.Id, new[] { personal }));

        var grant = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);

        await ExpireInAsync(a.Id, grant.Id);

        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(new[] { personal });
    }

    #endregion

    #region Job hết hạn

    [Fact]
    public async Task Expiration_Job_Revokes_Only_At_Grant_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var grantA = await CreateInAsync(a.Id, Internal(user.Id, QuoteModule));
        var grantB = await CreateInAsync(b.Id, Internal(user.Id, QuoteModule));
        await MakeOverdueAsync(grantA.Id);

        await _job.ExecuteAsync();

        (await GetGrantAsync(grantA.Id)).Status.ShouldBe(GrantStatus.Expired);
        (await GetGrantAsync(grantB.Id)).Status.ShouldBe(GrantStatus.Active);
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBeEmpty();
        (await GetBranchPermissionsAsync(user.Id, b.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);
    }

    [Fact]
    public async Task Expiration_Job_Expires_Legacy_Grant_Without_Branch()
    {
        var a = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);
        await WithUnitOfWorkAsync(() => UserPermissionManager.SetAsync(user.Id, a.Id, QuotePermissions));
        var legacy = new TemporaryAccessGrant
        {
            EmployeeType = TemporaryEmployeeType.Internal,
            UserId = user.Id,
            EmployeeFullName = "Lịch trực cũ",
            StartDate = DateTime.Today.AddDays(-2),
            ExpiryDate = DateTime.Now.AddMinutes(-5),
            SelectedModules = "[\"" + QuoteModule + "\"]",
            GrantedPermissions = System.Text.Json.JsonSerializer.Serialize(QuotePermissions),
        };
        await WithUnitOfWorkAsync(() => _grantRepository.InsertAsync(legacy, autoSave: true));

        await _job.ExecuteAsync();

        var saved = await GetGrantAsync(legacy.Id);
        saved.Status.ShouldBe(GrantStatus.Expired);
        saved.BranchId.ShouldBeNull();
        // Không biết chi nhánh → không đụng quyền ở chi nhánh nào
        (await GetBranchPermissionsAsync(user.Id, a.Id)).ShouldBe(QuotePermissions, ignoreOrder: true);
    }

    #endregion
}
