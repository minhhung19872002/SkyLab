using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.TestRequests;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.BackgroundJobs;

/// <summary>
/// Hangfire job để gửi thông báo nhắc nhở cho QLKT:
/// - Case 3: Pending work assignment reminder (chưa phân công >= 2 ngày) - chạy lúc 8h sáng
/// </summary>
public class TechnicalManagerReminderJob : ITransientDependency
{
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly MasterDataSnapshotService _snapshot;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly INotificationCreator _notificationCreator;
    private readonly ILogger<TechnicalManagerReminderJob> _logger;

    public TechnicalManagerReminderJob(
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        MasterDataSnapshotService snapshot,
        IAsyncQueryableExecuter asyncExecuter,
        INotificationCreator notificationCreator,
        ILogger<TechnicalManagerReminderJob> logger)
    {
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _testRequestRepository = testRequestRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _snapshot = snapshot;
        _asyncExecuter = asyncExecuter;
        _notificationCreator = notificationCreator;
        _logger = logger;
    }

    /// <summary>
    /// Case 3 QLKT: Gửi thông báo nhắc nhở chưa phân công công việc >= 2 ngày
    /// - Ngày gửi = Ngày gửi QLKT của phiếu (TestRequest.UnderReviewDate); dữ liệu cũ dùng LaboratoryTask.TransferDate
    /// - Nhắc hằng ngày cho tới khi hết chỉ tiêu chưa phân công
    /// Chạy lúc 8h sáng hàng ngày
    /// </summary>
    [UnitOfWork]
    public virtual async Task SendPendingWorkAssignmentRemindersAsync()
    {
        _logger.LogInformation("TechnicalManagerReminderJob: Starting pending work assignment reminder check...");

        var threshold = DateTime.Now.Date.AddDays(-2); // Đã gửi từ 2 ngày trước trở về trước

        try
        {
            var candidateTasks = await GetCandidateTasksAsync(threshold);
            var pendingCountByTaskId = await GetPendingIndicatorCountByTaskIdAsync(candidateTasks.Select(t => t.Id).ToList());

            _logger.LogInformation(
                "Found {Count} tasks with indicators not yet assigned (sent >= 2 days ago, {CandidateCount} candidate tasks)",
                pendingCountByTaskId.Count,
                candidateTasks.Count);

            foreach (var task in candidateTasks)
            {
                if (!pendingCountByTaskId.TryGetValue(task.Id, out var pendingIndicatorCount))
                {
                    continue;
                }

                try
                {
                    foreach (var managerId in task.TechnicalManagerIds.Distinct())
                    {
                        await _notificationCreator.NotifyPendingWorkAssignmentAsync(
                            managerId,
                            task.ContractNumber ?? "",
                            task.Id,  // Pass taskId for navigation to task management detail
                            pendingIndicatorCount,
                            task.SentDate);
                    }

                    _logger.LogInformation(
                        "Sent pending work assignment reminder for contract {ContractNumber} to QLKT {TechnicalManagerId}. Pending indicators: {Count}",
                        task.ContractNumber,
                        string.Join(", ", task.TechnicalManagerIds),
                        pendingIndicatorCount);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending pending work assignment reminder for task {TaskId}", task.Id);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TechnicalManagerReminderJob: Error during pending work assignment reminder check");
            throw;
        }

        _logger.LogInformation("TechnicalManagerReminderJob: Completed pending work assignment reminder check");
    }

    private sealed record CandidateTask(Guid Id, string? ContractNumber, List<Guid> TechnicalManagerIds, DateTime SentDate);

    /// <summary>
    /// Công việc đã gửi QLKT từ <paramref name="threshold"/> trở về trước, phiếu còn đang xử lý.
    /// Bỏ task chờ nhận mẫu chung (QLKT chưa thao tác được).
    /// </summary>
    private async Task<List<CandidateTask>> GetCandidateTasksAsync(DateTime threshold)
    {
        var taskQueryable = await _laboratoryTaskRepository.GetQueryableAsync();
        var testRequestQueryable = await _testRequestRepository.GetQueryableAsync();

        var rows = await _asyncExecuter.ToListAsync(
            from t in taskQueryable
            join tr in testRequestQueryable on t.TestRequestId equals tr.Id
            where t.TechnicalManagerIds.Count > 0 &&
                  t.Status != LaboratoryTaskStatus.WaitingSharedSample &&
                  tr.Status != TestRequestStatus.Cancelled &&
                  tr.Status != TestRequestStatus.Completed &&
                  tr.Status != TestRequestStatus.ResultSent &&
                  tr.Status != TestRequestStatus.ReportPublished &&
                  (tr.UnderReviewDate ?? t.TransferDate).HasValue &&
                  (tr.UnderReviewDate ?? t.TransferDate)!.Value.Date <= threshold
            select new { t.Id, t.ContractNumber, t.TechnicalManagerIds, SentDate = (tr.UnderReviewDate ?? t.TransferDate)!.Value });

        return rows
            .Select(r => new CandidateTask(r.Id, r.ContractNumber, r.TechnicalManagerIds, r.SentDate))
            .ToList();
    }

    /// <summary>
    /// Đếm chỉ tiêu chưa phân công theo task — cùng điều kiện "Cần phân công" của <see cref="LaboratoryTaskStatusCalculator"/>:
    /// chỉ tiêu đang chờ QLKT xử lý (Chờ / Chấp nhận TN / Đã đổi PP), chưa có đủ KTV + PP, KTV chưa bắt đầu.
    /// Bỏ dòng cha của combo (chỉ để hiển thị, phân công nằm ở chỉ tiêu phụ).
    /// Chỉ trả về task có ít nhất 1 chỉ tiêu chưa phân công.
    /// </summary>
    private async Task<Dictionary<Guid, int>> GetPendingIndicatorCountByTaskIdAsync(List<Guid> taskIds)
    {
        if (taskIds.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        var indicatorQueryable = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
        var pendingIndicators = await _asyncExecuter.ToListAsync(indicatorQueryable
            .Where(ti => taskIds.Contains(ti.LaboratoryTaskId) &&
                         (ti.ApprovalStatus == IndicatorApprovalStatus.Pending ||
                          ti.ApprovalStatus == IndicatorApprovalStatus.AcceptedForTesting ||
                          ti.ApprovalStatus == IndicatorApprovalStatus.MethodChanged) &&
                         (!ti.TechnicianId.HasValue || !ti.MethodId.HasValue) &&
                         !ti.TestDate.HasValue &&
                         !ti.EntryDate.HasValue)
            .Select(ti => new { ti.LaboratoryTaskId, ti.TestRequestSampleIndicatorId }));

        var comboParentRowIds = await GetComboParentRowIdsAsync(
            pendingIndicators.Select(ti => ti.TestRequestSampleIndicatorId));

        return pendingIndicators
            .Where(ti => !comboParentRowIds.Contains(ti.TestRequestSampleIndicatorId))
            .GroupBy(ti => ti.LaboratoryTaskId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    /// <summary>
    /// Id các dòng chỉ tiêu (TestRequestSampleIndicator) là dòng cha của combo, trong các mẫu chứa <paramref name="sampleIndicatorIds"/>.
    /// Cùng cách nhận diện với QLCV/QLTN/QLCL (<see cref="SubIndicatorParentMatcher"/>).
    /// </summary>
    private async Task<HashSet<Guid>> GetComboParentRowIdsAsync(IEnumerable<Guid> sampleIndicatorIds)
    {
        var idList = sampleIndicatorIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var sampleIndicatorQuery = await _sampleIndicatorRepository.GetQueryableAsync();
        var sampleIds = sampleIndicatorQuery
            .Where(si => idList.Contains(si.Id))
            .Select(si => si.TestRequestSampleId)
            .Distinct();
        var rows = await _asyncExecuter.ToListAsync(sampleIndicatorQuery
            .Where(si => sampleIds.Contains(si.TestRequestSampleId))
            .Select(si => new { si.Id, si.TestRequestSampleId, si.IndicatorId, si.TestMethodId, si.SpecimenTypeId }));

        var masterIndicatorById = await _snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(rows.Select(r => r.IndicatorId));
        return SubIndicatorParentMatcher.FindParentRowIdsWithSubs(rows
            .Select(r => new SubIndicatorParentMatcher.Row(
                r.Id,
                r.TestRequestSampleId,
                r.IndicatorId,
                masterIndicatorById.TryGetValue(r.IndicatorId, out var master) ? master.ParentIndicatorId : null,
                r.TestMethodId,
                r.SpecimenTypeId))
            .ToList());
    }
}
