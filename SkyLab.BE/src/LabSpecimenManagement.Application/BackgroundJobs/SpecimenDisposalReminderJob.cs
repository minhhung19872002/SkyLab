using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.SampleStorage;
using LabSpecimenManagement.TestRequests;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Linq;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.BackgroundJobs;

/// <summary>
/// Hangfire job đánh dấu mẫu lưu kho tới hạn hủy (NeedDisposal = true) + báo chuông (bug #18). Chạy mỗi giờ.
/// <list type="bullet">
/// <item>Phiếu có Thời gian lưu mẫu: mẫu đang "Lưu kho" quá hạn lưu (lần đầu vào kho + số ngày).</item>
/// <item>Phiếu không nhập Thời gian lưu mẫu: giữ quy tắc cũ, HĐ hoàn thành + 5 ngày.</item>
/// </list>
/// Rule dùng chung với màn Quản lý mẫu: <see cref="SampleStorageHistoryEvaluator"/>.
/// Chỉ xét HĐ có lưu mẫu (giống danh sách Quản lý mẫu).
/// Mỗi lần có mẫu mới tới hạn → gửi 1 thông báo / HĐ cho QLKT + TNV các phòng thử nghiệm của HĐ.
/// </summary>
public class SpecimenDisposalReminderJob : ITransientDependency
{
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<SpecimenHistory, Guid> _specimenHistoryRepository;
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly UserBranchProfileProvider _branchProfiles;
    private readonly INotificationCreator _notificationCreator;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly IClock _clock;
    private readonly ILogger<SpecimenDisposalReminderJob> _logger;

    public SpecimenDisposalReminderJob(
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<SpecimenHistory, Guid> specimenHistoryRepository,
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<Laboratory, Guid> laboratoryRepository,
        IIdentityUserRepository userRepository,
        UserBranchProfileProvider branchProfiles,
        INotificationCreator notificationCreator,
        IAsyncQueryableExecuter asyncExecuter,
        IClock clock,
        ILogger<SpecimenDisposalReminderJob> logger)
    {
        _testRequestRepository = testRequestRepository;
        _sampleRepository = sampleRepository;
        _specimenHistoryRepository = specimenHistoryRepository;
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _laboratoryRepository = laboratoryRepository;
        _userRepository = userRepository;
        _branchProfiles = branchProfiles;
        _notificationCreator = notificationCreator;
        _asyncExecuter = asyncExecuter;
        _clock = clock;
        _logger = logger;
    }

    private sealed record DisposalDue(Guid TestRequestId, Guid? BranchId, string ContractNumber, int PendingSampleCount);

    [UnitOfWork]
    public virtual async Task MarkSpecimensForDisposalAsync()
    {
        _logger.LogInformation("SpecimenDisposalReminderJob: Starting specimen disposal marking...");

        try
        {
            var dueRequests = await MarkDueSamplesAsync(_clock.Now);
            if (dueRequests.Count > 0)
            {
                await NotifyAsync(dueRequests);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SpecimenDisposalReminderJob: Error during specimen disposal marking");
            throw;
        }

        _logger.LogInformation("SpecimenDisposalReminderJob: Completed specimen disposal marking");
    }

    /// <summary>
    /// Đánh dấu NeedDisposal cho mẫu tới hạn. Trả về các HĐ vừa có mẫu tới hạn mà còn mẫu chờ xử lý hủy (cần báo).
    /// </summary>
    private async Task<List<DisposalDue>> MarkDueSamplesAsync(DateTime now)
    {
        var query = await _testRequestRepository.WithDetailsAsync(x => x.Samples);
        var candidates = await _asyncExecuter.ToListAsync(query.Where(tr =>
            tr.Status >= TestRequestStatus.SampleSent &&
            tr.SampleStorage == SampleStorageOption.Yes &&
            tr.Samples.Any(s => !s.IsCancelled && !s.NeedDisposal)));

        if (candidates.Count == 0)
        {
            return new List<DisposalDue>();
        }

        var states = await LoadHistoryStatesAsync(candidates.SelectMany(tr => tr.Samples));
        SampleHistoryState StateOf(Guid sampleId) =>
            states.TryGetValue(sampleId, out var state) ? state : SampleHistoryState.Empty;

        var result = new List<DisposalDue>();
        var markedCount = 0;

        foreach (var testRequest in candidates)
        {
            var completedOverdue = SampleStorageHistoryEvaluator.IsCompletedOverdue(
                testRequest.Status, testRequest.CompletedDate, testRequest.SampleStorageDays, now);

            var newlyDue = testRequest.Samples
                .Where(s => !s.IsCancelled && !s.NeedDisposal &&
                            SampleStorageHistoryEvaluator.IsSampleDueForDisposal(
                                StateOf(s.Id), testRequest.SampleStorageDays, completedOverdue, now))
                .ToList();

            if (newlyDue.Count == 0)
            {
                continue;
            }

            foreach (var sample in newlyDue)
            {
                sample.NeedDisposal = true;
                sample.NeedDisposalDate = now;
                await _sampleRepository.UpdateAsync(sample);
            }
            markedCount += newlyDue.Count;

            // Báo khi trong số mẫu vừa tới hạn có mẫu còn chờ xử lý (chưa Chờ hủy / Đã hủy / Trả khách).
            // Số mẫu trong thông báo = tổng mẫu của HĐ đã tới hạn mà chưa xử lý.
            if (newlyDue.Any(s => SampleStorageHistoryEvaluator.IsAwaitingDisposalAction(StateOf(s.Id))))
            {
                var pendingCount = testRequest.Samples.Count(s =>
                    !s.IsCancelled && s.NeedDisposal &&
                    SampleStorageHistoryEvaluator.IsAwaitingDisposalAction(StateOf(s.Id)));

                result.Add(new DisposalDue(
                    testRequest.Id,
                    testRequest.BranchId,
                    SampleStorageHistoryEvaluator.DisplayContractNumber(testRequest.ContractNumber, testRequest.RequestNumber),
                    pendingCount));
            }
        }

        _logger.LogInformation(
            "SpecimenDisposalReminderJob: Marked {MarkedCount} samples for disposal, {RequestCount} contracts to notify",
            markedCount,
            result.Count);

        return result;
    }

    private async Task<Dictionary<Guid, SampleHistoryState>> LoadHistoryStatesAsync(IEnumerable<TestRequestSample> samples)
    {
        var sampleIds = samples.Select(s => s.Id).Distinct().ToList();
        var historyQuery = await _specimenHistoryRepository.GetQueryableAsync();
        var histories = await _asyncExecuter.ToListAsync(historyQuery.Where(h => sampleIds.Contains(h.SpecimenId)));

        return histories
            .GroupBy(h => h.SpecimenId)
            .ToDictionary(
                g => g.Key,
                g => SampleStorageHistoryEvaluator.Evaluate(SampleStorageHistoryEvaluator.OrderNewestFirst(g)));
    }

    /// <summary>
    /// Người nhận / HĐ = QLKT của các phòng thử nghiệm nhận HĐ + TNV ("Nhân viên" / "Thử nghiệm viên")
    /// thuộc phòng ban của phòng thử nghiệm đó (hoặc phòng ban của QLKT, giống danh sách phân công KTV), cùng chi nhánh.
    /// </summary>
    private async Task NotifyAsync(List<DisposalDue> dueRequests)
    {
        var requestIds = dueRequests.Select(x => x.TestRequestId).ToList();
        var tasks = await _laboratoryTaskRepository.GetListAsync(t => requestIds.Contains(t.TestRequestId));
        var labIds = tasks.Select(t => t.LaboratoryId).Distinct().ToList();
        var labDepartmentById = (await _laboratoryRepository.GetListAsync(l => labIds.Contains(l.Id)))
            .ToDictionary(l => l.Id, l => l.DepartmentId);

        var activeUsers = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        var activeUserIds = activeUsers.Select(u => u.Id).ToHashSet();
        var profilesByBranch = new Dictionary<Guid, Dictionary<Guid, UserBranchProfile>>();

        foreach (var due in dueRequests)
        {
            try
            {
                var requestTasks = tasks.Where(t => t.TestRequestId == due.TestRequestId).ToList();
                var branchKey = due.BranchId ?? Guid.Empty;
                if (!profilesByBranch.TryGetValue(branchKey, out var profiles))
                {
                    profiles = await _branchProfiles.GetManyAsync(activeUsers, due.BranchId);
                    profilesByBranch[branchKey] = profiles;
                }

                var managerIds = requestTasks
                    .SelectMany(t => t.TechnicalManagerIds)
                    .Where(activeUserIds.Contains)
                    .ToHashSet();

                var departmentIds = requestTasks
                    .Where(t => labDepartmentById.ContainsKey(t.LaboratoryId))
                    .Select(t => labDepartmentById[t.LaboratoryId])
                    .Concat(managerIds
                        .Where(profiles.ContainsKey)
                        .Select(id => profiles[id].DepartmentId)
                        .Where(id => id.HasValue)
                        .Select(id => id!.Value))
                    .ToHashSet();

                var technicianIds = profiles.Values
                    .Where(p => p.IsMember &&
                                p.DepartmentId.HasValue && departmentIds.Contains(p.DepartmentId.Value) &&
                                !string.IsNullOrWhiteSpace(p.Position) &&
                                BranchConsts.TechnicianPositions.Contains(p.Position))
                    .Select(p => p.UserId);

                var recipients = managerIds.Concat(technicianIds).Distinct().ToList();
                if (recipients.Count == 0)
                {
                    _logger.LogWarning(
                        "SpecimenDisposalReminderJob: Contract {ContractNumber} has samples due for disposal but no QLKT/TNV to notify",
                        due.ContractNumber);
                    continue;
                }

                foreach (var userId in recipients)
                {
                    await _notificationCreator.NotifySampleDisposalDueAsync(
                        userId, due.TestRequestId, due.BranchId, due.ContractNumber, due.PendingSampleCount);
                }

                _logger.LogInformation(
                    "SpecimenDisposalReminderJob: Notified {RecipientCount} users: contract {ContractNumber} has {Count} samples to dispose",
                    recipients.Count,
                    due.ContractNumber,
                    due.PendingSampleCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SpecimenDisposalReminderJob: Error notifying disposal for test request {TestRequestId}", due.TestRequestId);
            }
        }
    }
}
