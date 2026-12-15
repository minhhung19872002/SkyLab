using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.TemporaryAccess;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.Branches;

/// <summary>Kết quả chuyển quyền riêng / lịch trực dùng chung sang từng chi nhánh.</summary>
public class BranchUserPermissionSplitResult
{
    public int MovedUsers { get; set; }
    public int CreatedGrants { get; set; }
    public int AssignedTemporaryGrants { get; set; }
    public int ClonedTemporaryGrants { get; set; }

    /// <summary>Cộng tác viên ngoài được phân công vào chi nhánh khởi tạo.</summary>
    public int AssignedExternalUsers { get; set; }

    /// <summary>User còn quyền riêng kiểu cũ ("U") vì chưa được phân công chi nhánh nào.</summary>
    public List<Guid> SkippedUsers { get; } = new();
}

/// <summary>
/// Chuyển dữ liệu cũ dùng chung mọi chi nhánh sang dữ liệu riêng từng chi nhánh:
/// <list type="number">
/// <item>Quyền riêng của nhân viên (provider "U") → nhân bản thành quyền riêng tại mỗi chi nhánh nhân viên được phân công
/// (dòng "Tất cả chi nhánh" → mọi chi nhánh chưa xoá, kể cả đang ngừng hoạt động), rồi xoá bản "U".
/// Nhân viên chưa có phân công nào: giữ nguyên.</item>
/// <item>Lịch trực chưa có chi nhánh: còn hiệu lực → nhân bản sang từng chi nhánh của người được cấp (quyền đã được nhân bản ở bước 1);
/// đã hết hạn → gán chi nhánh đầu tiên của người được cấp (không có thì chi nhánh khởi tạo / chi nhánh đầu tiên).</item>
/// <item>Cộng tác viên ngoài có lịch trực còn hiệu lực nhưng chưa thuộc chi nhánh nào → phân công vào chi nhánh khởi tạo (chạy trước bước 1).</item>
/// </list>
/// Chạy lặp lại an toàn (chạy ở mỗi lần seed; hết dữ liệu cũ thì không làm gì).
/// </summary>
public class BranchUserPermissionSplitter : DomainService
{
    public const string LegacyUserProviderName = "U";

    private readonly IRepository<PermissionGrant, Guid> _grantRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<TemporaryAccessGrant, Guid> _temporaryGrantRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDataFilter _dataFilter;
    private readonly IIdentityUserRepository _userRepository;

    public BranchUserPermissionSplitter(
        IRepository<PermissionGrant, Guid> grantRepository,
        IRepository<Branch, Guid> branchRepository,
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<TemporaryAccessGrant, Guid> temporaryGrantRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IDataFilter dataFilter,
        IIdentityUserRepository userRepository)
    {
        _userRepository = userRepository;
        _grantRepository = grantRepository;
        _branchRepository = branchRepository;
        _assignmentRepository = assignmentRepository;
        _temporaryGrantRepository = temporaryGrantRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _dataFilter = dataFilter;
    }

    public async Task<BranchUserPermissionSplitResult> SplitAsync()
    {
        var result = new BranchUserPermissionSplitResult();

        using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        var legacyGrants = await AsyncExecuter.ToListAsync(
            (await _grantRepository.GetQueryableAsync()).Where(g => g.ProviderName == LegacyUserProviderName));

        List<TemporaryAccessGrant> unassignedTemporaryGrants;
        using (_dataFilter.Disable<IMultiBranch>())
        {
            unassignedTemporaryGrants = await AsyncExecuter.ToListAsync(
                (await _temporaryGrantRepository.GetQueryableAsync()).Where(g => g.BranchId == null));
        }

        if (legacyGrants.Count == 0 && unassignedTemporaryGrants.Count == 0)
        {
            await uow.CompleteAsync();
            return result;
        }

        // Chi nhánh chưa xoá (kể cả đang ngừng hoạt động), theo thứ tự hiển thị.
        var branches = (await _branchRepository.GetListAsync())
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Name)
            .ToList();
        if (branches.Count == 0)
        {
            // Chưa có chi nhánh → chuyển ở lần seed sau.
            await uow.CompleteAsync();
            return result;
        }

        // Filter xoá mềm đang bật → bỏ qua dòng phân công tại chi nhánh đã xoá.
        var assignmentsByUser = (await _assignmentRepository.GetListAsync())
            .GroupBy(a => a.UserId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var fallbackBranchId = branches.FirstOrDefault(b => b.Id == BranchConsts.InitialBranchId)?.Id ?? branches[0].Id;

        // 0. Cộng tác viên ngoài (tài khoản do lịch trực tạo) chưa thuộc chi nhánh nào mà lịch trực còn hiệu lực
        //    → phân công vào chi nhánh khởi tạo để vẫn đăng nhập và dùng được quyền đã cấp.
        foreach (var externalUserId in unassignedTemporaryGrants
                     .Where(g => g.Status == GrantStatus.Active && g.ExternalUserId.HasValue)
                     .Select(g => g.ExternalUserId!.Value)
                     .Distinct())
        {
            if (assignmentsByUser.ContainsKey(externalUserId) || await _userRepository.FindAsync(externalUserId, includeDetails: false) == null)
            {
                continue;
            }

            var assignment = await _assignmentRepository.InsertAsync(
                new UserBranchAssignment(GuidGenerator.Create(), externalUserId, fallbackBranchId));
            assignmentsByUser[externalUserId] = new List<UserBranchAssignment> { assignment };
            result.AssignedExternalUsers++;
        }

        List<Guid> TargetBranches(Guid userId)
        {
            if (!assignmentsByUser.TryGetValue(userId, out var rows))
            {
                return new List<Guid>();
            }

            if (rows.Any(r => r.BranchId == null))
            {
                return branches.Select(b => b.Id).ToList();
            }

            var assigned = rows.Select(r => r.BranchId!.Value).ToHashSet();
            return branches.Where(b => assigned.Contains(b.Id)).Select(b => b.Id).ToList();
        }

        // 1. Quyền riêng "U" → "UB" tại từng chi nhánh.
        foreach (var userGroup in legacyGrants.GroupBy(g => g.ProviderKey))
        {
            if (!Guid.TryParse(userGroup.Key, out var userId))
            {
                continue;
            }

            var targets = TargetBranches(userId);
            if (targets.Count == 0)
            {
                result.SkippedUsers.Add(userId);
                continue;
            }

            foreach (var branchId in targets)
            {
                var key = BranchUserPermissions.Compose(userId, branchId);
                var existing = (await _grantRepository.GetListAsync(g =>
                        g.ProviderName == BranchUserPermissions.ProviderName && g.ProviderKey == key))
                    .Select(g => g.Name)
                    .ToHashSet(StringComparer.Ordinal);

                foreach (var grant in userGroup.Where(g => existing.Add(g.Name)))
                {
                    await _grantRepository.InsertAsync(new PermissionGrant(
                        GuidGenerator.Create(), grant.Name, BranchUserPermissions.ProviderName, key, grant.TenantId));
                    result.CreatedGrants++;
                }
            }

            await _grantRepository.DeleteManyAsync(userGroup.ToList());
            result.MovedUsers++;
        }

        var branchById = branches.ToDictionary(b => b.Id);
        void AssignBranch(TemporaryAccessGrant grant, Guid branchId)
        {
            grant.BranchId = branchId;
            grant.BranchCode = branchById[branchId].Code;
            grant.BranchName = branchById[branchId].Name;
        }

        // 2. Lịch trực chưa có chi nhánh.
        foreach (var grant in unassignedTemporaryGrants)
        {
            var userId = grant.UserId ?? grant.ExternalUserId;
            var targets = userId.HasValue ? TargetBranches(userId.Value) : new List<Guid>();

            if (grant.Status != GrantStatus.Active || targets.Count <= 1)
            {
                AssignBranch(grant, targets.Count > 0 ? targets[0] : fallbackBranchId);
                await _temporaryGrantRepository.UpdateAsync(grant);
                result.AssignedTemporaryGrants++;
                continue;
            }

            AssignBranch(grant, targets[0]);
            await _temporaryGrantRepository.UpdateAsync(grant);
            result.AssignedTemporaryGrants++;

            foreach (var branchId in targets.Skip(1))
            {
                await _temporaryGrantRepository.InsertAsync(CloneForBranch(grant, branchId));
                result.ClonedTemporaryGrants++;
            }
        }

        await uow.CompleteAsync();

        Logger.LogInformation(
            "Chuyển quyền riêng của {Users} nhân viên sang từng chi nhánh ({Grants} quyền); gán chi nhánh cho {Assigned} lịch trực, nhân bản {Cloned} lịch trực; phân công {External} cộng tác viên ngoài.",
            result.MovedUsers, result.CreatedGrants, result.AssignedTemporaryGrants, result.ClonedTemporaryGrants, result.AssignedExternalUsers);
        if (result.SkippedUsers.Count > 0)
        {
            Logger.LogWarning(
                "Giữ quyền riêng kiểu cũ của {Count} tài khoản chưa được phân công chi nhánh: {Users}",
                result.SkippedUsers.Count, string.Join(", ", result.SkippedUsers));
        }

        return result;
    }

    private TemporaryAccessGrant CloneForBranch(TemporaryAccessGrant source, Guid branchId)
    {
        var clone = new TemporaryAccessGrant
        {
            BranchId = branchId,
            EmployeeType = source.EmployeeType,
            UserId = source.UserId,
            ExternalUserId = source.ExternalUserId,
            ExternalUsername = source.ExternalUsername,
            EmployeeFullName = source.EmployeeFullName,
            EmployeeEmail = source.EmployeeEmail,
            EmployeePhone = source.EmployeePhone,
            StartDate = source.StartDate,
            ExpiryDate = source.ExpiryDate,
            SelectedModules = source.SelectedModules,
            GrantedPermissions = source.GrantedPermissions,
            Status = source.Status,
            Reason = source.Reason,
            GrantedByName = source.GrantedByName,
        };

        // Giữ người cấp / thời điểm cấp của bản gốc (ABP chỉ tự điền khi còn trống).
        ObjectHelper.TrySetProperty(clone, x => x.CreatorId, () => source.CreatorId);
        ObjectHelper.TrySetProperty(clone, x => x.CreationTime, () => source.CreationTime);
        return clone;
    }
}
