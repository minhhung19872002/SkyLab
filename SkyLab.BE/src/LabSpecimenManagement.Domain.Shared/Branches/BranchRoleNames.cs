using System;
using System.Text.RegularExpressions;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Nhóm quyền tách theo chi nhánh: mỗi chi nhánh có bộ nhóm quyền riêng (tên hiển thị được trùng giữa các chi nhánh).
/// ABP lưu quyền của nhóm theo TÊN nhóm (AbpPermissionGrants, ProviderKey) và tên nhóm phải duy nhất,
/// nên tên nội bộ của nhóm thuộc chi nhánh = "{tên hiển thị}#{branchId:N}".
/// Nhóm không có hậu tố = nhóm hệ thống (chỉ có "admin"), dùng được ở mọi chi nhánh và dòng "Tất cả chi nhánh".
/// Người dùng chỉ thấy tên hiển thị.
/// </summary>
public static partial class BranchRoleNames
{
    public const char Separator = '#';

    /// <summary>"#" + 32 ký tự hex của Guid.</summary>
    public const int SuffixLength = 33;

    /// <summary>Độ dài tối đa tên hiển thị (tên nội bộ ≤ 256 ký tự của ABP).</summary>
    public const int MaxDisplayNameLength = 200;

    [GeneratedRegex("#([0-9a-fA-F]{32})$")]
    private static partial Regex SuffixRegex();

    public static string Compose(string displayName, Guid branchId) =>
        $"{displayName.Trim()}{Separator}{branchId:N}";

    /// <summary>Chi nhánh sở hữu nhóm (null = nhóm hệ thống).</summary>
    public static Guid? GetBranchId(string? roleName)
    {
        if (string.IsNullOrEmpty(roleName))
        {
            return null;
        }

        var match = SuffixRegex().Match(roleName);
        return match.Success && Guid.TryParseExact(match.Groups[1].Value, "N", out var id) ? id : null;
    }

    public static bool IsSystem(string? roleName) => GetBranchId(roleName) == null;

    /// <summary>Tên hiển thị (bỏ hậu tố chi nhánh).</summary>
    public static string ToDisplayName(string? roleName)
    {
        if (string.IsNullOrEmpty(roleName))
        {
            return string.Empty;
        }

        return GetBranchId(roleName) == null ? roleName : roleName[..^SuffixLength];
    }

    /// <summary>Nhóm dùng được trong dòng phân công tại <paramref name="branchId"/> (null = "Tất cả chi nhánh").</summary>
    public static bool BelongsTo(string? roleName, Guid? branchId)
    {
        var owner = GetBranchId(roleName);
        return owner == null || owner == branchId;
    }
}
