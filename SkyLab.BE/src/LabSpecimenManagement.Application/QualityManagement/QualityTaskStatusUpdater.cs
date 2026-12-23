using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace LabSpecimenManagement.QualityManagement;

/// <summary>
/// Tính trạng thái QualityManagementTask (ResultApproval) từ trạng thái các chỉ tiêu QLCL.
/// Dùng chung cho QLCL (in kết quả) và QLKT (gửi kết quả → tự động duyệt, BA 2026-12-20).
/// </summary>
public class QualityTaskStatusUpdater : ITransientDependency
{
    private readonly IRepository<QualityManagementTask, Guid> _taskRepository;
    private readonly IRepository<QualityManagementIndicator, Guid> _indicatorRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly MasterDataSnapshotService _snapshot;
    private readonly IUserNameProvider _userNameProvider;
    private readonly ICurrentUser _currentUser;

    public QualityTaskStatusUpdater(
        IRepository<QualityManagementTask, Guid> taskRepository,
        IRepository<QualityManagementIndicator, Guid> indicatorRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        MasterDataSnapshotService snapshot,
        IUserNameProvider userNameProvider,
        ICurrentUser currentUser)
    {
        _taskRepository = taskRepository;
        _indicatorRepository = indicatorRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _sampleRepository = sampleRepository;
        _testRequestRepository = testRequestRepository;
        _snapshot = snapshot;
        _userNameProvider = userNameProvider;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Tính lại trạng thái task sau khi chỉ tiêu QLCL đổi trạng thái duyệt
    /// (QLKT gửi kết quả / dữ liệu cũ QLCL duyệt - từ chối).
    /// </summary>
    public async Task UpdateTaskStatusAsync(Guid taskId)
    {
        var task = await _taskRepository.GetAsync(taskId);
        var allIndicators = await _indicatorRepository.GetListAsync(i => i.QualityManagementTaskId == taskId);

        if (!allIndicators.Any())
        {
            return;
        }

        // Bỏ dòng cha có chỉ tiêu phụ — chỉ tính chỉ tiêu phụ và chỉ tiêu thường
        var indicators = await FilterForStatusCalculationAsync(allIndicators);

        if (!indicators.Any())
        {
            return;
        }

        var allApproved = indicators.All(i => i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved);
        var anyRejected = indicators.Any(i => i.ApprovalStatus == QualityIndicatorApprovalStatus.Rejected);
        var anyPending = indicators.Any(i => i.ApprovalStatus == QualityIndicatorApprovalStatus.PendingApproval);

        var previousStatus = task.Status;

        if (allApproved)
        {
            // Tất cả APPROVED → tính theo số chỉ tiêu đã in (duyệt lại sau khi in không được kéo lùi về Chờ phát hành)
            task.Status = await ResolvePublishStatusAsync(task, indicators);
        }
        else if (anyRejected && !anyPending)
        {
            task.Status = QualityManagementStatus.Rejected;
        }
        else if (anyPending)
        {
            task.Status = QualityManagementStatus.PendingApproval;
        }

        await _taskRepository.UpdateAsync(task);

        // Lưu thông tin duyệt lên phiếu yêu cầu khi tất cả chỉ tiêu đã duyệt (giữ lần duyệt đầu)
        if (allApproved && previousStatus != QualityManagementStatus.PendingPublish)
        {
            var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);

            if (!testRequest.ApprovedDate.HasValue)
            {
                testRequest.ApprovedDate = DateTime.Now;
                testRequest.ApprovedByUserId = _currentUser.Id;
                testRequest.ApprovedByUserName = await _userNameProvider.GetUserNameAsync(_currentUser.Id);
                // Không cập nhật TestRequest.Status ở đây - cập nhật khi in / giao BPGN
                await _testRequestRepository.UpdateAsync(testRequest);
            }
        }
    }

    /// <summary>
    /// Cập nhật trạng thái task sau khi in kết quả.
    /// Đồng thời cập nhật TestRequest.Status = ReportPublished ngay khi có chỉ tiêu được in.
    /// </summary>
    public async Task UpdateTaskStatusAfterPrintAsync(QualityManagementTask task)
    {
        var allIndicators = await _indicatorRepository.GetListAsync(i => i.QualityManagementTaskId == task.Id);
        var filteredIndicators = await FilterForStatusCalculationAsync(allIndicators);

        var pendingApprovalIndicators = filteredIndicators
            .Where(i => i.ApprovalStatus == QualityIndicatorApprovalStatus.PendingApproval)
            .ToList();
        var approvedIndicators = filteredIndicators
            .Where(i => i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved)
            .ToList();

        // Dữ liệu cũ: còn chỉ tiêu chờ duyệt → giữ PendingApproval
        if (pendingApprovalIndicators.Any())
        {
            task.Status = QualityManagementStatus.PendingApproval;
            await _taskRepository.UpdateAsync(task);

            if (approvedIndicators.Any(i => i.IsPrinted))
            {
                await MarkTestRequestReportPublishedAsync(task.TestRequestId);
            }
            return;
        }

        if (!approvedIndicators.Any() || !approvedIndicators.Any(i => i.IsPrinted))
        {
            // Chưa in gì - giữ nguyên trạng thái
            return;
        }

        task.Status = await ResolvePublishStatusAsync(task, approvedIndicators);
        await _taskRepository.UpdateAsync(task);

        await MarkTestRequestReportPublishedAsync(task.TestRequestId);
    }

    /// <summary>
    /// Lọc các QualityManagementIndicator để tính status: loại các dòng cha có chỉ tiêu phụ trong cùng task,
    /// chỉ tính chỉ tiêu phụ và chỉ tiêu thường.
    /// </summary>
    public async Task<List<QualityManagementIndicator>> FilterForStatusCalculationAsync(
        List<QualityManagementIndicator> qualityIndicators)
    {
        if (!qualityIndicators.Any())
        {
            return qualityIndicators;
        }

        var labIndicatorIds = qualityIndicators.Select(qi => qi.LaboratoryTaskIndicatorId).Distinct().ToList();
        var labIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(li => labIndicatorIds.Contains(li.Id));
        var labIndicatorMap = labIndicators.ToDictionary(li => li.Id, li => li);

        var sampleIndicatorIds = labIndicators.Select(li => li.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id));
        var sampleIndicatorById = sampleIndicators.ToDictionary(si => si.Id);

        // Gồm cả chỉ tiêu đã xóa mềm — giữ cấu trúc combo của phiếu cũ
        var indicatorMap = await _snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            sampleIndicators.Select(si => si.IndicatorId).Distinct().ToList());

        // Dòng (mẫu + chỉ tiêu + PP + nền mẫu) để ghép cha/con (cha/con chỉ xét trong cùng 1 mẫu)
        var rows = new List<SubIndicatorParentMatcher.Row>();
        foreach (var qi in qualityIndicators)
        {
            if (!labIndicatorMap.TryGetValue(qi.LaboratoryTaskIndicatorId, out var labInd)) continue;
            if (!sampleIndicatorById.TryGetValue(labInd.TestRequestSampleIndicatorId, out var si)) continue;

            rows.Add(new SubIndicatorParentMatcher.Row(
                qi.Id,
                si.TestRequestSampleId,
                si.IndicatorId,
                indicatorMap.GetValueOrDefault(si.IndicatorId)?.ParentIndicatorId,
                labInd.MethodId,
                si.SpecimenTypeId));
        }

        var parentRowIdsWithSubs = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(rows);

        // Sub-indicator, standalone và dòng không tìm thấy mapping (edge case) giữ lại
        return qualityIndicators.Where(qi => !parentRowIdsWithSubs.Contains(qi.Id)).ToList();
    }

    /// <summary>
    /// Trạng thái phát hành khi tất cả chỉ tiêu đã duyệt: dựa vào số chỉ tiêu đã in
    /// so với tổng chỉ tiêu thực tế của phiếu yêu cầu (không chỉ QM indicators).
    /// </summary>
    private async Task<QualityManagementStatus> ResolvePublishStatusAsync(
        QualityManagementTask task, List<QualityManagementIndicator> approvedIndicators)
    {
        var printedCount = approvedIndicators.Count(i => i.IsPrinted);
        if (printedCount == 0)
        {
            return QualityManagementStatus.PendingPublish;
        }

        var totalExpected = await GetTotalActiveSampleIndicatorCountAsync(task.TestRequestId);
        return printedCount < totalExpected
            ? QualityManagementStatus.PartialPublished
            : QualityManagementStatus.FullyPublished;
    }

    private async Task<int> GetTotalActiveSampleIndicatorCountAsync(Guid testRequestId)
    {
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequestId);
        var sampleIds = samples.Select(s => s.Id).ToList();

        if (!sampleIds.Any()) return 0;

        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(
            si => sampleIds.Contains(si.TestRequestSampleId));

        // Gồm cả chỉ tiêu đã xóa mềm — giữ cấu trúc combo của phiếu cũ
        var indicatorMap = await _snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            sampleIndicators.Select(si => si.IndicatorId));

        var parentRowIds = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(sampleIndicators
            .Select(si => new SubIndicatorParentMatcher.Row(
                si.Id,
                si.TestRequestSampleId,
                si.IndicatorId,
                indicatorMap.GetValueOrDefault(si.IndicatorId)?.ParentIndicatorId,
                si.TestMethodId,
                si.SpecimenTypeId))
            .ToList());

        return sampleIndicators.Count(si => !parentRowIds.Contains(si.Id));
    }

    private async Task MarkTestRequestReportPublishedAsync(Guid testRequestId)
    {
        var testRequest = await _testRequestRepository.GetAsync(testRequestId);
        // Không kéo lùi phiếu đã hoàn thành / đã hủy, không đè "Chờ phê duyệt thay đổi" (duyệt thay đổi cần giữ trạng thái này)
        if (testRequest.Status is TestRequestStatus.ReportPublished
            or TestRequestStatus.Completed
            or TestRequestStatus.Cancelled
            or TestRequestStatus.PendingChangeApproval)
        {
            return;
        }

        testRequest.Status = TestRequestStatus.ReportPublished;
        testRequest.ReportPublishedDate = DateTime.Now;
        testRequest.ReportPublishedByUserId = _currentUser.Id;
        testRequest.ReportPublishedByUserName = await _userNameProvider.GetUserNameAsync(_currentUser.Id);
        await _testRequestRepository.UpdateAsync(testRequest);
    }
}
