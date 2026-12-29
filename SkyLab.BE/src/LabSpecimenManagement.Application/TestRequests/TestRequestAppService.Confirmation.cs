using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Partial class for BPGN Customer Confirmation workflow (per-indicator)
/// </summary>
public partial class TestRequestAppService
{
    #region Workflow Redesign - BPGN Confirmation (Per-Indicator)

    /// <summary>
    /// Lấy danh sách chỉ tiêu chờ KH xác nhận
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.TestRequests.Default)]
    public async Task<List<IndicatorPendingConfirmationDto>> GetIndicatorsPendingConfirmationAsync(Guid id)
    {
        var testRequest = await Repository.GetAsync(id);

        if (!CanConfirmCustomerIndicators(testRequest))
        {
            return new List<IndicatorPendingConfirmationDto>();
        }

        var result = new List<IndicatorPendingConfirmationDto>();

        // Get all LaboratoryTasks of this TestRequest
        var tasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == id);

        foreach (var task in tasks)
        {
            var taskIndicators = await GetIndicatorsAwaitingCustomerConfirmationAsync(task.Id);

            // Chỉ tiêu phụ chỉ để chia nhỏ kết quả → KH chỉ xác nhận ở chỉ tiêu cha, con đi theo cha
            var subsByParent = await GroupFollowingSubIndicatorsAsync(taskIndicators);
            var followingSubIds = subsByParent.Values.SelectMany(x => x).Select(x => x.TaskIndicator.Id).ToHashSet();

            foreach (var indicator in taskIndicators.Where(ti => !followingSubIds.Contains(ti.Id)))
            {
                var dto = await MapToIndicatorPendingConfirmationDtoAsync(indicator, task);
                dto.SubIndicatorNames = subsByParent.TryGetValue(indicator.Id, out var subs)
                    ? subs.Select(x => x.Name).ToList()
                    : new List<string>();
                result.Add(dto);
            }
        }

        return result;
    }

    /// <summary>
    /// BPGN xác nhận từng chỉ tiêu (KH xác nhận đồng ý/không đồng ý)
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.TestRequests.Edit)]
    public async Task<IndicatorPendingConfirmationDto> ConfirmIndicatorAsync(
        Guid id,
        Guid indicatorId,
        ConfirmIndicatorDto input)
    {
        var testRequest = await Repository.GetAsync(id);

        EnsureCanConfirmCustomerIndicators(testRequest);

        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);

        // Validate: Task must belong to this TestRequest
        if (task.TestRequestId != id)
        {
            throw new ValidationException("indicatorId", "Chỉ tiêu không thuộc phiếu yêu cầu này");
        }

        if (!LaboratoryTaskStatusRefresher.IsAwaitingCustomerConfirmation(taskIndicator))
        {
            throw new ValidationException("indicatorId", "Chỉ tiêu không còn chờ KH xác nhận");
        }

        // Gom chỉ tiêu phụ TRƯỚC khi xử lý cha (xử lý xong cha đổi trạng thái, không ghép được nữa)
        var subsByParent = await GroupFollowingSubIndicatorsAsync(
            await GetIndicatorsAwaitingCustomerConfirmationAsync(task.Id));

        await ConfirmIndicatorWithSubsAsync(taskIndicator, input.Confirmed, subsByParent);

        // Update task and TR status after confirmation
        await UpdateTaskAndTestRequestStatusAfterConfirmationAsync(task, testRequest);

        return await MapToIndicatorPendingConfirmationDtoAsync(taskIndicator, task);
    }

    /// <summary>
    /// BPGN xác nhận nhiều chỉ tiêu cùng lúc (KH xác nhận đồng ý/không đồng ý)
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.TestRequests.Edit)]
    public async Task<List<IndicatorPendingConfirmationDto>> BulkConfirmIndicatorsAsync(
        Guid id,
        BulkConfirmIndicatorsDto input)
    {
        var testRequest = await Repository.GetAsync(id);

        EnsureCanConfirmCustomerIndicators(testRequest);

        if (!input.IndicatorIds.Any())
        {
            throw new ValidationException("indicatorIds", "Vui lòng chọn ít nhất một chỉ tiêu");
        }

        var results = new List<IndicatorPendingConfirmationDto>();
        var affectedTasks = new HashSet<Guid>();
        var processedIds = new HashSet<Guid>();
        // Gom chỉ tiêu phụ theo task, tính 1 lần trước khi xử lý chỉ tiêu nào của task đó
        var subsByParentPerTask = new Dictionary<Guid, Dictionary<Guid, List<FollowingSubIndicator>>>();

        foreach (var indicatorId in input.IndicatorIds.Distinct())
        {
            if (processedIds.Contains(indicatorId)) continue; // Đã xử lý theo chỉ tiêu cha

            var taskIndicator = await _laboratoryTaskIndicatorRepository.FindAsync(indicatorId);
            if (taskIndicator == null) continue;

            if (!LaboratoryTaskStatusRefresher.IsAwaitingCustomerConfirmation(taskIndicator)) continue;

            var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);
            if (task.TestRequestId != id) continue;

            if (!subsByParentPerTask.TryGetValue(task.Id, out var subsByParent))
            {
                subsByParent = await GroupFollowingSubIndicatorsAsync(
                    await GetIndicatorsAwaitingCustomerConfirmationAsync(task.Id));
                subsByParentPerTask[task.Id] = subsByParent;
            }

            var handledIds = await ConfirmIndicatorWithSubsAsync(taskIndicator, input.Confirmed, subsByParent);
            processedIds.UnionWith(handledIds);

            affectedTasks.Add(task.Id);
            results.Add(await MapToIndicatorPendingConfirmationDtoAsync(taskIndicator, task));
        }

        // Update all affected tasks and TR status
        foreach (var taskId in affectedTasks)
        {
            var task = await _laboratoryTaskRepository.GetAsync(taskId);
            await UpdateTaskStatusAfterConfirmationAsync(task, testRequest);
        }

        // Update TestRequest status
        await UpdateTestRequestStatusAfterConfirmationAsync(testRequest);

        return results;
    }

    #endregion

    #region Private Confirmation Helper Methods

    /// <summary>
    /// KH xác nhận được ở mọi trạng thái phiếu còn đang xử lý (không chỉ "Chờ KH xác nhận"):
    /// sau khi đã gửi mẫu, QLKT vẫn có thể từ chối TN / đổi PP / YC bổ sung → phiếu giữ "Đã gửi mẫu"/"Đang TN"
    /// nhưng công việc chờ KH phản hồi. Danh sách chỉ trả chỉ tiêu đang chờ nên không mở rộng gì thêm.
    /// </summary>
    private static bool CanConfirmCustomerIndicators(TestRequest testRequest) =>
        testRequest.Status != TestRequestStatus.Cancelled &&
        testRequest.Status != TestRequestStatus.Completed;

    private static void EnsureCanConfirmCustomerIndicators(TestRequest testRequest)
    {
        if (!CanConfirmCustomerIndicators(testRequest))
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Phiếu đã hủy hoặc đã hoàn thành, không thể xác nhận chỉ tiêu", "testRequest");
        }
    }

    /// <summary>Chỉ tiêu phụ đi theo chỉ tiêu cha khi KH xác nhận</summary>
    private sealed record FollowingSubIndicator(LaboratoryTaskIndicator TaskIndicator, string Name);

    /// <summary>
    /// Chỉ tiêu của task đang chờ KH xác nhận (đổi PP / từ chối TN / YC bổ sung) và chưa được xác nhận
    /// </summary>
    private async Task<List<LaboratoryTaskIndicator>> GetIndicatorsAwaitingCustomerConfirmationAsync(Guid taskId)
    {
        return await _laboratoryTaskIndicatorRepository.GetListAsync(
            ti => ti.LaboratoryTaskId == taskId &&
                  !ti.CustomerConfirmationDate.HasValue &&
                  (ti.ApprovalStatus == IndicatorApprovalStatus.MethodChangeRequested ||
                   ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected ||
                   ti.ApprovalStatus == IndicatorApprovalStatus.SupplementaryRequested));
    }

    /// <summary>
    /// Gom chỉ tiêu phụ theo chỉ tiêu cha (key = Id dòng công việc của cha).
    /// Con chỉ đi theo cha khi cha cũng đang chờ KH xác nhận, cùng mẫu, cùng trạng thái;
    /// con "mồ côi" (cha không còn chờ xác nhận) không nằm trong kết quả → vẫn hiện riêng để xử lý.
    /// </summary>
    private async Task<Dictionary<Guid, List<FollowingSubIndicator>>> GroupFollowingSubIndicatorsAsync(
        List<LaboratoryTaskIndicator> awaitingIndicators)
    {
        var result = new Dictionary<Guid, List<FollowingSubIndicator>>();
        if (awaitingIndicators.Count < 2)
        {
            return result;
        }

        var sampleIndicatorIds = awaitingIndicators.Select(ti => ti.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicators = (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id)))
            .ToDictionary(si => si.Id);
        var masterIndicators = await Snapshot.GetDictionaryIncludingDeletedAsync<MasterData.Indicator>(
            sampleIndicators.Values.Select(si => si.IndicatorId));

        foreach (var sub in awaitingIndicators)
        {
            if (!sampleIndicators.TryGetValue(sub.TestRequestSampleIndicatorId, out var subSi)) continue;
            if (!masterIndicators.TryGetValue(subSi.IndicatorId, out var subMaster)) continue;
            if (subMaster.ParentIndicatorId == null) continue;

            var candidates = awaitingIndicators.Where(p =>
                p.Id != sub.Id &&
                p.ApprovalStatus == sub.ApprovalStatus &&
                sampleIndicators.TryGetValue(p.TestRequestSampleIndicatorId, out var parentSi) &&
                parentSi.TestRequestSampleId == subSi.TestRequestSampleId &&
                parentSi.IndicatorId == subMaster.ParentIndicatorId).ToList();
            if (candidates.Count == 0) continue;

            // 1 dòng cha → như cũ. Nhiều dòng cha cùng chỉ tiêu (khác PP / nền mẫu) → ưu tiên cùng PP, rồi cùng nền mẫu;
            // không khớp thì lấy dòng đầu như cũ
            var parent = candidates[0];
            if (candidates.Count > 1)
            {
                var sameMethod = candidates.Where(p => p.MethodId == sub.MethodId).ToList();
                var pool = sameMethod.Count > 0 ? sameMethod : candidates;
                parent = pool.FirstOrDefault(p =>
                             sampleIndicators[p.TestRequestSampleIndicatorId].SpecimenTypeId == subSi.SpecimenTypeId)
                         ?? pool[0];
            }

            if (!result.TryGetValue(parent.Id, out var subs))
            {
                subs = new List<FollowingSubIndicator>();
                result[parent.Id] = subs;
            }
            subs.Add(new FollowingSubIndicator(
                sub,
                MasterData.Snapshots.MasterDataSnapshotService.Pick(subSi.IndicatorName, subMaster.Name) ?? ""));
        }

        return result;
    }

    /// <summary>
    /// Xác nhận 1 chỉ tiêu; nếu là chỉ tiêu cha thì áp dụng cùng kết quả cho các chỉ tiêu phụ đi theo.
    /// Trả về Id các dòng đã xử lý (cha + con).
    /// </summary>
    private async Task<List<Guid>> ConfirmIndicatorWithSubsAsync(
        LaboratoryTaskIndicator taskIndicator,
        bool confirmed,
        Dictionary<Guid, List<FollowingSubIndicator>> subsByParent)
    {
        var handledIds = new List<Guid> { taskIndicator.Id };

        await ProcessIndicatorConfirmationAsync(taskIndicator, confirmed);
        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);

        if (subsByParent.TryGetValue(taskIndicator.Id, out var subs))
        {
            foreach (var sub in subs)
            {
                await ProcessIndicatorConfirmationAsync(sub.TaskIndicator, confirmed);
                await _laboratoryTaskIndicatorRepository.UpdateAsync(sub.TaskIndicator);
                handledIds.Add(sub.TaskIndicator.Id);
            }
        }

        return handledIds;
    }

    /// <summary>
    /// Xử lý xác nhận cho từng chỉ tiêu dựa trên trạng thái hiện tại
    /// </summary>
    private async Task ProcessIndicatorConfirmationAsync(LaboratoryTaskIndicator indicator, bool confirmed)
    {
        indicator.CustomerConfirmationDate = Clock.Now;
        indicator.CustomerConfirmedById = CurrentUser.Id;
        indicator.CustomerConfirmedByName = CurrentUser.Name ?? CurrentUser.UserName;

        switch (indicator.ApprovalStatus)
        {
            case IndicatorApprovalStatus.MethodChangeRequested:
                if (confirmed)
                {
                    // KH đồng ý đổi PP → cập nhật PP mới và chuyển sang MethodChanged
                    var latestHistory = await GetLatestMethodChangeHistoryAsync(indicator.Id);
                    if (latestHistory != null)
                    {
                        // Cập nhật PP mới cho indicator (+ snapshot tên PP mới)
                        indicator.MethodId = latestHistory.NewMethodId;
                        indicator.MethodCode = null;
                        indicator.MethodName = null;
                        indicator.MethodFormattedName = null;
                        await Snapshot.SnapshotAsync(indicator);

                        // Cập nhật history
                        latestHistory.Approve(CurrentUser.Id!.Value, CurrentUser.Name ?? CurrentUser.UserName ?? "");
                        await _methodChangeHistoryRepository.UpdateAsync(latestHistory);
                    }
                    indicator.ApprovalStatus = IndicatorApprovalStatus.MethodChanged;
                }
                else
                {
                    // KH không đồng ý đổi PP → CustomerCancelled (hủy chỉ tiêu)
                    var latestHistory = await GetLatestMethodChangeHistoryAsync(indicator.Id);
                    if (latestHistory != null)
                    {
                        latestHistory.Reject(CurrentUser.Id!.Value, CurrentUser.Name ?? CurrentUser.UserName ?? "");
                        await _methodChangeHistoryRepository.UpdateAsync(latestHistory);
                    }
                    indicator.ApprovalStatus = IndicatorApprovalStatus.CustomerCancelled;
                }
                break;

            case IndicatorApprovalStatus.TestingRejected:
                if (confirmed)
                {
                    // KH đồng ý từ chối TN → giữ nguyên TestingRejected
                    // (không thay đổi status, chỉ ghi nhận ngày xác nhận)
                }
                else
                {
                    // KH không đồng ý từ chối (vẫn muốn TN) → quay về Pending để QLKT đánh giá lại
                    // Clear rejection info
                    indicator.TestingRejectionReason = null;
                    indicator.TestingRejectionDate = null;
                    indicator.TestingRejectedById = null;
                    indicator.TestingRejectedByName = null;
                    indicator.ApprovalStatus = IndicatorApprovalStatus.Pending;
                }
                break;

            case IndicatorApprovalStatus.SupplementaryRequested:
                if (confirmed)
                {
                    // KH đồng ý cung cấp bổ sung → quay về Pending để tiếp tục TN
                    // (Giống như đổi PP được đồng ý - chỉ tiêu quay về trạng thái chờ TN)
                    // Clear supplementary request info
                    indicator.SupplementaryRequestReason = null;
                    indicator.SupplementaryRequestDate = null;
                    indicator.SupplementaryRequestedById = null;
                    indicator.SupplementaryRequestedByName = null;
                    indicator.ApprovalStatus = IndicatorApprovalStatus.Pending;
                }
                else
                {
                    // KH từ chối cung cấp bổ sung → hủy chỉ tiêu
                    indicator.ApprovalStatus = IndicatorApprovalStatus.CustomerCancelled;
                }
                break;
        }
    }

    /// <summary>
    /// Lấy lịch sử đổi PP mới nhất của chỉ tiêu (chưa được xác nhận)
    /// </summary>
    private async Task<MethodChangeHistory?> GetLatestMethodChangeHistoryAsync(Guid indicatorId)
    {
        var histories = await _methodChangeHistoryRepository.GetListAsync(
            h => h.IndicatorId == indicatorId && h.IsApproved == null);
        return histories.OrderByDescending(h => h.RequestedDate).FirstOrDefault();
    }

    /// <summary>
    /// Cập nhật trạng thái Task và TestRequest sau khi xác nhận
    /// </summary>
    private async Task UpdateTaskAndTestRequestStatusAfterConfirmationAsync(
        LaboratoryTask task,
        TestRequest testRequest)
    {
        await UpdateTaskStatusAfterConfirmationAsync(task, testRequest);
        await UpdateTestRequestStatusAfterConfirmationAsync(testRequest);
    }

    /// <summary>
    /// Cập nhật trạng thái Task sau khi xác nhận
    /// </summary>
    private async Task UpdateTaskStatusAfterConfirmationAsync(LaboratoryTask task, TestRequest testRequest)
    {
        // Phiếu đã qua bước duyệt yêu cầu (đã gửi mẫu / đang TN...): chỉ tiêu khác có thể đã phân công / đang TN
        // → tính theo logic chung của Quản lý công việc thay vì chỉ các trạng thái "chấp nhận"
        if (testRequest.Status != TestRequestStatus.WaitingCustomerConfirm)
        {
            var refreshed = await TaskStatusRefresher.CalculateAsync(task);
            if (refreshed != task.Status)
            {
                task.Status = refreshed;
                await _laboratoryTaskRepository.UpdateAsync(task);
            }
            return;
        }

        var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            ti => ti.LaboratoryTaskId == task.Id);

        // Loại bỏ các chỉ tiêu đã bị KH hủy
        var activeIndicators = taskIndicators
            .Where(ti => ti.ApprovalStatus != IndicatorApprovalStatus.CustomerCancelled)
            .ToList();

        // Kiểm tra còn chỉ tiêu chờ xác nhận không
        var hasPendingConfirmation = activeIndicators.Any(ti =>
            ti.ApprovalStatus == IndicatorApprovalStatus.MethodChangeRequested ||
            ti.ApprovalStatus == IndicatorApprovalStatus.SupplementaryRequested ||
            (ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected && !ti.CustomerConfirmationDate.HasValue));

        if (hasPendingConfirmation)
        {
            // Còn chỉ tiêu chờ xác nhận - giữ nguyên WaitingCustomerResponse
            return;
        }

        // Kiểm tra có chỉ tiêu quay về Pending hoặc AcceptedForTesting (từ SupplementaryRequested) không
        var hasPending = activeIndicators.Any(ti => ti.ApprovalStatus == IndicatorApprovalStatus.Pending);
        var hasAcceptedForTestingNeedReassign = activeIndicators.Any(ti =>
            ti.ApprovalStatus == IndicatorApprovalStatus.AcceptedForTesting &&
            ti.CustomerConfirmationDate.HasValue); // Đã được KH xác nhận bổ sung

        if (hasPending || hasAcceptedForTestingNeedReassign)
        {
            // Có chỉ tiêu quay về Pending hoặc AcceptedForTesting (sau khi KH đồng ý bổ sung)
            // → Task quay về UnderEvaluation để QLKT phân công lại
            task.Status = LaboratoryTaskStatus.UnderEvaluation;
            await _laboratoryTaskRepository.UpdateAsync(task);
            return;
        }

        // Tính toán trạng thái cuối cùng
        // Bao gồm cả Approved vì có thể một số chỉ tiêu đã hoàn thành trước đó
        var hasAccepted = activeIndicators.Any(ti =>
            ti.ApprovalStatus == IndicatorApprovalStatus.AcceptedForTesting ||
            ti.ApprovalStatus == IndicatorApprovalStatus.MethodChanged ||
            ti.ApprovalStatus == IndicatorApprovalStatus.Approved);
        var hasRejected = activeIndicators.Any(ti =>
            ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected);
        var allRejected = activeIndicators.All(ti =>
            ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected);

        if (allRejected || !activeIndicators.Any())
        {
            task.Status = LaboratoryTaskStatus.TestingRejected;
        }
        else if (hasAccepted && hasRejected)
        {
            task.Status = LaboratoryTaskStatus.PartialAccepted;
        }
        else if (hasAccepted)
        {
            task.Status = LaboratoryTaskStatus.FullyAccepted;
        }

        await _laboratoryTaskRepository.UpdateAsync(task);
    }

    /// <summary>
    /// Cập nhật trạng thái TestRequest sau khi xác nhận
    /// </summary>
    private async Task UpdateTestRequestStatusAfterConfirmationAsync(TestRequest testRequest)
    {
        // Trừ tiền luôn chạy, kể cả khi phiếu còn phòng chờ đánh giá / chờ KH phản hồi (return sớm bên dưới)
        await RecalculateTotalCostAfterConfirmationAsync(testRequest);
        await UpdateTestRequestStatusFromTasksAsync(testRequest);
    }

    /// <summary>
    /// Phiếu "Chờ KH xác nhận" → tính lại trạng thái phiếu theo các phòng (còn chờ KH / đánh giá lại / đã duyệt / hủy).
    /// Phiếu ở trạng thái khác (đã gửi mẫu, đang TN...) giữ nguyên, không kéo lùi về bước duyệt yêu cầu.
    /// </summary>
    private async Task UpdateTestRequestStatusFromTasksAsync(TestRequest testRequest)
    {
        if (testRequest.Status != TestRequestStatus.WaitingCustomerConfirm)
        {
            return;
        }

        // Lấy tất cả tasks của TestRequest này
        var tasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == testRequest.Id);

        // Kiểm tra có task nào còn chờ xác nhận không
        var hasWaitingCustomerResponse = tasks.Any(t => t.Status == LaboratoryTaskStatus.WaitingCustomerResponse);
        if (hasWaitingCustomerResponse)
        {
            // Còn task chờ xác nhận - giữ nguyên WaitingCustomerConfirm
            return;
        }

        // Kiểm tra có task nào quay về UnderEvaluation không
        var hasUnderEvaluation = tasks.Any(t => t.Status == LaboratoryTaskStatus.UnderEvaluation);
        if (hasUnderEvaluation)
        {
            // Có task quay về UnderEvaluation → TR quay về UnderReview
            testRequest.Status = TestRequestStatus.UnderReview;
            await Repository.UpdateAsync(testRequest);
            return;
        }

        // Tính toán trạng thái cuối cùng
        var allTasksRejected = tasks.All(t => t.Status == LaboratoryTaskStatus.TestingRejected);
        var allTasksProcessed = tasks.All(t =>
            t.Status == LaboratoryTaskStatus.FullyAccepted ||
            t.Status == LaboratoryTaskStatus.PartialAccepted ||
            t.Status == LaboratoryTaskStatus.TestingRejected);

        if (allTasksRejected)
        {
            testRequest.Status = TestRequestStatus.Cancelled;
        }
        else if (allTasksProcessed)
        {
            testRequest.Status = TestRequestStatus.RequestApproved;
            testRequest.RequestApprovedDate = DateTime.Now;
        }

        await Repository.UpdateAsync(testRequest);
    }

    /// <summary>
    /// Tính lại TotalCost sau khi KH xác nhận (không tính mẫu nhiệm vụ), lưu lịch sử nếu tiền đổi
    /// </summary>
    private async Task RecalculateTotalCostAfterConfirmationAsync(TestRequest testRequest)
    {
        if (testRequest.SampleTypeTask)
        {
            return;
        }

        var oldTotalCost = testRequest.TotalCost;
        var newTotalCost = await RecalculateTotalCostExcludingCancelledAsync(testRequest.Id)
            + testRequest.OtherServiceCost; // dịch vụ khác không bị trừ khi hủy chỉ tiêu

        if (oldTotalCost == newTotalCost)
        {
            return;
        }

        await SaveCostChangeHistoryAsync(
            testRequest.Id,
            CostChangeType.IndicatorCancelled,
            oldTotalCost,
            newTotalCost,
            reason: "Trừ tiền chỉ tiêu KH hủy / từ chối thử nghiệm đã được KH xác nhận");

        testRequest.TotalCost = newTotalCost;
        await Repository.UpdateAsync(testRequest);
    }

    /// <summary>
    /// Tính lại TotalCost, loại trừ các chỉ tiêu không tính tiền (xem LaboratoryTaskIndicator.IsExcludedFromCost)
    /// </summary>
    private async Task<decimal> RecalculateTotalCostExcludingCancelledAsync(Guid testRequestId)
    {
        decimal totalCost = 0;

        // Lấy tất cả samples không bị hủy
        var samples = await _sampleRepository.GetListAsync(s =>
            s.TestRequestId == testRequestId && !s.IsCustomerCancelled);

        // Lấy tất cả sample IDs
        var sampleIds = samples.Select(s => s.Id).ToList();

        // Lấy tất cả sample indicators một lần
        var allSampleIndicators = await _sampleIndicatorRepository.GetListAsync(si =>
            sampleIds.Contains(si.TestRequestSampleId));

        // Lấy tất cả sample indicator IDs
        var sampleIndicatorIds = allSampleIndicators.Select(si => si.Id).ToList();

        // Lấy tất cả lab task indicators một lần (tối ưu query)
        var allLabTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(lti =>
            sampleIndicatorIds.Contains(lti.TestRequestSampleIndicatorId));

        foreach (var sample in samples)
        {
            decimal sampleCost = 0;

            // Lấy sample indicators của sample này
            var sampleIndicators = allSampleIndicators.Where(si => si.TestRequestSampleId == sample.Id);

            foreach (var sampleIndicator in sampleIndicators)
            {
                var labTaskIndicator = allLabTaskIndicators.FirstOrDefault(lti =>
                    lti.TestRequestSampleIndicatorId == sampleIndicator.Id);

                // Không tính tiền chỉ tiêu KH hủy / từ chối TN đã được KH xác nhận
                if (labTaskIndicator == null || !labTaskIndicator.IsExcludedFromCost())
                {
                    sampleCost += sampleIndicator.UnitPrice;
                }
            }

            // Cập nhật sample cost nếu thay đổi
            if (sample.TotalIndicatorCost != sampleCost)
            {
                sample.TotalIndicatorCost = sampleCost;
                await _sampleRepository.UpdateAsync(sample);
            }

            totalCost += sampleCost;
        }

        return totalCost;
    }

    /// <summary>
    /// Lưu lịch sử thay đổi tiền
    /// </summary>
    private async Task SaveCostChangeHistoryAsync(
        Guid testRequestId,
        CostChangeType changeType,
        decimal oldTotalCost,
        decimal newTotalCost,
        Guid? affectedIndicatorId = null,
        string? affectedIndicatorName = null,
        decimal? indicatorUnitPrice = null,
        string? reason = null)
    {
        var history = new CostChangeHistory(
            GuidGenerator.Create(),
            testRequestId,
            changeType,
            oldTotalCost,
            newTotalCost,
            affectedIndicatorId,
            affectedIndicatorName,
            indicatorUnitPrice,
            reason);

        await _costChangeHistoryRepository.InsertAsync(history);
    }

    /// <summary>
    /// Map indicator to pending confirmation DTO
    /// </summary>
    private async Task<IndicatorPendingConfirmationDto> MapToIndicatorPendingConfirmationDtoAsync(
        LaboratoryTaskIndicator indicator,
        LaboratoryTask task)
    {
        // Get sample indicator info
        var sampleIndicator = await _sampleIndicatorRepository.FindAsync(indicator.TestRequestSampleIndicatorId);
        var sample = sampleIndicator != null
            ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId)
            : null;
        // Snapshot trước, thiếu mới tra master (kể cả đã xóa mềm)
        var indicatorInfo = sampleIndicator != null && string.IsNullOrWhiteSpace(sampleIndicator.IndicatorName)
            ? await Snapshot.FindIncludingDeletedAsync<MasterData.Indicator>(sampleIndicator.IndicatorId)
            : null;

        // Get laboratory info
        var laboratoryName = !string.IsNullOrWhiteSpace(task.LaboratoryName)
            ? task.LaboratoryName
            : (await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(new[] { task.LaboratoryId })).GetValueOrDefault(task.LaboratoryId);

        // Get method change history if applicable
        string? oldMethodName = null;
        string? newMethodName = null;
        string? methodChangeReason = null;
        string? requestedByName = null;
        DateTime? requestedDate = null;

        if (indicator.ApprovalStatus == IndicatorApprovalStatus.MethodChangeRequested)
        {
            var latestHistory = await GetLatestMethodChangeHistoryAsync(indicator.Id);
            if (latestHistory != null)
            {
                oldMethodName = latestHistory.OldMethodName;
                newMethodName = latestHistory.NewMethodName;
                methodChangeReason = latestHistory.Reason;
                requestedByName = latestHistory.RequestedByUserName;
                requestedDate = latestHistory.RequestedDate;
            }
        }
        else if (indicator.ApprovalStatus == IndicatorApprovalStatus.TestingRejected)
        {
            requestedByName = indicator.TestingRejectedByName;
            requestedDate = indicator.TestingRejectionDate;
        }
        else if (indicator.ApprovalStatus == IndicatorApprovalStatus.SupplementaryRequested)
        {
            requestedByName = indicator.SupplementaryRequestedByName;
            requestedDate = indicator.SupplementaryRequestDate;
        }

        return new IndicatorPendingConfirmationDto
        {
            Id = indicator.Id,
            SampleCode = sample?.SampleCode,
            SampleName = sample?.SampleName,
            IndicatorCode = MasterData.Snapshots.MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorCode, indicatorInfo?.Code),
            IndicatorName = MasterData.Snapshots.MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, indicatorInfo?.Name),
            IndicatorFormattedName = MasterData.Snapshots.MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorFormattedName, indicatorInfo?.FormattedName),
            LaboratoryName = laboratoryName,
            ApprovalStatus = indicator.ApprovalStatus,
            TestingRejectionReason = indicator.TestingRejectionReason,
            OldMethodName = oldMethodName,
            NewMethodName = newMethodName,
            MethodChangeReason = methodChangeReason,
            RequestedByName = requestedByName,
            RequestedDate = requestedDate,
            // Supplementary request fields
            SupplementaryRequestReason = indicator.SupplementaryRequestReason,
            SupplementaryRequestDate = indicator.SupplementaryRequestDate,
            SupplementaryRequestedByName = indicator.SupplementaryRequestedByName
        };
    }

    #endregion
}
