using System;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Quotations;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Kiểm thử tầng dữ liệu cho tính năng chi nhánh: global filter, tự gán chi nhánh khi tạo mới,
/// suy ra chi nhánh từ bản ghi cha, snapshot mã/tên chi nhánh và unique index theo chi nhánh.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class MultiBranchDataTests : LabSpecimenManagementEntityFrameworkCoreTestBase
{
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<Quotation, Guid> _quotationRepository;
    private readonly IRepository<QuotationSample, Guid> _quotationSampleRepository;
    private readonly ICurrentBranch _currentBranch;
    private readonly IDataFilter<IMultiBranch> _branchFilter;
    private readonly IDataFilter _dataFilter;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<IdentityUser, Guid> _userRepository;

    public MultiBranchDataTests()
    {
        _dataFilter = GetRequiredService<IDataFilter>();
        _assignmentRepository = GetRequiredService<IRepository<UserBranchAssignment, Guid>>();
        _userRepository = GetRequiredService<IRepository<IdentityUser, Guid>>();
        _branchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        _departmentRepository = GetRequiredService<IRepository<Department, Guid>>();
        _quotationRepository = GetRequiredService<IRepository<Quotation, Guid>>();
        _quotationSampleRepository = GetRequiredService<IRepository<QuotationSample, Guid>>();
        _currentBranch = GetRequiredService<ICurrentBranch>();
        _branchFilter = GetRequiredService<IDataFilter<IMultiBranch>>();
    }

    private async Task<(Branch A, Branch B)> CreateTwoBranchesAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var a = new Branch(Guid.NewGuid(), "A" + suffix, "Chi nhánh A " + suffix);
        var b = new Branch(Guid.NewGuid(), "B" + suffix, "Chi nhánh B " + suffix);
        await WithUnitOfWorkAsync(async () =>
        {
            await _branchRepository.InsertAsync(a);
            await _branchRepository.InsertAsync(b);
        });
        return (a, b);
    }

    private static string NewCode() => "D" + Guid.NewGuid().ToString("N")[..8];

    [Fact]
    public async Task Insert_Assigns_Current_Branch_And_Filter_Isolates_Branches()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var deptA = new Department(Guid.NewGuid(), NewCode(), "PB A");
        var deptB = new Department(Guid.NewGuid(), NewCode(), "PB B");

        using (_currentBranch.Change(a.Id))
        {
            await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(deptA));
        }
        using (_currentBranch.Change(b.Id))
        {
            await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(deptB));
        }

        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentBranch.Change(a.Id))
            {
                var ids = (await _departmentRepository.GetListAsync()).Select(d => d.Id).ToList();
                ids.ShouldContain(deptA.Id);
                ids.ShouldNotContain(deptB.Id);
                (await _departmentRepository.FindAsync(deptB.Id)).ShouldBeNull();
            }

            using (_currentBranch.Change(null, isAllBranches: true))
            {
                var ids = (await _departmentRepository.GetListAsync()).Select(d => d.Id).ToList();
                ids.ShouldContain(deptA.Id);
                ids.ShouldContain(deptB.Id);
            }

            // Đã có ngữ cảnh nhưng không có chi nhánh nào (user chưa được phân công) → không thấy gì
            using (_currentBranch.Change(null))
            {
                (await _departmentRepository.GetListAsync()).ShouldBeEmpty();
            }

            // Tắt filter (vd. kiểm tra trùng toàn hệ thống) → thấy hết
            using (_currentBranch.Change(a.Id))
            using (_branchFilter.Disable())
            {
                (await _departmentRepository.FindAsync(deptB.Id)).ShouldNotBeNull();
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (_branchFilter.Disable())
            {
                (await _departmentRepository.GetAsync(deptA.Id)).BranchId.ShouldBe(a.Id);
                (await _departmentRepository.GetAsync(deptB.Id)).BranchId.ShouldBe(b.Id);
            }
        });
    }

    [Fact]
    public async Task Insert_In_All_Branches_Mode_Is_Rejected()
    {
        await CreateTwoBranchesAsync();

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            var ex = await Should.ThrowAsync<Common.Exceptions.ValidationException>(() =>
                WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(new Department(Guid.NewGuid(), NewCode(), "PB"))));
            ex.Message.ShouldBe(BranchConsts.SelectBranchToCreateMessage);
        }
    }

    [Fact]
    public async Task Insert_In_All_Branches_Mode_With_Explicit_Branch_Is_Allowed()
    {
        var (a, _) = await CreateTwoBranchesAsync();
        var dept = new Department(Guid.NewGuid(), NewCode(), "PB") { BranchId = a.Id };

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(dept));
        }

        await WithUnitOfWorkAsync(async () =>
        {
            using (_branchFilter.Disable())
            {
                (await _departmentRepository.GetAsync(dept.Id)).BranchId.ShouldBe(a.Id);
            }
        });
    }

    [Fact]
    public async Task Child_Inserted_In_All_Branches_Mode_Inherits_Parent_Branch()
    {
        var (_, b) = await CreateTwoBranchesAsync();
        var quotation = new Quotation(Guid.NewGuid(), "BG-" + Guid.NewGuid().ToString("N")[..8], DateTime.Today, "KH");

        using (_currentBranch.Change(b.Id))
        {
            await WithUnitOfWorkAsync(() => _quotationRepository.InsertAsync(quotation));
        }

        // Đang xem "Tất cả chi nhánh" mà thêm mẫu vào báo giá đã có → lấy chi nhánh từ báo giá
        var sample = new QuotationSample(Guid.NewGuid(), quotation.Id, 1, "Mẫu 1");
        using (_currentBranch.Change(null, isAllBranches: true))
        {
            await WithUnitOfWorkAsync(() => _quotationSampleRepository.InsertAsync(sample));
        }

        await WithUnitOfWorkAsync(async () =>
        {
            using (_branchFilter.Disable())
            {
                (await _quotationSampleRepository.GetAsync(sample.Id)).BranchId.ShouldBe(b.Id);
            }
        });
    }

    [Fact]
    public async Task Snapshot_Keeps_Branch_Code_And_Name_At_Creation()
    {
        var (a, _) = await CreateTwoBranchesAsync();
        var quotation = new Quotation(Guid.NewGuid(), "BG-" + Guid.NewGuid().ToString("N")[..8], DateTime.Today, "KH");

        using (_currentBranch.Change(a.Id))
        {
            await WithUnitOfWorkAsync(() => _quotationRepository.InsertAsync(quotation));
        }

        // Đổi tên chi nhánh sau khi tạo phiếu → phiếu vẫn giữ tên cũ
        await WithUnitOfWorkAsync(async () =>
        {
            var branch = await _branchRepository.GetAsync(a.Id);
            branch.Name = "Tên mới";
            await _branchRepository.UpdateAsync(branch);
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentBranch.Change(a.Id))
            {
                var saved = await _quotationRepository.GetAsync(quotation.Id);
                saved.BranchId.ShouldBe(a.Id);
                saved.BranchCode.ShouldBe(a.Code);
                saved.BranchName.ShouldBe(a.Name);
            }
        });
    }

    [Fact]
    public async Task Department_Code_Is_Unique_Per_Branch_Only()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var code = NewCode();

        using (_currentBranch.Change(a.Id))
        {
            await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(new Department(Guid.NewGuid(), code, "PB A")));
        }

        // Cùng mã, khác chi nhánh → được
        using (_currentBranch.Change(b.Id))
        {
            await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(new Department(Guid.NewGuid(), code, "PB B")));
        }

        // Cùng mã, cùng chi nhánh → vi phạm unique index
        using (_currentBranch.Change(a.Id))
        {
            await Should.ThrowAsync<DbUpdateException>(() =>
                WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(new Department(Guid.NewGuid(), code, "PB A2"), autoSave: true)));
        }
    }

    [Fact]
    public async Task Deleted_Branch_Keeps_Data_But_Nobody_Can_See_It()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var deptA = new Department(Guid.NewGuid(), NewCode(), "PB A");
        var deptB = new Department(Guid.NewGuid(), NewCode(), "PB B");
        var legacy = new Department(Guid.NewGuid(), NewCode(), "PB chưa gán chi nhánh");
        using (_currentBranch.Change(a.Id))
        {
            await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(deptA));
        }
        using (_currentBranch.Change(b.Id))
        {
            await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(deptB));
        }
        await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(legacy));

        var user = new IdentityUser(Guid.NewGuid(), "u" + a.Code.ToLowerInvariant(), a.Code.ToLowerInvariant() + "@test.local");
        var assignmentA = new UserBranchAssignment(Guid.NewGuid(), user.Id, a.Id) { DepartmentId = deptA.Id };
        var assignmentB = new UserBranchAssignment(Guid.NewGuid(), user.Id, b.Id) { DepartmentId = deptB.Id };
        await WithUnitOfWorkAsync(async () =>
        {
            await _userRepository.InsertAsync(user, autoSave: true);
            await _assignmentRepository.InsertAsync(assignmentA);
            await _assignmentRepository.InsertAsync(assignmentB);
        });

        // Xoá chi nhánh A (xoá mềm)
        await WithUnitOfWorkAsync(() => _branchRepository.DeleteAsync(a.Id));

        await WithUnitOfWorkAsync(async () =>
        {
            (await _branchRepository.FindAsync(a.Id)).ShouldBeNull();

            // "Tất cả chi nhánh": vẫn thấy chi nhánh còn lại + bản ghi chưa gán chi nhánh, không thấy chi nhánh đã xoá
            using (_currentBranch.Change(null, isAllBranches: true))
            {
                var ids = (await _departmentRepository.GetListAsync()).Select(d => d.Id).ToList();
                ids.ShouldNotContain(deptA.Id);
                ids.ShouldContain(deptB.Id);
                ids.ShouldContain(legacy.Id);
                (await _departmentRepository.FindAsync(deptA.Id)).ShouldBeNull();
            }

            // Không có ngữ cảnh (job nền) cũng không thấy
            (await _departmentRepository.FindAsync(deptA.Id)).ShouldBeNull();
            (await _departmentRepository.FindAsync(deptB.Id)).ShouldNotBeNull();

            // Chi nhánh còn lại không bị ảnh hưởng
            using (_currentBranch.Change(b.Id))
            {
                (await _departmentRepository.FindAsync(deptB.Id)).ShouldNotBeNull();
            }

            // Phân công tại chi nhánh đã xoá không còn hiệu lực, phân công chi nhánh khác giữ nguyên
            var assignmentIds = (await _assignmentRepository.GetListAsync(x => x.UserId == user.Id)).Select(x => x.Id).ToList();
            assignmentIds.ShouldBe(new[] { assignmentB.Id });
        });

        // Dữ liệu vẫn còn nguyên trong DB
        await WithUnitOfWorkAsync(async () =>
        {
            using (_branchFilter.Disable())
            {
                var saved = await _departmentRepository.GetAsync(deptA.Id);
                saved.BranchId.ShouldBe(a.Id);
                saved.IsDeleted.ShouldBeFalse();
            }

            using (_dataFilter.Disable<ISoftDelete>())
            {
                (await _branchRepository.GetAsync(a.Id)).IsDeleted.ShouldBeTrue();
                (await _assignmentRepository.GetListAsync(x => x.UserId == user.Id)).Count.ShouldBe(2);
            }
        });

        // Mã của chi nhánh đã xoá được dùng lại cho chi nhánh mới; chi nhánh mới không thấy dữ liệu cũ
        var reused = new Branch(Guid.NewGuid(), a.Code, "Chi nhánh mới dùng lại mã");
        await WithUnitOfWorkAsync(() => _branchRepository.InsertAsync(reused, autoSave: true));
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentBranch.Change(reused.Id))
            {
                (await _departmentRepository.GetListAsync()).ShouldBeEmpty();
            }
        });
    }

    [Fact]
    public async Task Insert_Without_Branch_Context_Leaves_Branch_Empty()
    {
        // Job nền / seed: không có ngữ cảnh chi nhánh → không chặn, không lọc
        var dept = new Department(Guid.NewGuid(), NewCode(), "PB seed");
        await WithUnitOfWorkAsync(() => _departmentRepository.InsertAsync(dept));

        await WithUnitOfWorkAsync(async () =>
        {
            (await _departmentRepository.GetAsync(dept.Id)).BranchId.ShouldBeNull();
        });
    }
}
