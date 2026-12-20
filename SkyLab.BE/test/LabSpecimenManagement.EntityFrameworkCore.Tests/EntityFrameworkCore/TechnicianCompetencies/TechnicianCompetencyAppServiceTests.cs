using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.EntityFrameworkCore.Branches;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.TechnicianCompetencies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.TechnicianCompetencies;

/// <summary>
/// Năng lực thử nghiệm (tab Chi tiết nhân viên): danh mục từ dịch vụ đang hoạt động, thêm / đánh giá lại / thu hồi,
/// lịch sử, hồ sơ chung theo NV × chi nhánh, tệp minh chứng — kèm các trường hợp biên.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class TechnicianCompetencyAppServiceTests : BranchScopedTestBase
{
    private static readonly string WebRoot = Path.Combine(Path.GetTempPath(), "skylab-competency-tests");

    private readonly ITechnicianCompetencyAppService _service;
    private readonly IRepository<TechnicianCompetency, Guid> _competencyRepository;
    private readonly IRepository<TechnicianCompetencyHistory, Guid> _historyRepository;
    private readonly IRepository<TestMethod, Guid> _methodRepository;
    private readonly IRepository<Indicator, Guid> _indicatorRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly IRepository<TestMethodIndicator, Guid> _tmiRepository;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;

    public TechnicianCompetencyAppServiceTests()
    {
        _service = GetRequiredService<ITechnicianCompetencyAppService>();
        _competencyRepository = GetRequiredService<IRepository<TechnicianCompetency, Guid>>();
        _historyRepository = GetRequiredService<IRepository<TechnicianCompetencyHistory, Guid>>();
        _methodRepository = GetRequiredService<IRepository<TestMethod, Guid>>();
        _indicatorRepository = GetRequiredService<IRepository<Indicator, Guid>>();
        _specimenTypeRepository = GetRequiredService<IRepository<SpecimenType, Guid>>();
        _tmiRepository = GetRequiredService<IRepository<TestMethodIndicator, Guid>>();
        _laboratoryRepository = GetRequiredService<IRepository<Laboratory, Guid>>();
    }

    protected override void AfterAddApplication(IServiceCollection services)
    {
        var env = Substitute.For<IWebHostEnvironment>();
        env.WebRootPath.Returns(WebRoot);
        env.ContentRootPath.Returns(WebRoot);
        services.RemoveAll<IWebHostEnvironment>();
        services.AddSingleton(env);
        base.AfterAddApplication(services);
    }

    #region Helpers

    private sealed class Seed
    {
        public Guid BranchId { get; init; }
        public Guid Water { get; init; }
        public Guid Soil { get; init; }
        public Guid Ph { get; init; }
        public Guid Arsenic { get; init; }
        public Guid Method1 { get; init; }
        public Guid Method2 { get; init; }
        public Guid InactiveMethod { get; init; }
        public Guid SubIndicator { get; init; }
        public Guid InactiveSpecimenType { get; init; }
    }

    private static CompetencyItemKeyDto Key(Guid? specimenTypeId, Guid indicatorId, Guid methodId) =>
        new() { SpecimenTypeId = specimenTypeId, IndicatorId = indicatorId, TestMethodId = methodId };

    private static CreateTechnicianCompetenciesDto Create(DateTime evaluated, DateTime? expiry, params CompetencyItemKeyDto[] items) =>
        new() { Items = items.ToList(), EvaluatedDate = evaluated, ExpiryDate = expiry };

    private static readonly DateTime Day = new(2026, 12, 20);

    /// <summary>
    /// Danh mục 1 chi nhánh:
    /// Nước·pH·PP1, Nước·pH·PP2, Nước·Asen·PP1, Đất·pH·PP1, (không nền)·pH·PP1 (hợp lệ);
    /// loại: PP ngừng, chỉ tiêu phụ, dịch vụ ngừng, nền mẫu ngừng.
    /// </summary>
    private async Task<Seed> SeedCatalogAsync(Guid branchId)
    {
        var department = await CreateDepartmentAsync(branchId);
        using (InBranch(branchId))
        {
            return await WithUnitOfWorkAsync(async () =>
            {
                var lab = await _laboratoryRepository.InsertAsync(new Laboratory(Guid.NewGuid(), "L" + Suffix(), department.Id), autoSave: true);

                SpecimenType St(string name, bool active = true) => new(Guid.NewGuid(), "ST" + Suffix(), name) { IsActive = active };
                Indicator Ind(string name, Guid? parent = null) => new(Guid.NewGuid(), "I" + Suffix(), name, null, lab.Id, parent);
                TestMethod Tm(string name, bool active = true) => new(Guid.NewGuid(), "M" + Suffix(), name) { IsActive = active };

                var water = await _specimenTypeRepository.InsertAsync(St("Nước"), autoSave: true);
                var soil = await _specimenTypeRepository.InsertAsync(St("Đất"), autoSave: true);
                var inactiveSt = await _specimenTypeRepository.InsertAsync(St("Khí", active: false), autoSave: true);
                var ph = await _indicatorRepository.InsertAsync(Ind("pH"), autoSave: true);
                var arsenic = await _indicatorRepository.InsertAsync(Ind("Asen"), autoSave: true);
                var sub = await _indicatorRepository.InsertAsync(Ind("pH con", ph.Id), autoSave: true);
                var m1 = await _methodRepository.InsertAsync(Tm("TCVN 1"), autoSave: true);
                var m2 = await _methodRepository.InsertAsync(Tm("TCVN 2"), autoSave: true);
                var inactiveM = await _methodRepository.InsertAsync(Tm("TCVN cũ", active: false), autoSave: true);

                async Task Tmi(Guid method, Guid indicator, Guid? st, bool active = true) =>
                    await _tmiRepository.InsertAsync(new TestMethodIndicator(Guid.NewGuid(), method, indicator, 100, st, isActive: active), autoSave: true);

                await Tmi(m1.Id, ph.Id, water.Id);
                await Tmi(m2.Id, ph.Id, water.Id);
                await Tmi(m1.Id, arsenic.Id, water.Id);
                await Tmi(m1.Id, ph.Id, soil.Id);
                await Tmi(m1.Id, ph.Id, null);
                await Tmi(inactiveM.Id, ph.Id, water.Id);
                await Tmi(m1.Id, sub.Id, water.Id);
                await Tmi(m2.Id, arsenic.Id, water.Id, active: false);
                await Tmi(m1.Id, ph.Id, inactiveSt.Id);

                return new Seed
                {
                    BranchId = branchId,
                    Water = water.Id,
                    Soil = soil.Id,
                    Ph = ph.Id,
                    Arsenic = arsenic.Id,
                    Method1 = m1.Id,
                    Method2 = m2.Id,
                    InactiveMethod = inactiveM.Id,
                    SubIndicator = sub.Id,
                    InactiveSpecimenType = inactiveSt.Id,
                };
            });
        }
    }

    /// <summary>Nhân viên có chức vụ tại từng chi nhánh (null = dòng "Tất cả chi nhánh").</summary>
    private async Task<IdentityUser> CreateEmployeeAsync(params (Guid? BranchId, string? Position)[] rows)
    {
        var suffix = Suffix().ToLowerInvariant();
        var user = new IdentityUser(Guid.NewGuid(), "t" + suffix, "t" + suffix + "@test.local") { Name = "TNV " + suffix };
        await WithUnitOfWorkAsync(async () =>
        {
            await UserRepository.InsertAsync(user, autoSave: true);
            foreach (var (branchId, position) in rows)
            {
                await AssignmentRepository.InsertAsync(
                    new UserBranchAssignment(Guid.NewGuid(), user.Id, branchId) { Position = position }, autoSave: true);
            }
        });
        return user;
    }

    private async Task<(Seed Seed, IdentityUser User)> SetupAsync()
    {
        var branch = await CreateBranchAsync();
        var seed = await SeedCatalogAsync(branch.Id);
        var user = await CreateEmployeeAsync((branch.Id, TechnicianCompetencyConsts.TechnicianPosition));
        return (seed, user);
    }

    private Task<T> In<T>(Guid branchId, Func<Task<T>> action)
    {
        using (InBranch(branchId))
        {
            return WithUnitOfWorkAsync(action);
        }
    }

    private async Task In(Guid branchId, Func<Task> action)
    {
        using (InBranch(branchId))
        {
            await WithUnitOfWorkAsync(action);
        }
    }

    #endregion

    #region Chức vụ Thử nghiệm viên

    [Fact]
    public async Task IsTechnician_DungChucVuTaiChiNhanh()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var tnvA = await CreateEmployeeAsync((a.Id, "Thử nghiệm viên"), (b.Id, "Trưởng phòng"));
        var allBranchTnv = await CreateEmployeeAsync((null, " thử nghiệm viên "));
        var noPosition = await CreateEmployeeAsync((a.Id, null));
        var noAssignment = await CreateEmployeeAsync();

        (await In(a.Id, () => _service.GetOverviewAsync(tnvA.Id))).IsTechnician.ShouldBeTrue();
        (await In(b.Id, () => _service.GetOverviewAsync(tnvA.Id))).IsTechnician.ShouldBeFalse();
        (await In(a.Id, () => _service.GetOverviewAsync(allBranchTnv.Id))).IsTechnician.ShouldBeTrue();
        (await In(a.Id, () => _service.GetOverviewAsync(noPosition.Id))).IsTechnician.ShouldBeFalse();
        (await In(a.Id, () => _service.GetOverviewAsync(noAssignment.Id))).IsTechnician.ShouldBeFalse();

        using (InAllBranches())
        {
            (await WithUnitOfWorkAsync(() => _service.GetOverviewAsync(tnvA.Id))).IsTechnician.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task KhongPhaiTNV_KhongDuocThemHoacSuaHoSo()
    {
        var (seed, _) = await SetupAsync();
        var manager = await CreateEmployeeAsync((seed.BranchId, "Trưởng phòng"));

        var ex = await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.CreateManyAsync(manager.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1)))));
        ex.Message.ShouldBe("Nhân viên không có chức vụ Thử nghiệm viên tại chi nhánh này.");

        await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.UpdateProfileAsync(manager.Id, new UpdateTechnicianCompetencyProfileDto { Qualification = "x" })));
    }

    [Fact]
    public async Task CheDoTatCaChiNhanh_KhongDuocCapNhat()
    {
        var (seed, user) = await SetupAsync();
        using (InAllBranches())
        {
            var ex = await Should.ThrowAsync<UserFriendlyException>(() => WithUnitOfWorkAsync(() =>
                _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1)))));
            ex.Message.ShouldContain("chi nhánh cụ thể");

            await Should.ThrowAsync<UserFriendlyException>(() => WithUnitOfWorkAsync(() =>
                _service.UploadEvidenceAsync("a.pdf", new byte[] { 1 })));
        }
    }

    #endregion

    #region Danh mục

    [Fact]
    public async Task Catalog_ChiLayDichVuDangHoatDong_BoChiTieuPhu_GopTrung()
    {
        var (seed, user) = await SetupAsync();
        var otherBranch = await CreateBranchAsync();
        await SeedCatalogAsync(otherBranch.Id);

        var catalog = await In(seed.BranchId, () => _service.GetCatalogAsync(user.Id));

        catalog.Select(c => (c.SpecimenTypeId, c.IndicatorId, c.TestMethodId)).ShouldBe(
            new (Guid?, Guid, Guid)[]
            {
                (seed.Water, seed.Ph, seed.Method1),
                (seed.Water, seed.Ph, seed.Method2),
                (seed.Water, seed.Arsenic, seed.Method1),
                (seed.Soil, seed.Ph, seed.Method1),
                (null, seed.Ph, seed.Method1),
            },
            ignoreOrder: true);
        catalog.ShouldNotContain(c => c.TestMethodId == seed.InactiveMethod);
        catalog.ShouldNotContain(c => c.IndicatorId == seed.SubIndicator);
        catalog.ShouldNotContain(c => c.SpecimenTypeId == seed.InactiveSpecimenType);
        catalog.Single(c => c.SpecimenTypeId == null).SpecimenTypeName.ShouldBe("(Không nền mẫu)");
        catalog.ShouldAllBe(c => !c.IsAuthorized);
    }

    [Fact]
    public async Task Catalog_DanhDauMucDaUyQuyen()
    {
        var (seed, user) = await SetupAsync();
        await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(null, seed.Ph, seed.Method1))));

        var catalog = await In(seed.BranchId, () => _service.GetCatalogAsync(user.Id));
        catalog.Where(c => c.IsAuthorized).Select(c => c.SpecimenTypeId).ShouldBe(new Guid?[] { null });
    }

    #endregion

    #region Thêm ủy quyền

    [Fact]
    public async Task Create_KhongThoiHan_Luu9999_TraVeNull_GhiLichSu()
    {
        var (seed, user) = await SetupAsync();

        var created = await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null,
            Key(seed.Water, seed.Ph, seed.Method1),
            Key(seed.Water, seed.Ph, seed.Method1), // trùng trong cùng lần chọn → 1 dòng
            Key(null, seed.Ph, seed.Method1))));

        created.Count.ShouldBe(2);
        created.ShouldAllBe(c => c.ExpiryDate == null && !c.IsExpired && c.EvaluatedDate == Day);

        var stored = await In(seed.BranchId, () => _competencyRepository.GetListAsync(c => c.UserId == user.Id));
        stored.Count.ShouldBe(2);
        stored.ShouldAllBe(c => c.ExpiryDate == new DateTime(9999, 12, 31) && c.HasNoExpiry && c.BranchId == seed.BranchId);

        var history = await In(seed.BranchId, () => _service.GetHistoryAsync(user.Id, null));
        history.Count.ShouldBe(2);
        history.ShouldAllBe(h => h.Action == TechnicianCompetencyAction.Added && h.Detail == "Ngày đánh giá 20/12/2026 · Hết hạn Không thời hạn");
        history.Select(h => h.ItemName).ShouldBe(new[] { "Nước · pH · TCVN 1", "(Không nền mẫu) · pH · TCVN 1" }, ignoreOrder: true);

        var overview = await In(seed.BranchId, () => _service.GetOverviewAsync(user.Id));
        overview.Items.Select(i => i.SpecimenTypeName).ShouldBe(new[] { "(Không nền mẫu)", "Nước" });
    }

    [Fact]
    public async Task Create_CoNgayHetHan_VaNam9999_CoiLaKhongThoiHan()
    {
        var (seed, user) = await SetupAsync();

        var created = await In(seed.BranchId, () => _service.CreateManyAsync(user.Id,
            Create(Day.AddHours(15), new DateTime(2027, 12, 20, 23, 0, 0), Key(seed.Water, seed.Ph, seed.Method1))));
        created.Single().EvaluatedDate.ShouldBe(Day); // bỏ phần giờ
        created.Single().ExpiryDate.ShouldBe(new DateTime(2027, 12, 20));

        var noExpiry = await In(seed.BranchId, () => _service.CreateManyAsync(user.Id,
            Create(Day, new DateTime(9999, 12, 31), Key(seed.Water, seed.Ph, seed.Method2))));
        noExpiry.Single().ExpiryDate.ShouldBeNull();

        var history = await In(seed.BranchId, () => _service.GetHistoryAsync(user.Id, null));
        history.ShouldContain(h => h.Detail == "Ngày đánh giá 20/12/2026 · Hết hạn 20/12/2027");
    }

    [Theory]
    [InlineData(0, "Ngày hết hạn phải sau ngày đánh giá.")]
    [InlineData(-1, "Ngày hết hạn phải sau ngày đánh giá.")]
    public async Task Create_NgayHetHanKhongSauNgayDanhGia_BaoLoi(int offsetDays, string expected)
    {
        var (seed, user) = await SetupAsync();
        var ex = await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.CreateManyAsync(user.Id, Create(Day, Day.AddDays(offsetDays).AddHours(10), Key(seed.Water, seed.Ph, seed.Method1)))));
        ex.Message.ShouldBe(expected);
    }

    [Fact]
    public async Task Create_ThieuNgayDanhGia_HoacKhongChonMuc_BaoLoi()
    {
        var (seed, user) = await SetupAsync();

        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.CreateManyAsync(user.Id, Create(default, null, Key(seed.Water, seed.Ph, seed.Method1))))))
            .Message.ShouldBe("Vui lòng chọn ngày đánh giá.");

        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.CreateManyAsync(user.Id, new CreateTechnicianCompetenciesDto { Items = null!, EvaluatedDate = Day }))))
            .Message.ShouldBe("Vui lòng chọn ít nhất 1 chỉ tiêu và phương pháp.");

        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.CreateManyAsync(user.Id, Create(Day, null)))))
            .Message.ShouldBe("Vui lòng chọn ít nhất 1 chỉ tiêu và phương pháp.");
    }

    [Fact]
    public async Task Create_MucKhongConHoatDong_HoacChiNhanhKhac_BaoLoi_KhongLuuGi()
    {
        var (seed, user) = await SetupAsync();
        var other = await CreateBranchAsync();
        var otherSeed = await SeedCatalogAsync(other.Id);

        foreach (var key in new[]
                 {
                     Key(seed.Water, seed.Ph, seed.InactiveMethod),
                     Key(seed.Water, seed.SubIndicator, seed.Method1),
                     Key(seed.Water, seed.Arsenic, seed.Method2), // dịch vụ ngừng
                     Key(seed.InactiveSpecimenType, seed.Ph, seed.Method1),
                     Key(seed.Soil, seed.Arsenic, seed.Method1), // không có dịch vụ
                     Key(otherSeed.Water, otherSeed.Ph, otherSeed.Method1),
                 })
        {
            var ex = await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
                _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1), key))));
            ex.Message.ShouldContain("không còn hoạt động");
        }

        (await In(seed.BranchId, () => _competencyRepository.GetCountAsync())).ShouldBe(0);
    }

    [Fact]
    public async Task Create_TrungMucDangUyQuyen_BaoLoi()
    {
        var (seed, user) = await SetupAsync();
        await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1))));

        var ex = await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method2), Key(seed.Water, seed.Ph, seed.Method1)))));
        ex.Message.ShouldContain("Đánh giá lại");
        (await In(seed.BranchId, () => _competencyRepository.GetListAsync(c => c.UserId == user.Id))).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Create_HaiTNV_CungMuc_KhongAnhHuongNhau()
    {
        var (seed, user) = await SetupAsync();
        var other = await CreateEmployeeAsync((seed.BranchId, TechnicianCompetencyConsts.TechnicianPosition));
        var key = Key(null, seed.Ph, seed.Method1);

        await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, key)));
        await In(seed.BranchId, () => _service.CreateManyAsync(other.Id, Create(Day, null, key)));

        (await In(seed.BranchId, () => _service.GetOverviewAsync(user.Id))).Items.Count.ShouldBe(1);
        (await In(seed.BranchId, () => _service.GetOverviewAsync(other.Id))).Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task HetHan_QuaNgayHetHan_IsExpired()
    {
        var (seed, user) = await SetupAsync();
        var created = await In(seed.BranchId, () => _service.CreateManyAsync(user.Id,
            Create(new DateTime(2020, 1, 1), new DateTime(2021, 1, 1), Key(seed.Water, seed.Ph, seed.Method1))));
        created.Single().IsExpired.ShouldBeTrue();
    }

    [Fact]
    public async Task DuLieuTachTheoChiNhanh()
    {
        var (seed, user) = await SetupAsync();
        var other = await CreateBranchAsync();
        await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1))));
        await In(seed.BranchId, () => _service.UpdateProfileAsync(user.Id, new UpdateTechnicianCompetencyProfileDto { Qualification = "Cử nhân" }));

        var overview = await In(other.Id, () => _service.GetOverviewAsync(user.Id));
        overview.Items.ShouldBeEmpty();
        overview.Profile.Qualification.ShouldBeNull();
        (await In(other.Id, () => _service.GetHistoryAsync(user.Id, null))).ShouldBeEmpty();
    }

    [Fact]
    public async Task TenMasterDataDaXoaMem_VanHienDung()
    {
        var (seed, user) = await SetupAsync();
        await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1))));
        await In(seed.BranchId, () => _methodRepository.DeleteAsync(seed.Method1));

        var item = (await In(seed.BranchId, () => _service.GetOverviewAsync(user.Id))).Items.Single();
        item.TestMethodName.ShouldBe("TCVN 1");
    }

    #endregion

    #region Đánh giá lại / Thu hồi

    [Fact]
    public async Task Reevaluate_CapNhatNgay_GhiLichSuTruocSau()
    {
        var (seed, user) = await SetupAsync();
        var row = (await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1))))).Single();

        var updated = await In(seed.BranchId, () => _service.ReevaluateAsync(row.Id, new ReevaluateTechnicianCompetencyDto
        {
            EvaluatedDate = new DateTime(2027, 1, 5),
            ExpiryDate = new DateTime(2028, 1, 5),
        }));
        updated.EvaluatedDate.ShouldBe(new DateTime(2027, 1, 5));
        updated.ExpiryDate.ShouldBe(new DateTime(2028, 1, 5));

        // Về lại Không thời hạn
        var back = await In(seed.BranchId, () => _service.ReevaluateAsync(row.Id, new ReevaluateTechnicianCompetencyDto { EvaluatedDate = new DateTime(2027, 2, 1) }));
        back.ExpiryDate.ShouldBeNull();

        var history = await In(seed.BranchId, () => _service.GetHistoryAsync(user.Id, row.Id));
        history.Where(h => h.Action == TechnicianCompetencyAction.Reevaluated).Select(h => h.Detail).ShouldBe(new[]
        {
            "Ngày đánh giá 01/02/2027 · Hết hạn 05/01/2028 → Không thời hạn",
            "Ngày đánh giá 05/01/2027 · Hết hạn Không thời hạn → 05/01/2028",
        }, ignoreOrder: true);

        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.ReevaluateAsync(row.Id, new ReevaluateTechnicianCompetencyDto { EvaluatedDate = Day, ExpiryDate = Day }))))
            .Message.ShouldBe("Ngày hết hạn phải sau ngày đánh giá.");
    }

    [Fact]
    public async Task Reevaluate_NhanVienKhongConLaTNV_BaoLoi()
    {
        var (seed, user) = await SetupAsync();
        var row = (await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1))))).Single();

        await WithUnitOfWorkAsync(async () =>
        {
            var assignment = await AssignmentRepository.GetAsync(a => a.UserId == user.Id);
            assignment.Position = "Trưởng phòng";
            await AssignmentRepository.UpdateAsync(assignment, autoSave: true);
        });

        await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.ReevaluateAsync(row.Id, new ReevaluateTechnicianCompetencyDto { EvaluatedDate = Day })));
        var overview = await In(seed.BranchId, () => _service.GetOverviewAsync(user.Id));
        overview.IsTechnician.ShouldBeFalse();
        overview.Items.Count.ShouldBe(1); // vẫn xem được danh sách cũ
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Revoke_ThieuLyDo_BaoLoi(string? reason)
    {
        var (seed, user) = await SetupAsync();
        var row = (await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1))))).Single();

        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.RevokeAsync(row.Id, new RevokeTechnicianCompetencyDto { Reason = reason! }))))
            .Message.ShouldBe("Vui lòng nhập lý do thu hồi.");
    }

    [Fact]
    public async Task Revoke_LyDoQuaDai_BaoLoi()
    {
        var (seed, user) = await SetupAsync();
        var row = (await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1))))).Single();

        await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.RevokeAsync(row.Id, new RevokeTechnicianCompetencyDto { Reason = new string('a', 501) })));
        // Đúng 500 ký tự (sau khi bỏ khoảng trắng 2 đầu) vẫn hợp lệ
        await In(seed.BranchId, () => _service.RevokeAsync(row.Id, new RevokeTechnicianCompetencyDto { Reason = "  " + new string('a', 500) + "  " }));
    }

    [Fact]
    public async Task Revoke_RoiThemLai_LichSuGopTheoBo()
    {
        var (seed, user) = await SetupAsync();
        var key = Key(null, seed.Ph, seed.Method1);
        var first = (await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day, null, key, Key(seed.Water, seed.Ph, seed.Method1))))).First(x => x.SpecimenTypeId == null);

        await In(seed.BranchId, () => _service.RevokeAsync(first.Id, new RevokeTechnicianCompetencyDto { Reason = " PT không đạt " }));

        var overview = await In(seed.BranchId, () => _service.GetOverviewAsync(user.Id));
        overview.Items.ShouldNotContain(i => i.Id == first.Id);
        (await In(seed.BranchId, () => _service.GetCatalogAsync(user.Id))).Single(c => c.SpecimenTypeId == null).IsAuthorized.ShouldBeFalse();

        // Dòng đã thu hồi: không đánh giá lại / thu hồi lại được
        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.RevokeAsync(first.Id, new RevokeTechnicianCompetencyDto { Reason = "x" })))).Message.ShouldContain("đã bị thu hồi");
        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.ReevaluateAsync(first.Id, new ReevaluateTechnicianCompetencyDto { EvaluatedDate = Day })))).Message.ShouldContain("đã bị thu hồi");

        // Thêm lại cùng bộ (unique index chỉ áp cho dòng chưa thu hồi)
        var again = (await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, Create(Day.AddDays(1), null, key)))).Single();
        again.Id.ShouldNotBe(first.Id);

        var filtered = await In(seed.BranchId, () => _service.GetHistoryAsync(user.Id, again.Id));
        filtered.Select(h => h.Action).ShouldBe(new[]
        {
            TechnicianCompetencyAction.Added, TechnicianCompetencyAction.Revoked, TechnicianCompetencyAction.Added,
        }, ignoreOrder: true);
        filtered.Single(h => h.Action == TechnicianCompetencyAction.Revoked).Reason.ShouldBe("PT không đạt");
        // Lọc theo bộ có nền mẫu null không lẫn bộ Nước · pH · PP1
        filtered.ShouldAllBe(h => h.ItemName.StartsWith("(Không nền mẫu)"));

        // Lọc theo dòng đã thu hồi vẫn xem được
        (await In(seed.BranchId, () => _service.GetHistoryAsync(user.Id, first.Id))).Count.ShouldBe(3);
        (await In(seed.BranchId, () => _service.GetHistoryAsync(user.Id, null))).Count.ShouldBe(4);
    }

    #endregion

    #region Hồ sơ năng lực chung

    [Fact]
    public async Task Profile_TrimRongThanhNull_CapNhatKhongTaoTrung()
    {
        var (seed, user) = await SetupAsync();

        var saved = await In(seed.BranchId, () => _service.UpdateProfileAsync(user.Id, new UpdateTechnicianCompetencyProfileDto
        {
            Qualification = "  Cử nhân Hoá  ",
            Experience = "   ",
            Training = null,
        }));
        saved.Qualification.ShouldBe("Cử nhân Hoá");
        saved.Experience.ShouldBeNull();
        saved.Training.ShouldBeNull();

        await In(seed.BranchId, () => _service.UpdateProfileAsync(user.Id, new UpdateTechnicianCompetencyProfileDto { Training = "ISO 17025" }));
        var profile = (await In(seed.BranchId, () => _service.GetOverviewAsync(user.Id))).Profile;
        profile.Qualification.ShouldBeNull();
        profile.Training.ShouldBe("ISO 17025");

        var profiles = GetRequiredService<IRepository<TechnicianCompetencyProfile, Guid>>();
        (await In(seed.BranchId, () => profiles.GetListAsync(p => p.UserId == user.Id))).Count.ShouldBe(1);

        // Rich text (HTML): không giới hạn độ dài; HTML rỗng (chỉ có thẻ / &nbsp;) → null
        var longHtml = "<ul><li><p>" + new string('x', 2000) + "</p></li></ul>";
        saved = await In(seed.BranchId, () => _service.UpdateProfileAsync(user.Id, new UpdateTechnicianCompetencyProfileDto
        {
            Qualification = "<p></p>",
            Experience = longHtml,
            Training = "<p>&nbsp; </p><p></p>",
        }));
        saved.Qualification.ShouldBeNull();
        saved.Experience.ShouldBe(longHtml);
        saved.Training.ShouldBeNull();
    }

    #endregion

    #region Tệp minh chứng

    [Theory]
    [InlineData("a.png")]
    [InlineData("a.pdf.exe")]
    [InlineData("pdf")]
    [InlineData("")]
    public async Task Upload_SaiDinhDang_BaoLoi(string fileName)
    {
        var (seed, _) = await SetupAsync();
        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () => _service.UploadEvidenceAsync(fileName, new byte[] { 1 }))))
            .Message.ShouldContain("Chỉ nhận tệp");
    }

    [Fact]
    public async Task Upload_TrongHoacQua10MB_BaoLoi()
    {
        var (seed, _) = await SetupAsync();
        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () => _service.UploadEvidenceAsync("a.pdf", Array.Empty<byte>()))))
            .Message.ShouldBe("Tệp minh chứng trống.");
        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () =>
            _service.UploadEvidenceAsync("a.pdf", new byte[TechnicianCompetencyConsts.MaxEvidenceFileSize + 1]))))
            .Message.ShouldBe("Tệp minh chứng tối đa 10 MB.");

        var ok = await In(seed.BranchId, () => _service.UploadEvidenceAsync("a.PDF", new byte[TechnicianCompetencyConsts.MaxEvidenceFileSize]));
        ok.FileSize.ShouldBe(TechnicianCompetencyConsts.MaxEvidenceFileSize);
    }

    [Fact]
    public async Task Upload_TenCoDuongDan_ChiGiuTenTep_TenDaiBiCat()
    {
        var (seed, _) = await SetupAsync();
        var traversal = await In(seed.BranchId, () => _service.UploadEvidenceAsync("..\\..\\bien-ban.docx", new byte[] { 1 }));
        traversal.FileName.ShouldBe("bien-ban.docx");
        File.Exists(Path.Combine(WebRoot, "uploads", "competency-evidence", traversal.FileId + ".docx")).ShouldBeTrue();

        var longName = await In(seed.BranchId, () => _service.UploadEvidenceAsync(new string('a', 400) + ".xlsx", new byte[] { 1 }));
        longName.FileName.Length.ShouldBe(TechnicianCompetencyConsts.MaxFileNameLength);
        longName.FileName.ShouldEndWith(".xlsx");
    }

    [Fact]
    public async Task Evidence_ChiTaiDuocTepDangDungOChiNhanh()
    {
        var (seed, user) = await SetupAsync();
        var other = await CreateBranchAsync();
        var bytes = new byte[] { 37, 80, 68, 70 };
        var upload = await In(seed.BranchId, () => _service.UploadEvidenceAsync("Biên bản PT.pdf", bytes));

        // Chưa gắn vào ủy quyền nào → không tải được
        (await In(seed.BranchId, () => _service.GetEvidenceAsync(upload.FileId))).Stream.ShouldBeNull();

        var input = Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1));
        input.EvidenceFileId = upload.FileId;
        input.EvidenceFileName = upload.FileName;
        var row = (await In(seed.BranchId, () => _service.CreateManyAsync(user.Id, input))).Single();
        row.EvidenceFileName.ShouldBe("Biên bản PT.pdf");

        var (stream, name, contentType) = await In(seed.BranchId, () => _service.GetEvidenceAsync(upload.FileId));
        stream.ShouldNotBeNull();
        using (var ms = new MemoryStream())
        {
            await stream!.CopyToAsync(ms);
            stream.Dispose();
            ms.ToArray().ShouldBe(bytes);
        }
        name.ShouldBe("Biên bản PT.pdf");
        contentType.ShouldBe("application/pdf");

        // Chi nhánh khác / id không hợp lệ
        (await In(other.Id, () => _service.GetEvidenceAsync(upload.FileId))).Stream.ShouldBeNull();
        (await In(seed.BranchId, () => _service.GetEvidenceAsync("..\\..\\appsettings"))).Stream.ShouldBeNull();
        (await In(seed.BranchId, () => _service.GetEvidenceAsync(""))).Stream.ShouldBeNull();

        // Đánh giá lại bỏ tệp → tệp cũ vẫn tải được qua lịch sử
        await In(seed.BranchId, () => _service.ReevaluateAsync(row.Id, new ReevaluateTechnicianCompetencyDto { EvaluatedDate = Day }));
        var afterRemove = await In(seed.BranchId, () => _service.GetEvidenceAsync(upload.FileId));
        afterRemove.Stream.ShouldNotBeNull();
        afterRemove.Stream!.Dispose();
    }

    [Theory]
    [InlineData("not-a-guid", "a.pdf")]
    [InlineData("3f2504e0-4f89-11d3-9a0c-0305e82c3301", "a.pdf")] // phải dạng N
    [InlineData("3f2504e04f8911d39a0c0305e82c3301", "a.exe")]
    [InlineData("3f2504e04f8911d39a0c0305e82c3301", null)]
    public async Task Create_TepMinhChungKhongHopLe_BaoLoi(string fileId, string? fileName)
    {
        var (seed, user) = await SetupAsync();
        var input = Create(Day, null, Key(seed.Water, seed.Ph, seed.Method1));
        input.EvidenceFileId = fileId;
        input.EvidenceFileName = fileName;

        (await Should.ThrowAsync<UserFriendlyException>(() => In(seed.BranchId, () => _service.CreateManyAsync(user.Id, input))))
            .Message.ShouldBe("Tệp minh chứng không hợp lệ. Vui lòng đính kèm lại.");
    }

    #endregion
}
