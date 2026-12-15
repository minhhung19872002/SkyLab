using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.AuditLogs;
using LabSpecimenManagement.Branches;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Volo.Abp.Auditing;
using Volo.Abp.AuditLogging;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Lịch sử thay đổi (audit log) tách theo chi nhánh: log ghi kèm chi nhánh đang làm việc,
/// mỗi chi nhánh chỉ thấy log của mình (danh sách, thống kê, chi tiết), "Tất cả chi nhánh" thấy toàn bộ
/// kể cả log cũ chưa có chi nhánh và log của chi nhánh đã xoá.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class AuditLogBranchIsolationTests : LabSpecimenManagementEntityFrameworkCoreTestBase
{
    private readonly IAuditingManager _auditingManager;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IAuditLogAppService _auditLogAppService;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly ICurrentBranch _currentBranch;
    private readonly IDataFilter _dataFilter;
    private readonly IDbContextProvider<LabSpecimenManagementDbContext> _dbContextProvider;

    public AuditLogBranchIsolationTests()
    {
        _auditingManager = GetRequiredService<IAuditingManager>();
        _auditLogRepository = GetRequiredService<IAuditLogRepository>();
        _auditLogAppService = GetRequiredService<IAuditLogAppService>();
        _branchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        _currentBranch = GetRequiredService<ICurrentBranch>();
        _dataFilter = GetRequiredService<IDataFilter>();
        _dbContextProvider = GetRequiredService<IDbContextProvider<LabSpecimenManagementDbContext>>();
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

    /// <summary>URL riêng cho mỗi test → đếm chính xác dù DB dùng chung giữa các test.</summary>
    private static string NewMarker() => "/api/test-audit/" + Guid.NewGuid().ToString("N");

    /// <summary>Ghi 1 audit log qua pipeline auditing thật của ABP (contributor + AuditingStore).</summary>
    private async Task WriteLogAsync(string url, string httpMethod = "GET")
    {
        using var handle = _auditingManager.BeginScope();
        var log = _auditingManager.Current!.Log;
        log.Url = url;
        log.HttpMethod = httpMethod;
        log.HttpStatusCode = 200;
        await handle.SaveAsync();
    }

    private async Task WriteLogInBranchAsync(Guid? branchId, string url, string httpMethod = "GET", bool isAllBranches = false)
    {
        using (_currentBranch.Change(branchId, isAllBranches))
        {
            await WriteLogAsync(url, httpMethod);
        }
    }

    /// <summary>Đọc thẳng cột BranchId của log theo URL (không qua repository đã lọc).</summary>
    private Task<List<Guid?>> GetStoredBranchIdsAsync(string url)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();
            return await dbContext.Set<AuditLog>()
                .Where(x => x.Url == url)
                .Select(x => EF.Property<Guid?>(x, BranchConsts.AuditLogBranchIdPropertyName))
                .ToListAsync();
        });
    }

    private Task<List<string>> ListUrlsAsync(string marker, string? httpMethod = null)
    {
        return WithUnitOfWorkAsync(async () =>
            (await _auditLogRepository.GetListAsync(url: marker, httpMethod: httpMethod, maxResultCount: 1000))
            .Select(x => x.Url!)
            .OrderBy(x => x)
            .ToList());
    }

    private Task<long> CountAsync(string marker)
    {
        return WithUnitOfWorkAsync(() => _auditLogRepository.GetCountAsync(url: marker));
    }

    private Task<Guid> GetIdUnfilteredAsync(string url)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            using (_dataFilter.Disable<IMultiBranch>())
            {
                return (await _auditLogRepository.GetListAsync(url: url)).Single().Id;
            }
        });
    }

    // ---------- Ghi chi nhánh vào log ----------

    [Fact]
    public async Task Contributor_Stores_Current_Branch_On_Audit_Log()
    {
        var (a, _) = await CreateTwoBranchesAsync();
        var url = NewMarker();

        await WriteLogInBranchAsync(a.Id, url);

        (await GetStoredBranchIdsAsync(url)).ShouldBe(new List<Guid?> { a.Id });
    }

    [Fact]
    public async Task Contributor_Leaves_Branch_Empty_For_All_Branches_And_No_Context()
    {
        var allUrl = NewMarker();
        var noContextUrl = NewMarker();
        var unassignedUrl = NewMarker();

        await WriteLogInBranchAsync(null, allUrl, isAllBranches: true);
        await WriteLogAsync(noContextUrl); // job nền / chưa đăng nhập: chưa có ngữ cảnh chi nhánh
        await WriteLogInBranchAsync(null, unassignedUrl); // user chưa được phân công chi nhánh

        (await GetStoredBranchIdsAsync(allUrl)).ShouldBe(new List<Guid?> { null });
        (await GetStoredBranchIdsAsync(noContextUrl)).ShouldBe(new List<Guid?> { null });
        (await GetStoredBranchIdsAsync(unassignedUrl)).ShouldBe(new List<Guid?> { null });
    }

    [Fact]
    public async Task Inner_Branch_Change_Inside_Request_Does_Not_Override_Request_Branch()
    {
        // Chi nhánh của log = chi nhánh lúc bắt đầu request (header), dù code bên trong tạm đổi chi nhánh.
        var (a, b) = await CreateTwoBranchesAsync();
        var url = NewMarker();

        using (_currentBranch.Change(a.Id))
        {
            using var handle = _auditingManager.BeginScope();
            _auditingManager.Current!.Log.Url = url;
            using (_currentBranch.Change(b.Id))
            {
                await handle.SaveAsync();
            }
        }

        (await GetStoredBranchIdsAsync(url)).ShouldBe(new List<Guid?> { a.Id });
    }

    // ---------- Lọc danh sách / đếm ----------

    [Fact]
    public async Task Each_Branch_Sees_Only_Its_Own_Logs()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var marker = NewMarker();

        await WriteLogInBranchAsync(a.Id, marker + "/a1");
        await WriteLogInBranchAsync(a.Id, marker + "/a2", "POST");
        await WriteLogInBranchAsync(b.Id, marker + "/b1", "POST");

        using (_currentBranch.Change(a.Id))
        {
            (await ListUrlsAsync(marker)).ShouldBe(new[] { marker + "/a1", marker + "/a2" });
            (await CountAsync(marker)).ShouldBe(2);
        }

        using (_currentBranch.Change(b.Id))
        {
            (await ListUrlsAsync(marker)).ShouldBe(new[] { marker + "/b1" });
            (await CountAsync(marker)).ShouldBe(1);
        }
    }

    [Fact]
    public async Task Branch_Filter_Combines_With_Other_Filters()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var marker = NewMarker();

        await WriteLogInBranchAsync(a.Id, marker + "/a-get");
        await WriteLogInBranchAsync(a.Id, marker + "/a-post", "POST");
        await WriteLogInBranchAsync(b.Id, marker + "/b-post", "POST");

        using (_currentBranch.Change(a.Id))
        {
            (await ListUrlsAsync(marker, "POST")).ShouldBe(new[] { marker + "/a-post" });
            (await ListUrlsAsync(marker, "DELETE")).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task Specific_Branch_Does_Not_See_Logs_Without_Branch()
    {
        // Log cũ (ghi trước khi có cột chi nhánh) / log ở "Tất cả chi nhánh" chỉ hiện khi xem "Tất cả chi nhánh".
        var (a, _) = await CreateTwoBranchesAsync();
        var marker = NewMarker();

        await WriteLogAsync(marker + "/legacy");
        await WriteLogInBranchAsync(null, marker + "/all", isAllBranches: true);
        await WriteLogInBranchAsync(a.Id, marker + "/a");

        using (_currentBranch.Change(a.Id))
        {
            (await ListUrlsAsync(marker)).ShouldBe(new[] { marker + "/a" });
        }
    }

    [Fact]
    public async Task All_Branches_Sees_Every_Log_Including_Legacy_And_Deleted_Branch()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var marker = NewMarker();

        await WriteLogAsync(marker + "/1-legacy");
        await WriteLogInBranchAsync(a.Id, marker + "/2-a");
        await WriteLogInBranchAsync(b.Id, marker + "/3-b");

        // Xoá (mềm) chi nhánh B: log của B vẫn phải còn ở "Tất cả chi nhánh" (truy vết ISO 17025).
        await WithUnitOfWorkAsync(() => _branchRepository.DeleteAsync(b.Id));

        var expected = new[] { marker + "/1-legacy", marker + "/2-a", marker + "/3-b" };

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            (await ListUrlsAsync(marker)).ShouldBe(expected);
            (await CountAsync(marker)).ShouldBe(3);
        }

        // Chưa có ngữ cảnh chi nhánh (job nền) cũng không lọc.
        (await ListUrlsAsync(marker)).ShouldBe(expected);
    }

    [Fact]
    public async Task User_Without_Branch_Sees_No_Logs()
    {
        var (a, _) = await CreateTwoBranchesAsync();
        var marker = NewMarker();

        await WriteLogAsync(marker + "/legacy");
        await WriteLogInBranchAsync(a.Id, marker + "/a");
        (await CountAsync(marker)).ShouldBe(2); // log đã được ghi (không lọc khi chưa có ngữ cảnh)

        // Đã đăng nhập nhưng chưa được phân công chi nhánh nào: không phải "Tất cả", không có chi nhánh.
        using (_currentBranch.Change(null))
        {
            (await ListUrlsAsync(marker)).ShouldBeEmpty();
            (await CountAsync(marker)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task Disabling_Branch_Filter_Shows_All_Logs()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var marker = NewMarker();

        await WriteLogInBranchAsync(a.Id, marker + "/a");
        await WriteLogInBranchAsync(b.Id, marker + "/b");

        using (_currentBranch.Change(a.Id))
        using (_dataFilter.Disable<IMultiBranch>())
        {
            (await ListUrlsAsync(marker)).ShouldBe(new[] { marker + "/a", marker + "/b" });
        }
    }

    // ---------- Xem chi tiết theo Id ----------

    [Fact]
    public async Task Cannot_Open_Other_Branch_Log_By_Id()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var url = NewMarker();
        await WriteLogInBranchAsync(b.Id, url);
        var id = await GetIdUnfilteredAsync(url);

        using (_currentBranch.Change(a.Id))
        {
            await WithUnitOfWorkAsync(async () =>
            {
                (await _auditLogRepository.FindAsync(id)).ShouldBeNull();
                (await _auditLogRepository.FindAsync(id, includeDetails: false)).ShouldBeNull();
            });
            await Should.ThrowAsync<EntityNotFoundException>(() => _auditLogAppService.GetAsync(id));
            await Should.ThrowAsync<EntityNotFoundException>(() => _auditLogAppService.GetEntityChangesAsync(id));
        }

        using (_currentBranch.Change(b.Id))
        {
            (await _auditLogAppService.GetAsync(id)).Url.ShouldBe(url);
            (await _auditLogAppService.GetEntityChangesAsync(id)).Items.ShouldBeEmpty();
        }

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            (await _auditLogAppService.GetAsync(id)).Url.ShouldBe(url);
        }
    }

    // ---------- App service: danh sách + thống kê ----------

    [Fact]
    public async Task AppService_List_And_Statistics_Follow_Current_Branch()
    {
        var (a, b) = await CreateTwoBranchesAsync();
        var marker = NewMarker();

        await WriteLogInBranchAsync(a.Id, marker + "/a-get");
        await WriteLogInBranchAsync(a.Id, marker + "/a-post", "POST");
        await WriteLogInBranchAsync(a.Id, marker + "/a-put", "PUT");
        await WriteLogInBranchAsync(b.Id, marker + "/b-delete", "DELETE");

        using (_currentBranch.Change(a.Id))
        {
            var list = await _auditLogAppService.GetListAsync(new GetAuditLogsInput { MaxResultCount = 100 });
            list.TotalCount.ShouldBe(3);
            list.Items.Select(x => x.Url).ShouldBe(
                new[] { marker + "/a-get", marker + "/a-post", marker + "/a-put" }, ignoreOrder: true);

            // Chi nhánh A mới tạo → thống kê chỉ gồm đúng 3 log của A.
            var stats = await _auditLogAppService.GetStatisticsAsync();
            stats.Total.ShouldBe(3);
            stats.Today.ShouldBe(3);
            stats.Gets.ShouldBe(1);
            stats.Posts.ShouldBe(1);
            stats.Puts.ShouldBe(1);
            stats.Deletes.ShouldBe(0);
        }

        using (_currentBranch.Change(b.Id))
        {
            var stats = await _auditLogAppService.GetStatisticsAsync();
            stats.Total.ShouldBe(1);
            stats.Deletes.ShouldBe(1);
            stats.Gets.ShouldBe(0);
        }

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            var list = await _auditLogAppService.GetListAsync(new GetAuditLogsInput { Url = marker, MaxResultCount = 100 });
            list.TotalCount.ShouldBe(4);

            var stats = await _auditLogAppService.GetStatisticsAsync();
            stats.Total.ShouldBeGreaterThanOrEqualTo(4);
        }
    }
}
