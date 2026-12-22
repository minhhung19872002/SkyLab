using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.Testing;
using LabSpecimenManagement.Testing.BlindCodes;
using Microsoft.AspNetCore.Authorization;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Mẫu thử (chỉ tiêu × mẫu được tách theo Số mẫu lấy): phân công, duyệt / từ chối, chọn KQ hiển thị, lịch sử.
/// </summary>
public partial class LaboratoryTaskAppService
{
    private SampleTrialManager TrialManager => LazyServiceProvider.LazyGetRequiredService<SampleTrialManager>();
    private BlindCodeScopeProvider BlindCodes => LazyServiceProvider.LazyGetRequiredService<BlindCodeScopeProvider>();
    private SampleTrialAssigneeLookup TrialAssigneeLookup => LazyServiceProvider.LazyGetRequiredService<SampleTrialAssigneeLookup>();
    private Volo.Abp.Domain.Repositories.IRepository<LaboratoryTaskIndicatorTrial, Guid> TrialRepository =>
        LazyServiceProvider.LazyGetRequiredService<Volo.Abp.Domain.Repositories.IRepository<LaboratoryTaskIndicatorTrial, Guid>>();
    private Volo.Abp.Domain.Repositories.IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> TrialAssigneeRepository =>
        LazyServiceProvider.LazyGetRequiredService<Volo.Abp.Domain.Repositories.IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid>>();

    #region Phân công

    /// <summary>
    /// Phân công hàng loạt người thực hiện cho mẫu thử (thêm / thay / gỡ).
    /// Bỏ qua mẫu thử đã gửi KQ / đã duyệt và chỉ tiêu đã chốt; gỡ người khỏi mẫu thử đã có dữ liệu TN phải có lý do.
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskDto> AssignTrialsAsync(Guid taskId, AssignSampleTrialsDto input)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền phân công thử nghiệm viên");
        }

        var userIds = input.UserIds.Distinct().ToList();
        if (userIds.Count == 0)
        {
            throw new ValidationException("userIds", "Vui lòng chọn người thực hiện");
        }

        var ctx = await TrialManager.LoadAsync(taskId);
        var selectedIds = input.TrialIds.ToHashSet();
        var selected = ctx.Trials.Where(t => selectedIds.Contains(t.Id)).OrderBy(t => t.TrialNo).ToList();
        if (selected.Count == 0)
        {
            throw new ValidationException("trialIds", "Vui lòng chọn mẫu thử cần phân công");
        }

        var eligible = selected
            .Where(t => IsTrialAssignable(ctx.IndicatorById[t.LaboratoryTaskIndicatorId], t))
            .ToList();
        if (eligible.Count == 0)
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Các mẫu thử đã chọn đã gửi KQ / đã duyệt hoặc chỉ tiêu đã chốt, không thể phân công lại", "trialIds");
        }

        // Chỉ tiêu chưa có phương pháp thì chưa giao việc được (như luồng giao việc cũ)
        var noMethod = eligible
            .Select(t => ctx.IndicatorById[t.LaboratoryTaskIndicatorId])
            .Where(i => !i.MethodId.HasValue)
            .Distinct()
            .ToList();
        if (noMethod.Count > 0)
        {
            var names = noMethod
                .Select(i => $"{ctx.SampleIndicatorByTaskIndicatorId.GetValueOrDefault(i.Id)?.IndicatorName} ({ctx.SampleByTaskIndicatorId.GetValueOrDefault(i.Id)?.SampleCode})")
                .Distinct();
            throw new ValidationException("method", $"Vui lòng chọn phương pháp trước khi phân công: {string.Join(", ", names)}");
        }

        // Tính trước thay đổi từng mẫu thử để kiểm tra lý do rồi mới ghi
        var reason = input.Reason?.Trim();
        var plans = new List<(LaboratoryTaskIndicatorTrial Trial, List<Guid> ToAdd, List<LaboratoryTaskIndicatorTrialAssignee> ToRemove)>();
        foreach (var trial in eligible)
        {
            var current = ctx.AssigneesOf(trial.Id);
            var currentIds = current.Select(a => a.UserId).ToHashSet();
            var toAdd = input.Mode == SampleTrialAssignMode.Remove
                ? new List<Guid>()
                : userIds.Where(id => !currentIds.Contains(id)).ToList();
            var toRemove = input.Mode switch
            {
                SampleTrialAssignMode.Add => new List<LaboratoryTaskIndicatorTrialAssignee>(),
                SampleTrialAssignMode.Replace => current.Where(a => !userIds.Contains(a.UserId)).ToList(),
                _ => current.Where(a => userIds.Contains(a.UserId)).ToList()
            };

            if (toRemove.Count > 0 && trial.HasTestingData && string.IsNullOrWhiteSpace(reason))
            {
                throw new ValidationException("reason",
                    $"Mẫu thử {ctx.BuildCode(trial)} đã có dữ liệu thử nghiệm, vui lòng nhập lý do thay đổi người thực hiện");
            }

            // Mẫu thử đã có dữ liệu TN phải luôn còn người thực hiện (không để KQ "mồ côi" ở trạng thái Chưa phân công)
            if (toRemove.Count > 0 && trial.HasTestingData && current.Count - toRemove.Count + toAdd.Count == 0)
            {
                throw new Common.Exceptions.InvalidOperationException(
                    $"Mẫu thử {ctx.BuildCode(trial)} đã có kết quả, không thể gỡ người thực hiện cuối cùng. Vui lòng thêm người khác trước khi gỡ.",
                    "userIds");
            }

            if (toAdd.Count > 0 || toRemove.Count > 0)
            {
                plans.Add((trial, toAdd, toRemove));
            }
        }

        if (plans.Count == 0)
        {
            return await MapToDetailDtoAsync(task);
        }

        var events = new List<LaboratoryTaskIndicatorTrialEvent>();
        var newAssignees = new List<LaboratoryTaskIndicatorTrialAssignee>();
        var removedAssignees = new List<LaboratoryTaskIndicatorTrialAssignee>();
        var addedIndicatorsByUser = new Dictionary<Guid, HashSet<Guid>>();
        foreach (var (trial, toAdd, toRemove) in plans)
        {
            if (toRemove.Count > 0)
            {
                removedAssignees.AddRange(toRemove);
                events.Add(TrialManager.NewEvent(trial, SampleTrialEventType.Unassigned, reason, toRemove.Select(a => a.UserId)));
            }

            if (toAdd.Count > 0)
            {
                newAssignees.AddRange(toAdd.Select(userId => TrialManager.NewAssignee(trial, userId)));
                events.Add(TrialManager.NewEvent(trial, SampleTrialEventType.Assigned, reason, toAdd));
                foreach (var userId in toAdd)
                {
                    if (!addedIndicatorsByUser.TryGetValue(userId, out var set))
                    {
                        addedIndicatorsByUser[userId] = set = new HashSet<Guid>();
                    }

                    set.Add(trial.LaboratoryTaskIndicatorId);
                }
            }
        }

        await TrialManager.DeleteAssigneesAsync(ctx, removedAssignees);
        await TrialManager.InsertAssigneesAsync(ctx, newAssignees);
        await TrialManager.InsertEventsAsync(events);

        var indicators = plans.Select(p => ctx.IndicatorById[p.Trial.LaboratoryTaskIndicatorId]).Distinct().ToList();
        foreach (var indicator in indicators)
        {
            TrialManager.Recalculate(ctx, indicator);
        }

        await TrialManager.SaveAsync(Array.Empty<LaboratoryTaskIndicatorTrial>(), indicators);

        await UpdateTaskStatusAsync(task);
        await NotifyTrialAssigneesAddedAsync(task, ctx, addedIndicatorsByUser);

        return await MapToDetailDtoAsync(task);
    }

    /// <summary>Đổi người thực hiện được khi mẫu thử chưa gửi KQ (hoặc bị từ chối) và chỉ tiêu chưa chốt</summary>
    private static bool IsTrialAssignable(LaboratoryTaskIndicator indicator, LaboratoryTaskIndicatorTrial trial) =>
        SampleTrialManager.IsIndicatorOpen(indicator) &&
        trial.Status is SampleTrialStatus.Pending or SampleTrialStatus.Rejected;

    private async Task NotifyTrialAssigneesAddedAsync(
        LaboratoryTask task,
        SampleTrialContext ctx,
        Dictionary<Guid, HashSet<Guid>> indicatorIdsByUser)
    {
        if (indicatorIdsByUser.Count == 0) return;

        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        var contractNumber = testRequest.ContractNumber ?? task.ContractNumber ?? "";
        var technicalManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý kỹ thuật";

        foreach (var (userId, indicatorIds) in indicatorIdsByUser)
        {
            if (indicatorIds.Count == 1)
            {
                var taskIndicator = ctx.IndicatorById[indicatorIds.First()];
                var sampleIndicator = ctx.SampleIndicatorByTaskIndicatorId.GetValueOrDefault(taskIndicator.Id);
                var sample = ctx.SampleByTaskIndicatorId.GetValueOrDefault(taskIndicator.Id);
                var indicator = sampleIndicator != null ? await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId) : null;
                var method = taskIndicator.MethodId.HasValue ? await Snapshot.FindIncludingDeletedAsync<TestMethod>(taskIndicator.MethodId.Value) : null;

                await _notificationCreator.NotifySingleIndicatorAssignedToTechnicianAsync(
                    userId,
                    contractNumber,
                    task.Id,
                    technicalManagerName,
                    sample?.SampleName ?? "",
                    MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, indicator?.Name) ?? "",
                    MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name) ?? "",
                    task.RequestCompletionDate);
            }
            else
            {
                await _notificationCreator.NotifyMultipleIndicatorsAssignedToTechnicianAsync(
                    userId,
                    contractNumber,
                    task.Id,
                    indicatorIds.Count,
                    task.RequestCompletionDate);
            }
        }
    }

    /// <summary>
    /// Giao việc kiểu cũ (1 KTV / chỉ tiêu): thay người của mọi mẫu thử còn phân công được bằng KTV đã chọn.
    /// </summary>
    private async Task SyncLegacyAssignmentToTrialsAsync(Guid taskId, IEnumerable<LaboratoryTaskIndicator> assignedIndicators)
    {
        var ctx = await TrialManager.LoadAsync(taskId);
        var newAssignees = new List<LaboratoryTaskIndicatorTrialAssignee>();
        var removedAssignees = new List<LaboratoryTaskIndicatorTrialAssignee>();
        var events = new List<LaboratoryTaskIndicatorTrialEvent>();
        var changedIndicators = new List<LaboratoryTaskIndicator>();

        foreach (var assigned in assignedIndicators)
        {
            if (!assigned.TechnicianId.HasValue || !ctx.IndicatorById.TryGetValue(assigned.Id, out var indicator)) continue;

            var technicianId = assigned.TechnicianId.Value;
            var changed = false;
            foreach (var trial in ctx.TrialsOf(indicator.Id).Where(t => IsTrialAssignable(indicator, t)))
            {
                var current = ctx.AssigneesOf(trial.Id);
                var toRemove = current.Where(a => a.UserId != technicianId).ToList();
                if (toRemove.Count > 0)
                {
                    removedAssignees.AddRange(toRemove);
                    events.Add(TrialManager.NewEvent(trial, SampleTrialEventType.Unassigned, null, toRemove.Select(a => a.UserId)));
                    changed = true;
                }

                if (current.All(a => a.UserId != technicianId))
                {
                    newAssignees.Add(TrialManager.NewAssignee(trial, technicianId));
                    events.Add(TrialManager.NewEvent(trial, SampleTrialEventType.Assigned, null, new[] { technicianId }));
                    changed = true;
                }
            }

            if (changed)
            {
                changedIndicators.Add(indicator);
            }
        }

        if (changedIndicators.Count == 0) return;

        await TrialManager.DeleteAssigneesAsync(ctx, removedAssignees);
        await TrialManager.InsertAssigneesAsync(ctx, newAssignees);
        await TrialManager.InsertEventsAsync(events);
        foreach (var indicator in changedIndicators)
        {
            TrialManager.Recalculate(ctx, indicator);
        }

        await TrialManager.SaveAsync(Array.Empty<LaboratoryTaskIndicatorTrial>(), changedIndicators);
    }

    #endregion

    #region Duyệt / từ chối

    /// <summary>
    /// QLKT duyệt / từ chối mẫu thử. Duyệt mẫu thử QLCL trả lại = gửi lại QLCL.
    /// Chỉ tiêu được duyệt (gửi QLCL) khi mọi mẫu thử đã duyệt.
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskDto> ApproveTrialsAsync(Guid taskId, ApproveSampleTrialsDto input)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền phê duyệt kết quả");
        }

        var ctx = await TrialManager.LoadAsync(taskId);
        var selectedIds = input.TrialIds.ToHashSet();
        var trials = ctx.Trials
            .Where(t => selectedIds.Contains(t.Id))
            .Where(t => IsTrialActionable(ctx, t, input.Approve))
            .ToList();

        await ProcessTrialApprovalAsync(task, ctx, trials, input.Approve, input.Comment, input.StandardIds);
        return await MapToDetailDtoAsync(task);
    }

    private static bool IsTrialActionable(SampleTrialContext ctx, LaboratoryTaskIndicatorTrial trial, bool approve)
    {
        var indicator = ctx.IndicatorById[trial.LaboratoryTaskIndicatorId];
        return approve
            ? SampleTrialManager.IsApprovable(indicator, trial)
            : SampleTrialManager.IsRejectable(indicator, trial);
    }

    /// <summary>
    /// Duyệt / từ chối danh sách mẫu thử (đã lọc hợp lệ), tính lại chỉ tiêu và chạy các bước sau duyệt như luồng cũ:
    /// chỉ tiêu vừa duyệt xong → gửi QLCL, duyệt chỉ tiêu cha, cập nhật phiếu, báo QLCL; từ chối → báo người thực hiện.
    /// </summary>
    private async Task<List<LaboratoryTaskIndicator>> ProcessTrialApprovalAsync(
        LaboratoryTask task,
        SampleTrialContext ctx,
        List<LaboratoryTaskIndicatorTrial> trials,
        bool approve,
        string? comment,
        Dictionary<Guid, Guid?>? standardIds)
    {
        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (!approve && comment == null)
        {
            throw new ValidationException("reason", "Vui lòng nhập lý do từ chối");
        }

        if (trials.Count == 0)
        {
            throw new Common.Exceptions.InvalidOperationException(
                approve
                    ? "Không có mẫu thử nào đã gửi kết quả để duyệt"
                    : "Không có mẫu thử nào có thể từ chối",
                "trialIds");
        }

        if (approve)
        {
            var qualityManagerIds = await GetQualityManagerIdsAsync(task);
            if (!qualityManagerIds.Any())
            {
                throw new Common.Exceptions.InvalidOperationException(
                    "Không thể duyệt kết quả vì không có Quản lý chất lượng nào trong hệ thống. Vui lòng liên hệ quản trị viên để thêm người dùng có vai trò Quản lý chất lượng.", "qualityManager");
            }
        }

        var indicators = trials
            .Select(t => ctx.IndicatorById[t.LaboratoryTaskIndicatorId])
            .Distinct()
            .ToList();

        if (standardIds != null)
        {
            foreach (var indicator in indicators)
            {
                if (!standardIds.TryGetValue(indicator.Id, out var standardId)) continue;
                if (indicator.StandardId == standardId) continue;
                indicator.StandardId = standardId;
                await RefreshStandardSnapshotAsync(indicator);
            }
        }

        var now = Clock.Now;
        var events = new List<LaboratoryTaskIndicatorTrialEvent>();
        foreach (var trial in trials)
        {
            if (approve)
            {
                trial.Status = SampleTrialStatus.Approved;
                trial.ApprovalDate = now;
                trial.ApprovedById = CurrentUser.Id;
                trial.RejectionReason = null;
                trial.RejectedById = null;
                trial.RejectedDate = null;
                trial.IsRejectedByQuality = false;
                events.Add(TrialManager.NewEvent(trial, SampleTrialEventType.Approved, comment));
            }
            else
            {
                // Về TNV sửa và gửi lại: giữ KQ / ngày TN
                trial.Status = SampleTrialStatus.Rejected;
                trial.RejectionReason = comment;
                trial.RejectedById = CurrentUser.Id;
                trial.RejectedDate = now;
                trial.ApprovalDate = null;
                trial.ApprovedById = null;
                trial.IsRejectedByQuality = false;
                events.Add(TrialManager.NewEvent(trial, SampleTrialEventType.Rejected, comment));
            }
        }

        var newlyApproved = new List<LaboratoryTaskIndicator>();
        foreach (var indicator in indicators)
        {
            var before = TrialManager.Recalculate(ctx, indicator);
            if (indicator.ApprovalStatus == IndicatorApprovalStatus.Approved && before != IndicatorApprovalStatus.Approved)
            {
                // Duyệt xong mọi mẫu thử → tự gửi QLCL như luồng cũ
                indicator.IsSentToQuality = true;
                newlyApproved.Add(indicator);
            }
        }

        await TrialManager.SaveAsync(trials, indicators);
        await TrialManager.InsertEventsAsync(events);

        if (!approve)
        {
            // Giữ lịch sử từ chối theo chỉ tiêu cho các màn hình / báo cáo cũ
            var histories = indicators
                .Select(i => new IndicatorRejectionHistory(GuidGenerator.Create(), i.Id, comment!, CurrentUser.Id!.Value, now))
                .ToList();
            await _rejectionHistoryRepository.InsertManyAsync(histories, autoSave: true);
        }

        if (newlyApproved.Count > 0)
        {
            var toQuality = new List<LaboratoryTaskIndicator>(newlyApproved);
            foreach (var indicator in newlyApproved)
            {
                var parent = await AutoApproveParentIndicatorIfNeededAsync(indicator, task);
                if (parent != null && toQuality.All(x => x.Id != parent.Id))
                {
                    toQuality.Add(parent);
                }
            }

            await CreateQualityManagementTaskAsync(task, toQuality);
            await UpdateTaskStatusAsync(task);
            await TryUpdateTestRequestToPendingApprovalAsync(task.TestRequestId);
        }
        else
        {
            await UpdateTaskStatusAsync(task);
            await UpdateTestRequestStatusAsync(task.TestRequestId);
        }

        if (!approve)
        {
            await NotifyTrialAssigneesOnRejectAsync(task, ctx, trials);
        }

        return indicators;
    }

    /// <summary>Báo người thực hiện (và người gửi KQ) của mẫu thử bị QLKT từ chối, gom theo người</summary>
    private async Task NotifyTrialAssigneesOnRejectAsync(
        LaboratoryTask task,
        SampleTrialContext ctx,
        List<LaboratoryTaskIndicatorTrial> rejectedTrials)
    {
        var indicatorIdsByUser = new Dictionary<Guid, HashSet<Guid>>();
        foreach (var trial in rejectedTrials)
        {
            var userIds = ctx.AssigneesOf(trial.Id).Select(a => a.UserId).ToList();
            if (trial.SubmittedById.HasValue) userIds.Add(trial.SubmittedById.Value);
            foreach (var userId in userIds.Distinct())
            {
                if (!indicatorIdsByUser.TryGetValue(userId, out var set))
                {
                    indicatorIdsByUser[userId] = set = new HashSet<Guid>();
                }

                set.Add(trial.LaboratoryTaskIndicatorId);
            }
        }

        if (indicatorIdsByUser.Count == 0) return;

        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        var contractNumber = testRequest.ContractNumber ?? task.ContractNumber ?? "";
        var technicalManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý kỹ thuật";

        foreach (var (userId, indicatorIds) in indicatorIdsByUser)
        {
            if (indicatorIds.Count == 1)
            {
                var taskIndicator = ctx.IndicatorById[indicatorIds.First()];
                var sampleIndicator = ctx.SampleIndicatorByTaskIndicatorId.GetValueOrDefault(taskIndicator.Id);
                var sample = ctx.SampleByTaskIndicatorId.GetValueOrDefault(taskIndicator.Id);
                var indicator = sampleIndicator != null ? await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId) : null;
                var method = taskIndicator.MethodId.HasValue ? await Snapshot.FindIncludingDeletedAsync<TestMethod>(taskIndicator.MethodId.Value) : null;

                await _notificationCreator.NotifySingleResultRejectedByTechnicalManagerAsync(
                    userId,
                    contractNumber,
                    task.Id,
                    technicalManagerName,
                    sample?.SampleName ?? "",
                    MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, indicator?.Name) ?? "",
                    MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name) ?? "");
            }
            else
            {
                await _notificationCreator.NotifyMultipleResultsRejectedByTechnicalManagerAsync(
                    userId,
                    contractNumber,
                    task.Id,
                    technicalManagerName);
            }
        }
    }

    #endregion

    #region Chọn KQ hiển thị + lịch sử

    /// <summary>
    /// QLKT chọn KQ hiển thị của chỉ tiêu: 1 mẫu thử cụ thể, hoặc null = MAX. Không đổi khi chỉ tiêu đã duyệt.
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> SelectResultTrialAsync(Guid indicatorId, SelectResultTrialDto input)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền chọn kết quả");
        }

        var ctx = await TrialManager.LoadAsync(task.Id);
        var indicator = ctx.IndicatorById[indicatorId];
        if (!SampleTrialManager.IsIndicatorOpen(indicator))
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ tiêu đã duyệt / đã chốt, không thể đổi kết quả", "indicator");
        }

        var trials = ctx.TrialsOf(indicatorId);
        if (input.TrialId.HasValue && trials.All(t => t.Id != input.TrialId.Value))
        {
            throw new ValidationException("trialId", "Mẫu thử không thuộc chỉ tiêu này");
        }

        if (input.TrialId.HasValue && trials.Any(t => string.IsNullOrWhiteSpace(t.Result)))
        {
            throw new Common.Exceptions.InvalidOperationException("Còn mẫu thử chưa có kết quả, chưa thể chọn kết quả hiển thị", "trialId");
        }

        indicator.SelectedResultTrialId = input.TrialId;
        TrialManager.Recalculate(ctx, indicator);
        await TrialManager.SaveAsync(Array.Empty<LaboratoryTaskIndicatorTrial>(), new[] { indicator });

        return await MapToIndicatorDtoAsync(indicator);
    }

    /// <summary>Popup lịch sử thử nghiệm của 1 chỉ tiêu × mẫu</summary>
    [Authorize]
    public async Task<SampleTrialHistoryDto> GetTrialHistoryAsync(Guid indicatorId)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var ctx = await TrialManager.LoadAsync(taskIndicator.LaboratoryTaskId);
        var sampleIndicator = ctx.SampleIndicatorByTaskIndicatorId.GetValueOrDefault(indicatorId);
        var sample = ctx.SampleByTaskIndicatorId.GetValueOrDefault(indicatorId);
        var indicator = sampleIndicator != null ? await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId) : null;

        var result = new SampleTrialHistoryDto
        {
            LaboratoryTaskIndicatorId = indicatorId,
            IndicatorName = MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, indicator?.Name),
            SampleCode = sample?.SampleCode,
            SampleName = sample?.SampleName,
            Trials = await TrialManager.BuildHistoryAsync(ctx, indicatorId)
        };

        // Popup dùng chung với màn Quản lý thử nghiệm → TNV chỉ thấy mã che (thử nghiệm mù).
        // Người vào được QLCV (admin / QLKT / hỗ trợ) vốn thấy mã thật nên không đổi gì.
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);
        var blindCodes = await BlindCodes.GetAsync();
        if (!blindCodes.CanSeeRealCodes(task.Id, task.LaboratoryId))
        {
            result.SampleCode = blindCodes.Sample(task.Id, task.LaboratoryId, sample?.SampleCode);
            foreach (var trial in result.Trials)
            {
                trial.Code = blindCodes.Trial(task.Id, task.LaboratoryId, sample?.SampleCode, trial.TrialNo);
            }
        }

        return result;
    }

    #endregion
}
