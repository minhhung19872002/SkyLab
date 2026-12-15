using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.PermissionManagement;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Quyền riêng của nhân viên tách theo chi nhánh: lưu ở bảng AbpPermissionGrants với provider
/// <see cref="ProviderName"/> và key = (user, chi nhánh). Thay cho provider "U" của ABP (dùng chung mọi chi nhánh).
/// </summary>
public static class BranchUserPermissions
{
    public const string ProviderName = "UB";

    /// <summary>Key 64 ký tự (vừa đúng giới hạn ProviderKey của ABP): userId + branchId dạng "N".</summary>
    public static string Compose(Guid userId, Guid branchId) => userId.ToString("N") + branchId.ToString("N");

    public static bool TryParse(string? key, out Guid userId, out Guid branchId)
    {
        userId = Guid.Empty;
        branchId = Guid.Empty;
        return key is { Length: 64 }
               && Guid.TryParseExact(key[..32], "N", out userId)
               && Guid.TryParseExact(key[32..], "N", out branchId);
    }

    /// <summary>
    /// Chi nhánh có quyền riêng của user hiệu lực trong ngữ cảnh đang chọn:
    /// chi nhánh cụ thể → chính nó (nếu được vào); "Tất cả chi nhánh" → mọi chi nhánh được vào; không có ngữ cảnh → không có.
    /// </summary>
    public static IReadOnlyList<Guid> GetEffectiveBranchIds(UserBranchAccess access, Guid? branchId, bool isAllBranches)
    {
        if (isAllBranches)
        {
            return access.CanViewAllBranches
                ? access.AccessibleBranches.Select(b => b.Id).ToList()
                : Array.Empty<Guid>();
        }

        return branchId.HasValue && access.CanAccess(branchId.Value)
            ? new[] { branchId.Value }
            : Array.Empty<Guid>();
    }
}

/// <summary>Đọc/ghi quyền riêng của nhân viên tại từng chi nhánh (xem <see cref="BranchUserPermissions"/>).</summary>
public class BranchUserPermissionManager : DomainService
{
    private readonly IPermissionGrantRepository _grantRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IDataFilter _dataFilter;

    public BranchUserPermissionManager(
        IPermissionGrantRepository grantRepository,
        IRepository<Branch, Guid> branchRepository,
        IDataFilter dataFilter)
    {
        _grantRepository = grantRepository;
        _branchRepository = branchRepository;
        _dataFilter = dataFilter;
    }

    public Task<List<PermissionGrant>> GetGrantsAsync(Guid userId, Guid branchId) =>
        _grantRepository.GetListAsync(BranchUserPermissions.ProviderName, BranchUserPermissions.Compose(userId, branchId));

    public async Task<HashSet<string>> GetNamesAsync(Guid userId, Guid branchId) =>
        (await GetGrantsAsync(userId, branchId)).Select(g => g.Name).ToHashSet(StringComparer.Ordinal);

    /// <summary>Hợp quyền riêng của user tại các chi nhánh.</summary>
    public async Task<HashSet<string>> GetNamesAsync(Guid userId, IEnumerable<Guid> branchIds)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var branchId in branchIds.Distinct())
        {
            names.UnionWith(await GetNamesAsync(userId, branchId));
        }

        return names;
    }

    /// <summary>Thay toàn bộ quyền riêng của user tại chi nhánh bằng <paramref name="names"/>.</summary>
    public async Task SetAsync(Guid userId, Guid branchId, IEnumerable<string> names)
    {
        var target = names.Where(n => !string.IsNullOrWhiteSpace(n)).ToHashSet(StringComparer.Ordinal);
        var existing = await GetGrantsAsync(userId, branchId);

        var toDelete = existing.Where(g => !target.Contains(g.Name)).ToList();
        if (toDelete.Count > 0)
        {
            await _grantRepository.DeleteManyAsync(toDelete);
        }

        var existingNames = existing.Select(g => g.Name).ToHashSet(StringComparer.Ordinal);
        await AddMissingAsync(userId, branchId, target.Where(n => !existingNames.Contains(n)));
    }

    /// <summary>Thêm các quyền chưa có; trả về đúng những quyền vừa thêm.</summary>
    public async Task<List<string>> AddAsync(Guid userId, Guid branchId, IEnumerable<string> names)
    {
        var existingNames = await GetNamesAsync(userId, branchId);
        var toInsert = names.Where(n => !string.IsNullOrWhiteSpace(n) && !existingNames.Contains(n))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        await AddMissingAsync(userId, branchId, toInsert);
        return toInsert;
    }

    /// <summary>Xoá các quyền được liệt kê (chỉ quyền riêng tại đúng chi nhánh này).</summary>
    public async Task RemoveAsync(Guid userId, Guid branchId, IEnumerable<string> names)
    {
        var target = names.ToHashSet(StringComparer.Ordinal);
        if (target.Count == 0)
        {
            return;
        }

        var toDelete = (await GetGrantsAsync(userId, branchId)).Where(g => target.Contains(g.Name)).ToList();
        if (toDelete.Count > 0)
        {
            await _grantRepository.DeleteManyAsync(toDelete);
        }
    }

    public async Task DeleteForBranchAsync(Guid userId, Guid branchId)
    {
        var grants = await GetGrantsAsync(userId, branchId);
        if (grants.Count > 0)
        {
            await _grantRepository.DeleteManyAsync(grants);
        }
    }

    /// <summary>Xoá quyền riêng của user tại mọi chi nhánh (kể cả chi nhánh đã xoá), trừ <paramref name="keepBranchIds"/>.</summary>
    public async Task DeleteForUserAsync(Guid userId, IReadOnlyCollection<Guid>? keepBranchIds = null)
    {
        foreach (var branchId in await GetAllBranchIdsAsync())
        {
            if (keepBranchIds == null || !keepBranchIds.Contains(branchId))
            {
                await DeleteForBranchAsync(userId, branchId);
            }
        }
    }

    private async Task<List<Guid>> GetAllBranchIdsAsync()
    {
        using (_dataFilter.Disable<Volo.Abp.ISoftDelete>())
        {
            return (await _branchRepository.GetQueryableAsync()).Select(b => b.Id).ToList();
        }
    }

    private async Task AddMissingAsync(Guid userId, Guid branchId, IEnumerable<string> names)
    {
        var key = BranchUserPermissions.Compose(userId, branchId);
        var grants = names
            .Select(n => new PermissionGrant(GuidGenerator.Create(), n, BranchUserPermissions.ProviderName, key, CurrentTenant.Id))
            .ToList();
        if (grants.Count > 0)
        {
            await _grantRepository.InsertManyAsync(grants);
        }
    }
}
