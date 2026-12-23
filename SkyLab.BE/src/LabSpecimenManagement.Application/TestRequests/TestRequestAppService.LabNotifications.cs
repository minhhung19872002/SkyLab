using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Thông báo cho QLKT khi chỉ tiêu tới phòng (#14, #15):
/// - Gửi QLKT trên phiếu chưa gửi mẫu → không thông báo.
/// - Gửi mẫu → "Mẫu mới cần thử nghiệm", mỗi phòng 1 lần (phòng đã nhận mẫu trước đó thì bỏ qua).
/// - Gửi QLKT trên phiếu đã gửi mẫu → "Mẫu/chỉ tiêu mới", chỉ phòng có chỉ tiêu mới, đếm theo phòng.
/// Chỉ tiêu phụ đếm theo con (bỏ dòng cha combo).
/// </summary>
public partial class TestRequestAppService
{
    /// <summary>Chỉ tiêu không còn làm ở phòng → không đếm vào "N chỉ tiêu cần thực hiện".</summary>
    private static readonly IndicatorApprovalStatus[] NotToTestStatuses =
    {
        IndicatorApprovalStatus.TestingRejected,
        IndicatorApprovalStatus.CustomerCancelled
    };

    private sealed record LabTaskIndicatorRow(Guid LaboratoryTaskId, Guid LaboratoryId, Guid SampleIndicatorId, IndicatorApprovalStatus ApprovalStatus);

    /// <summary>Chỉ tiêu đã gửi phòng: Id dòng chỉ tiêu của phiếu → phòng đang giữ.</summary>
    private async Task<Dictionary<Guid, Guid>> GetSentIndicatorLabIdsAsync(Guid testRequestId)
    {
        return (await GetLabTaskIndicatorRowsAsync(testRequestId))
            .GroupBy(r => r.SampleIndicatorId)
            .ToDictionary(g => g.Key, g => g.First().LaboratoryId);
    }

    private async Task<List<LabTaskIndicatorRow>> GetLabTaskIndicatorRowsAsync(Guid testRequestId)
    {
        var tasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == testRequestId);
        if (tasks.Count == 0) return new List<LabTaskIndicatorRow>();

        var labIdByTaskId = tasks.ToDictionary(t => t.Id, t => t.LaboratoryId);
        var taskIds = labIdByTaskId.Keys.ToList();
        var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(ti => taskIds.Contains(ti.LaboratoryTaskId));
        return taskIndicators
            .Select(ti => new LabTaskIndicatorRow(ti.LaboratoryTaskId, labIdByTaskId[ti.LaboratoryTaskId], ti.TestRequestSampleIndicatorId, ti.ApprovalStatus))
            .ToList();
    }

    /// <summary>Dòng chỉ tiêu của phiếu (để biết mẫu + nhận diện dòng cha combo).</summary>
    private async Task<(Dictionary<Guid, TestRequestSampleIndicator> ById, HashSet<Guid> ComboParentIds, Dictionary<Guid, TestRequestSample> SampleById)>
        LoadRequestIndicatorsAsync(Guid testRequestId)
    {
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequestId);
        var sampleIds = samples.Select(s => s.Id).ToList();
        var indicators = await _sampleIndicatorRepository.GetListAsync(si => sampleIds.Contains(si.TestRequestSampleId));

        var masterById = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(indicators.Select(i => i.IndicatorId).Distinct());
        var comboParentIds = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(indicators
            .Select(i => new SubIndicatorParentMatcher.Row(
                i.Id,
                i.TestRequestSampleId,
                i.IndicatorId,
                masterById.TryGetValue(i.IndicatorId, out var master) ? master.ParentIndicatorId : null,
                i.TestMethodId,
                i.SpecimenTypeId))
            .ToList());

        return (indicators.ToDictionary(i => i.Id), comboParentIds, samples.ToDictionary(s => s.Id));
    }

    /// <summary>
    /// #14: Gửi mẫu → "Mẫu mới cần thử nghiệm" cho QLKT các phòng chưa nhận mẫu lần nào
    /// (<paramref name="alreadySentTaskIds"/> = công việc phòng đã có ngày gửi mẫu trước lần gửi này).
    /// Đếm chỉ tiêu còn làm: bỏ Từ chối TN / KH huỷ / mẫu huỷ / dòng cha combo. Phòng không còn chỉ tiêu nào → bỏ qua.
    /// </summary>
    private async Task NotifyTechnicalManagersOnSampleSentAsync(TestRequest testRequest, ISet<Guid> alreadySentTaskIds)
    {
        var labTasks = (await _laboratoryTaskRepository.GetListAsync(lt => lt.TestRequestId == testRequest.Id))
            .Where(t => !alreadySentTaskIds.Contains(t.Id) && t.TechnicalManagerIds.Count > 0)
            .ToList();
        if (labTasks.Count == 0) return;

        var rows = await GetLabTaskIndicatorRowsAsync(testRequest.Id);
        var (indicatorById, comboParentIds, sampleById) = await LoadRequestIndicatorsAsync(testRequest.Id);

        foreach (var labTask in labTasks)
        {
            var indicatorCount = rows.Count(r =>
                r.LaboratoryTaskId == labTask.Id &&
                !NotToTestStatuses.Contains(r.ApprovalStatus) &&
                !comboParentIds.Contains(r.SampleIndicatorId) &&
                indicatorById.TryGetValue(r.SampleIndicatorId, out var si) &&
                sampleById.TryGetValue(si.TestRequestSampleId, out var sample) &&
                !sample.IsCancelled && !sample.IsCustomerCancelled);
            if (indicatorCount == 0) continue;

            foreach (var managerId in labTask.TechnicalManagerIds.Distinct())
            {
                await _notificationCreator.NotifySampleSentToLabAsync(
                    managerId,
                    testRequest.ContractNumber ?? "",
                    labTask.Id,
                    indicatorCount,
                    labTask.RequestCompletionDate);
            }
        }
    }

    /// <summary>
    /// #15: Gửi QLKT trên phiếu đã gửi mẫu → "Mẫu/chỉ tiêu mới" cho QLKT phòng có chỉ tiêu mới tới.
    /// Chỉ tiêu mới = chưa có ở phòng đó trước lần gửi (<paramref name="labIdBySentIndicatorBefore"/>).
    /// Mẫu mới = mẫu mà phòng đó chưa có chỉ tiêu nào trước lần gửi.
    /// </summary>
    private async Task NotifyTechnicalManagersOnIndicatorsAddedAsync(
        TestRequest testRequest,
        IReadOnlyDictionary<Guid, Guid> labIdBySentIndicatorBefore)
    {
        var rows = await GetLabTaskIndicatorRowsAsync(testRequest.Id);
        var newRows = rows
            .Where(r => !labIdBySentIndicatorBefore.TryGetValue(r.SampleIndicatorId, out var labBefore) || labBefore != r.LaboratoryId)
            .ToList();
        if (newRows.Count == 0) return;

        var (indicatorById, comboParentIds, _) = await LoadRequestIndicatorsAsync(testRequest.Id);
        Guid? SampleIdOf(Guid sampleIndicatorId) =>
            indicatorById.TryGetValue(sampleIndicatorId, out var si) ? si.TestRequestSampleId : null;

        var labTaskById = (await _laboratoryTaskRepository.GetListAsync(lt => lt.TestRequestId == testRequest.Id))
            .ToDictionary(t => t.Id);

        foreach (var group in newRows.GroupBy(r => r.LaboratoryTaskId))
        {
            if (!labTaskById.TryGetValue(group.Key, out var labTask) || labTask.TechnicalManagerIds.Count == 0) continue;

            var samplesBefore = labIdBySentIndicatorBefore
                .Where(kv => kv.Value == labTask.LaboratoryId)
                .Select(kv => SampleIdOf(kv.Key))
                .Where(id => id.HasValue)
                .ToHashSet();
            var newSampleCount = group
                .Select(r => SampleIdOf(r.SampleIndicatorId))
                .Where(id => id.HasValue && !samplesBefore.Contains(id))
                .Distinct()
                .Count();
            var newIndicatorCount = group.Count(r => !comboParentIds.Contains(r.SampleIndicatorId));
            if (newSampleCount == 0 && newIndicatorCount == 0) continue;

            foreach (var managerId in labTask.TechnicalManagerIds.Distinct())
            {
                await _notificationCreator.NotifyNewSamplesAddedAsync(
                    managerId,
                    testRequest.ContractNumber ?? "",
                    labTask.Id,
                    newSampleCount,
                    newIndicatorCount);
            }
        }
    }
}
