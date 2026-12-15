using System;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.TestRequests;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Branches;

/// <summary>
/// Thông báo gắn chi nhánh của phiếu / nhiệm vụ: chuông chỉ hiện thông báo của chi nhánh đang chọn + thông báo chung,
/// "Tất cả chi nhánh" hiện hết kèm tên chi nhánh.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class NotificationBranchTests : BranchScopedTestBase
{
    private readonly INotificationAppService _appService;
    private readonly INotificationCreator _creator;
    private readonly NotificationBranchResolver _resolver;
    private readonly IRepository<Notification, Guid> _notificationRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly FakeNotificationHubService _hub;

    public NotificationBranchTests()
    {
        _appService = GetRequiredService<INotificationAppService>();
        _creator = GetRequiredService<INotificationCreator>();
        _resolver = GetRequiredService<NotificationBranchResolver>();
        _notificationRepository = GetRequiredService<IRepository<Notification, Guid>>();
        _testRequestRepository = GetRequiredService<IRepository<TestRequest, Guid>>();
        _hub = GetRequiredService<FakeNotificationHubService>();
    }

    private async Task<Notification> InsertNotificationAsync(Guid userId, Guid? branchId, bool isRead = false)
    {
        var notification = new Notification(Guid.NewGuid(), userId, "TB " + Suffix(), "Nội dung", NotificationType.SampleSentToLab)
        {
            BranchId = branchId,
            IsRead = isRead,
        };
        await WithUnitOfWorkAsync(() => _notificationRepository.InsertAsync(notification, autoSave: true));
        return notification;
    }

    private async Task<TestRequest> InsertTestRequestAsync(Guid branchId)
    {
        var request = new TestRequest(Guid.NewGuid(), "TR-" + Suffix(), DateTime.Now, "Khách " + Suffix()) { BranchId = branchId };
        using (InBranch(branchId))
        {
            await WithUnitOfWorkAsync(() => _testRequestRepository.InsertAsync(request, autoSave: true));
        }

        return request;
    }

    private Task<Notification> GetNotificationAsync(Guid id) =>
        WithUnitOfWorkAsync(() => _notificationRepository.GetAsync(id));

    [Fact]
    public async Task Bell_Shows_Current_Branch_And_Shared_Notifications()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var inA = await InsertNotificationAsync(user.Id, a.Id);
        var inB = await InsertNotificationAsync(user.Id, b.Id);
        var shared = await InsertNotificationAsync(user.Id, null);
        await InsertNotificationAsync(user.Id, a.Id, isRead: true);
        await InsertNotificationAsync(CurrentUserId, a.Id); // của người khác

        using (AsUser(user.Id))
        {
            using (InBranch(a.Id))
            {
                var list = await _appService.GetMyNotificationsAsync(new GetNotificationsInput { MaxResultCount = 100 });
                list.TotalCount.ShouldBe(3);
                list.Items.Select(x => x.Id).ShouldContain(inA.Id);
                list.Items.Select(x => x.Id).ShouldContain(shared.Id);
                list.Items.Select(x => x.Id).ShouldNotContain(inB.Id);
                list.Items.Single(x => x.Id == inA.Id).BranchName.ShouldBe(a.Name);
                list.Items.Single(x => x.Id == shared.Id).BranchName.ShouldBeNull();

                (await _appService.GetUnreadCountAsync()).ShouldBe(2);
            }

            using (InBranch(b.Id))
            {
                (await _appService.GetUnreadCountAsync()).ShouldBe(2);
            }

            using (InAllBranches())
            {
                var list = await _appService.GetMyNotificationsAsync(new GetNotificationsInput { MaxResultCount = 100 });
                list.TotalCount.ShouldBe(4);
                list.Items.Single(x => x.Id == inB.Id).BranchName.ShouldBe(b.Name);
                (await _appService.GetUnreadCountAsync()).ShouldBe(3);
            }

            // Không có ngữ cảnh chi nhánh → không lọc
            (await _appService.GetUnreadCountAsync()).ShouldBe(3);
        }
    }

    [Fact]
    public async Task Mark_All_As_Read_Only_Touches_Current_Branch_And_Shared()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var inA = await InsertNotificationAsync(user.Id, a.Id);
        var inB = await InsertNotificationAsync(user.Id, b.Id);
        var shared = await InsertNotificationAsync(user.Id, null);

        using (AsUser(user.Id))
        using (InBranch(a.Id))
        {
            await _appService.MarkAllAsReadAsync();
        }

        (await GetNotificationAsync(inA.Id)).IsRead.ShouldBeTrue();
        (await GetNotificationAsync(shared.Id)).IsRead.ShouldBeTrue();
        (await GetNotificationAsync(inB.Id)).IsRead.ShouldBeFalse();

        using (AsUser(user.Id))
        using (InAllBranches())
        {
            await _appService.MarkAllAsReadAsync();
        }

        (await GetNotificationAsync(inB.Id)).IsRead.ShouldBeTrue();
    }

    [Fact]
    public async Task Unread_Count_By_Branch_Covers_Every_Branch()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        await InsertNotificationAsync(user.Id, a.Id);
        await InsertNotificationAsync(user.Id, a.Id);
        await InsertNotificationAsync(user.Id, a.Id, isRead: true);
        await InsertNotificationAsync(user.Id, b.Id);
        await InsertNotificationAsync(user.Id, null);

        using (AsUser(user.Id))
        using (InBranch(a.Id)) // không phụ thuộc chi nhánh đang chọn
        {
            var counts = await _appService.GetUnreadCountByBranchAsync();
            counts.Single(c => c.BranchId == a.Id).Count.ShouldBe(2);
            counts.Single(c => c.BranchId == b.Id).Count.ShouldBe(1);
            counts.Single(c => c.BranchId == null).Count.ShouldBe(1);
            counts.Count.ShouldBe(3);
        }
    }

    [Fact]
    public async Task Resolver_Uses_Branch_Of_Referenced_Test_Request()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var request = await InsertTestRequestAsync(b.Id);

        using (InBranch(a.Id))
        {
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(NotificationBranchResolver.TestRequestReference, request.Id.ToString())))
                .ShouldBe(b.Id);

            // Không xác định được phiếu → chi nhánh đang chọn
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(NotificationBranchResolver.TestRequestReference, Guid.NewGuid().ToString())))
                .ShouldBe(a.Id);
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(NotificationBranchResolver.TestRequestReference, "không-phải-guid")))
                .ShouldBe(a.Id);
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync("Khác", request.Id.ToString())))
                .ShouldBe(a.Id);
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(null, null))).ShouldBe(a.Id);
        }

        using (InAllBranches())
        {
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(NotificationBranchResolver.TestRequestReference, request.Id.ToString())))
                .ShouldBe(b.Id);
            (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(null, null))).ShouldBeNull();
        }

        // Job nền (không có ngữ cảnh) vẫn lấy được chi nhánh của phiếu, kể cả phiếu đã xoá
        await WithUnitOfWorkAsync(() => _testRequestRepository.DeleteAsync(request.Id, autoSave: true));
        (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(NotificationBranchResolver.TestRequestReference, request.Id.ToString())))
            .ShouldBe(b.Id);
        (await WithUnitOfWorkAsync(() => _resolver.ResolveAsync(null, null))).ShouldBeNull();
    }

    [Fact]
    public async Task Created_Notifications_Carry_Branch_And_Are_Pushed()
    {
        var a = await CreateBranchAsync();
        var b = await CreateBranchAsync();
        var user = await CreateUserAsync(a.Id, b.Id);
        var request = await InsertTestRequestAsync(b.Id);

        using (InBranch(a.Id))
        {
            await WithUnitOfWorkAsync(() => _appService.CreateNotificationAsync(new CreateNotificationDto
            {
                UserId = user.Id,
                Title = "Phiếu mới",
                Message = "Có phiếu mới",
                Type = NotificationType.SampleSentToLab,
                ReferenceId = request.Id.ToString(),
                ReferenceType = NotificationBranchResolver.TestRequestReference,
            }));
            await WithUnitOfWorkAsync(() => _appService.CreateNotificationAsync(new CreateNotificationDto
            {
                UserId = user.Id,
                Title = "Không tham chiếu",
                Message = "...",
                Type = NotificationType.SampleSentToLab,
            }));
            await WithUnitOfWorkAsync(() => _creator.NotifyNewTestRequestPendingAsync(user.Id, "HD-" + Suffix(), request.Id, 2));
        }

        var saved = await WithUnitOfWorkAsync(() => _notificationRepository.GetListAsync(n => n.UserId == user.Id));
        saved.Count.ShouldBe(3);
        saved.Single(n => n.Title == "Phiếu mới").BranchId.ShouldBe(b.Id);
        saved.Single(n => n.Title == "Không tham chiếu").BranchId.ShouldBe(a.Id);
        saved.Single(n => n.Title != "Phiếu mới" && n.Title != "Không tham chiếu").BranchId.ShouldBe(b.Id);
        foreach (var n in saved)
        {
            _hub.NewNotifications.ShouldContain((user.Id, n.Id));
        }
    }
}
