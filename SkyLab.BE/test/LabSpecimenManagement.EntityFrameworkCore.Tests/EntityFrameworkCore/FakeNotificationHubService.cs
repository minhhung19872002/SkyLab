using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using LabSpecimenManagement.Notifications;
using Volo.Abp.DependencyInjection;

namespace LabSpecimenManagement.EntityFrameworkCore;

/// <summary>
/// SignalR chỉ đăng ký ở HttpApi.Host → test thay bằng bản ghi lại các lần gửi.
/// </summary>
[Dependency(TryRegister = true)]
[ExposeServices(typeof(INotificationHubService), typeof(FakeNotificationHubService))]
public class FakeNotificationHubService : INotificationHubService, ISingletonDependency
{
    public ConcurrentBag<(Guid UserId, Guid NotificationId)> NewNotifications { get; } = new();

    public ConcurrentBag<Guid> ExpiredAccounts { get; } = new();

    public Task NotifyNewNotificationAsync(Guid userId, Guid notificationId)
    {
        NewNotifications.Add((userId, notificationId));
        return Task.CompletedTask;
    }

    public Task NotifyAccountExpiredAsync(Guid userId)
    {
        ExpiredAccounts.Add(userId);
        return Task.CompletedTask;
    }
}
