using System;
using System.Collections.Generic;
using System.Linq;

namespace LabSpecimenManagement.QualityManagement;

/// <summary>
/// Sổ nhận mẫu giao việc — gom chỉ tiêu phụ dưới chỉ tiêu cha (BA 2026-12-15):
/// <list type="bullet">
/// <item>Các dòng con (cùng mẫu + cùng cha + cùng phương pháp) đứng liền nhau, tại vị trí của dòng cha.</item>
/// <item>Dòng riêng của cha bị ẩn khi có ít nhất 1 con được ghép vào nó.</item>
/// <item>Mẫu có cùng chỉ tiêu cha + phương pháp nhiều lần: con thứ k (theo từng chỉ tiêu con, xếp theo thứ tự tạo) ghép với cha thứ k,
/// mỗi bộ là 1 nhóm riêng (<see cref="SampleAssignmentLogDto.SubIndicatorGroup"/>).</item>
/// <item>Tên cha trên dòng con ưu tiên lấy từ dòng cha (snapshot chứng từ), không có thì giữ tên master.</item>
/// </list>
/// Chạy sau phân trang theo HĐ nên mọi dòng của 1 mẫu luôn nằm cùng trang.
/// </summary>
internal static class SampleLogSubIndicatorGrouping
{
    public static List<SampleAssignmentLogDto> Apply(List<SampleAssignmentLogDto> rows)
    {
        if (!rows.Any(r => r.ParentIndicatorId.HasValue))
        {
            return rows;
        }

        // Các dòng cha theo (mẫu, chỉ tiêu, phương pháp), theo thứ tự xuất hiện
        var parentIndexesByKey = new Dictionary<(Guid SampleId, Guid IndicatorId, Guid? MethodId), List<int>>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.ParentIndicatorId.HasValue) continue;

            var key = (row.SampleId, row.MasterIndicatorId, row.MethodId);
            if (!parentIndexesByKey.TryGetValue(key, out var indexes))
            {
                indexes = new List<int>();
                parentIndexesByKey[key] = indexes;
            }
            indexes.Add(i);
        }
        foreach (var indexes in parentIndexesByKey.Values)
        {
            indexes.Sort((a, b) => CompareCreationOrder(rows[a], rows[b]));
        }

        // Lần xuất hiện thứ k của từng chỉ tiêu con (theo thứ tự tạo) → ghép với cha thứ k
        var occurrenceOf = new int[rows.Count];
        var subIndexesByOccurrenceKey = Enumerable.Range(0, rows.Count)
            .Where(i => rows[i].ParentIndicatorId.HasValue)
            .GroupBy(i => (rows[i].SampleId, rows[i].ParentIndicatorId, rows[i].MethodId, rows[i].MasterIndicatorId));
        foreach (var group in subIndexesByOccurrenceKey)
        {
            var ordered = group.ToList();
            ordered.Sort((a, b) => CompareCreationOrder(rows[a], rows[b]));
            for (var k = 0; k < ordered.Count; k++)
            {
                occurrenceOf[ordered[k]] = k;
            }
        }

        // rank = vị trí của nhóm: dòng thường giữ vị trí cũ; dòng con lấy vị trí dòng cha được ghép
        // (hoặc vị trí con đầu tiên nếu cha không có trong danh sách, ví dụ cha bị lọc ra).
        var rank = new int[rows.Count];
        var firstOrphanIndexByKey = new Dictionary<(Guid, Guid, Guid?), int>();
        var hiddenParentIndexes = new HashSet<int>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.ParentIndicatorId is not Guid parentId)
            {
                rank[i] = i;
                continue;
            }

            var key = (row.SampleId, parentId, row.MethodId);
            if (parentIndexesByKey.TryGetValue(key, out var parentIndexes))
            {
                var parentIndex = parentIndexes[Math.Min(occurrenceOf[i], parentIndexes.Count - 1)];
                var parent = rows[parentIndex];
                row.ParentIndicatorName = parent.IndicatorName ?? row.ParentIndicatorName;
                row.ParentIndicatorFormattedName = parent.IndicatorFormattedName ?? row.ParentIndicatorFormattedName;
                hiddenParentIndexes.Add(parentIndex);
                rank[i] = parentIndex;
            }
            else
            {
                if (!firstOrphanIndexByKey.TryGetValue(key, out var firstIndex))
                {
                    firstIndex = i;
                    firstOrphanIndexByKey[key] = i;
                }
                rank[i] = firstIndex;
            }

            // rank là chỉ số dòng gốc → duy nhất cho từng nhóm trong trang
            row.SubIndicatorGroup = rank[i];
        }

        return Enumerable.Range(0, rows.Count)
            .Where(i => !hiddenParentIndexes.Contains(i))
            .OrderBy(i => rank[i])
            .ThenBy(i => i)
            .Select(i => rows[i])
            .ToList();
    }

    /// <summary>
    /// Thứ tự tạo chỉ tiêu trên phiếu: Id là GUID tuần tự dạng chuỗi (ABP + PostgreSQL),
    /// cha luôn được tạo ngay trước các con của nó → so chuỗi Id cho ra đúng cặp cha–con.
    /// </summary>
    private static int CompareCreationOrder(SampleAssignmentLogDto a, SampleAssignmentLogDto b) =>
        string.CompareOrdinal(a.TestRequestSampleIndicatorId.ToString(), b.TestRequestSampleIndicatorId.ToString());
}
