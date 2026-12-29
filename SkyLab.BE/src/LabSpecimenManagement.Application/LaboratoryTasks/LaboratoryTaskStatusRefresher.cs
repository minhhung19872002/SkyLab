using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Tính lại trạng thái công việc (LaboratoryTask) từ chỉ tiêu, dùng ở những chỗ ngoài Quản lý công việc
/// (Phiếu yêu cầu: KH xác nhận sau khi đã gửi mẫu, xoá chỉ tiêu từ chối TN đã được KH xác nhận).
/// </summary>
public class LaboratoryTaskStatusRefresher : ITransientDependency
{
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _taskIndicatorRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly MasterDataSnapshotService _snapshot;

    public LaboratoryTaskStatusRefresher(
        IRepository<LaboratoryTaskIndicator, Guid> taskIndicatorRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        MasterDataSnapshotService snapshot)
    {
        _taskIndicatorRepository = taskIndicatorRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _snapshot = snapshot;
    }

    /// <summary>
    /// Trạng thái công việc theo chỉ tiêu hiện có:
    /// còn chỉ tiêu chờ KH xác nhận → Chờ KH phản hồi; còn lại theo LaboratoryTaskStatusCalculator.
    /// Không còn chỉ tiêu đang xử lý: tất cả là từ chối TN (đã KH xác nhận) → Từ chối TN, ngược lại giữ nguyên.
    /// </summary>
    public async Task<LaboratoryTaskStatus> CalculateAsync(LaboratoryTask task)
    {
        var taskIndicators = await _taskIndicatorRepository.GetListAsync(ti => ti.LaboratoryTaskId == task.Id);

        var notCancelled = taskIndicators
            .Where(ti => ti.ApprovalStatus != IndicatorApprovalStatus.CustomerCancelled)
            .ToList();
        if (notCancelled.Any(IsAwaitingCustomerConfirmation))
        {
            return LaboratoryTaskStatus.WaitingCustomerResponse;
        }

        var activeIndicators = await FilterIndicatorsForStatusCalculationAsync(
            LaboratoryTaskStatusCalculator.ExcludeFinalized(taskIndicators));
        var calculated = LaboratoryTaskStatusCalculator.Calculate(activeIndicators);
        if (calculated.HasValue)
        {
            return calculated.Value;
        }

        return notCancelled.Any() && notCancelled.All(ti => ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected)
            ? LaboratoryTaskStatus.TestingRejected
            : task.Status;
    }

    /// <summary>Chỉ tiêu đang chờ KH xác nhận: đổi PP / YC bổ sung / từ chối TN chưa được KH xác nhận</summary>
    public static bool IsAwaitingCustomerConfirmation(LaboratoryTaskIndicator ti) =>
        !ti.CustomerConfirmationDate.HasValue &&
        (ti.ApprovalStatus == IndicatorApprovalStatus.MethodChangeRequested ||
         ti.ApprovalStatus == IndicatorApprovalStatus.SupplementaryRequested ||
         ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected);

    /// <summary>
    /// Loại dòng chỉ tiêu cha có chỉ tiêu phụ trong cùng mẫu (cha chỉ để hiển thị).
    /// Giống LaboratoryTaskAppService.FilterIndicatorsForStatusCalculationAsync.
    /// </summary>
    private async Task<List<LaboratoryTaskIndicator>> FilterIndicatorsForStatusCalculationAsync(
        List<LaboratoryTaskIndicator> taskIndicators)
    {
        if (!taskIndicators.Any())
        {
            return taskIndicators;
        }

        var sampleIndicatorIds = taskIndicators.Select(ti => ti.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicatorById = (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id)))
            .ToDictionary(si => si.Id);

        var indicatorIds = sampleIndicatorById.Values.Select(si => si.IndicatorId).Distinct().ToList();
        var indicatorMap = (await _snapshot.GetListIncludingDeletedAsync<Indicator>(ind => indicatorIds.Contains(ind.Id)))
            .ToDictionary(ind => ind.Id);

        var rows = new List<SubIndicatorParentMatcher.Row>();
        foreach (var ti in taskIndicators)
        {
            if (!sampleIndicatorById.TryGetValue(ti.TestRequestSampleIndicatorId, out var si)) continue;
            rows.Add(new SubIndicatorParentMatcher.Row(
                ti.Id,
                si.TestRequestSampleId,
                si.IndicatorId,
                indicatorMap.GetValueOrDefault(si.IndicatorId)?.ParentIndicatorId,
                ti.MethodId,
                si.SpecimenTypeId));
        }

        var parentRowIdsWithSubs = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(rows);
        return taskIndicators.Where(ti => !parentRowIdsWithSubs.Contains(ti.Id)).ToList();
    }
}
