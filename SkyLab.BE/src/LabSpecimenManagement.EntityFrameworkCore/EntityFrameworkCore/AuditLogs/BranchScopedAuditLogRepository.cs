using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace LabSpecimenManagement.EntityFrameworkCore.AuditLogs;

/// <summary>
/// Audit log tách theo chi nhánh giống dữ liệu <see cref="IMultiBranch"/> (xem cột <see cref="BranchConsts.AuditLogBranchIdPropertyName"/>):
/// <list type="bullet">
/// <item>Đang ở 1 chi nhánh: chỉ thấy log ghi tại chi nhánh đó. Log cũ chưa có chi nhánh không hiện.</item>
/// <item>"Tất cả chi nhánh" / chưa có ngữ cảnh / tắt <c>IDataFilter&lt;IMultiBranch&gt;</c>: thấy mọi log,
/// kể cả của chi nhánh đã xoá (nhật ký truy vết ISO 17025 không được mất).</item>
/// </list>
/// Áp cho danh sách, đếm (thống kê) và xem chi tiết theo Id.
/// </summary>
public class BranchScopedAuditLogRepository : EfCoreAuditLogRepository
{
    public BranchScopedAuditLogRepository(IDbContextProvider<IAuditLoggingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    protected override async Task<IQueryable<AuditLog>> GetListQueryAsync(
        DateTime? startTime = null,
        DateTime? endTime = null,
        string? httpMethod = null,
        string? url = null,
        string? clientId = null,
        Guid? userId = null,
        string? userName = null,
        string? applicationName = null,
        string? clientIpAddress = null,
        string? correlationId = null,
        int? maxExecutionDuration = null,
        int? minExecutionDuration = null,
        bool? hasException = null,
        HttpStatusCode? httpStatusCode = null,
        bool includeDetails = false)
    {
        var query = await base.GetListQueryAsync(
            startTime, endTime, httpMethod, url, clientId, userId, userName, applicationName,
            clientIpAddress, correlationId, maxExecutionDuration, minExecutionDuration,
            hasException, httpStatusCode, includeDetails);

        return ApplyBranchScope(query);
    }

    public override async Task<IQueryable<AuditLog>> GetQueryableAsync()
    {
        return ApplyBranchScope(await base.GetQueryableAsync());
    }

    /// <summary>Mặc định ABP tìm theo khoá chính qua DbSet.Find (bỏ qua mọi điều kiện) → đi qua queryable đã lọc.</summary>
    public override async Task<AuditLog?> FindAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var query = includeDetails ? await WithDetailsAsync() : await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(x => x.Id == id, GetCancellationToken(cancellationToken));
    }

    private IQueryable<AuditLog> ApplyBranchScope(IQueryable<AuditLog> query)
    {
        if (!DataFilter.IsEnabled<IMultiBranch>())
        {
            return query;
        }

        var currentBranch = LazyServiceProvider.LazyGetRequiredService<ICurrentBranch>();
        if (!currentBranch.IsResolved || currentBranch.IsAllBranches)
        {
            return query;
        }

        // User đã đăng nhập nhưng chưa được phân công chi nhánh nào → Guid.Empty → không thấy log nào.
        var branchId = currentBranch.Id ?? Guid.Empty;
        return query.Where(x => EF.Property<Guid?>(x, BranchConsts.AuditLogBranchIdPropertyName) == branchId);
    }
}
