using System;
using System.Collections.Generic;
using System.Linq;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Ghép chỉ tiêu phụ ↔ dòng chỉ tiêu cha trong cùng 1 danh sách (task / phiếu).
/// Cha ứng viên của 1 sub = các dòng cùng mẫu, IndicatorId == sub.ParentIndicatorId, cùng phương pháp.
/// - 0 hoặc 1 ứng viên → như logic cũ (key mẫu + chỉ tiêu cha + PP).
/// - Nhiều ứng viên (1 chỉ tiêu + cùng PP có nhiều dòng, khác nền mẫu/giá) → ưu tiên dòng cùng nền mẫu với sub;
///   không dòng nào cùng nền mẫu → giữ toàn bộ ứng viên (logic cũ).
/// Phiếu bình thường (mỗi mẫu + chỉ tiêu + PP chỉ 1 dòng cha) cho kết quả y hệt logic cũ.
/// </summary>
public static class SubIndicatorParentMatcher
{
    /// <param name="Id">Id dòng (LaboratoryTaskIndicator / QualityManagementIndicator / TestRequestSampleIndicator...)</param>
    /// <param name="ParentIndicatorId">ParentIndicatorId của chỉ tiêu master (null = không phải chỉ tiêu phụ / không rõ)</param>
    /// <param name="SpecimenTypeId">Nền mẫu của dòng chỉ tiêu (TestRequestSampleIndicator.SpecimenTypeId)</param>
    public readonly record struct Row(
        Guid Id,
        Guid SampleId,
        Guid IndicatorId,
        Guid? ParentIndicatorId,
        Guid? MethodId,
        Guid? SpecimenTypeId);

    /// <summary>Các dòng cha ứng viên của 1 sub (theo thứ tự trong <paramref name="rows"/>).</summary>
    public static List<Row> FindParentCandidates(Row sub, IEnumerable<Row> rows)
    {
        if (!sub.ParentIndicatorId.HasValue) return new List<Row>();

        var all = rows
            .Where(r => r.Id != sub.Id &&
                        r.SampleId == sub.SampleId &&
                        r.IndicatorId == sub.ParentIndicatorId.Value &&
                        r.MethodId == sub.MethodId)
            .ToList();
        return NarrowBySpecimen(all, sub.SpecimenTypeId);
    }

    /// <summary>Id các dòng cha có ít nhất 1 chỉ tiêu phụ (theo ứng viên của từng sub).</summary>
    public static HashSet<Guid> FindParentRowIdsWithSubs(IReadOnlyCollection<Row> rows)
    {
        var rowsByKey = rows
            .GroupBy(r => (r.SampleId, r.IndicatorId, r.MethodId))
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new HashSet<Guid>();
        foreach (var sub in rows)
        {
            if (!sub.ParentIndicatorId.HasValue) continue;
            if (!rowsByKey.TryGetValue((sub.SampleId, sub.ParentIndicatorId.Value, sub.MethodId), out var all)) continue;

            foreach (var parent in NarrowBySpecimen(all, sub.SpecimenTypeId))
            {
                result.Add(parent.Id);
            }
        }

        return result;
    }

    /// <summary>
    /// Id các chỉ tiêu phụ đi theo 1 dòng cha khi QLKT đánh giá (chấp nhận / đổi PP / từ chối...).
    /// Sub có dòng cha khớp (cùng mẫu + chỉ tiêu cha + PP, ưu tiên cùng nền mẫu) → chỉ đi theo đúng dòng đó.
    /// Sub không có dòng cha nào khớp PP (mồ côi) → giữ logic cũ: đi theo mọi dòng cha cùng chỉ tiêu trong mẫu.
    /// Phiếu bình thường (mỗi mẫu + chỉ tiêu chỉ 1 dòng cha) → y hệt logic cũ (mọi sub cùng mẫu của chỉ tiêu cha).
    /// </summary>
    public static List<Guid> FindSubRowIdsOfParent(Guid parentRowId, IReadOnlyCollection<Row> rows)
    {
        var result = new List<Guid>();
        var parent = rows.FirstOrDefault(r => r.Id == parentRowId);
        if (parent.Id != parentRowId || parent.ParentIndicatorId.HasValue) return result;

        foreach (var sub in rows)
        {
            if (sub.Id == parent.Id ||
                sub.SampleId != parent.SampleId ||
                sub.ParentIndicatorId != parent.IndicatorId)
            {
                continue;
            }

            var candidates = FindParentCandidates(sub, rows);
            if (candidates.Count == 0 || candidates.Any(c => c.Id == parent.Id))
            {
                result.Add(sub.Id);
            }
        }

        return result;
    }

    private static List<Row> NarrowBySpecimen(List<Row> candidates, Guid? specimenTypeId)
    {
        if (candidates.Count <= 1) return candidates;
        var sameSpecimen = candidates.Where(r => r.SpecimenTypeId == specimenTypeId).ToList();
        return sameSpecimen.Count > 0 ? sameSpecimen : candidates;
    }
}
