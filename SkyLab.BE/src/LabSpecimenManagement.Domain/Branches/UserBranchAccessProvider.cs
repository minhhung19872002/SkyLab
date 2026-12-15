using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Đọc phân công chi nhánh của user (có cache). Được gọi ở mỗi lần kiểm tra quyền,
/// nên toàn bộ dữ liệu cần thiết được cache theo user và cache danh sách chi nhánh dùng chung.
/// </summary>
public class UserBranchAccessProvider : IUserBranchAccessProvider, ITransientDependency
{
    private const string ActiveBranchesCacheKey = "active";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IDistributedCache<UserBranchAssignmentsCacheItem> _assignmentCache;
    private readonly IDistributedCache<ActiveBranchesCacheItem> _branchCache;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public UserBranchAccessProvider(
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<Branch, Guid> branchRepository,
        IIdentityRoleRepository roleRepository,
        IDistributedCache<UserBranchAssignmentsCacheItem> assignmentCache,
        IDistributedCache<ActiveBranchesCacheItem> branchCache,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _assignmentRepository = assignmentRepository;
        _branchRepository = branchRepository;
        _roleRepository = roleRepository;
        _assignmentCache = assignmentCache;
        _branchCache = branchCache;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public async Task<UserBranchAccess> GetAsync(Guid userId)
    {
        var assignments = await _assignmentCache.GetOrAddAsync(
            userId.ToString(),
            () => LoadAssignmentsAsync(userId),
            () => new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheDuration });

        var branches = await GetActiveBranchesAsync();

        return new UserBranchAccess(assignments!.Items, branches);
    }

    public async Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync()
    {
        var item = await _branchCache.GetOrAddAsync(
            ActiveBranchesCacheKey,
            LoadActiveBranchesAsync,
            () => new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheDuration });

        return item!.Items;
    }

    public Task ClearUserCacheAsync(Guid userId) => _assignmentCache.RemoveAsync(userId.ToString());

    public Task ClearBranchCacheAsync() => _branchCache.RemoveAsync(ActiveBranchesCacheKey);

    private async Task<UserBranchAssignmentsCacheItem> LoadAssignmentsAsync(Guid userId)
    {
        // Có thể được gọi khi chưa có UoW (vd. trong lúc kiểm tra quyền) → tự mở UoW chỉ đọc.
        using var uow = _unitOfWorkManager.Begin(requiresNew: false, isTransactional: false);

        var query = await _assignmentRepository.WithDetailsAsync(a => a.Roles);
        var assignments = query.Where(a => a.UserId == userId).ToList();

        var roleIds = assignments.SelectMany(a => a.Roles).Select(r => r.RoleId).Distinct().ToList();
        var roleNames = roleIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _roleRepository.GetListAsync(roleIds)).ToDictionary(r => r.Id, r => r.Name);

        await uow.CompleteAsync();

        return new UserBranchAssignmentsCacheItem
        {
            Items = assignments.Select(a => new UserBranchAssignmentInfo
            {
                BranchId = a.BranchId,
                DepartmentId = a.DepartmentId,
                Position = a.Position,
                RoleNames = a.Roles
                    .Where(r => roleNames.ContainsKey(r.RoleId))
                    .Select(r => roleNames[r.RoleId])
                    .ToList()
            }).ToList()
        };
    }

    private async Task<ActiveBranchesCacheItem> LoadActiveBranchesAsync()
    {
        using var uow = _unitOfWorkManager.Begin(requiresNew: false, isTransactional: false);

        var query = await _branchRepository.GetQueryableAsync();
        var branches = query
            .Where(b => b.IsActive)
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Name)
            .Select(b => new BranchInfo { Id = b.Id, Code = b.Code, Name = b.Name, SortOrder = b.SortOrder })
            .ToList();

        await uow.CompleteAsync();

        return new ActiveBranchesCacheItem { Items = branches };
    }
}

// v2: tên nhóm quyền tách theo chi nhánh (đổi tên cache để bỏ cache cũ còn giữ tên nhóm dùng chung).
[CacheName("UserBranchAssignments.v2")]
public class UserBranchAssignmentsCacheItem
{
    public List<UserBranchAssignmentInfo> Items { get; set; } = new();
}

[CacheName("ActiveBranches")]
public class ActiveBranchesCacheItem
{
    public List<BranchInfo> Items { get; set; } = new();
}
