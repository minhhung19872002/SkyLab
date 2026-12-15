using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.AuditLogging;

namespace LabSpecimenManagement.AuditLogs;

[RemoteService(IsEnabled = false)]
[Authorize(Permissions.LabSpecimenManagementPermissions.AuditLogs.Default)]
public class AuditLogAppService : ApplicationService, IAuditLogAppService
{
    private readonly IAuditLogRepository _auditLogRepository;

    public AuditLogAppService(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    /// <summary>
    /// Danh sách log: lọc + tìm kiếm + sắp xếp + phân trang đều chạy ở DB, nên tổng số/phân trang
    /// luôn khớp với kết quả tìm. Queryable của repository đã giới hạn theo chi nhánh đang chọn.
    /// </summary>
    public async Task<PagedResultDto<AuditLogDto>> GetListAsync(GetAuditLogsInput input)
    {
        var query = ApplyFilters(await _auditLogRepository.GetQueryableAsync(), input);

        var count = await AsyncExecuter.LongCountAsync(query);
        var items = await AsyncExecuter.ToListAsync(
            ApplySorting(query, input.Sorting)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount));

        return new PagedResultDto<AuditLogDto>(
            count,
            items.Select(x => MapToDto(x)).ToList()
        );
    }

    /// <summary>Cùng điều kiện như repository audit log của ABP, thêm ô tìm nhanh <see cref="GetAuditLogsInput.Filter"/>.</summary>
    private static IQueryable<AuditLog> ApplyFilters(IQueryable<AuditLog> query, GetAuditLogsInput input)
    {
        var keyword = input.Filter?.Trim().ToLower();
        var httpStatusCode = input.HttpStatusCode > 0 ? input.HttpStatusCode : null;

        return query
            .WhereIf(!keyword.IsNullOrEmpty(), x =>
                (x.Url != null && x.Url.ToLower().Contains(keyword!))
                || (x.UserName != null && x.UserName.ToLower().Contains(keyword!)))
            .WhereIf(input.StartTime.HasValue, x => x.ExecutionTime >= input.StartTime)
            .WhereIf(input.EndTime.HasValue, x => x.ExecutionTime <= input.EndTime)
            .WhereIf(input.HasException == true, x => x.Exceptions != null && x.Exceptions != "")
            .WhereIf(input.HasException == false, x => x.Exceptions == null || x.Exceptions == "")
            .WhereIf(!input.HttpMethod.IsNullOrEmpty(), x => x.HttpMethod == input.HttpMethod)
            .WhereIf(!input.Url.IsNullOrEmpty(), x => x.Url != null && x.Url.Contains(input.Url!))
            .WhereIf(input.UserId.HasValue, x => x.UserId == input.UserId)
            .WhereIf(!input.UserName.IsNullOrEmpty(), x => x.UserName == input.UserName)
            .WhereIf(!input.ApplicationName.IsNullOrEmpty(), x => x.ApplicationName == input.ApplicationName)
            .WhereIf(!input.ClientIpAddress.IsNullOrEmpty(), x => x.ClientIpAddress == input.ClientIpAddress)
            .WhereIf(!input.CorrelationId.IsNullOrEmpty(), x => x.CorrelationId == input.CorrelationId)
            .WhereIf(httpStatusCode.HasValue, x => x.HttpStatusCode == httpStatusCode)
            .WhereIf(input.MaxExecutionDuration > 0, x => x.ExecutionDuration <= input.MaxExecutionDuration)
            .WhereIf(input.MinExecutionDuration > 0, x => x.ExecutionDuration >= input.MinExecutionDuration);
    }

    /// <summary>
    /// Chỉ cho sắp xếp theo thời gian thực hiện / thời gian xử lý (vd "executionTime desc"); chuỗi khác → mới nhất trước.
    /// Không đưa thẳng chuỗi sorting của client vào dynamic LINQ.
    /// </summary>
    private static IQueryable<AuditLog> ApplySorting(IQueryable<AuditLog> query, string? sorting)
    {
        var parts = (sorting ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var field = parts.Length > 0 ? parts[0] : nameof(AuditLog.ExecutionTime);
        var ascending = parts.Length > 1 && parts[1].Equals("asc", StringComparison.OrdinalIgnoreCase);

        IOrderedQueryable<AuditLog> ordered = field.Equals(nameof(AuditLog.ExecutionDuration), StringComparison.OrdinalIgnoreCase)
            ? (ascending ? query.OrderBy(x => x.ExecutionDuration) : query.OrderByDescending(x => x.ExecutionDuration))
            : (ascending ? query.OrderBy(x => x.ExecutionTime) : query.OrderByDescending(x => x.ExecutionTime));

        // Thứ tự ổn định khi trùng giá trị → không lặp/sót dòng giữa các trang.
        return ascending ? ordered.ThenBy(x => x.Id) : ordered.ThenByDescending(x => x.Id);
    }

    public async Task<AuditLogDto> GetAsync(Guid id)
    {
        var auditLog = await _auditLogRepository.GetAsync(id);
        return MapToDto(auditLog, includeDetails: true);
    }

    public async Task<ListResultDto<EntityChangeDto>> GetEntityChangesAsync(Guid auditLogId)
    {
        var auditLog = await _auditLogRepository.GetAsync(auditLogId);
        var entityChanges = auditLog.EntityChanges.Select(MapToEntityChangeDto).ToList();
        return new ListResultDto<EntityChangeDto>(entityChanges);
    }

    public async Task<AuditLogStatisticsDto> GetStatisticsAsync()
    {
        var today = DateTime.Now.Date;
        var tomorrow = today.AddDays(1);

        var total = await _auditLogRepository.GetCountAsync();
        var todayCount = await _auditLogRepository.GetCountAsync(startTime: today, endTime: tomorrow);
        var gets = await _auditLogRepository.GetCountAsync(httpMethod: "GET");
        var posts = await _auditLogRepository.GetCountAsync(httpMethod: "POST");
        var puts = await _auditLogRepository.GetCountAsync(httpMethod: "PUT");
        var deletes = await _auditLogRepository.GetCountAsync(httpMethod: "DELETE");

        return new AuditLogStatisticsDto
        {
            Total = total,
            Today = todayCount,
            Gets = gets,
            Posts = posts,
            Puts = puts,
            Deletes = deletes
        };
    }

    private AuditLogDto MapToDto(AuditLog auditLog, bool includeDetails = false)
    {
        var dto = new AuditLogDto
        {
            Id = auditLog.Id,
            ApplicationName = auditLog.ApplicationName,
            UserId = auditLog.UserId,
            UserName = auditLog.UserName,
            TenantId = auditLog.TenantId,
            TenantName = auditLog.TenantName,
            ImpersonatorUserId = auditLog.ImpersonatorUserId,
            ImpersonatorTenantId = auditLog.ImpersonatorTenantId,
            ExecutionTime = auditLog.ExecutionTime,
            ExecutionDuration = auditLog.ExecutionDuration,
            ClientIpAddress = auditLog.ClientIpAddress,
            ClientName = auditLog.ClientName,
            ClientId = auditLog.ClientId,
            CorrelationId = auditLog.CorrelationId,
            BrowserInfo = auditLog.BrowserInfo,
            HttpMethod = auditLog.HttpMethod,
            Url = auditLog.Url,
            HttpStatusCode = auditLog.HttpStatusCode,
            Comments = auditLog.Comments
        };

        if (includeDetails)
        {
            dto.Exceptions = auditLog.Exceptions;

            dto.Actions = auditLog.Actions.Select(a => new AuditLogActionDto
            {
                Id = a.Id,
                ServiceName = a.ServiceName,
                MethodName = a.MethodName,
                Parameters = a.Parameters,
                ExecutionTime = a.ExecutionTime,
                ExecutionDuration = a.ExecutionDuration
            }).ToList();

            dto.EntityChanges = auditLog.EntityChanges.Select(MapToEntityChangeDto).ToList();
        }

        return dto;
    }

    private EntityChangeDto MapToEntityChangeDto(EntityChange entityChange)
    {
        return new EntityChangeDto
        {
            Id = entityChange.Id,
            AuditLogId = entityChange.AuditLogId,
            ChangeTime = entityChange.ChangeTime,
            ChangeType = entityChange.ChangeType.ToString(),
            EntityTenantId = entityChange.EntityTenantId,
            EntityId = entityChange.EntityId,
            EntityTypeFullName = entityChange.EntityTypeFullName,
            PropertyChanges = entityChange.PropertyChanges.Select(p => new EntityPropertyChangeDto
            {
                Id = p.Id,
                EntityChangeId = p.EntityChangeId,
                NewValue = p.NewValue,
                OriginalValue = p.OriginalValue,
                PropertyName = p.PropertyName,
                PropertyTypeFullName = p.PropertyTypeFullName
            }).ToList()
        };
    }
}
