using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.MasterData.Indicators;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Quy tắc trùng tên chỉ tiêu dùng chung cho danh mục (thêm/sửa) và tạo nhanh trong phiếu yêu cầu.
/// </summary>
public static class IndicatorNameRules
{
    /// <summary>Khóa so trùng: NFC + trim + gộp khoảng trắng (kể cả NBSP, tab) + không phân biệt hoa thường.</summary>
    public static string NameKey(string? value)
        => Regex.Replace(StringHelper.NormalizeAndTrim(value), @"\s+", " ").ToLowerInvariant();

    /// <summary>
    /// Tên chỉ tiêu (cha/độc lập) không được trùng nhau trong danh sách và không trùng bất kỳ chỉ tiêu nào
    /// đang có (kể cả chỉ tiêu phụ, chỉ tiêu ngừng; không tính đã xóa).
    /// </summary>
    public static async Task EnsureUniqueAsync(
        IRepository<Indicator, Guid> repository, IReadOnlyCollection<string> names, Guid? excludeId = null)
    {
        var seen = new HashSet<string>();
        foreach (var name in names)
        {
            if (!seen.Add(NameKey(name)))
                throw new UserFriendlyException($"Tên chỉ tiêu '{name}' bị nhập trùng");
        }

        var query = await repository.GetQueryableAsync();
        var existing = query
            .Where(x => excludeId == null || x.Id != excludeId)
            .Select(x => new { x.Id, x.Code, x.Name, x.ParentIndicatorId })
            .ToList();

        var dup = existing.FirstOrDefault(x => seen.Contains(NameKey(x.Name)));
        if (dup == null) return;

        var parentName = dup.ParentIndicatorId.HasValue
            ? existing.FirstOrDefault(x => x.Id == dup.ParentIndicatorId.Value)?.Name
              ?? (await repository.FindAsync(dup.ParentIndicatorId.Value))?.Name
            : null;
        throw new UserFriendlyException(parentName != null
            ? $"Chỉ tiêu '{dup.Name}' đã tồn tại trong hệ thống (là chỉ tiêu phụ của '{parentName}')"
            : $"Chỉ tiêu '{dup.Name}' đã tồn tại trong hệ thống ({dup.Code})");
    }

    /// <summary>Chỉ tiêu phụ: không trùng tên chỉ tiêu cha, không trùng nhau trong cùng chỉ tiêu cha.</summary>
    public static void EnsureSubNamesValid(string parentName, IEnumerable<string> subNames)
        => EnsureSubNamesValid(parentName, subNames.Select(n => (n, true)).ToList());

    /// <summary>
    /// Như trên, nhưng chỉ báo lỗi cho chỉ tiêu phụ MỚI / ĐỔI TÊN (IsChanged) — dữ liệu cũ đang trùng vẫn lưu được.
    /// </summary>
    public static void EnsureSubNamesValid(string parentName, IReadOnlyList<(string Name, bool IsChanged)> subs)
    {
        var parentKey = NameKey(parentName);
        var keys = subs.Select(s => NameKey(s.Name)).ToList();
        for (var i = 0; i < subs.Count; i++)
        {
            if (!subs[i].IsChanged || keys[i].Length == 0) continue;
            if (keys[i] == parentKey)
                throw new UserFriendlyException($"Chỉ tiêu phụ '{subs[i].Name}' trùng tên với chỉ tiêu '{parentName}'");
            if (keys.Where((k, j) => j != i && k == keys[i]).Any())
                throw new UserFriendlyException($"Chỉ tiêu phụ '{subs[i].Name}' của chỉ tiêu '{parentName}' bị trùng tên");
        }
    }
}
