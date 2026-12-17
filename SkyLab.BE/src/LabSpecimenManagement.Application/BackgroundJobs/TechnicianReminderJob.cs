using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.TestRequests;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.BackgroundJobs;

/// <summary>
/// Hangfire job để gửi thông báo nhắc nhở cho KTV (Thử nghiệm viên):
/// - Case 3: Pending indicator reminder (chỉ tiêu được gán >= 2 ngày nhưng chưa thực hiện)
/// - Chạy lúc 8h sáng hàng ngày
/// - Gửi riêng biệt cho từng hợp đồng
/// </summary>
public class TechnicianReminderJob : ITransientDependency
{
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<LaboratoryTaskIndicatorTrial, Guid> _trialRepository;
    private readonly IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> _trialAssigneeRepository;
    private readonly IAsyncQueryableExecuter AsyncExecuter;
    private readonly INotificationCreator _notificationCreator;
    private readonly ILogger<TechnicianReminderJob> _logger;

    public TechnicianReminderJob(
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<LaboratoryTaskIndicatorTrial, Guid> trialRepository,
        IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> trialAssigneeRepository,
        IAsyncQueryableExecuter asyncExecuter,
        INotificationCreator notificationCreator,
        ILogger<TechnicianReminderJob> logger)
    {
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _testRequestRepository = testRequestRepository;
        _trialRepository = trialRepository;
        _trialAssigneeRepository = trialAssigneeRepository;
        AsyncExecuter = asyncExecuter;
        _notificationCreator = notificationCreator;
        _logger = logger;
    }

    /// <summary>
    /// Case 3 KTV: Gửi thông báo nhắc nhở chỉ tiêu chưa thực hiện >= 2 ngày
    /// - Điều kiện: được phân công mẫu thử >= 2 ngày trước VÀ mẫu thử chưa gửi KQ (dữ liệu cũ: TechnicianId + AssignedDate)
    /// - Spam hàng ngày cho đến khi tất cả chỉ tiêu không còn trạng thái "Cần làm"
    /// - Gửi riêng biệt cho từng hợp đồng
    /// </summary>
    [UnitOfWork]
    public virtual async Task SendPendingIndicatorRemindersAsync()
    {
        _logger.LogInformation("TechnicianReminderJob: Starting pending indicator reminder check...");

        var now = DateTime.Now.Date;
        var threshold = now.AddDays(-2); // Đã gán từ 2 ngày trước trở về trước

        try
        {
            // Nguồn 1 — mẫu thử: TNV được phân công mẫu thử >= 2 ngày, mẫu thử chưa gửi KQ
            var assigneeQueryable = await _trialAssigneeRepository.GetQueryableAsync();
            var trialQueryable = await _trialRepository.GetQueryableAsync();
            var indicatorQueryable = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
            var trialPending = await AsyncExecuter.ToListAsync(
                from a in assigneeQueryable
                join t in trialQueryable on a.TrialId equals t.Id
                join ti in indicatorQueryable on a.LaboratoryTaskIndicatorId equals ti.Id
                where a.AssignedDate.Date <= threshold &&
                      t.Status == SampleTrialStatus.Pending &&
                      ti.ApprovalStatus == IndicatorApprovalStatus.Pending
                select new { a.UserId, ti.LaboratoryTaskId, IndicatorId = ti.Id });

            // Nguồn 2 — dữ liệu cũ: chỉ tiêu gán KTV trực tiếp, chưa có phân công mẫu thử
            var legacyPending = await AsyncExecuter.ToListAsync(
                from ti in indicatorQueryable
                where ti.TechnicianId.HasValue &&
                      ti.AssignedDate.HasValue &&
                      ti.AssignedDate.Value.Date <= threshold &&
                      ti.ApprovalStatus == IndicatorApprovalStatus.Pending &&
                      !assigneeQueryable.Any(a => a.LaboratoryTaskIndicatorId == ti.Id)
                select new { UserId = ti.TechnicianId!.Value, ti.LaboratoryTaskId, IndicatorId = ti.Id });

            var pendingItems = trialPending.Concat(legacyPending)
                .Select(x => (x.UserId, x.LaboratoryTaskId, x.IndicatorId))
                .Distinct()
                .ToList();

            _logger.LogInformation("Found {Count} pending (KTV × indicator) items that need reminder (assigned >= 2 days ago)", pendingItems.Count);

            if (!pendingItems.Any())
            {
                _logger.LogInformation("TechnicianReminderJob: No pending indicators found, skipping...");
                return;
            }

            // Group by KTV and LaboratoryTask (gửi riêng biệt cho từng hợp đồng)
            var indicatorsByTechnicianAndContract = pendingItems
                .GroupBy(x => new { Value = x.UserId, x.LaboratoryTaskId })
                .ToList();

            // Get all LaboratoryTasks to map to TestRequestId
            var taskIds = indicatorsByTechnicianAndContract.Select(g => g.Key.LaboratoryTaskId).Distinct().ToList();
            var tasks = await _laboratoryTaskRepository.GetListAsync(t => taskIds.Contains(t.Id));
            var taskDict = tasks.ToDictionary(t => t.Id);

            // Regroup by TechnicianId and TestRequestId
            var groupedNotifications = new Dictionary<(Guid TechnicianId, Guid TestRequestId), List<(Guid UserId, Guid LaboratoryTaskId, Guid IndicatorId)>>();

            foreach (var group in indicatorsByTechnicianAndContract)
            {
                if (!taskDict.TryGetValue(group.Key.LaboratoryTaskId, out var task))
                    continue;

                var key = (group.Key.Value, task.TestRequestId);
                if (!groupedNotifications.ContainsKey(key))
                {
                    groupedNotifications[key] = new List<(Guid UserId, Guid LaboratoryTaskId, Guid IndicatorId)>();
                }
                groupedNotifications[key].AddRange(group);
            }

            // Send notifications
            foreach (var kvp in groupedNotifications)
            {
                var (technicianId, testRequestId) = kvp.Key;
                var pendingIndicators = kvp.Value;
                var pendingCount = pendingIndicators.Count;

                try
                {
                    var testRequest = await _testRequestRepository.FindAsync(testRequestId);
                    var contractNumber = testRequest?.ContractNumber ?? "";

                    // Get the first laboratoryTaskId for navigation (since indicators may span multiple tasks)
                    var laboratoryTaskId = pendingIndicators.Count > 0 ? pendingIndicators[0].LaboratoryTaskId : Guid.Empty;

                    await _notificationCreator.NotifyPendingIndicatorReminderAsync(
                        technicianId,
                        contractNumber,
                        laboratoryTaskId,  // Pass taskId for navigation to testing detail
                        pendingCount);

                    _logger.LogInformation(
                        "Sent pending indicator reminder for contract {ContractNumber} to KTV {TechnicianId}. Pending count: {Count}",
                        contractNumber,
                        technicianId,
                        pendingCount);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Error sending pending indicator reminder for TestRequest {TestRequestId} to KTV {TechnicianId}",
                        testRequestId, technicianId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TechnicianReminderJob: Error during pending indicator reminder check");
            throw;
        }

        _logger.LogInformation("TechnicianReminderJob: Completed pending indicator reminder check");
    }
}
