using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Security.Claims;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Thay cho <see cref="UserPermissionValueProvider"/> của ABP: quyền riêng của user tính theo chi nhánh đang chọn
/// (provider <see cref="BranchUserPermissions.ProviderName"/>); "Tất cả chi nhánh" = hợp quyền riêng ở mọi chi nhánh được vào.
/// </summary>
public class BranchUserPermissionValueProvider : PermissionValueProvider
{
    public override string Name => BranchUserPermissions.ProviderName;

    private readonly IUserBranchAccessProvider _accessProvider;
    private readonly ICurrentBranch _currentBranch;

    public BranchUserPermissionValueProvider(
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
        foreach (var key in await GetProviderKeysAsync(context.Principal))
        {
            if (await PermissionStore.IsGrantedAsync(context.Permission.Name, Name, key))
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

        foreach (var key in await GetProviderKeysAsync(context.Principal))
        {
            if (permissionNames.Count == 0)
            {
                break;
            }

            var grants = await PermissionStore.IsGrantedAsync(permissionNames.ToArray(), Name, key);
            foreach (var grant in grants.Result.Where(g => g.Value == PermissionGrantResult.Granted))
            {
                result.Result[grant.Key] = PermissionGrantResult.Granted;
                permissionNames.Remove(grant.Key);
            }
        }

        return result;
    }

    private async Task<IReadOnlyList<string>> GetProviderKeysAsync(ClaimsPrincipal? principal)
    {
        var userIdValue = principal?.FindFirst(AbpClaimTypes.UserId)?.Value;
        if (userIdValue == null || !Guid.TryParse(userIdValue, out var userId))
        {
            return Array.Empty<string>();
        }

        var access = await _accessProvider.GetAsync(userId);
        var (branchId, isAll) = _currentBranch.IsResolved
            ? (_currentBranch.Id, _currentBranch.IsAllBranches)
            : access.ResolveDefault();

        return BranchUserPermissions.GetEffectiveBranchIds(access, branchId, isAll)
            .Select(id => BranchUserPermissions.Compose(userId, id))
            .ToList();
    }
}
