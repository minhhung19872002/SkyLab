using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.Testing.BlindCodes;
using Volo.Abp.Application.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace LabSpecimenManagement.Notifications;

[Authorize]
public class NotificationAppService : ApplicationService, INotificationAppService
{
    private static readonly HashSet<NotificationType> KtvAssignmentTypes = new()
    {
        NotificationType.SingleIndicatorAssignedToTechnician,
        NotificationType.MultipleIndicatorsAssignedToTechnician,
    };

    /// <summary>ReferenceType của thông báo gửi Thử nghiệm viên (xem NotificationCreator, nhóm KTV)</summary>
    private const string TestingReferenceType = "Testing";
    private const string ContractNumberKey = "contractNumber";

    private readonly IRepository<Notification, Guid> _notificationRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly ICurrentUser _currentUser;
    private readonly INotificationHubService? _notificationHubService;

    private ICurrentBranch CurrentBranch => LazyServiceProvider.LazyGetRequiredService<ICurrentBranch>();
    private NotificationBranchResolver BranchResolver => LazyServiceProvider.LazyGetRequiredService<NotificationBranchResolver>();
    private IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> TrialAssigneeRepository => LazyServiceProvider.LazyGetRequiredService<IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid>>();
    private IRepository<Branch, Guid> BranchRepository =>LazyServiceProvider.LazyGetRequiredService<IRepository<Branch, Guid>>();
    private IRepository<LaboratoryTask, Guid> LaboratoryTaskRepository => LazyServiceProvider.LazyGetRequiredService<IRepository<LaboratoryTask, Guid>>();
    private BlindCodeScopeProvider BlindCodes => LazyServiceProvider.LazyGetRequiredService<BlindCodeScopeProvider>();

    public NotificationAppService(
        IRepository<Notification, Guid> notificationRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        ICurrentUser currentUser,
        INotificationHubService? notificationHubService = null)
    {
        _notificationRepository = notificationRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _currentUser = currentUser;
        _notificationHubService = notificationHubService;
    }

    /// <summary>
    /// Lấy danh sách thông báo của user hiện tại
    /// </summary>
    public async Task<PagedResultDto<NotificationDto>> GetMyNotificationsAsync(GetNotificationsInput input)
    {
        var currentUserId = _currentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");

        var allNotifications = await AsyncExecuter.ToListAsync(ApplyBranchScope(
            (await _notificationRepository.GetQueryableAsync()).Where(n => n.UserId == currentUserId)));

        // Apply filters
        var filteredItems = allNotifications.AsEnumerable();

        if (input.IsRead.HasValue)
        {
            filteredItems = filteredItems.Where(n => n.IsRead == input.IsRead.Value);
        }

        if (input.Type.HasValue)
        {
            filteredItems = filteredItems.Where(n => n.Type == input.Type.Value);
        }

        var orderedItems = filteredItems.OrderByDescending(n => n.CreationTime).ToList();

        var totalCount = orderedItems.Count;
        var items = orderedItems
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        var branchNames = await GetBranchNamesAsync(items);

        var dtos = items.Select(n => new NotificationDto
        {
            Id = n.Id,
            UserId = n.UserId,
            BranchId = n.BranchId,
            BranchName = n.BranchId.HasValue ? branchNames.GetValueOrDefault(n.BranchId.Value) : null,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            ReferenceId = n.ReferenceId,
            ReferenceType = n.ReferenceType,
            IsRead = n.IsRead,
            ReadAt = n.ReadAt,
            CreationTime = n.CreationTime,
            DeadlineDate = n.DeadlineDate,
            SenderName = n.SenderName,
            ItemCount = n.ItemCount,
            AdditionalData = n.AdditionalData,
            DaysRemaining = n.DeadlineDate.HasValue
                ? (int?)(n.DeadlineDate.Value.Date - DateTime.UtcNow.Date).Days
                : null
        }).ToList();

        // Compute IsTaskCompleted for KTV assignment notifications
        var ktvDtos = dtos
            .Where(d => KtvAssignmentTypes.Contains(d.Type) && !string.IsNullOrEmpty(d.ReferenceId))
            .ToList();

        if (ktvDtos.Count > 0)
        {
            var taskIds = ktvDtos
                .Select(d => Guid.TryParse(d.ReferenceId, out var g) ? g : (Guid?)null)
                .Where(g => g.HasValue)
                .Select(g => g!.Value)
                .Distinct()
                .ToArray();

            // KTV = người được gán chỉ tiêu (dữ liệu cũ) hoặc được phân công ít nhất 1 mẫu thử
            var trialAssigneeQueryable = await TrialAssigneeRepository.GetQueryableAsync();
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(ti =>
                taskIds.Contains(ti.LaboratoryTaskId) &&
                (ti.TechnicianId == currentUserId ||
                 trialAssigneeQueryable.Any(a => a.LaboratoryTaskIndicatorId == ti.Id && a.UserId == currentUserId)) &&
                ti.ApprovalStatus != IndicatorApprovalStatus.CustomerCancelled &&
                ti.ApprovalStatus != IndicatorApprovalStatus.CannotTest);

            var indicatorsByTaskId = taskIndicators
                .GroupBy(ti => ti.LaboratoryTaskId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var dto in ktvDtos)
            {
                if (Guid.TryParse(dto.ReferenceId, out var taskId) &&
                    indicatorsByTaskId.TryGetValue(taskId, out var indicators) &&
                    indicators.Count > 0)
                {
                    dto.IsTaskCompleted = indicators.All(ti => ti.ApprovalStatus == IndicatorApprovalStatus.Approved);
                }
                else
                {
                    dto.IsTaskCompleted = false;
                }
            }
        }

        await MaskTestingContractNumbersAsync(dtos);

        return new PagedResultDto<NotificationDto>(totalCount, dtos);
    }

    /// <summary>
    /// Thử nghiệm mù: thông báo gửi Thử nghiệm viên (ReferenceType "Testing") hiện Số HĐ dạng mã che,
    /// giống màn Quản lý thử nghiệm. Che lúc đọc nên áp dụng cả thông báo cũ; DB vẫn giữ Số HĐ thật.
    /// </summary>
    private async Task MaskTestingContractNumbersAsync(List<NotificationDto> dtos)
    {
        var testingDtos = dtos
            .Where(d => d.ReferenceType == TestingReferenceType &&
                        !string.IsNullOrEmpty(d.AdditionalData) &&
                        Guid.TryParse(d.ReferenceId, out _))
            .ToList();
        if (testingDtos.Count == 0)
        {
            return;
        }

        var blindCodes = await BlindCodes.GetAsync();
        if (blindCodes.SeesAllRealCodes)
        {
            return;
        }

        var taskIds = testingDtos.Select(d => Guid.Parse(d.ReferenceId!)).Distinct().ToList();
        var laboratoryIdByTaskId = (await LaboratoryTaskRepository.GetListAsync(t => taskIds.Contains(t.Id)))
            .ToDictionary(t => t.Id, t => t.LaboratoryId);

        foreach (var dto in testingDtos)
        {
            var taskId = Guid.Parse(dto.ReferenceId!);
            // Không tìm thấy công việc → vẫn che (an toàn)
            var laboratoryId = laboratoryIdByTaskId.GetValueOrDefault(taskId);
            if (blindCodes.CanSeeRealCodes(taskId, laboratoryId))
            {
                continue;
            }

            try
            {
                if (JsonNode.Parse(dto.AdditionalData!) is JsonObject data &&
                    data[ContractNumberKey] is JsonValue contractValue &&
                    contractValue.TryGetValue<string>(out var contractNumber))
                {
                    data[ContractNumberKey] = blindCodes.Contract(taskId, laboratoryId, contractNumber);
                    dto.AdditionalData = data.ToJsonString();
                }
            }
            catch (JsonException)
            {
                // AdditionalData hỏng → bỏ hẳn để không lộ Số HĐ
                dto.AdditionalData = null;
            }
        }
    }

    /// <summary>
    /// Lấy số thông báo chưa đọc
    /// </summary>
    public async Task<int> GetUnreadCountAsync()
    {
        var currentUserId = _currentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");

        return await AsyncExecuter.CountAsync(ApplyBranchScope(
            (await _notificationRepository.GetQueryableAsync()).Where(n => n.UserId == currentUserId && !n.IsRead)));
    }

    /// <summary>
    /// Đánh dấu đã đọc một thông báo
    /// </summary>
    public async Task MarkAsReadAsync(Guid id)
    {
        var currentUserId = _currentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");

        var notification = await _notificationRepository.GetAsync(id);

        if (notification.UserId != currentUserId)
        {
            throw new ForbiddenAccessException("Bạn không có quyền truy cập thông báo này");
        }

        notification.MarkAsRead();
        await _notificationRepository.UpdateAsync(notification);
    }

    /// <summary>
    /// Đánh dấu đã đọc tất cả thông báo
    /// </summary>
    public async Task MarkAllAsReadAsync()
    {
        var currentUserId = _currentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");

        // Chỉ những thông báo đang hiện (chi nhánh đang chọn + thông báo chung)
        var unreadNotifications = await AsyncExecuter.ToListAsync(ApplyBranchScope(
            (await _notificationRepository.GetQueryableAsync()).Where(n => n.UserId == currentUserId && !n.IsRead)));

        foreach (var notification in unreadNotifications)
        {
            notification.MarkAsRead();
        }

        await _notificationRepository.UpdateManyAsync(unreadNotifications);
    }

    /// <summary>
    /// Tạo thông báo mới (internal use)
    /// </summary>
    public async Task CreateNotificationAsync(CreateNotificationDto input)
    {
        var notification = new Notification(
            GuidGenerator.Create(),
            input.UserId,
            input.Title,
            input.Message,
            input.Type,
            input.ReferenceId,
            input.ReferenceType,
            input.DeadlineDate,
            input.SenderName,
            input.ItemCount,
            input.AdditionalData
        )
        {
            BranchId = await BranchResolver.ResolveAsync(input.ReferenceType, input.ReferenceId)
        };

        await _notificationRepository.InsertAsync(notification);

        // Push realtime notification
        if (_notificationHubService != null)
        {
            await _notificationHubService.NotifyNewNotificationAsync(notification.UserId, notification.Id);
        }
    }

    /// <summary>
    /// Tạo thông báo cho nhiều users cùng lúc
    /// </summary>
    public async Task CreateNotificationsForUsersAsync(
        IEnumerable<Guid> userIds,
        string title,
        string message,
        NotificationType type,
        string? referenceId = null,
        string? referenceType = null)
    {
        var branchId = await BranchResolver.ResolveAsync(referenceType, referenceId);
        var notifications = userIds.Select(userId => new Notification(
            GuidGenerator.Create(),
            userId,
            title,
            message,
            type,
            referenceId,
            referenceType)
        {
            BranchId = branchId
        }).ToList();

        await _notificationRepository.InsertManyAsync(notifications);

        // Push realtime notifications to all users
        if (_notificationHubService != null)
        {
            foreach (var notification in notifications)
            {
                await _notificationHubService.NotifyNewNotificationAsync(notification.UserId, notification.Id);
            }
        }
    }
    /// <summary>
    /// Số thông báo chưa đọc theo từng chi nhánh (mọi chi nhánh, không phụ thuộc chi nhánh đang chọn).
    /// BranchId null = thông báo chung.
    /// </summary>
    public async Task<List<NotificationBranchUnreadCountDto>> GetUnreadCountByBranchAsync()
    {
        var currentUserId = _currentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");

        var counts = await AsyncExecuter.ToListAsync(
            (await _notificationRepository.GetQueryableAsync())
                .Where(n => n.UserId == currentUserId && !n.IsRead)
                .GroupBy(n => n.BranchId)
                .Select(g => new { BranchId = g.Key, Count = g.Count() }));

        return counts
            .Select(c => new NotificationBranchUnreadCountDto { BranchId = c.BranchId, Count = c.Count })
            .ToList();
    }

    /// <summary>
    /// Đang chọn 1 chi nhánh → thông báo của chi nhánh đó + thông báo chung (BranchId null).
    /// Chế độ "Tất cả chi nhánh" / chưa chọn → tất cả.
    /// </summary>
    private IQueryable<Notification> ApplyBranchScope(IQueryable<Notification> query)
    {
        if (CurrentBranch.IsResolved && !CurrentBranch.IsAllBranches && CurrentBranch.Id.HasValue)
        {
            var branchId = CurrentBranch.Id.Value;
            return query.Where(n => n.BranchId == null || n.BranchId == branchId);
        }

        return query;
    }

    private async Task<Dictionary<Guid, string>> GetBranchNamesAsync(IEnumerable<Notification> notifications)
    {
        var ids = notifications.Where(n => n.BranchId.HasValue).Select(n => n.BranchId!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        // Kể cả chi nhánh đã xoá (thông báo cũ vẫn hiện đúng tên).
        using (DataFilter.Disable<ISoftDelete>())
        {
            return (await BranchRepository.GetListAsync(b => ids.Contains(b.Id))).ToDictionary(b => b.Id, b => b.Name);
        }
    }
}
