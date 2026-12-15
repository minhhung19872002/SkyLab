using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Data;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Uow;
using IdentityRole = Volo.Abp.Identity.IdentityRole;

namespace LabSpecimenManagement.Branches;

/// <summary>Kết quả tách nhóm quyền dùng chung thành nhóm quyền riêng của từng chi nhánh.</summary>
public class BranchRoleSplitResult
{
    public List<string> SplitRoles { get; } = new();
    public int CreatedRoles { get; set; }
    public int MovedAssignments { get; set; }

    /// <summary>User bị gỡ nhóm (không phải admin) khỏi dòng "Tất cả chi nhánh".</summary>
    public List<Guid> StrippedAllBranchesUsers { get; } = new();
}

/// <summary>
/// Chuyển nhóm quyền dùng chung (không có hậu tố chi nhánh, trừ admin) sang nhóm quyền riêng của từng chi nhánh:
/// <list type="number">
/// <item>Mỗi chi nhánh chưa xoá (kể cả đang ngừng hoạt động) có 1 bản sao cùng tên hiển thị, cùng quyền.</item>
/// <item>Dòng phân công tại chi nhánh nào dùng bản sao của chi nhánh đó → quyền thực tế không đổi.</item>
/// <item>Dòng "Tất cả chi nhánh" chỉ giữ nhóm admin.</item>
/// <item>Xoá nhóm gốc.</item>
/// </list>
/// Chạy lặp lại an toàn (chạy ở mỗi lần seed; không còn nhóm dùng chung thì không làm gì).
/// </summary>
public class BranchRoleSplitter : DomainService
{
    private const string RoleProviderName = "R";

    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IdentityRoleManager _roleManager;
    private readonly IdentityUserManager _userManager;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly IUserBranchAccessProvider _accessProvider;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDataFilter _dataFilter;

    public BranchRoleSplitter(
        IIdentityRoleRepository roleRepository,
        IdentityRoleManager roleManager,
        IdentityUserManager userManager,
        IRepository<Branch, Guid> branchRepository,
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IPermissionGrantRepository permissionGrantRepository,
        IUserBranchAccessProvider accessProvider,
        IUnitOfWorkManager unitOfWorkManager,
        IDataFilter dataFilter)
    {
        _roleRepository = roleRepository;
        _roleManager = roleManager;
        _userManager = userManager;
        _branchRepository = branchRepository;
        _assignmentRepository = assignmentRepository;
        _permissionGrantRepository = permissionGrantRepository;
        _accessProvider = accessProvider;
        _unitOfWorkManager = unitOfWorkManager;
        _dataFilter = dataFilter;
    }

    public async Task<BranchRoleSplitResult> SplitAsync()
    {
        var result = new BranchRoleSplitResult();

        using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        var roles = await _roleRepository.GetListAsync();
        var legacyRoles = roles
            .Where(r => BranchRoleNames.IsSystem(r.Name) && !UserBranchAssignmentManager.IsAdminRole(r.Name))
            .ToList();
        if (legacyRoles.Count == 0)
        {
            await uow.CompleteAsync();
            return result;
        }

        var branches = await _branchRepository.GetListAsync();
        if (branches.Count == 0)
        {
            // Chưa có chi nhánh → giữ nhóm dùng chung, tách ở lần seed sau khi đã có chi nhánh.
            await uow.CompleteAsync();
            return result;
        }

        var roleByName = roles.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);

        // (nhóm gốc, chi nhánh) → bản sao
        var cloneIds = new Dictionary<(Guid RoleId, Guid BranchId), Guid>();
        foreach (var legacy in legacyRoles)
        {
            result.SplitRoles.Add(legacy.Name);
            var grants = await _permissionGrantRepository.GetListAsync(RoleProviderName, legacy.Name);
            var displayName = legacy.Name.Length > BranchRoleNames.MaxDisplayNameLength
                ? legacy.Name[..BranchRoleNames.MaxDisplayNameLength].TrimEnd()
                : legacy.Name;

            foreach (var branch in branches)
            {
                var cloneName = BranchRoleNames.Compose(displayName, branch.Id);
                if (!roleByName.TryGetValue(cloneName, out var clone))
                {
                    clone = new IdentityRole(GuidGenerator.Create(), cloneName, legacy.TenantId)
                    {
                        IsDefault = legacy.IsDefault,
                        IsPublic = legacy.IsPublic
                    };
                    (await _roleManager.CreateAsync(clone)).CheckErrors();
                    roleByName[cloneName] = clone;
                    result.CreatedRoles++;
                }

                var existingGrants = (await _permissionGrantRepository.GetListAsync(RoleProviderName, clone.Name))
                    .Select(g => g.Name)
                    .ToHashSet(StringComparer.Ordinal);
                foreach (var grant in grants.Where(g => !existingGrants.Contains(g.Name)))
                {
                    await _permissionGrantRepository.InsertAsync(
                        new PermissionGrant(GuidGenerator.Create(), grant.Name, RoleProviderName, clone.Name, grant.TenantId));
                }

                cloneIds[(legacy.Id, branch.Id)] = clone.Id;
            }
        }

        var legacyIds = legacyRoles.Select(r => r.Id).ToHashSet();
        List<UserBranchAssignment> assignments;
        // Dòng tại chi nhánh đã xoá bị filter xoá mềm ẩn đi → tắt filter để gỡ cả nhóm gốc ở đó,
        // tránh còn RoleId trỏ tới nhóm gốc sắp bị xoá.
        using (_dataFilter.Disable<ISoftDelete>())
        {
            assignments = (await _assignmentRepository.WithDetailsAsync(a => a.Roles))
                .Where(a => a.Roles.Any(r => legacyIds.Contains(r.RoleId)))
                .ToList();
        }

        var affectedUsers = new HashSet<Guid>();
        foreach (var assignment in assignments)
        {
            var newIds = new List<Guid>();
            foreach (var roleId in assignment.Roles.Select(r => r.RoleId))
            {
                if (!legacyIds.Contains(roleId))
                {
                    newIds.Add(roleId);
                }
                else if (assignment.BranchId.HasValue && cloneIds.TryGetValue((roleId, assignment.BranchId.Value), out var cloneId))
                {
                    newIds.Add(cloneId);
                }
                // Dòng "Tất cả chi nhánh" / chi nhánh đã xoá: bỏ nhóm.
            }

            if (assignment.BranchId == null)
            {
                result.StrippedAllBranchesUsers.Add(assignment.UserId);
            }

            assignment.SetRoles(newIds);
            await _assignmentRepository.UpdateAsync(assignment);
            affectedUsers.Add(assignment.UserId);
            result.MovedAssignments++;
        }

        await uow.SaveChangesAsync();

        // AbpUserRoles = hợp nhóm quyền của mọi dòng phân công còn hiệu lực (filter bật → bỏ chi nhánh đã xoá).
        var allAssignments = (await _assignmentRepository.WithDetailsAsync(a => a.Roles))
            .Where(a => affectedUsers.Contains(a.UserId))
            .ToList();
        foreach (var userId in affectedUsers)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                continue;
            }

            var ids = allAssignments.Where(a => a.UserId == userId)
                .SelectMany(a => a.Roles).Select(r => r.RoleId).ToHashSet();
            var names = roleByName.Values.Where(r => ids.Contains(r.Id)).Select(r => r.Name).ToList();
            (await _userManager.SetRolesAsync(user, names)).CheckErrors();
        }

        foreach (var legacy in legacyRoles)
        {
            if (legacy.IsStatic)
            {
                legacy.IsStatic = false;
                (await _roleManager.UpdateAsync(legacy)).CheckErrors();
            }

            var legacyGrants = await _permissionGrantRepository.GetListAsync(RoleProviderName, legacy.Name);
            if (legacyGrants.Count > 0)
            {
                await _permissionGrantRepository.DeleteManyAsync(legacyGrants);
            }

            (await _roleManager.DeleteAsync(legacy)).CheckErrors();
        }

        await uow.CompleteAsync();

        foreach (var userId in affectedUsers)
        {
            await _accessProvider.ClearUserCacheAsync(userId);
        }

        Logger.LogInformation(
            "Tách {RoleCount} nhóm quyền dùng chung ({Roles}) sang {BranchCount} chi nhánh: tạo {Created} nhóm, chuyển {Moved} dòng phân công.",
            legacyRoles.Count, string.Join(", ", result.SplitRoles), branches.Count, result.CreatedRoles, result.MovedAssignments);
        if (result.StrippedAllBranchesUsers.Count > 0)
        {
            Logger.LogWarning(
                "Gỡ nhóm quyền (không phải admin) khỏi dòng \"Tất cả chi nhánh\" của {Count} tài khoản: {Users}",
                result.StrippedAllBranchesUsers.Count, string.Join(", ", result.StrippedAllBranchesUsers));
        }

        return result;
    }
}
