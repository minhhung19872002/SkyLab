using System;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.TestRequests;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.BackgroundJobs;

/// <summary>
/// Hangfire job để gửi thông báo nhắc nhở cho Bộ phận Giao nhận mẫu (SampleReceiver):
/// - Case 4: Sample return reminder (phiếu đang chờ trả kết quả cho KH) - chạy lúc 8h sáng hàng ngày
/// </summary>
public class SampleReceiverReminderJob : ITransientDependency
{
    /// <summary>
    /// Phiếu đang chờ trả kết quả cho KH — cùng danh sách với popup / khung Việc cần làm của Nhận mẫu
    /// (TestRequestAppService.GetSampleReceiverPendingTasksAsync). ResultSent đã ngưng dùng, giữ cho dữ liệu cũ.
    /// </summary>
    private static readonly TestRequestStatus[] ReturnStatuses =
    {
        TestRequestStatus.ReportPublished,
        TestRequestStatus.PartialResultSent,
        TestRequestStatus.ResultSent
    };

    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly INotificationCreator _notificationCreator;
    private readonly ILogger<SampleReceiverReminderJob> _logger;

    public SampleReceiverReminderJob(
        IRepository<TestRequest, Guid> testRequestRepository,
        INotificationCreator notificationCreator,
        ILogger<SampleReceiverReminderJob> logger)
    {
        _testRequestRepository = testRequestRepository;
        _notificationCreator = notificationCreator;
        _logger = logger;
    }

    /// <summary>
    /// Case 4 SampleReceiver: Gửi thông báo nhắc nhở trả mẫu cho khách hàng
    /// Chạy lúc 8h sáng hàng ngày cho các TestRequest đang chờ trả kết quả (<see cref="ReturnStatuses"/>).
    /// </summary>
    [UnitOfWork]
    public virtual async Task SendSampleReturnRemindersAsync()
    {
        _logger.LogInformation("SampleReceiverReminderJob: Starting sample return reminder check...");

        try
        {
            // Lấy các TestRequest đang chờ trả kết quả và có CreatorId (job nền không có chi nhánh → mọi chi nhánh)
            var pendingTestRequests = await _testRequestRepository.GetListAsync(
                tr => ReturnStatuses.Contains(tr.Status) &&
                      tr.CreatorId.HasValue);

            _logger.LogInformation("Found {Count} test requests waiting for result return", pendingTestRequests.Count);

            foreach (var testRequest in pendingTestRequests)
            {
                try
                {
                    await _notificationCreator.NotifySampleReturnReminderAsync(
                        testRequest.CreatorId!.Value,
                        testRequest.ContractNumber ?? "",
                        testRequest.Id);

                    _logger.LogInformation(
                        "Sent sample return reminder for contract {ContractNumber} to creator {CreatorId}",
                        testRequest.ContractNumber,
                        testRequest.CreatorId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending sample return reminder for TestRequest {TestRequestId}", testRequest.Id);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SampleReceiverReminderJob: Error during sample return reminder check");
            throw;
        }

        _logger.LogInformation("SampleReceiverReminderJob: Completed sample return reminder check");
    }
}
