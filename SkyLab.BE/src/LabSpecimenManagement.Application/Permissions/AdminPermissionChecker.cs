using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions;
using P = LabSpecimenManagement.Permissions.LabSpecimenManagementPermissions;

namespace LabSpecimenManagement.Permissions;

/// <summary>
/// Thay cho AlwaysAllowPermissionChecker: BE vẫn cho qua mọi quyền nghiệp vụ (FE đã chặn theo quyền),
/// riêng nhóm quyền quản trị thì kiểm tra thật theo nhóm quyền / quyền riêng tại chi nhánh đang chọn,
/// để không ai tự gán mình vào nhóm admin, tạo / sửa tài khoản, cấp quyền tạm... bằng cách gọi API trực tiếp.
/// </summary>
public class AdminPermissionChecker : IPermissionChecker
{
    private static readonly string[] StrictNames =
    {
        P.RoleManagement.Create,
        P.RoleManagement.Edit,
        P.RoleManagement.Delete,
        P.RoleManagement.ManagePermissions,
        P.RoleManagement.ManageUsers,
        P.Users.Create,
        P.Users.Edit,
        P.Users.Delete,
        P.Users.ManageRoles,
        P.Branches.Create,
        P.Branches.Edit,
        P.Branches.Delete,
        P.TemporaryAccess.Create,
        P.TemporaryAccess.Edit,
        P.TemporaryAccess.Expire,
        P.Settings.Edit,
        P.AuditLogs.Default,
        P.Migration.Default,
        P.Migration.Preview,
        P.Migration.Import,
        // Xem lịch sử thay đổi "Tài liệu thử nghiệm": không quyền → ẩn nút + chặn API.
        P.LaboratoryTasks.ViewFileHistory,
        P.Tests.ViewFileHistory,
    };

    // Quyền của các module ABP (/api/identity, /api/permission-management, /api/multi-tenancy, ...): FE không dùng,
    // không nhóm quyền nào được cấp → luôn bị chặn.
    private static readonly string[] StrictPrefixes =
    {
        "AbpIdentity.",
        "AbpTenantManagement.",
        "FeatureManagement.",
        "SettingManagement.",
    };

    private readonly PermissionChecker _inner;

    public AdminPermissionChecker(PermissionChecker inner)
    {
        _inner = inner;
    }

    public static bool IsStrict(string name) =>
        StrictNames.Contains(name, StringComparer.Ordinal)
        || StrictPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal));

    public Task<bool> IsGrantedAsync(string name) =>
        IsStrict(name) ? _inner.IsGrantedAsync(name) : Task.FromResult(true);

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string name) =>
        IsStrict(name) ? _inner.IsGrantedAsync(claimsPrincipal, name) : Task.FromResult(true);

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names) =>
        CheckManyAsync(names, strict => _inner.IsGrantedAsync(strict));

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string[] names) =>
        CheckManyAsync(names, strict => _inner.IsGrantedAsync(claimsPrincipal, strict));

    private static async Task<MultiplePermissionGrantResult> CheckManyAsync(
        string[] names,
        Func<string[], Task<MultiplePermissionGrantResult>> checkStrict)
    {
        var result = new MultiplePermissionGrantResult(names, PermissionGrantResult.Granted);

        var strict = names.Where(IsStrict).Distinct().ToArray();
        if (strict.Length == 0)
        {
            return result;
        }

        var strictResult = await checkStrict(strict);
        foreach (var name in strict)
        {
            result.Result[name] = strictResult.Result.TryGetValue(name, out var value)
                ? value
                : PermissionGrantResult.Undefined;
        }

        return result;
    }
}
