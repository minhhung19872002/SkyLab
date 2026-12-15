using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Chỉ tiêu phụ luôn đi theo khoa phòng của chỉ tiêu cha (cùng mẫu + cùng phương pháp)
/// </summary>
public partial class TestRequestAppService
{
    /// <summary>
    /// Gán LaboratoryId của chỉ tiêu phụ (trong <paramref name="candidates"/>) = khoa phòng của chỉ tiêu cha
    /// cùng mẫu + cùng phương pháp (ưu tiên cùng nền mẫu) tìm trong <paramref name="pool"/>.
    /// Cha chưa có khoa phòng → giữ nguyên.
    /// </summary>
    private async Task AlignSubIndicatorLabsToParentAsync(
        IReadOnlyCollection<TestRequestSampleIndicator> candidates,
        IReadOnlyCollection<TestRequestSampleIndicator> pool)
    {
        if (candidates.Count == 0) return;

        var indicatorIds = candidates.Select(c => c.IndicatorId).Distinct().ToList();
        var parentOf = (await _indicatorRepository.GetListAsync(i => indicatorIds.Contains(i.Id)))
            .Where(i => i.ParentIndicatorId.HasValue)
            .ToDictionary(i => i.Id, i => i.ParentIndicatorId!.Value);
        if (parentOf.Count == 0) return;

        foreach (var sub in candidates)
        {
            if (!parentOf.TryGetValue(sub.IndicatorId, out var parentIndicatorId)) continue;

            var parentsInSample = pool
                .Where(p => p.TestRequestSampleId == sub.TestRequestSampleId
                            && p.IndicatorId == parentIndicatorId
                            && p.TestMethodId == sub.TestMethodId
                            && p.LaboratoryId.HasValue)
                .ToList();
            var parent = parentsInSample.FirstOrDefault(p => p.SpecimenTypeId == sub.SpecimenTypeId)
                         ?? parentsInSample.FirstOrDefault();
            if (parent == null || parent.LaboratoryId == sub.LaboratoryId) continue;

            var oldLaboratoryId = sub.LaboratoryId;
            sub.LaboratoryId = parent.LaboratoryId;
            await SnapshotSampleIndicatorAsync(sub, oldLaboratoryId, sub.TestMethodId, sub.SpecimenTypeId);
            await _sampleIndicatorRepository.UpdateAsync(sub, autoSave: true);
        }
    }
}
