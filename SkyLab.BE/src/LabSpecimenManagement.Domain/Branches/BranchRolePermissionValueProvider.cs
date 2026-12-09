using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Security.Claims;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Thay cho <see cref="RolePermissionValueProvider"/> của ABP: nhóm quyền của user không lấy từ
/// role claim (hợp mọi chi nhánh) mà lấy theo phân công tại chi nhánh đang chọn.
/// Vẫn dùng provider name "R" nên quyền cấp cho nhóm quyền (bảng AbpPermissionGrants) giữ nguyên.
/// </summary>
public class BranchRolePermissionValueProvider : PermissionValueProvider
{
    public const string ProviderName = RolePermissionValueProvider.ProviderName;

    public override string Name => ProviderName;

    private readonly IUserBranchAccessProvider _accessProvider;
    private readonly ICurrentBranch _currentBranch;

    public BranchRolePermissionValueProvider(
        IPermissionStore permissionStore,
        IUserBranchAccessProvider accessProvider,
        ICurrentBranch currentBranch)
        : base(permissionStore)
    {
        _accessProvider = accessProvider;
        _currentBranch = currentBranch;
    }

    public override async Task<PermissionGrantResult> CheckAsync(PermissionValueCheckContext context)
    {
        var roles = await GetRoleNamesAsync(context.Principal);
        foreach (var role in roles)
        {
            if (await PermissionStore.IsGrantedAsync(context.Permission.Name, Name, role))
            {
                return PermissionGrantResult.Granted;
            }
        }

        return PermissionGrantResult.Undefined;
    }

    public override async Task<MultiplePermissionGrantResult> CheckAsync(PermissionValuesCheckContext context)
    {
        var permissionNames = context.Permissions.Select(x => x.Name).Distinct().ToList();
        var result = new MultiplePermissionGrantResult(permissionNames.ToArray());

        var roles = await GetRoleNamesAsync(context.Principal);
        foreach (var role in roles)
        {
            if (permissionNames.Count == 0)
            {
                break;
            }

            var grants = await PermissionStore.IsGrantedAsync(permissionNames.ToArray(), Name, role);
            foreach (var grant in grants.Result.Where(g => g.Value == PermissionGrantResult.Granted))
            {
                result.Result[grant.Key] = PermissionGrantResult.Granted;
                permissionNames.Remove(grant.Key);
            }
        }

        return result;
    }

    private async Task<IReadOnlyList<string>> GetRoleNamesAsync(ClaimsPrincipal? principal)
    {
        var userIdValue = principal?.FindFirst(AbpClaimTypes.UserId)?.Value;
        if (userIdValue == null || !Guid.TryParse(userIdValue, out var userId))
        {
            // Không phải user (vd. client credentials) → giữ hành vi cũ: đọc role claim.
            return principal?.FindAll(AbpClaimTypes.Role).Select(c => c.Value).Distinct().ToList()
                   ?? (IReadOnlyList<string>)Array.Empty<string>();
        }

        var access = await _accessProvider.GetAsync(userId);

        if (_currentBranch.IsResolved)
        {
            return access.GetRoleNames(_currentBranch.Id, _currentBranch.IsAllBranches);
        }

        var (branchId, isAll) = access.ResolveDefault();
        return access.GetRoleNames(branchId, isAll);
    }
}
