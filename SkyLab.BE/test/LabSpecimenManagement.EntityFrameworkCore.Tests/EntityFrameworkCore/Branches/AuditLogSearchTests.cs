using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.AuditLogs;
using LabSpecimenManagement.Branches;
using Shouldly;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Trang Lịch sử thay đổi: tìm kiếm / lọc / sắp xếp / phân trang chạy ở server
/// → tổng số và số trang luôn khớp với kết quả tìm (trước đây tìm cục bộ trên 1 trang).
/// Mỗi test dùng 1 chi nhánh mới tạo nên số đếm chính xác dù DB dùng chung.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class AuditLogSearchTests : LabSpecimenManagementEntityFrameworkCoreTestBase
{
    private readonly IAuditingStore _auditingStore;
    private readonly IAuditLogAppService _auditLogAppService;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly ICurrentBranch _currentBranch;

    public AuditLogSearchTests()
    {
        _auditingStore = GetRequiredService<IAuditingStore>();
        _auditLogAppService = GetRequiredService<IAuditLogAppService>();
        _branchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        _currentBranch = GetRequiredService<ICurrentBranch>();
    }

    private async Task<Guid> CreateBranchAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var branch = new Branch(Guid.NewGuid(), "S" + suffix, "Chi nhánh tìm kiếm " + suffix);
        await WithUnitOfWorkAsync(() => _branchRepository.InsertAsync(branch));
        return branch.Id;
    }

    private async Task WriteLogAsync(
        Guid branchId,
        string url,
        string? userName = null,
        string httpMethod = "GET",
        DateTime? executionTime = null,
        int executionDuration = 10,
        string? exception = null)
    {
        // Ghi thẳng qua store (pipeline auditing tự tính lại thời gian xử lý → không đặt được để test sắp xếp).
        // Việc gắn chi nhánh qua contributor đã test ở AuditLogBranchIsolationTests.
        var log = new AuditLogInfo
        {
            Url = url,
            UserName = userName,
            HttpMethod = httpMethod,
            HttpStatusCode = exception == null ? 200 : 500,
            ExecutionTime = executionTime ?? DateTime.Now,
            ExecutionDuration = executionDuration,
        };
        if (exception != null)
        {
            log.Exceptions.Add(new Exception(exception));
        }
        log.SetProperty(BranchConsts.AuditLogBranchIdPropertyName, branchId);
        await _auditingStore.SaveAsync(log);
    }

    private async Task<(long Total, List<string> Urls)> SearchAsync(Guid branchId, GetAuditLogsInput input)
    {
        if (input.MaxResultCount == 10)
        {
            input.MaxResultCount = 100;
        }

        using (_currentBranch.Change(branchId))
        {
            var result = await _auditLogAppService.GetListAsync(input);
            return (result.TotalCount, result.Items.Select(x => x.Url!).ToList());
        }
    }

    [Fact]
    public async Task Filter_Matches_Url_Case_Insensitive()
    {
        var branch = await CreateBranchAsync();
        await WriteLogAsync(branch, "/api/v1/departments/create", "admin");
        await WriteLogAsync(branch, "/api/v1/Departments/1", "admin");
        await WriteLogAsync(branch, "/api/v1/customers", "admin");

        var (total, urls) = await SearchAsync(branch, new GetAuditLogsInput { Filter = "DEPARTMENTS" });

        total.ShouldBe(2);
        urls.ShouldBe(new[] { "/api/v1/departments/create", "/api/v1/Departments/1" }, ignoreOrder: true);
    }

    [Fact]
    public async Task Filter_Matches_Partial_User_Name_Case_Insensitive()
    {
        var branch = await CreateBranchAsync();
        await WriteLogAsync(branch, "/api/a", "Admin.KiemThu");
        await WriteLogAsync(branch, "/api/b", "nhanvien01");
        await WriteLogAsync(branch, "/api/c", null);

        var (total, urls) = await SearchAsync(branch, new GetAuditLogsInput { Filter = "admin" });

        total.ShouldBe(1);
        urls.ShouldBe(new[] { "/api/a" });
    }

    [Fact]
    public async Task Filter_Without_Match_Returns_Zero_Total()
    {
        var branch = await CreateBranchAsync();
        await WriteLogAsync(branch, "/api/a", "admin");
        await WriteLogAsync(branch, "/api/b", "admin");

        // Case trên sheet QA: gõ "admind" → không có kết quả và tổng cũng phải = 0 (không còn "1-50/962").
        var (total, urls) = await SearchAsync(branch, new GetAuditLogsInput { Filter = "admind" });

        total.ShouldBe(0);
        urls.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_Filter_Returns_Everything(string? filter)
    {
        var branch = await CreateBranchAsync();
        await WriteLogAsync(branch, "/api/a", "admin");
        await WriteLogAsync(branch, "/api/b", null);

        var (total, _) = await SearchAsync(branch, new GetAuditLogsInput { Filter = filter });

        total.ShouldBe(2);
    }

    [Fact]
    public async Task Filter_Is_Trimmed_And_Treats_Wildcards_Literally()
    {
        var branch = await CreateBranchAsync();
        await WriteLogAsync(branch, "/api/report_daily", "admin");
        await WriteLogAsync(branch, "/api/reportXdaily", "admin");
        await WriteLogAsync(branch, "/api/100%-done", "admin");

        (await SearchAsync(branch, new GetAuditLogsInput { Filter = "  report_daily  " })).Urls
            .ShouldBe(new[] { "/api/report_daily" });
        (await SearchAsync(branch, new GetAuditLogsInput { Filter = "100%" })).Urls
            .ShouldBe(new[] { "/api/100%-done" });
    }

    [Fact]
    public async Task Filter_Combines_With_Method_Date_And_Exception_Filters()
    {
        var branch = await CreateBranchAsync();
        var day = new DateTime(2026, 12, 10, 9, 0, 0);
        await WriteLogAsync(branch, "/api/specimens/1", "admin", "GET", day);
        await WriteLogAsync(branch, "/api/specimens/2", "admin", "POST", day);
        await WriteLogAsync(branch, "/api/specimens/3", "admin", "POST", day.AddDays(-5));
        await WriteLogAsync(branch, "/api/specimens/4", "admin", "POST", day, exception: "boom");
        await WriteLogAsync(branch, "/api/customers/1", "admin", "POST", day);

        var (total, urls) = await SearchAsync(branch, new GetAuditLogsInput
        {
            Filter = "specimens",
            HttpMethod = "POST",
            StartTime = day.Date,
            EndTime = day.Date.AddDays(1).AddTicks(-1),
        });
        total.ShouldBe(2);
        urls.ShouldBe(new[] { "/api/specimens/2", "/api/specimens/4" }, ignoreOrder: true);

        (await SearchAsync(branch, new GetAuditLogsInput { Filter = "specimens", HasException = true })).Urls
            .ShouldBe(new[] { "/api/specimens/4" });
        (await SearchAsync(branch, new GetAuditLogsInput { Filter = "specimens", HasException = false })).Total
            .ShouldBe(3);
        (await SearchAsync(branch, new GetAuditLogsInput { Filter = "specimens", HttpStatusCode = 500 })).Urls
            .ShouldBe(new[] { "/api/specimens/4" });
    }

    [Fact]
    public async Task Filter_Only_Searches_Current_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var token = Guid.NewGuid().ToString("N");
        await WriteLogAsync(a, "/api/" + token + "/a", "admin");
        await WriteLogAsync(b, "/api/" + token + "/b", "admin");

        (await SearchAsync(a, new GetAuditLogsInput { Filter = token })).Urls.ShouldBe(new[] { "/api/" + token + "/a" });
        (await SearchAsync(b, new GetAuditLogsInput { Filter = token })).Urls.ShouldBe(new[] { "/api/" + token + "/b" });

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            var all = await _auditLogAppService.GetListAsync(new GetAuditLogsInput { Filter = token, MaxResultCount = 100 });
            all.TotalCount.ShouldBe(2);
        }
    }

    [Fact]
    public async Task Pagination_Total_Is_Search_Total_And_Pages_Do_Not_Overlap()
    {
        var branch = await CreateBranchAsync();
        var start = new DateTime(2026, 12, 1, 8, 0, 0);
        for (var i = 0; i < 7; i++)
        {
            await WriteLogAsync(branch, $"/api/match/{i}", "admin", executionTime: start.AddMinutes(i));
        }
        // Cùng thời điểm → vẫn phải chia trang ổn định (không lặp/sót).
        await WriteLogAsync(branch, "/api/match/same-1", "admin", executionTime: start);
        await WriteLogAsync(branch, "/api/match/same-2", "admin", executionTime: start);
        await WriteLogAsync(branch, "/api/other", "admin", executionTime: start);

        var pages = new List<string>();
        for (var skip = 0; skip < 9; skip += 4)
        {
            var (total, urls) = await SearchAsync(branch, new GetAuditLogsInput
            {
                Filter = "match",
                SkipCount = skip,
                MaxResultCount = 4,
            });
            total.ShouldBe(9);
            urls.Count.ShouldBe(Math.Min(4, 9 - skip));
            pages.AddRange(urls);
        }

        pages.Count.ShouldBe(9);
        pages.Distinct().Count().ShouldBe(9);
        pages.ShouldNotContain("/api/other");
        pages[0].ShouldBe("/api/match/6"); // mặc định mới nhất trước
    }

    [Fact]
    public async Task Sorting_Supports_Execution_Time_And_Duration_And_Ignores_Unknown_Fields()
    {
        var branch = await CreateBranchAsync();
        var start = new DateTime(2026, 12, 1, 8, 0, 0);
        await WriteLogAsync(branch, "/api/1", executionTime: start, executionDuration: 300);
        await WriteLogAsync(branch, "/api/2", executionTime: start.AddMinutes(1), executionDuration: 100);
        await WriteLogAsync(branch, "/api/3", executionTime: start.AddMinutes(2), executionDuration: 200);

        async Task<List<string>> SortedAsync(string? sorting) =>
            (await SearchAsync(branch, new GetAuditLogsInput { Sorting = sorting })).Urls;

        (await SortedAsync(null)).ShouldBe(new[] { "/api/3", "/api/2", "/api/1" });
        (await SortedAsync("executionTime desc")).ShouldBe(new[] { "/api/3", "/api/2", "/api/1" });
        (await SortedAsync("ExecutionTime ASC")).ShouldBe(new[] { "/api/1", "/api/2", "/api/3" });
        (await SortedAsync("executionDuration desc")).ShouldBe(new[] { "/api/1", "/api/3", "/api/2" });
        (await SortedAsync("executionDuration asc")).ShouldBe(new[] { "/api/2", "/api/3", "/api/1" });

        // Trường lạ / chuỗi lạ (kể cả cố chèn biểu thức) → không lỗi, về mặc định mới nhất trước.
        (await SortedAsync("UserName desc")).ShouldBe(new[] { "/api/3", "/api/2", "/api/1" });
        (await SortedAsync("ExecutionTime desc; drop table x")).ShouldBe(new[] { "/api/3", "/api/2", "/api/1" });
        (await SortedAsync("   ")).ShouldBe(new[] { "/api/3", "/api/2", "/api/1" });
    }
}
