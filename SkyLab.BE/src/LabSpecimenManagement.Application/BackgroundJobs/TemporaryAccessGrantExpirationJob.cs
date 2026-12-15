using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.TemporaryAccess;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.BackgroundJobs;

/// <summary>
/// Hangfire job to expire temporary access grants whose ExpiryDate has passed.
/// Runs hourly. Bypasses app service auth — operates directly on repositories.
/// </summary>
public class TemporaryAccessGrantExpirationJob : ITransientDependency
{
    private readonly IRepository<TemporaryAccessGrant, Guid> _repository;
    private readonly BranchUserPermissionManager _userPermissionManager;
    private readonly IDataFilter<IMultiBranch> _branchFilter;
    private readonly IdentityUserManager _userManager;
    private readonly INotificationHubService _notificationHubService;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ILogger<TemporaryAccessGrantExpirationJob> _logger;

    public TemporaryAccessGrantExpirationJob(
        IRepository<TemporaryAccessGrant, Guid> repository,
        BranchUserPermissionManager userPermissionManager,
        IDataFilter<IMultiBranch> branchFilter,
        IdentityUserManager userManager,
        INotificationHubService notificationHubService,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<TemporaryAccessGrantExpirationJob> logger)
    {
        _repository = repository;
        _userPermissionManager = userPermissionManager;
        _branchFilter = branchFilter;
        _userManager = userManager;
        _notificationHubService = notificationHubService;
        _unitOfWorkManager = unitOfWorkManager;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        _logger.LogInformation("Starting temporary access grant expiration job...");

        try
        {
            var now = DateTime.Now;
            // Mọi chi nhánh (kể cả chi nhánh đã xoá)
            List<TemporaryAccessGrant> expiredGrants;
            using (_branchFilter.Disable())
            {
                expiredGrants = await _repository.GetListAsync(
                    g => g.Status == GrantStatus.Active && g.ExpiryDate <= now);
            }

            if (expiredGrants.Count == 0)
            {
                _logger.LogInformation("Temporary access expiration job: no expired grants found.");
                return;
            }

            var expiredCount = 0;
            foreach (var grant in expiredGrants)
            {
                // Track which external user to notify — determined inside UoW, notified after commit
                Guid? externalUserToNotify = null;
                try
                {
                    using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                    externalUserToNotify = await ExpireGrantAsync(grant);
                    await uow.CompleteAsync();
                    expiredCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to expire grant {GrantId} for {EmployeeName}", grant.Id, grant.EmployeeFullName);
                    continue;
                }

                // Send SignalR AFTER successful commit — avoids false notification on rollback
                if (externalUserToNotify.HasValue)
                {
                    try
                    {
                        await _notificationHubService.NotifyAccountExpiredAsync(externalUserToNotify.Value);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "SignalR AccountExpired notification failed for user {UserId}", externalUserToNotify);
                    }
                }
            }

            _logger.LogInformation("Temporary access expiration job completed. Expired {Count}/{Total} grants.", expiredCount, expiredGrants.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing temporary access grant expiration job");
            throw;
        }
    }

    /// <summary>
    /// Expires a single grant. Returns the external UserId to notify via SignalR (null if internal).
    /// Must be called inside an active UoW.
    /// </summary>
    private async Task<Guid?> ExpireGrantAsync(TemporaryAccessGrant grant)
    {
        var userId = grant.EmployeeType == TemporaryEmployeeType.Internal
            ? grant.UserId!.Value
            : grant.ExternalUserId!.Value;

        // Smart revoke: only remove permissions not needed by other active grants for this user
        await RevokePermissionsAsync(userId, grant.BranchId, grant.GrantedPermissions ?? "[]", grant.Id);

        Guid? externalUserToNotify = null;
        if (grant.EmployeeType == TemporaryEmployeeType.External && grant.ExternalUserId.HasValue)
        {
            var externalUser = await _userManager.FindByIdAsync(grant.ExternalUserId.Value.ToString());
            if (externalUser != null)
            {
                externalUser.SetIsActive(false);
                await _userManager.UpdateAsync(externalUser);
            }
            externalUserToNotify = grant.ExternalUserId.Value;
        }

        grant.Status = GrantStatus.Expired;
        await _repository.UpdateAsync(grant, autoSave: false); // flushed by uow.CompleteAsync()
        return externalUserToNotify;
    }

    /// <summary>
    /// Revokes permissions from the expired grant (quyền riêng tại chi nhánh của lịch trực),
    /// skipping any still required by other active grants of the same user in the same branch.
    /// Mirrors TemporaryAccessGrantAppService.RevokeGrantedPermissionsAsync smart-revoke logic.
    /// </summary>
    private async Task RevokePermissionsAsync(Guid userId, Guid? branchId, string grantedPermissionsJson, Guid currentGrantId)
    {
        List<string> grantedPerms;
        try { grantedPerms = JsonSerializer.Deserialize<List<string>>(grantedPermissionsJson) ?? new(); }
        catch (JsonException) { return; }

        if (!grantedPerms.Any()) return;

        if (!branchId.HasValue)
        {
            // Lịch trực cũ chưa được gán chi nhánh (chỉ khi hệ thống chưa có chi nhánh nào) → quyền kiểu cũ không còn hiệu lực.
            _logger.LogWarning("Temporary access grant {GrantId} has no branch; skipping permission revoke.", currentGrantId);
            return;
        }

        // Collect permissions still required by other active grants for this user in the same branch
        var now = DateTime.Now;
        List<TemporaryAccessGrant> otherActiveGrants;
        using (_branchFilter.Disable())
        {
            otherActiveGrants = await _repository.GetListAsync(g =>
                g.Id != currentGrantId &&
                g.BranchId == branchId &&
                g.Status == GrantStatus.Active &&
                g.ExpiryDate >= now &&
                (g.UserId == userId || g.ExternalUserId == userId));
        }

        var stillNeededPerms = new HashSet<string>();
        foreach (var otherGrant in otherActiveGrants)
        {
            List<string> otherModules;
            try { otherModules = JsonSerializer.Deserialize<List<string>>(otherGrant.SelectedModules) ?? new(); }
            catch (JsonException) { otherModules = new(); }

            foreach (var p in TemporaryAccessPermissionMapper.GetPermissionsForModules(otherModules))
                stillNeededPerms.Add(p);
        }

        var toRevoke = grantedPerms.Where(p => !stillNeededPerms.Contains(p)).ToList();
        if (!toRevoke.Any()) return;

        await _userPermissionManager.RemoveAsync(userId, branchId.Value, toRevoke);
    }
}
