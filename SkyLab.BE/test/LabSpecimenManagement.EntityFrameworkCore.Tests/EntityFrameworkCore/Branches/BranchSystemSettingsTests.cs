using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.Settings;
using Shouldly;
using Volo.Abp.SettingManagement;
using Xunit;
using ValidationException = LabSpecimenManagement.Common.Exceptions.ValidationException;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Tab "Cài đặt chung" lưu riêng từng chi nhánh: chỉ sửa ở chi nhánh đang chọn,
/// "Tất cả chi nhánh" chỉ xem; chi nhánh chưa sửa lấy giá trị chung (cài đặt cũ).
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class BranchSystemSettingsTests : BranchScopedTestBase
{
    private readonly ISettingsAppService _appService;
    private readonly ISettingManager _settingManager;

    public BranchSystemSettingsTests()
    {
        _appService = GetRequiredService<ISettingsAppService>();
        _settingManager = GetRequiredService<ISettingManager>();
    }

    private static SystemSettingsDto Settings(string labName, int tat = 7, Guid? branchId = null) => new()
    {
        LabName = labName,
        LabCode = "LC",
        Address = "Địa chỉ " + labName,
        DefaultTAT = tat,
        WorkingDays = new List<string> { "Mon", "Tue" },
        Language = "vi",
        Timezone = "Asia/Ho_Chi_Minh",
        BranchId = branchId,
    };

    private async Task<SystemSettingsDto> SaveInAsync(Guid branchId, SystemSettingsDto input)
    {
        using (InBranch(branchId))
        {
            return await WithUnitOfWorkAsync(() => _appService.UpdateSystemSettingsAsync(input));
        }
    }

    private Task<SystemSettingsDto> GetAsync(Guid? branchId = null) =>
        WithUnitOfWorkAsync(() => _appService.GetSystemSettingsAsync(branchId));

    [Fact]
    public async Task Each_Branch_Keeps_Its_Own_Settings_And_Falls_Back_To_Shared_Values()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var c = await CreateBranchAsync();
        var shared = "Chung " + Suffix();
        await WithUnitOfWorkAsync(() => _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.System.LabName, shared));

        var savedA = await SaveInAsync(a.Id, Settings("PTN A", 3, a.Id));
        await SaveInAsync(b.Id, Settings("PTN B", 9));

        savedA.LabName.ShouldBe("PTN A");
        savedA.BranchId.ShouldBe(a.Id);
        savedA.IsReadOnly.ShouldBeFalse();

        using (InBranch(a.Id))
        {
            var dto = await GetAsync();
            dto.LabName.ShouldBe("PTN A");
            dto.DefaultTAT.ShouldBe(3);
            dto.WorkingDays.ShouldBe(new[] { "Mon", "Tue" });
            dto.BranchId.ShouldBe(a.Id);
            dto.BranchName.ShouldBe(a.Name);
            dto.IsReadOnly.ShouldBeFalse();
        }

        using (InBranch(b.Id))
        {
            var dto = await GetAsync();
            dto.LabName.ShouldBe("PTN B");
            dto.DefaultTAT.ShouldBe(9);
        }

        // Chi nhánh chưa sửa → giá trị chung
        using (InBranch(c.Id))
        {
            var dto = await GetAsync();
            dto.LabName.ShouldBe(shared);
            dto.IsReadOnly.ShouldBeFalse();
        }

        // Sửa giá trị chung không ảnh hưởng chi nhánh đã có cài đặt riêng
        await WithUnitOfWorkAsync(() => _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.System.LabName, shared + "*"));
        using (InBranch(a.Id))
        {
            (await GetAsync()).LabName.ShouldBe("PTN A");
        }

        using (InBranch(c.Id))
        {
            (await GetAsync()).LabName.ShouldBe(shared + "*");
        }
    }

    [Fact]
    public async Task Clearing_A_Field_Keeps_It_Empty_Instead_Of_Falling_Back()
    {
        var a = await CreateBranchAsync();
        await WithUnitOfWorkAsync(() => _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.System.Address, "Địa chỉ chung"));

        var input = Settings("PTN A");
        input.Address = string.Empty;
        await SaveInAsync(a.Id, input);

        using (InBranch(a.Id))
        {
            (await GetAsync()).Address.ShouldBe(string.Empty);
        }
    }

    [Fact]
    public async Task All_Branches_Mode_Is_Read_Only()
    {
        var a = await CreateBranchAsync();
        await SaveInAsync(a.Id, Settings("PTN A"));

        using (InAllBranches())
        {
            var ex = await Should.ThrowAsync<ValidationException>(() =>
                WithUnitOfWorkAsync(() => _appService.UpdateSystemSettingsAsync(Settings("Sửa từ tất cả", branchId: a.Id))));
            ex.Message.ShouldContain("chọn 1 chi nhánh cụ thể");

            // Chọn chi nhánh để xem
            var dto = await GetAsync(a.Id);
            dto.LabName.ShouldBe("PTN A");
            dto.BranchName.ShouldBe(a.Name);
            dto.IsReadOnly.ShouldBeTrue();

            // Không chọn → giá trị chung
            var global = await GetAsync();
            global.BranchId.ShouldBeNull();
            global.IsReadOnly.ShouldBeTrue();
        }

        // Không có ngữ cảnh chi nhánh cũng không sửa được
        await Should.ThrowAsync<ValidationException>(() =>
            WithUnitOfWorkAsync(() => _appService.UpdateSystemSettingsAsync(Settings("Không ngữ cảnh"))));

        using (InBranch(a.Id))
        {
            (await GetAsync()).LabName.ShouldBe("PTN A");
        }
    }

    [Fact]
    public async Task Cannot_Save_Settings_Of_Another_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        await SaveInAsync(b.Id, Settings("PTN B"));

        var ex = await Should.ThrowAsync<ValidationException>(() => SaveInAsync(a.Id, Settings("Ghi đè B", branchId: b.Id)));
        ex.Message.ShouldContain("chi nhánh đang chọn");

        using (InBranch(b.Id))
        {
            (await GetAsync()).LabName.ShouldBe("PTN B");
        }

        // Admin đang ở A xem cài đặt của B → chỉ xem
        using (InBranch(a.Id))
        {
            var dto = await GetAsync(b.Id);
            dto.LabName.ShouldBe("PTN B");
            dto.IsReadOnly.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task Employee_Cannot_View_Settings_Of_Branch_They_Do_Not_Work_At()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id);
        await SaveInAsync(b.Id, Settings("PTN B"));

        using (AsUser(user.Id))
        using (InBranch(a.Id))
        {
            var ex = await Should.ThrowAsync<ValidationException>(() => GetAsync(b.Id));
            ex.Message.ShouldContain("không có quyền xem");

            var own = await GetAsync();
            own.BranchId.ShouldBe(a.Id);
            own.IsReadOnly.ShouldBeFalse();
        }
    }
}
