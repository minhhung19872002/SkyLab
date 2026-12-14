using System;
using System.Collections.Generic;
using System.Linq;

namespace LabSpecimenManagement.Common;

public static class UserNameMapExtensions
{
    /// <summary>Tên của nhiều user (vd. các QLKT) nối bằng ", " theo thứ tự ids; null nếu không có ai.</summary>
    public static string? JoinNames(this IReadOnlyDictionary<Guid, string> userNames, IEnumerable<Guid>? userIds)
    {
        if (userIds == null) return null;
        var names = userIds
            .Select(id => userNames.TryGetValue(id, out var name) ? name : null)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();
        return names.Count == 0 ? null : string.Join(", ", names);
    }

    /// <summary>Tên các user theo map id → danh sách user (vd. task → QLKT), nối bằng ", ".</summary>
    public static string? JoinNamesOf<TKey>(
        this IReadOnlyDictionary<Guid, string> userNames,
        IReadOnlyDictionary<TKey, List<Guid>> userIdsByKey,
        TKey key) where TKey : notnull
        => userIdsByKey.TryGetValue(key, out var ids) ? userNames.JoinNames(ids) : null;
}
