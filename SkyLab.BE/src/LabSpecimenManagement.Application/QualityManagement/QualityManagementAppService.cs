using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.PublishedReports;
using LabSpecimenManagement.ResultForms;
using LabSpecimenManagement.TestRequests;
using LabSpecimenManagement.Testing;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
// Alias vì dự án có LabSpecimenManagement.Common.Exceptions.EntityNotFoundException riêng;
// repository.GetAsync throw loại của ABP nên phải trỏ đúng loại đó
using AbpEntityNotFoundException = Volo.Abp.Domain.Entities.EntityNotFoundException;

namespace LabSpecimenManagement.QualityManagement;

[Authorize]
public partial class QualityManagementAppService : ApplicationService, IQualityManagementAppService
{
    private SampleTrialManager TrialManager => LazyServiceProvider.LazyGetRequiredService<SampleTrialManager>();
    private SampleTrialAssigneeLookup TrialAssigneeLookup => LazyServiceProvider.LazyGetRequiredService<SampleTrialAssigneeLookup>();

    private readonly IRepository<QualityManagementTask, Guid> _taskRepository;
    private readonly IRepository<QualityManagementIndicator, Guid> _indicatorRepository;
    private readonly IRepository<QualityIndicatorStatusHistory, Guid> _historyRepository;
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly IRepository<IndicatorRejectionHistory, Guid> _rejectionHistoryRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly IRepository<Indicator, Guid> _masterIndicatorRepository;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;
    private readonly IRepository<TestMethod, Guid> _testMethodRepository;
    private readonly IRepository<Standard, Guid> _standardRepository;
    private readonly IRepository<StandardIndicator, Guid> _standardIndicatorRepository;
    private readonly IRepository<TestRequestChangeHistory, Guid> _changeHistoryRepository;
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly IUserNameProvider _userNameProvider;
    private readonly ITestRequestAppService _testRequestAppService;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly INotificationCreator _notificationCreator;
    private readonly IResultFormAppService _resultFormAppService;
    private readonly IRepository<IndicatorImage, Guid> _indicatorImageRepository;
    private readonly IPublishedReportRepository _publishedReportRepository;
    private readonly IRepository<Note, Guid> _noteRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;

    /// <summary>Snapshot master data cho chứng từ (đọc tên ưu tiên snapshot, tra master gồm cả bản ghi đã xóa mềm)</summary>
    private MasterDataSnapshotService Snapshot => LazyServiceProvider.LazyGetRequiredService<MasterDataSnapshotService>();
    private SampleResultPrintGuard PrintGuard => LazyServiceProvider.LazyGetRequiredService<SampleResultPrintGuard>();

    public QualityManagementAppService(
        IRepository<QualityManagementTask, Guid> taskRepository,
        IRepository<QualityManagementIndicator, Guid> indicatorRepository,
        IRepository<QualityIndicatorStatusHistory, Guid> historyRepository,
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        IRepository<IndicatorRejectionHistory, Guid> rejectionHistoryRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        IRepository<Indicator, Guid> masterIndicatorRepository,
        IRepository<Laboratory, Guid> laboratoryRepository,
        IRepository<Department, Guid> departmentRepository,
        IRepository<TestMethod, Guid> testMethodRepository,
        IRepository<Standard, Guid> standardRepository,
        IRepository<StandardIndicator, Guid> standardIndicatorRepository,
        IRepository<TestRequestChangeHistory, Guid> changeHistoryRepository,
        IRepository<IdentityUser, Guid> userRepository,
        IUserNameProvider userNameProvider,
        ITestRequestAppService testRequestAppService,
        IRepository<SpecimenType, Guid> specimenTypeRepository,
        INotificationCreator notificationCreator,
        IResultFormAppService resultFormAppService,
        IRepository<IndicatorImage, Guid> indicatorImageRepository,
        IPublishedReportRepository publishedReportRepository,
        IRepository<Note, Guid> noteRepository)
    {
        _taskRepository = taskRepository;
        _indicatorRepository = indicatorRepository;
        _historyRepository = historyRepository;
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _rejectionHistoryRepository = rejectionHistoryRepository;
        _testRequestRepository = testRequestRepository;
        _sampleRepository = sampleRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _masterIndicatorRepository = masterIndicatorRepository;
        _laboratoryRepository = laboratoryRepository;
        _departmentRepository = departmentRepository;
        _testMethodRepository = testMethodRepository;
        _standardRepository = standardRepository;
        _standardIndicatorRepository = standardIndicatorRepository;
        _changeHistoryRepository = changeHistoryRepository;
        _userRepository = userRepository;
        _userNameProvider = userNameProvider;
        _testRequestAppService = testRequestAppService;
        _specimenTypeRepository = specimenTypeRepository;
        _notificationCreator = notificationCreator;
        _resultFormAppService = resultFormAppService;
        _indicatorImageRepository = indicatorImageRepository;
        _publishedReportRepository = publishedReportRepository;
        _noteRepository = noteRepository;
    }

    public async Task<PagedResultDto<QualityManagementTaskDto>> GetListAsync(GetQualityManagementListInput input)
    {
        var query = await _taskRepository.GetQueryableAsync();

        // Filter by search — Bug #68: số HĐ hoặc tên QLKT (khớp cột QLKT: "Surname Name", trống thì UserName)
        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = NormalizeSpaces(input.Search).ToLower();

            var matchingUserIds = (await _userRepository.GetListAsync())
                .Where(u =>
                {
                    var fullName = NormalizeSpaces($"{u.Surname} {u.Name}");
                    if (fullName.Length == 0) fullName = u.UserName ?? string.Empty;
                    return fullName.ToLower().Contains(search);
                })
                .Select(u => u.Id)
                .ToList();

            var managedTestRequestIds = (await _laboratoryTaskRepository.GetQueryableAsync())
                .Where(lt => lt.TechnicalManagerIds.Any(id => matchingUserIds.Contains(id)))
                .Select(lt => lt.TestRequestId);

            query = query.Where(t =>
                (t.ContractNumber != null && t.ContractNumber.ToLower().Contains(search)) ||
                managedTestRequestIds.Contains(t.TestRequestId));
        }

        // Filter by status
        if (input.Status.HasValue)
        {
            query = query.Where(t => t.Status == input.Status.Value);
        }

        // Filter by task type
        if (input.TaskType.HasValue)
        {
            query = query.Where(t => t.TaskType == input.TaskType.Value);
        }

        // Filter by date range (dynamic based on DateFilterField)
        if (input.FromDate.HasValue || input.ToDate.HasValue)
        {
            var dateFilterField = input.DateFilterField?.ToLower();
            var fromDate = input.FromDate;
            var toDate = input.ToDate;
            var toDateEnd = toDate.HasValue ? toDate.Value.Date.AddDays(1) : (DateTime?)null;

            if (dateFilterField == "requestcompletiondate")
            {
                if (fromDate.HasValue)
                    query = query.Where(t => t.RequestCompletionDate >= fromDate.Value);
                if (toDateEnd.HasValue)
                    query = query.Where(t => t.RequestCompletionDate < toDateEnd.Value);
            }
            else if (dateFilterField == "contractdate")
            {
                var trDateQuery = await _testRequestRepository.GetQueryableAsync();
                if (fromDate.HasValue)
                    trDateQuery = trDateQuery.Where(tr => tr.ContractDate >= fromDate.Value);
                if (toDateEnd.HasValue)
                    trDateQuery = trDateQuery.Where(tr => tr.ContractDate < toDateEnd.Value);
                var matchingIds = trDateQuery.Select(tr => tr.Id);
                query = query.Where(t => matchingIds.Contains(t.TestRequestId));
            }
            else if (dateFilterField == "latestapprovaldate")
            {
                var indQuery = await _indicatorRepository.GetQueryableAsync();
                if (fromDate.HasValue)
                    query = query.Where(t => indQuery
                        .Where(i => i.QualityManagementTaskId == t.Id && i.IsPrinted && i.PrintedDate.HasValue)
                        .Max(i => (DateTime?)i.PrintedDate) >= fromDate.Value);
                if (toDateEnd.HasValue)
                    query = query.Where(t => indQuery
                        .Where(i => i.QualityManagementTaskId == t.Id && i.IsPrinted && i.PrintedDate.HasValue)
                        .Max(i => (DateTime?)i.PrintedDate) < toDateEnd.Value);
            }
            else if (dateFilterField == "latestindicatorapprovaldate")
            {
                var indQuery = await _indicatorRepository.GetQueryableAsync();
                if (fromDate.HasValue)
                    query = query.Where(t => indQuery
                        .Where(i => i.QualityManagementTaskId == t.Id
                            && i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved
                            && i.ApprovalDate.HasValue)
                        .Max(i => (DateTime?)i.ApprovalDate) >= fromDate.Value);
                if (toDateEnd.HasValue)
                    query = query.Where(t => indQuery
                        .Where(i => i.QualityManagementTaskId == t.Id
                            && i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved
                            && i.ApprovalDate.HasValue)
                        .Max(i => (DateTime?)i.ApprovalDate) < toDateEnd.Value);
            }
            else
            {
                var trDateQuery = await _testRequestRepository.GetQueryableAsync();
                if (fromDate.HasValue)
                    trDateQuery = trDateQuery.Where(tr => tr.UnderReviewDate >= fromDate.Value);
                if (toDateEnd.HasValue)
                    trDateQuery = trDateQuery.Where(tr => tr.UnderReviewDate < toDateEnd.Value);
                var matchingIds = trDateQuery.Select(tr => tr.Id);
                query = query.Where(t => matchingIds.Contains(t.TestRequestId));
            }
        }

        // Filter overdue: RequestCompletionDate - Now <= 2 days and not HandedOver
        if (input.IsOverdue == true)
        {
            var now = DateTime.Now;
            query = query.Where(t =>
                t.RequestCompletionDate.HasValue &&
                (t.RequestCompletionDate.Value - now).TotalDays <= 2 &&
                t.Status != QualityManagementStatus.HandedOver);
        }

        // Filter by RequestCompletionDate range (Ngày YC xong)
        if (input.RequestCompletionDateFrom.HasValue)
        {
            query = query.Where(t => t.RequestCompletionDate >= input.RequestCompletionDateFrom.Value);
        }
        if (input.RequestCompletionDateTo.HasValue)
        {
            query = query.Where(t => t.RequestCompletionDate <= input.RequestCompletionDateTo.Value);
        }

        // Filter by LaboratoryIds (task chứa ít nhất 1 indicator thuộc lab được chọn)
        if (input.LaboratoryIds != null && input.LaboratoryIds.Count > 0)
        {
            var labTaskQuery = await _laboratoryTaskRepository.GetQueryableAsync();
            var taskIdsWithLab = labTaskQuery
                .Where(lt => input.LaboratoryIds.Contains(lt.LaboratoryId))
                .Select(lt => lt.TestRequestId)
                .Distinct();
            query = query.Where(t => taskIdsWithLab.Contains(t.TestRequestId));
        }

        var totalCount = query.Count();

        // Join TestRequest to get ContractDate for sorting
        var trQueryable = await _testRequestRepository.GetQueryableAsync();
        var joinedQuery = query.Join(
            trQueryable,
            t => t.TestRequestId,
            tr => tr.Id,
            (t, tr) => new { Task = t, ContractDate = tr.ContractDate, UnderReviewDate = tr.UnderReviewDate });

        // Sorting
        var sortingKey = string.IsNullOrWhiteSpace(input.Sorting) ? SortingFields.ContractDateDesc : input.Sorting.ToLower();
        var indicatorQueryable = await _indicatorRepository.GetQueryableAsync();
        var sortedQuery = sortingKey switch
        {
            SortingFields.ContractNumber => joinedQuery.OrderBy(x => x.Task.ContractNumber),
            SortingFields.ContractNumberDesc => joinedQuery.OrderByDescending(x => x.Task.ContractNumber),
            SortingFields.TransferDate => joinedQuery.OrderBy(x => x.UnderReviewDate),
            SortingFields.TransferDateDesc => joinedQuery.OrderByDescending(x => x.UnderReviewDate),
            SortingFields.RequestCompletionDate => joinedQuery.OrderBy(x => x.Task.RequestCompletionDate),
            SortingFields.RequestCompletionDateDesc => joinedQuery.OrderByDescending(x => x.Task.RequestCompletionDate),
            SortingFields.Status => joinedQuery.OrderBy(x => x.Task.Status),
            SortingFields.StatusDesc => joinedQuery.OrderByDescending(x => x.Task.Status),
            SortingFields.ContractDate => joinedQuery.OrderBy(x => x.ContractDate),
            SortingFields.ContractDateDesc => joinedQuery.OrderByDescending(x => x.ContractDate),
            SortingFields.LatestApprovalDate => joinedQuery
                .OrderByDescending(x => indicatorQueryable.Any(i => i.QualityManagementTaskId == x.Task.Id && i.IsPrinted))
                .ThenBy(x => indicatorQueryable
                    .Where(i => i.QualityManagementTaskId == x.Task.Id && i.IsPrinted && i.PrintedDate.HasValue)
                    .Max(i => (DateTime?)i.PrintedDate)),
            SortingFields.LatestApprovalDateDesc => joinedQuery
                .OrderByDescending(x => indicatorQueryable.Any(i => i.QualityManagementTaskId == x.Task.Id && i.IsPrinted))
                .ThenByDescending(x => indicatorQueryable
                    .Where(i => i.QualityManagementTaskId == x.Task.Id && i.IsPrinted && i.PrintedDate.HasValue)
                    .Max(i => (DateTime?)i.PrintedDate)),
            SortingFields.LatestIndicatorApprovalDate => joinedQuery
                .OrderByDescending(x => indicatorQueryable.Any(i => i.QualityManagementTaskId == x.Task.Id
                    && i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved))
                .ThenBy(x => indicatorQueryable
                    .Where(i => i.QualityManagementTaskId == x.Task.Id
                        && i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved
                        && i.ApprovalDate.HasValue)
                    .Max(i => (DateTime?)i.ApprovalDate)),
            SortingFields.LatestIndicatorApprovalDateDesc => joinedQuery
                .OrderByDescending(x => indicatorQueryable.Any(i => i.QualityManagementTaskId == x.Task.Id
                    && i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved))
                .ThenByDescending(x => indicatorQueryable
                    .Where(i => i.QualityManagementTaskId == x.Task.Id
                        && i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved
                        && i.ApprovalDate.HasValue)
                    .Max(i => (DateTime?)i.ApprovalDate)),
            _ => joinedQuery.OrderByDescending(x => x.ContractDate)
        };

        // Pagination
        var tasks = sortedQuery
            .Select(x => x.Task)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        var dtos = await MapToListDtosAsync(tasks);

        return new PagedResultDto<QualityManagementTaskDto>(totalCount, dtos);
    }

    public async Task<QualityManagementTaskDto> GetAsync(Guid id)
    {
        var task = await _taskRepository.GetAsync(id);
        return await MapToDetailDtoAsync(task);
    }

    public async Task<QualityManagementTaskDto> GetFullDetailAsync(Guid id)
    {
        var task = await _taskRepository.GetAsync(id);
        var dto = await MapToDetailDtoAsync(task);
        dto.AllIndicators = await MapAllIndicatorsToDtoAsync(task);
        dto.NotReadyToPrintSampleIds = (await PrintGuard.GetNotReadySampleIdsAsync(task.TestRequestId)).ToList();
        return dto;
    }

    public async Task<QualityManagementStatisticsDto> GetStatisticsAsync()
    {
        var tasks = await _taskRepository.GetListAsync();
        var now = DateTime.Now;

        return new QualityManagementStatisticsDto
        {
            PendingApprovalCount = tasks.Count(t => t.Status == QualityManagementStatus.PendingApproval),
            OverdueCount = tasks.Count(t =>
                t.RequestCompletionDate.HasValue &&
                (t.RequestCompletionDate.Value - now).TotalDays <= 2 &&
                t.Status != QualityManagementStatus.HandedOver),
            PendingPublishCount = tasks.Count(t => t.Status == QualityManagementStatus.PendingPublish),
            PublishedCount = tasks.Count(t =>
                t.Status == QualityManagementStatus.PartialPublished ||
                t.Status == QualityManagementStatus.FullyPublished)
        };
    }

    public async Task<QualityManagementIndicatorDto> ApproveIndicatorAsync(Guid indicatorId)
    {
        var indicator = await _indicatorRepository.GetAsync(indicatorId);

        if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.PendingApproval)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ tiêu này không ở trạng thái chờ phê duyệt.", "indicator");
        }

        var oldStatus = indicator.ApprovalStatus;

        // Update QualityManagementIndicator
        indicator.ApprovalStatus = QualityIndicatorApprovalStatus.Approved;
        indicator.ApprovalDate = DateTime.Now;
        indicator.ApprovedById = CurrentUser.Id;
        await _indicatorRepository.UpdateAsync(indicator);

        // Create history
        await _historyRepository.InsertAsync(new QualityIndicatorStatusHistory(
            GuidGenerator.Create(),
            indicator.Id,
            oldStatus,
            QualityIndicatorApprovalStatus.Approved,
            null
        ));

        // Update task status
        await UpdateTaskStatusAsync(indicator.QualityManagementTaskId);

        // Notify QLKT about result approved (Case 7)
        var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
        var labTask = await _laboratoryTaskRepository.GetAsync(labIndicator.LaboratoryTaskId);
        var testRequest = await _testRequestRepository.GetAsync(labTask.TestRequestId);
        var sampleIndicator = await _sampleIndicatorRepository.FindAsync(labIndicator.TestRequestSampleIndicatorId);
        var sample = sampleIndicator != null ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId) : null;
        var masterIndicator = sampleIndicator != null ? await _masterIndicatorRepository.FindAsync(sampleIndicator.IndicatorId) : null;
        var method = labIndicator.MethodId.HasValue ? await _testMethodRepository.FindAsync(labIndicator.MethodId.Value) : null;
        var qualityManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý chất lượng";

        if (labTask.TechnicalManagerIds.Count > 0)
        {
            foreach (var managerId in labTask.TechnicalManagerIds)
            {
                await _notificationCreator.NotifyResultApprovedByQualityManagerAsync(
                    managerId,
                    testRequest.ContractNumber ?? labTask.ContractNumber ?? "",
                    labTask.TestRequestId,
                    qualityManagerName,
                    sample?.SampleName,
                    MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, masterIndicator?.Name),
                    method?.Name);
            }
        }

        // CC: Notify SampleReceiver (test request creator)
        if (testRequest.CreatorId.HasValue)
        {
            await _notificationCreator.NotifyResultApprovedToSampleReceiverAsync(
                testRequest.CreatorId.Value,
                testRequest.ContractNumber ?? labTask.ContractNumber ?? "",
                labTask.TestRequestId,
                qualityManagerName,
                sample?.SampleName,
                MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, masterIndicator?.Name),
                method?.Name
            );
        }

        return await MapIndicatorToDto(indicator);
    }

    public async Task<QualityManagementIndicatorDto> RejectIndicatorAsync(Guid indicatorId, string reason)
    {
        // Bug #69: trim + validate ≥ 10 ký tự
        reason = NormalizeRejectReason(reason);

        var indicator = await _indicatorRepository.GetAsync(indicatorId);

        if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.PendingApproval &&
            indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ tiêu này không ở trạng thái chờ phê duyệt hoặc đã phê duyệt.", "indicator");
        }

        var oldStatus = indicator.ApprovalStatus;

        // Update QualityManagementIndicator
        indicator.ApprovalStatus = QualityIndicatorApprovalStatus.Rejected;
        indicator.ApprovalDate = DateTime.Now;
        indicator.ApprovedById = CurrentUser.Id;
        indicator.RejectionReason = reason;
        // Trả lại KQ đã in → bắt buộc in lại sau khi duyệt lại (giữ nguyên PrintedDate)
        indicator.IsPrinted = false;
        await _indicatorRepository.UpdateAsync(indicator);

        // Create history
        await _historyRepository.InsertAsync(new QualityIndicatorStatusHistory(
            GuidGenerator.Create(),
            indicator.Id,
            oldStatus,
            QualityIndicatorApprovalStatus.Rejected,
            reason
        ));

        // Sync to LaboratoryTaskIndicator
        var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
        labIndicator.ApprovalStatus = IndicatorApprovalStatus.Rejected;
        labIndicator.RejectionReason = reason;
        labIndicator.IsSentToQuality = false; // Reset để QLKT có thể gửi lại sau khi KTV sửa
        labIndicator.IsRejectedByQuality = true;
        await _laboratoryTaskIndicatorRepository.UpdateAsync(labIndicator);
        // Mọi mẫu thử của chỉ tiêu cũng bị từ chối (QLCL) → QLKT xử lý lại
        await TrialManager.RejectByQualityAsync(labIndicator.Id, reason);

        // Add to rejection history
        await _rejectionHistoryRepository.InsertAsync(new IndicatorRejectionHistory(
            GuidGenerator.Create(),
            labIndicator.Id,
            reason,
            CurrentUser.Id ?? Guid.Empty,
            Clock.Now
        ));

        // Update LaboratoryTask status to PendingApproval (QLCL từ chối → chờ QLKT xử lý)
        var labTask = await _laboratoryTaskRepository.GetAsync(labIndicator.LaboratoryTaskId);
        labTask.Status = LaboratoryTaskStatus.WaitingApproval;
        labTask.ResultRejectionReason = reason;
        await _laboratoryTaskRepository.UpdateAsync(labTask);

        // Update QualityManagementTask status
        await UpdateTaskStatusAsync(indicator.QualityManagementTaskId);

        // Notify QLKT about result rejected (Case 4 & 5)
        if (labTask.TechnicalManagerIds.Count > 0)
        {
            var testRequest = await _testRequestRepository.GetAsync(labTask.TestRequestId);
            var sampleIndicator = await _sampleIndicatorRepository.FindAsync(labIndicator.TestRequestSampleIndicatorId);
            var sample = sampleIndicator != null ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId) : null;
            var masterIndicator = sampleIndicator != null ? await _masterIndicatorRepository.FindAsync(sampleIndicator.IndicatorId) : null;
            var method = labIndicator.MethodId.HasValue ? await _testMethodRepository.FindAsync(labIndicator.MethodId.Value) : null;

            var qualityManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý chất lượng";

            foreach (var managerId in labTask.TechnicalManagerIds)
            {
                await _notificationCreator.NotifyResultRejectedByQualityManagerAsync(
                    managerId,
                    testRequest.ContractNumber ?? labTask.ContractNumber ?? "",
                    labTask.TestRequestId,
                    qualityManagerName,
                    1, // Single rejection
                    sample?.SampleName,
                    MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, masterIndicator?.Name),
                    method?.Name);
            }
        }

        return await MapIndicatorToDto(indicator);
    }

    public async Task<BulkApproveIndicatorsResultDto> BulkApproveIndicatorsAsync(List<Guid> indicatorIds)
    {
        var result = new BulkApproveIndicatorsResultDto();

        foreach (var indicatorId in indicatorIds)
        {
            try
            {
                var indicator = await _indicatorRepository.FindAsync(indicatorId);
                if (indicator == null)
                {
                    result.FailedCount++;
                    result.FailedIndicators.Add($"Không tìm thấy chỉ tiêu {indicatorId}");
                    continue;
                }

                if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.PendingApproval)
                {
                    result.FailedCount++;
                    result.FailedIndicators.Add($"Chỉ tiêu không ở trạng thái chờ phê duyệt");
                    continue;
                }

                var oldStatus = indicator.ApprovalStatus;

                // Update QualityManagementIndicator
                indicator.ApprovalStatus = QualityIndicatorApprovalStatus.Approved;
                indicator.ApprovalDate = DateTime.Now;
                indicator.ApprovedById = CurrentUser.Id;
                await _indicatorRepository.UpdateAsync(indicator);

                // Create history
                await _historyRepository.InsertAsync(new QualityIndicatorStatusHistory(
                    GuidGenerator.Create(),
                    indicator.Id,
                    oldStatus,
                    QualityIndicatorApprovalStatus.Approved,
                    null
                ));

                // Update task status
                await UpdateTaskStatusAsync(indicator.QualityManagementTaskId);

                // Notify QLKT about result approved (Case 7)
                var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
                var labTask = await _laboratoryTaskRepository.GetAsync(labIndicator.LaboratoryTaskId);
                var testRequest = await _testRequestRepository.GetAsync(labTask.TestRequestId);
                var sampleIndicator = await _sampleIndicatorRepository.FindAsync(labIndicator.TestRequestSampleIndicatorId);
                var sample = sampleIndicator != null ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId) : null;
                var masterIndicator = sampleIndicator != null ? await _masterIndicatorRepository.FindAsync(sampleIndicator.IndicatorId) : null;
                var method = labIndicator.MethodId.HasValue ? await _testMethodRepository.FindAsync(labIndicator.MethodId.Value) : null;
                var qualityManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý chất lượng";

                if (labTask.TechnicalManagerIds.Count > 0)
                {
                    foreach (var managerId in labTask.TechnicalManagerIds)
                    {
                        await _notificationCreator.NotifyResultApprovedByQualityManagerAsync(
                            managerId,
                            testRequest.ContractNumber ?? labTask.ContractNumber ?? "",
                            labTask.TestRequestId,
                            qualityManagerName,
                            sample?.SampleName,
                            MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, masterIndicator?.Name),
                            method?.Name);
                    }
                }

                // CC: Notify SampleReceiver (test request creator)
                if (testRequest.CreatorId.HasValue)
                {
                    await _notificationCreator.NotifyResultApprovedToSampleReceiverAsync(
                        testRequest.CreatorId.Value,
                        testRequest.ContractNumber ?? labTask.ContractNumber ?? "",
                        labTask.TestRequestId,
                        qualityManagerName,
                        sample?.SampleName,
                        MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, masterIndicator?.Name),
                        method?.Name
                    );
                }

                result.SuccessCount++;
                result.ApprovedIndicators.Add(await MapIndicatorToDto(indicator));
            }
            catch (Exception ex)
            {
                result.FailedCount++;
                result.FailedIndicators.Add($"Lỗi khi duyệt chỉ tiêu: {ex.Message}");
            }
        }

        return result;
    }

    public async Task<BulkRejectIndicatorsResultDto> BulkRejectIndicatorsAsync(List<Guid> indicatorIds, string reason)
    {
        // Bug #69: trim + validate ≥ 10 ký tự
        reason = NormalizeRejectReason(reason);

        var result = new BulkRejectIndicatorsResultDto();

        foreach (var indicatorId in indicatorIds)
        {
            try
            {
                var indicator = await _indicatorRepository.FindAsync(indicatorId);
                if (indicator == null)
                {
                    result.FailedCount++;
                    result.FailedIndicators.Add($"Không tìm thấy chỉ tiêu {indicatorId}");
                    continue;
                }

                if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.PendingApproval &&
                    indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
                {
                    result.FailedCount++;
                    result.FailedIndicators.Add($"Chỉ tiêu không ở trạng thái hợp lệ để từ chối");
                    continue;
                }

                var oldStatus = indicator.ApprovalStatus;

                // Update QualityManagementIndicator
                indicator.ApprovalStatus = QualityIndicatorApprovalStatus.Rejected;
                indicator.ApprovalDate = DateTime.Now;
                indicator.ApprovedById = CurrentUser.Id;
                indicator.RejectionReason = reason;
                // Trả lại KQ đã in → bắt buộc in lại sau khi duyệt lại (giữ nguyên PrintedDate)
                indicator.IsPrinted = false;
                await _indicatorRepository.UpdateAsync(indicator);

                // Create history
                await _historyRepository.InsertAsync(new QualityIndicatorStatusHistory(
                    GuidGenerator.Create(),
                    indicator.Id,
                    oldStatus,
                    QualityIndicatorApprovalStatus.Rejected,
                    reason
                ));

                // Sync to LaboratoryTaskIndicator
                var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
                labIndicator.ApprovalStatus = IndicatorApprovalStatus.Rejected;
                labIndicator.RejectionReason = reason;
                labIndicator.IsSentToQuality = false;
                labIndicator.IsRejectedByQuality = true;
                await _laboratoryTaskIndicatorRepository.UpdateAsync(labIndicator);
                await TrialManager.RejectByQualityAsync(labIndicator.Id, reason);

                // Add to rejection history
                await _rejectionHistoryRepository.InsertAsync(new IndicatorRejectionHistory(
                    GuidGenerator.Create(),
                    labIndicator.Id,
                    reason,
                    CurrentUser.Id ?? Guid.Empty,
                    Clock.Now
                ));

                // Update LaboratoryTask status to PendingApproval (QLCL từ chối → chờ QLKT xử lý)
                var labTask = await _laboratoryTaskRepository.GetAsync(labIndicator.LaboratoryTaskId);
                labTask.Status = LaboratoryTaskStatus.WaitingApproval;
                labTask.ResultRejectionReason = reason;
                await _laboratoryTaskRepository.UpdateAsync(labTask);

                // Update QualityManagementTask status
                await UpdateTaskStatusAsync(indicator.QualityManagementTaskId);

                // Notify QLKT about result rejected
                if (labTask.TechnicalManagerIds.Count > 0)
                {
                    var testRequest = await _testRequestRepository.GetAsync(labTask.TestRequestId);
                    var sampleIndicator = await _sampleIndicatorRepository.FindAsync(labIndicator.TestRequestSampleIndicatorId);
                    var sample = sampleIndicator != null ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId) : null;
                    var masterIndicator = sampleIndicator != null ? await _masterIndicatorRepository.FindAsync(sampleIndicator.IndicatorId) : null;
                    var method = labIndicator.MethodId.HasValue ? await _testMethodRepository.FindAsync(labIndicator.MethodId.Value) : null;

                    var qualityManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý chất lượng";

                    foreach (var managerId in labTask.TechnicalManagerIds)
                    {
                        await _notificationCreator.NotifyResultRejectedByQualityManagerAsync(
                            managerId,
                            testRequest.ContractNumber ?? labTask.ContractNumber ?? "",
                            labTask.TestRequestId,
                            qualityManagerName,
                            1,
                            sample?.SampleName,
                            MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, masterIndicator?.Name),
                            method?.Name);
                    }
                }

                result.SuccessCount++;
                result.RejectedIndicators.Add(await MapIndicatorToDto(indicator));
            }
            catch (Exception ex)
            {
                result.FailedCount++;
                result.FailedIndicators.Add($"Lỗi khi từ chối chỉ tiêu: {ex.Message}");
            }
        }

        return result;
    }

    public async Task<QualityManagementIndicatorDto> UpdateIndicatorStandardAsync(Guid indicatorId, Guid? standardId)
    {
        var indicator = await _indicatorRepository.GetAsync(indicatorId);

        indicator.StandardId = standardId;

        // Auto-fill reference limit if standard is selected
        if (standardId.HasValue)
        {
            var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
            var sampleIndicator = await _sampleIndicatorRepository.GetAsync(labIndicator.TestRequestSampleIndicatorId);
            var sample = await _sampleRepository.GetAsync(sampleIndicator.TestRequestSampleId);

            // Try to find matching StandardIndicator
            StandardIndicator? standardIndicator = null;

            if (labIndicator.MethodId.HasValue)
            {
                // First try with exact method + specimenType match
                standardIndicator = await _standardIndicatorRepository.FirstOrDefaultAsync(si =>
                    si.StandardId == standardId.Value &&
                    si.IndicatorId == sampleIndicator.IndicatorId &&
                    si.TestMethodId == labIndicator.MethodId.Value &&
                    (!sample.SpecimenTypeId.HasValue || !si.SpecimenTypeId.HasValue || si.SpecimenTypeId == sample.SpecimenTypeId.Value));
            }

            // If not found with method, try matching by indicator + specimenType only
            if (standardIndicator == null)
            {
                standardIndicator = await _standardIndicatorRepository.FirstOrDefaultAsync(si =>
                    si.StandardId == standardId.Value &&
                    si.IndicatorId == sampleIndicator.IndicatorId &&
                    (!sample.SpecimenTypeId.HasValue || !si.SpecimenTypeId.HasValue || si.SpecimenTypeId == sample.SpecimenTypeId.Value));
            }

            if (standardIndicator != null)
            {
                indicator.ReferenceLimit = $"{standardIndicator.ComparisonOperator} {standardIndicator.AllowedLimit}";
            }
            else
            {
                // No matching indicator found in this standard
                indicator.ReferenceLimit = null;
            }
        }
        else
        {
            indicator.ReferenceLimit = null;
        }

        await _indicatorRepository.UpdateAsync(indicator);

        return await MapIndicatorToDto(indicator);
    }

    public async Task<List<QualityIndicatorStatusHistoryDto>> GetIndicatorHistoryAsync(Guid indicatorId)
    {
        var histories = await _historyRepository.GetListAsync(h => h.QualityManagementIndicatorId == indicatorId);
        var orderedHistories = histories.OrderByDescending(x => x.CreationTime).ToList();

        var indicator = await _indicatorRepository.GetAsync(indicatorId);
        var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
        var sampleIndicator = await _sampleIndicatorRepository.GetAsync(labIndicator.TestRequestSampleIndicatorId);
        // Snapshot trước, master (gồm cả đã xóa mềm) sau — chỉ tiêu bị xóa vẫn xem được lịch sử
        var masterIndicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);
        var indicatorCode = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorCode, masterIndicator?.Code) ?? string.Empty;
        var indicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, masterIndicator?.Name) ?? string.Empty;
        var indicatorFormattedName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorFormattedName, masterIndicator?.FormattedName);

        // Batch fetch user names
        var userNames = await _userNameProvider.GetUserNamesAsync(orderedHistories.Select(h => h.CreatorId));

        return orderedHistories.Select(h => new QualityIndicatorStatusHistoryDto
        {
            Id = h.Id,
            QualityManagementIndicatorId = h.QualityManagementIndicatorId,
            IndicatorCode = indicatorCode,
            IndicatorName = indicatorName,
            IndicatorFormattedName = indicatorFormattedName,
            OldStatus = h.OldStatus,
            NewStatus = h.NewStatus,
            Comment = h.Comment,
            CreationTime = h.CreationTime,
            CreatorId = h.CreatorId,
            CreatorName = h.CreatorId.HasValue && userNames.TryGetValue(h.CreatorId.Value, out var name) ? name : ""
        }).ToList();
    }

    public async Task<TaskHistoryResponseDto> GetTaskHistoryAsync(Guid taskId)
    {
        var task = await _taskRepository.GetAsync(taskId);
        var response = new TaskHistoryResponseDto
        {
            TaskType = task.TaskType
        };

        if (task.TaskType == QualityTaskType.ChangeApproval)
        {
            // Get ALL change histories for this TestRequest (not just the linked batch)
            var allChangeHistories = await _changeHistoryRepository.GetListAsync(
                c => c.TestRequestId == task.TestRequestId);

            // Group change histories by batch (using CreationTime - changes in same transaction have same time)
            // Using a tolerance of 1 second to group changes in the same batch
            var batches = new List<(DateTime BatchTime, List<TestRequestChangeHistory> Changes)>();

            foreach (var ch in allChangeHistories.OrderBy(x => x.CreationTime))
            {
                var existingBatch = batches.FirstOrDefault(b =>
                    Math.Abs((b.BatchTime - ch.CreationTime).TotalSeconds) < 1);

                if (existingBatch.Changes != null)
                {
                    existingBatch.Changes.Add(ch);
                }
                else
                {
                    batches.Add((ch.CreationTime, new List<TestRequestChangeHistory> { ch }));
                }
            }

            // Batch fetch all user names upfront
            var allUserIds = allChangeHistories
                .SelectMany(ch => new[] { ch.CreatorId, ch.ApprovedById })
                .ToList();
            var userCache = await _userNameProvider.GetUserNamesAsync(allUserIds);

            // Build ChangeHistoryBatches (new grouped format)
            foreach (var batch in batches.OrderByDescending(b => b.BatchTime))
            {
                var firstChange = batch.Changes.First();

                // Get creator name from cache
                var creatorName = firstChange.CreatorId.HasValue && userCache.TryGetValue(firstChange.CreatorId.Value, out var cn) ? cn : "";

                // Get approver name from cache
                var approvedByName = firstChange.ApprovedById.HasValue && userCache.TryGetValue(firstChange.ApprovedById.Value, out var an) ? an : "";

                // Determine action based on status
                var action = firstChange.ApprovalStatus switch
                {
                    ChangeApprovalStatus.Pending => "Yêu cầu thay đổi",
                    ChangeApprovalStatus.Approved => "Đã phê duyệt",
                    ChangeApprovalStatus.Rejected => "Đã từ chối",
                    _ => "Không xác định"
                };

                var batchDto = new ChangeApprovalBatchDto
                {
                    CreationTime = batch.BatchTime,
                    CreatorId = firstChange.CreatorId,
                    CreatorName = creatorName,
                    Status = firstChange.ApprovalStatus,
                    Action = action,
                    ApprovalDate = firstChange.ApprovalDate,
                    ApprovedById = firstChange.ApprovedById,
                    ApprovedByName = approvedByName,
                    RejectionReason = firstChange.RejectionReason,
                    Fields = batch.Changes.Select(ch => new ChangeApprovalFieldDto
                    {
                        Id = ch.Id,
                        FieldName = ch.FieldName,
                        OldValue = ch.OldValue,
                        NewValue = ch.NewValue
                    }).ToList()
                };

                response.ChangeHistoryBatches.Add(batchDto);
            }

            // Also populate legacy ChangeHistories for backward compatibility (ALL records from ALL batches)
            foreach (var ch in allChangeHistories.OrderByDescending(x => x.CreationTime))
            {
                var creatorName = "";
                if (ch.CreatorId.HasValue && userCache.TryGetValue(ch.CreatorId.Value, out var name))
                {
                    creatorName = name;
                }

                var approvedByName = "";
                if (ch.ApprovedById.HasValue && userCache.TryGetValue(ch.ApprovedById.Value, out var approverName))
                {
                    approvedByName = approverName;
                }

                var action = ch.ApprovalStatus switch
                {
                    ChangeApprovalStatus.Pending => "Yêu cầu thay đổi",
                    ChangeApprovalStatus.Approved => "Đã phê duyệt",
                    ChangeApprovalStatus.Rejected => "Đã từ chối",
                    _ => "Không xác định"
                };

                response.ChangeHistories.Add(new ChangeApprovalHistoryDto
                {
                    Id = ch.Id,
                    Action = action,
                    Status = ch.ApprovalStatus,
                    FieldName = ch.FieldName,
                    OldValue = ch.OldValue,
                    NewValue = ch.NewValue,
                    RejectionReason = ch.RejectionReason,
                    CreationTime = ch.CreationTime,
                    CreatorId = ch.CreatorId,
                    CreatorName = creatorName,
                    ApprovalDate = ch.ApprovalDate,
                    ApprovedById = ch.ApprovedById,
                    ApprovedByName = approvedByName
                });
            }
        }
        else
        {
            // Get indicator status history for ResultApproval
            var indicators = await _indicatorRepository.GetListAsync(i => i.QualityManagementTaskId == taskId);
            var indicatorIds = indicators.Select(i => i.Id).ToList();

            var histories = await _historyRepository.GetListAsync(h => indicatorIds.Contains(h.QualityManagementIndicatorId));

            // Batch fetch all user names for histories
            var historyUserNames = await _userNameProvider.GetUserNamesAsync(histories.Select(h => h.CreatorId));

            // Group histories by indicator
            var groupedHistories = histories.GroupBy(h => h.QualityManagementIndicatorId);

            foreach (var group in groupedHistories)
            {
                var indicator = indicators.First(i => i.Id == group.Key);
                var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
                var sampleIndicator = await _sampleIndicatorRepository.GetAsync(labIndicator.TestRequestSampleIndicatorId);
                var sample = await _sampleRepository.GetAsync(sampleIndicator.TestRequestSampleId);
                var masterIndicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);
                var indicatorCode = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorCode, masterIndicator?.Code) ?? string.Empty;
                var indicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, masterIndicator?.Name) ?? string.Empty;
                var indicatorFormattedName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorFormattedName, masterIndicator?.FormattedName);

                var indicatorHistoryDto = new QualityTaskHistoryDto
                {
                    IndicatorId = indicator.Id,
                    IndicatorCode = indicatorCode,
                    IndicatorName = indicatorName,
                    IndicatorFormattedName = indicatorFormattedName,
                    SampleCode = sample.SampleCode,
                    SampleName = sample.SampleName
                };

                foreach (var h in group.OrderByDescending(x => x.CreationTime))
                {
                    var creatorName = h.CreatorId.HasValue && historyUserNames.TryGetValue(h.CreatorId.Value, out var name) ? name : "";

                    indicatorHistoryDto.Histories.Add(new QualityIndicatorStatusHistoryDto
                    {
                        Id = h.Id,
                        QualityManagementIndicatorId = h.QualityManagementIndicatorId,
                        IndicatorCode = indicatorCode,
                        IndicatorName = indicatorName,
                        IndicatorFormattedName = indicatorFormattedName,
                        OldStatus = h.OldStatus,
                        NewStatus = h.NewStatus,
                        Comment = h.Comment,
                        CreationTime = h.CreationTime,
                        CreatorId = h.CreatorId,
                        CreatorName = creatorName
                    });
                }

                response.IndicatorHistories.Add(indicatorHistoryDto);
            }
        }

        return response;
    }

    /// <summary>
    /// Resolve ngày in theo Lab: mỗi lab có ngày in riêng, lock lần đầu.
    /// Mixed 2-lab → lấy Max(ngày của các lab).
    /// Validate: nếu printDate nằm trong khoảng ngày thử nghiệm [Min(TestDate), Max(SubmitDate)] → dùng Max(SubmitDate).
    /// Returns: (printDate cho {{CurrentDate}}, perLabDates để set PrintedDate đúng cho từng indicator, indicatorLabMap)
    /// </summary>
    private async Task<(DateTime PrintDate, Dictionary<Guid, DateTime> PerLabDates, Dictionary<Guid, Guid> IndicatorLabMap)> ResolvePrintDateByLabAsync(
        Guid taskId, List<Guid> indicatorIds)
    {
        var indicators = await _indicatorRepository.GetListAsync(
            x => indicatorIds.Contains(x.Id));

        var labTaskIndicatorIds = indicators.Select(i => i.LaboratoryTaskIndicatorId).Distinct().ToList();
        var labTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            x => labTaskIndicatorIds.Contains(x.Id));
        var labTaskIndicatorDict = labTaskIndicators.ToDictionary(lti => lti.Id);

        var labTaskIds = labTaskIndicators.Select(lti => lti.LaboratoryTaskId).Distinct().ToList();
        var labTasks = await _laboratoryTaskRepository.GetListAsync(x => labTaskIds.Contains(x.Id));
        var labTaskDict = labTasks.ToDictionary(lt => lt.Id);

        // Map mỗi indicator → labId
        var indicatorLabMap = new Dictionary<Guid, Guid>();
        foreach (var ind in indicators)
        {
            if (labTaskIndicatorDict.TryGetValue(ind.LaboratoryTaskIndicatorId, out var lti)
                && labTaskDict.TryGetValue(lti.LaboratoryTaskId, out var lt))
            {
                indicatorLabMap[ind.Id] = lt.LaboratoryId;
            }
        }

        var involvedLabIds = indicatorLabMap.Values.Distinct().ToList();

        // Lấy tất cả indicator trong task để tìm existing PrintedDate per lab
        var allTaskIndicators = await _indicatorRepository.GetListAsync(
            x => x.QualityManagementTaskId == taskId);
        var allLabTaskIndicatorIds = allTaskIndicators.Select(i => i.LaboratoryTaskIndicatorId).Distinct().ToList();
        var allLabTaskIndicatorsLookup = await _laboratoryTaskIndicatorRepository.GetListAsync(
            x => allLabTaskIndicatorIds.Contains(x.Id));
        var allLabTaskIndicatorLookupDict = allLabTaskIndicatorsLookup.ToDictionary(lti => lti.Id);

        // Load ALL lab tasks (không chỉ lab đang in) để resolve labId cho toàn bộ task
        var allLabTaskIds = allLabTaskIndicatorsLookup.Select(lti => lti.LaboratoryTaskId).Distinct()
            .Except(labTaskDict.Keys).ToList();
        if (allLabTaskIds.Any())
        {
            var extraLabTasks = await _laboratoryTaskRepository.GetListAsync(x => allLabTaskIds.Contains(x.Id));
            foreach (var lt in extraLabTasks) labTaskDict[lt.Id] = lt;
        }

        // Group tất cả indicator trong task theo lab, lấy Min(PrintedDate) per lab
        var existingPrintDatePerLab = new Dictionary<Guid, DateTime>();
        foreach (var ind in allTaskIndicators)
        {
            if (!ind.PrintedDate.HasValue) continue;
            if (!allLabTaskIndicatorLookupDict.TryGetValue(ind.LaboratoryTaskIndicatorId, out var lti)) continue;
            if (!labTaskDict.TryGetValue(lti.LaboratoryTaskId, out var lt)) continue;

            var labId = lt.LaboratoryId;
            if (!existingPrintDatePerLab.ContainsKey(labId) || ind.PrintedDate.Value < existingPrintDatePerLab[labId])
            {
                existingPrintDatePerLab[labId] = ind.PrintedDate.Value;
            }
        }

        // Per-lab: nếu lab đã có PrintedDate → dùng ngày cũ, chưa có → DateTime.Now
        var now = DateTime.Now;
        var perLabDates = new Dictionary<Guid, DateTime>();
        foreach (var labId in involvedLabIds)
        {
            perLabDates[labId] = existingPrintDatePerLab.TryGetValue(labId, out var existing) ? existing : now;
        }

        // printDate = Max(ngày của các lab đang in) — cho case mixed 2-lab
        var printDate = perLabDates.Values.Any() ? perLabDates.Values.Max() : now;

        // Validate: nếu printDate nằm trong [Min(TestDate), Max(SubmitDate)] → dùng Max(SubmitDate)
        var printingLabTaskIndicators = labTaskIndicators;
        var minTestDate = printingLabTaskIndicators
            .Where(lti => lti.TestDate.HasValue)
            .Select(lti => lti.TestDate!.Value)
            .DefaultIfEmpty()
            .Min();
        var maxSubmitDate = printingLabTaskIndicators
            .Where(lti => lti.SubmitDate.HasValue)
            .Select(lti => lti.SubmitDate!.Value)
            .DefaultIfEmpty()
            .Max();

        if (minTestDate != default && maxSubmitDate != default
            && printDate >= minTestDate && printDate <= maxSubmitDate)
        {
            printDate = maxSubmitDate;
            // Cập nhật perLabDates cho các lab chưa có ngày in (lab mới) theo printDate đã adjust
            foreach (var labId in involvedLabIds)
            {
                if (!existingPrintDatePerLab.ContainsKey(labId))
                {
                    perLabDates[labId] = printDate;
                }
            }
        }

        return (printDate, perLabDates, indicatorLabMap);
    }

    public async Task<PrintResultOutputDto> PrintSingleResultAsync(Guid taskId, Guid indicatorId, string? note = null, string? templateName = null, Guid? vicePresidentId = null)
    {
        var task = await _taskRepository.GetAsync(taskId);
        var indicator = await _indicatorRepository.GetAsync(indicatorId);

        if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(new[] { indicatorId });

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, indicatorLabMap) = await ResolvePrintDateByLabAsync(taskId, new List<Guid> { indicatorId });

        // Generate PDF result form
        var result = await _resultFormAppService.GenerateSingleIndicatorResultFormAsync(new GenerateSingleIndicatorInput
        {
            TaskId = taskId,
            IndicatorId = indicatorId,
            Note = note,
            TemplateName = templateName,
            VicePresidentId = vicePresidentId,
            PrintDate = printDate
        });

        // Tạo record PublishedReport (log lịch sử in)
        var publishedReport = new PublishedReport(
            GuidGenerator.Create(),
            task.TestRequestId,
            task.Id,
            result.FileName,
            "Single",
            note,
            JsonSerializer.Serialize(new[] { indicatorId })
        );
        await _publishedReportRepository.InsertAsync(publishedReport);

        // Đánh dấu indicator đã in (phát hành) - chỉ set PrintedDate lần đầu, per-lab
        if (!indicator.PrintedDate.HasValue)
        {
            indicator.PrintedDate = indicatorLabMap.TryGetValue(indicatorId, out var labId)
                && perLabDates.TryGetValue(labId, out var labDate) ? labDate : printDate;
        }
        indicator.IsPrinted = true;
        await _indicatorRepository.UpdateAsync(indicator);

        // Cập nhật task status dựa vào số chỉ tiêu đã in
        await UpdateTaskStatusAfterPrintAsync(task);

        return new PrintResultOutputDto
        {
            FileName = result.FileName
        };
    }

    public async Task<PrintResultOutputDto> PrintMixedResultAsync(Guid taskId, PrintMixedDto input)
    {
        var task = await _taskRepository.GetAsync(taskId);
        var indicatorsToPrint = new List<QualityManagementIndicator>();

        foreach (var indicatorId in input.IndicatorIds)
        {
            var indicator = await _indicatorRepository.GetAsync(indicatorId);
            if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
            {
                throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
            }
            indicatorsToPrint.Add(indicator);
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(input.IndicatorIds);

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, indicatorLabMap) = await ResolvePrintDateByLabAsync(taskId, input.IndicatorIds);

        // Generate PDF result form
        var result = await _resultFormAppService.GenerateMixedIndicatorResultFormAsync(new GenerateMixedIndicatorInput
        {
            TaskId = taskId,
            IndicatorIds = input.IndicatorIds,
            Note = input.Note,
            TemplateName = input.TemplateName,
            VicePresidentId = input.VicePresidentId,
            PrintDate = printDate
        });

        // Tạo record PublishedReport (log lịch sử in) + lưu structured note data
        var publishedReport = new PublishedReport(
            GuidGenerator.Create(),
            task.TestRequestId,
            task.Id,
            result.FileName,
            "Mixed",
            input.Note,
            JsonSerializer.Serialize(input.IndicatorIds)
        );
        publishedReport.SelectedMasterNoteIds = input.SelectedMasterNoteIds?.Any() == true
            ? JsonSerializer.Serialize(input.SelectedMasterNoteIds)
            : null;
        publishedReport.FreeTextNote = input.FreeTextNote;
        publishedReport.VicePresidentId = input.VicePresidentId;
        await _publishedReportRepository.InsertAsync(publishedReport);

        // Đánh dấu tất cả indicators đã in (phát hành) - chỉ set PrintedDate lần đầu, per-lab
        foreach (var indicator in indicatorsToPrint)
        {
            if (!indicator.PrintedDate.HasValue)
            {
                indicator.PrintedDate = indicatorLabMap.TryGetValue(indicator.Id, out var labId)
                    && perLabDates.TryGetValue(labId, out var labDate) ? labDate : printDate;
            }
            indicator.IsPrinted = true;
            await _indicatorRepository.UpdateAsync(indicator);
        }

        // Cập nhật task status dựa vào số chỉ tiêu đã in
        await UpdateTaskStatusAfterPrintAsync(task);

        return new PrintResultOutputDto
        {
            FileName = result.FileName
        };
    }

    public async Task<PrintMultiResultOutputDto> PrintMixedPerSampleResultAsync(Guid taskId, PrintMixedDto input)
    {
        var task = await _taskRepository.GetAsync(taskId);
        var indicatorsToPrint = new List<QualityManagementIndicator>();

        foreach (var indicatorId in input.IndicatorIds)
        {
            var indicator = await _indicatorRepository.GetAsync(indicatorId);
            if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
                throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
            indicatorsToPrint.Add(indicator);
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(input.IndicatorIds);

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, indicatorLabMap) = await ResolvePrintDateByLabAsync(taskId, input.IndicatorIds);

        var results = await _resultFormAppService.GenerateMixedPerSampleResultFormAsync(new GenerateMixedIndicatorInput
        {
            TaskId = taskId,
            IndicatorIds = input.IndicatorIds,
            Note = input.Note,
            TemplateName = input.TemplateName,
            VicePresidentId = input.VicePresidentId,
            PrintDate = printDate
        });

        var serializedMasterNoteIds = input.SelectedMasterNoteIds?.Any() == true
            ? JsonSerializer.Serialize(input.SelectedMasterNoteIds)
            : null;

        foreach (var result in results)
        {
            var publishedReport = new PublishedReport(
                GuidGenerator.Create(),
                task.TestRequestId,
                task.Id,
                result.FileName,
                "MixedPerSample",
                input.Note,
                JsonSerializer.Serialize(input.IndicatorIds)
            );
            publishedReport.SelectedMasterNoteIds = serializedMasterNoteIds;
            publishedReport.FreeTextNote = input.FreeTextNote;
            publishedReport.VicePresidentId = input.VicePresidentId;
            await _publishedReportRepository.InsertAsync(publishedReport);
        }

        // Chỉ set PrintedDate lần đầu, per-lab
        foreach (var indicator in indicatorsToPrint)
        {
            if (!indicator.PrintedDate.HasValue)
            {
                indicator.PrintedDate = indicatorLabMap.TryGetValue(indicator.Id, out var labId)
                    && perLabDates.TryGetValue(labId, out var labDate) ? labDate : printDate;
            }
            indicator.IsPrinted = true;
            await _indicatorRepository.UpdateAsync(indicator);
        }

        await UpdateTaskStatusAfterPrintAsync(task);

        return new PrintMultiResultOutputDto
        {
            Results = results.Select(r => new PrintResultItemDto
            {
                FileName = r.FileName,
                SampleCode = r.SampleCode ?? "",
                TemplateName = input.TemplateName ?? "QLNN"
            }).ToList()
        };
    }

    public async Task<PrintNoteConfigDto?> GetLastPrintNoteConfigAsync(Guid taskId)
    {
        var lastReport = (await _publishedReportRepository.GetQueryableAsync())
            .Where(r => r.QualityManagementTaskId == taskId
                && (r.ReportType == "Mixed" || r.ReportType == "MixedPerSample"))
            .OrderByDescending(r => r.CreationTime)
            .FirstOrDefault();

        if (lastReport == null)
            return null;

        var masterNoteIds = new List<Guid>();
        if (!string.IsNullOrEmpty(lastReport.SelectedMasterNoteIds))
        {
            masterNoteIds = JsonSerializer.Deserialize<List<Guid>>(lastReport.SelectedMasterNoteIds) ?? new();
        }

        return new PrintNoteConfigDto
        {
            SelectedMasterNoteIds = masterNoteIds,
            FreeTextNote = lastReport.FreeTextNote,
            VicePresidentId = lastReport.VicePresidentId,
        };
    }

    public async Task<PrintMultiResultOutputDto> PrintMultiSingleResultAsync(Guid taskId, PrintMultiSingleDto input)
    {
        var task = await _taskRepository.GetAsync(taskId);

        // Get all selected indicators
        var indicatorsToPrint = new List<QualityManagementIndicator>();
        foreach (var indicatorId in input.IndicatorIds)
        {
            var indicator = await _indicatorRepository.GetAsync(indicatorId);
            if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
            {
                throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
            }
            indicatorsToPrint.Add(indicator);
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(input.IndicatorIds);

        // Build mapping: indicator -> (labId, labName, sampleId, sampleCode, sampleName)
        var indicatorMapping = new Dictionary<Guid, (Guid LabId, string LabName, Guid SampleId, string SampleCode, string SampleName)>();

        foreach (var indicator in indicatorsToPrint)
        {
            // Get laboratory from LaboratoryTaskIndicator
            var labTaskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
            var labTask = await _laboratoryTaskRepository.GetAsync(labTaskIndicator.LaboratoryTaskId);
            // Tên phòng: snapshot trên task trước, thiếu mới tra master (gồm cả đã xóa mềm)
            var labName = labTask.LaboratoryName;
            if (string.IsNullOrWhiteSpace(labName))
            {
                var labNames = await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(new[] { labTask.LaboratoryId });
                labName = labNames.GetValueOrDefault(labTask.LaboratoryId);
            }

            // Get sample from TestRequestSampleIndicator
            var sampleIndicator = await _sampleIndicatorRepository.GetAsync(labTaskIndicator.TestRequestSampleIndicatorId);
            var sample = await _sampleRepository.GetAsync(sampleIndicator.TestRequestSampleId);

            indicatorMapping[indicator.Id] = (labTask.LaboratoryId, labName ?? string.Empty, sample.Id, sample.SampleCode, sample.SampleName);
        }

        // Group indicators by (laboratoryId, sampleId)
        var labSampleGroups = indicatorsToPrint
            .GroupBy(ind => (indicatorMapping[ind.Id].LabId, indicatorMapping[ind.Id].SampleId))
            .ToDictionary(g => g.Key, g => g.Select(ind => ind.Id).ToList());

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, _) = await ResolvePrintDateByLabAsync(taskId, input.IndicatorIds);

        // Generate PDFs for each (lab × sample × template) combination
        var results = new List<PrintResultItemDto>();

        foreach (var labSampleGroup in labSampleGroups)
        {
            var (labId, sampleId) = labSampleGroup.Key;
            var labSampleIndicatorIds = labSampleGroup.Value;

            // Get lab and sample info from first indicator
            var firstIndicatorId = labSampleIndicatorIds.First();
            var (_, labName, _, sampleCode, sampleName) = indicatorMapping[firstIndicatorId];

            // Mỗi file PDF chỉ chứa 1 lab → dùng ngày in của lab đó
            var labPrintDate = perLabDates.TryGetValue(labId, out var ld) ? ld : printDate;

            foreach (var templateName in input.TemplateNames)
            {
                // QT.10-BM02 gộp tất cả mẫu vào 1 file → xử lý riêng bên dưới
                if (TemplateConstants.IsQT10CombinedTemplate(templateName)) continue;

                var generateInput = new GenerateMixedIndicatorInput
                {
                    TaskId = taskId,
                    IndicatorIds = labSampleIndicatorIds,
                    Note = input.Note,
                    TemplateName = templateName,
                    VicePresidentId = input.VicePresidentId,
                    PrintDate = labPrintDate
                };

                // Generate PDF for this lab + sample + template
                var result = TemplateConstants.IsQT10Template(templateName)
                    ? await _resultFormAppService.GenerateQT10ResultFormAsync(generateInput)
                    : await _resultFormAppService.GenerateMixedIndicatorResultFormAsync(generateInput);

                results.Add(new PrintResultItemDto
                {
                    FileName = result.FileName,
                    LaboratoryId = labId,
                    LaboratoryName = labName,
                    SampleId = sampleId,
                    SampleCode = sampleCode,
                    SampleName = sampleName,
                    TemplateName = templateName
                });

                // Tạo record PublishedReport (log lịch sử in)
                var publishedReport = new PublishedReport(
                    GuidGenerator.Create(),
                    task.TestRequestId,
                    task.Id,
                    result.FileName,
                    "Single",
                    input.Note,
                    JsonSerializer.Serialize(labSampleIndicatorIds)
                );
                await _publishedReportRepository.InsertAsync(publishedReport);
            }
        }

        // QT.10-BM02: 1 file cho tất cả mẫu đã chọn (bảng kết quả lặp lại theo từng mẫu)
        foreach (var templateName in input.TemplateNames.Where(TemplateConstants.IsQT10CombinedTemplate))
        {
            var allIndicatorIds = indicatorsToPrint.Select(ind => ind.Id).ToList();
            var result = await _resultFormAppService.GenerateQT10ResultFormAsync(new GenerateMixedIndicatorInput
            {
                TaskId = taskId,
                IndicatorIds = allIndicatorIds,
                Note = input.Note,
                TemplateName = templateName,
                VicePresidentId = input.VicePresidentId,
                PrintDate = printDate
            });

            results.Add(QT10PrintHelper.BuildCombinedPrintResultItem(result, templateName, indicatorMapping.Values
                .Select(m => (m.LabId, m.LabName, m.SampleId, m.SampleName))));

            await _publishedReportRepository.InsertAsync(new PublishedReport(
                GuidGenerator.Create(),
                task.TestRequestId,
                task.Id,
                result.FileName,
                "Single",
                input.Note,
                JsonSerializer.Serialize(allIndicatorIds)
            ));
        }

        // Chỉ set PrintedDate lần đầu, per-lab
        foreach (var indicator in indicatorsToPrint)
        {
            if (!indicator.PrintedDate.HasValue)
            {
                var indLabId = indicatorMapping.TryGetValue(indicator.Id, out var mapping) ? mapping.LabId : Guid.Empty;
                indicator.PrintedDate = perLabDates.TryGetValue(indLabId, out var labDate) ? labDate : printDate;
            }
            indicator.IsPrinted = true;
            await _indicatorRepository.UpdateAsync(indicator);
        }

        // Cập nhật task status dựa vào số chỉ tiêu đã in
        await UpdateTaskStatusAfterPrintAsync(task);

        return new PrintMultiResultOutputDto
        {
            Results = results
        };
    }

    /// <summary>
    /// [DEPRECATED] Sử dụng ConfirmHandoverAsync thay thế
    /// Method này được giữ lại để backward compatibility
    /// </summary>
    public async Task SendResultAsync(Guid taskId)
    {
        // Chuyển hướng sang ConfirmHandoverAsync
        await ConfirmHandoverAsync(taskId, null);
    }

    public async Task<List<StandardLookupDto>> GetStandardsLookupAsync()
    {
        var standards = await _standardRepository.GetListAsync(s => s.IsActive);

        return standards
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Name)
            .Select(s => new StandardLookupDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name
            })
            .ToList();
    }

    public async Task<StandardIndicatorInfoDto?> GetStandardIndicatorInfoAsync(Guid standardId, Guid indicatorId, Guid methodId)
    {
        var standardIndicator = await _standardIndicatorRepository.FirstOrDefaultAsync(si =>
            si.StandardId == standardId &&
            si.IndicatorId == indicatorId &&
            si.TestMethodId == methodId);

        if (standardIndicator == null)
        {
            return null;
        }

        return new StandardIndicatorInfoDto
        {
            StandardId = standardIndicator.StandardId,
            IndicatorId = standardIndicator.IndicatorId,
            MethodId = standardIndicator.TestMethodId,
            Unit = standardIndicator.Unit,
            ComparisonOperator = standardIndicator.ComparisonOperator,
            AllowedLimit = standardIndicator.AllowedLimit,
            ReferenceLimit = $"{standardIndicator.ComparisonOperator} {standardIndicator.AllowedLimit}"
        };
    }

    public async Task ApproveChangesAsync(Guid taskId)
    {
        var task = await _taskRepository.GetAsync(taskId);

        if (task.TaskType != QualityTaskType.ChangeApproval)
        {
            throw new Common.Exceptions.InvalidOperationException("Task này không phải là phê duyệt thay đổi.", "task");
        }

        // Call TestRequestAppService to apply changes and update status
        await _testRequestAppService.ApproveChangesAsync(task.TestRequestId);

        // Update task status - ChangeApproval tasks go directly to HandedOver (xong việc)
        task.Status = QualityManagementStatus.HandedOver;
        task.HandoverDate = DateTime.Now;
        task.HandoverByUserId = CurrentUser.Id;
        task.HandoverByUserName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);
        await _taskRepository.UpdateAsync(task);

        // Notify the test request creator (SampleReceiver)
        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        if (testRequest.CreatorId.HasValue)
        {
            await _notificationCreator.NotifyChangeApprovedAsync(
                testRequest.CreatorId.Value,
                testRequest.ContractNumber ?? "",
                testRequest.Id);
        }

        // CC: Notify all technical managers (QLKT) cho các phòng được gán ở phiếu yêu cầu
        var labTasks = await _laboratoryTaskRepository.GetListAsync(lt => lt.TestRequestId == testRequest.Id);
        var technicalManagerIds = labTasks
            .SelectMany(lt => lt.TechnicalManagerIds)
            .Distinct()
            .ToList();

        foreach (var managerId in technicalManagerIds)
        {
            await _notificationCreator.NotifyChangeApprovedAsync(
                managerId,
                testRequest.ContractNumber ?? "",
                testRequest.Id);
        }
    }

    public async Task RejectChangesAsync(Guid taskId, string reason)
    {
        // Bug #69: trim + validate ≥ 10 ký tự
        reason = NormalizeRejectReason(reason);

        var task = await _taskRepository.GetAsync(taskId);

        if (task.TaskType != QualityTaskType.ChangeApproval)
        {
            throw new Common.Exceptions.InvalidOperationException("Task này không phải là phê duyệt thay đổi.", "task");
        }

        // Call TestRequestAppService to reject changes and update status
        await _testRequestAppService.RejectChangesAsync(task.TestRequestId, reason);

        // Update task status
        task.Status = QualityManagementStatus.Rejected;
        await _taskRepository.UpdateAsync(task);

        // Notify the test request creator (SampleReceiver)
        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        if (testRequest.CreatorId.HasValue)
        {
            await _notificationCreator.NotifyChangeRejectedAsync(
                testRequest.CreatorId.Value,
                testRequest.ContractNumber ?? "",
                testRequest.Id);
        }

        // CC: Notify all technical managers (QLKT) cho các phòng được gán ở phiếu yêu cầu
        var labTasks = await _laboratoryTaskRepository.GetListAsync(lt => lt.TestRequestId == testRequest.Id);
        var technicalManagerIds = labTasks
            .SelectMany(lt => lt.TechnicalManagerIds)
            .Distinct()
            .ToList();

        foreach (var managerId in technicalManagerIds)
        {
            await _notificationCreator.NotifyChangeRejectedAsync(
                managerId,
                testRequest.ContractNumber ?? "",
                testRequest.Id);
        }
    }

    #region Work Reminder

    public async Task<List<QualityManagerPendingTaskDto>> GetQualityManagerPendingTasksAsync()
    {
        var currentUserId = CurrentUser.Id;
        if (!currentUserId.HasValue)
        {
            return new List<QualityManagerPendingTaskDto>();
        }

        // Lấy tất cả tasks chưa hoàn thành (chưa HandedOver)
        var tasks = await _taskRepository.GetListAsync(t =>
            t.Status != QualityManagementStatus.HandedOver);

        var result = new List<QualityManagerPendingTaskDto>();
        var now = DateTime.Now;

        foreach (var task in tasks)
        {
            // Determine task name based on priority:
            // 1. "Có kết quả cần phê duyệt" (PendingApproval)
            // 2. "Kết quả cần bàn giao cho bộ phận nhận/ trả mẫu" (PendingPublish, PartialPublished, FullyPublished)
            // 3. "Sắp tới ngày trả kết quả thử nghiệm" (deadline <= 5 days)
            string taskName;
            int? daysUntilDeadline = null;

            if (task.RequestCompletionDate.HasValue)
            {
                daysUntilDeadline = (int)(task.RequestCompletionDate.Value - now).TotalDays;
            }

            if (task.Status == QualityManagementStatus.PendingApproval)
            {
                taskName = "Có kết quả cần phê duyệt";
            }
            else if (task.Status == QualityManagementStatus.PendingPublish ||
                     task.Status == QualityManagementStatus.PartialPublished ||
                     task.Status == QualityManagementStatus.FullyPublished)
            {
                taskName = "Kết quả cần bàn giao cho bộ phận nhận/ trả mẫu";
            }
            else if (daysUntilDeadline.HasValue && daysUntilDeadline.Value <= 5)
            {
                taskName = "Sắp tới ngày trả kết quả thử nghiệm";
            }
            else
            {
                // Skip tasks that don't match any condition
                continue;
            }

            var testRequest = await _testRequestRepository.FindAsync(task.TestRequestId);

            result.Add(new QualityManagerPendingTaskDto
            {
                Id = task.Id,
                TestRequestId = task.TestRequestId,
                ContractNumber = task.ContractNumber,
                TaskName = taskName,
                TransferDate = testRequest?.UnderReviewDate,
                RequestCompletionDate = task.RequestCompletionDate,
                Status = task.Status,
                DaysUntilDeadline = daysUntilDeadline
            });
        }

        // Sort by priority: PendingApproval > PendingPublish/Published > Deadline approaching
        return result
            .OrderBy(t => t.TaskName == "Có kết quả cần phê duyệt" ? 0 :
                         t.TaskName == "Kết quả cần bàn giao cho bộ phận nhận/ trả mẫu" ? 1 : 2)
            .ThenBy(t => t.DaysUntilDeadline ?? int.MaxValue)
            .ToList();
    }

    #endregion

    #region Private Methods

    private async Task<QualityManagementTaskDto> MapToListDtoAsync(QualityManagementTask task)
    {
        // Dùng chung logic với bản batch để không thể lệch nhau
        var dtos = await MapToListDtosAsync(new List<QualityManagementTask> { task });
        return dtos[0];
    }

    // Batch toàn bộ dữ liệu liên quan cho cả trang
    // (thay vì query riêng cho MỖI task)
    private async Task<List<QualityManagementTaskDto>> MapToListDtosAsync(List<QualityManagementTask> tasks)
    {
        var dtos = new List<QualityManagementTaskDto>();
        if (tasks.Count == 0)
        {
            return dtos;
        }

        var taskIds = tasks.Select(t => t.Id).ToList();
        var testRequestIds = tasks.Select(t => t.TestRequestId).Distinct().ToList();

        var testRequestById = (await _testRequestRepository.GetListAsync(tr => testRequestIds.Contains(tr.Id)))
            .ToDictionary(tr => tr.Id);

        var allLabTasks = await _laboratoryTaskRepository.GetListAsync(lt => testRequestIds.Contains(lt.TestRequestId));
        var labTasksByRequest = allLabTasks.ToLookup(lt => lt.TestRequestId);

        // Tên phòng: snapshot trên task trước, thiếu mới tra master (gồm cả đã xóa mềm).
        // Tra master cho tất cả lab để giữ thứ tự hiển thị như bản gốc (thứ tự bản ghi Laboratory).
        var masterLabNames = await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(
            allLabTasks.Select(lt => lt.LaboratoryId));
        var labOrder = masterLabNames.Keys
            .Select((labId, index) => (labId, index))
            .ToDictionary(x => x.labId, x => x.index);

        var allManagerIds = allLabTasks.SelectMany(lt => lt.TechnicalManagerIds).Distinct().ToList();
        var allManagers = allManagerIds.Count == 0
            ? new List<Volo.Abp.Identity.IdentityUser>()
            : await _userRepository.GetListAsync(u => allManagerIds.Contains(u.Id));

        var allIndicators = await _indicatorRepository.GetListAsync(i => taskIds.Contains(i.QualityManagementTaskId));
        var indicatorsByTask = allIndicators.ToLookup(i => i.QualityManagementTaskId);

        // TotalIndicatorCount hiển thị phải là tổng chỉ tiêu của phiếu yêu cầu,
        // không phải số chỉ tiêu đã được gửi vào scope QLCL.
        var allSamples = await _sampleRepository.GetListAsync(s => testRequestIds.Contains(s.TestRequestId));
        var sampleById = allSamples.ToDictionary(s => s.Id);
        var allSampleIds = allSamples.Select(s => s.Id).ToList();
        var allSampleIndicators = allSampleIds.Count == 0
            ? new List<TestRequestSampleIndicator>()
            : await _sampleIndicatorRepository.GetListAsync(si => allSampleIds.Contains(si.TestRequestSampleId));

        // Gồm cả chỉ tiêu đã xóa mềm để cấu trúc combo của phiếu cũ không đổi
        var masterIndicatorById = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            allSampleIndicators.Select(si => si.IndicatorId));

        // Parent của combo chỉ dùng để nhóm hiển thị; tổng thực tế chỉ tính children và standalone.
        // Ghép cha/con theo mẫu + chỉ tiêu cha + PP (+ nền mẫu khi 1 chỉ tiêu cùng PP có nhiều dòng)
        var requestParentRowIds = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(allSampleIndicators
            .Select(si => new SubIndicatorParentMatcher.Row(
                si.Id,
                si.TestRequestSampleId,
                si.IndicatorId,
                masterIndicatorById.GetValueOrDefault(si.IndicatorId)?.ParentIndicatorId,
                si.TestMethodId,
                si.SpecimenTypeId))
            .ToList());

        var activeSampleIndicatorsByRequest = allSampleIndicators
            .Where(si => sampleById.ContainsKey(si.TestRequestSampleId))
            .Where(si => !requestParentRowIds.Contains(si.Id))
            .ToLookup(si => sampleById[si.TestRequestSampleId].TestRequestId);

        // Pending/Approved cũng áp dụng cùng quy tắc loại parent combo.
        var qualityLabIndicatorIds = allIndicators
            .Select(i => i.LaboratoryTaskIndicatorId)
            .Distinct()
            .ToList();
        var qualityLabIndicatorById = qualityLabIndicatorIds.Count == 0
            ? new Dictionary<Guid, LaboratoryTaskIndicator>()
            : (await _laboratoryTaskIndicatorRepository.GetListAsync(li => qualityLabIndicatorIds.Contains(li.Id)))
                .ToDictionary(li => li.Id);
        var sampleIndicatorById = allSampleIndicators.ToDictionary(si => si.Id);

        // Cha/con xét trong cùng QualityManagementTask (như key cũ TaskId + mẫu + chỉ tiêu cha + PP)
        var qualityParentRowIds = new HashSet<Guid>();
        foreach (var taskGroup in allIndicators.GroupBy(i => i.QualityManagementTaskId))
        {
            var rows = new List<SubIndicatorParentMatcher.Row>();
            foreach (var qualityIndicator in taskGroup)
            {
                if (!qualityLabIndicatorById.TryGetValue(qualityIndicator.LaboratoryTaskIndicatorId, out var labIndicator) ||
                    !sampleIndicatorById.TryGetValue(labIndicator.TestRequestSampleIndicatorId, out var sampleIndicator))
                {
                    continue;
                }

                rows.Add(new SubIndicatorParentMatcher.Row(
                    qualityIndicator.Id,
                    sampleIndicator.TestRequestSampleId,
                    sampleIndicator.IndicatorId,
                    masterIndicatorById.GetValueOrDefault(sampleIndicator.IndicatorId)?.ParentIndicatorId,
                    labIndicator.MethodId,
                    sampleIndicator.SpecimenTypeId));
            }

            qualityParentRowIds.UnionWith(SubIndicatorParentMatcher.FindParentRowIdsWithSubs(rows));
        }

        var activeQualityIndicatorsByTask = allIndicators
            .Where(qualityIndicator => !qualityParentRowIds.Contains(qualityIndicator.Id))
            .ToLookup(i => i.QualityManagementTaskId);

        foreach (var task in tasks)
        {
            testRequestById.TryGetValue(task.TestRequestId, out var testRequest);

            // Get laboratory names — giữ thứ tự theo danh sách labs như bản gốc
            var labTasks = labTasksByRequest[task.TestRequestId].ToList();
            var labNames = string.Join(", ", labTasks
                .GroupBy(lt => lt.LaboratoryId)
                .OrderBy(g => labOrder.TryGetValue(g.Key, out var order) ? order : int.MaxValue)
                .Select(g => MasterDataSnapshotService.Pick(
                    g.Select(lt => lt.LaboratoryName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)),
                    masterLabNames.GetValueOrDefault(g.Key)) ?? ""));

            // Get technical manager names (QLKT của phòng thử nghiệm)
            var managerIds = labTasks.SelectMany(lt => lt.TechnicalManagerIds).Distinct().ToHashSet();
            var managers = allManagers.Where(m => managerIds.Contains(m.Id)).ToList();
            var managerNames = string.Join(", ", managers.Select(m =>
            {
                var fullName = $"{m.Surname} {m.Name}".Trim();
                return string.IsNullOrWhiteSpace(fullName) ? m.UserName : fullName;
            }));

            // Get latest printed date from published indicators
            var indicators = indicatorsByTask[task.Id].ToList();
            var activeQualityIndicators = activeQualityIndicatorsByTask[task.Id].ToList();
            var latestPrintedDate = indicators
                .Where(i => i.IsPrinted && i.PrintedDate.HasValue)
                .Select(i => i.PrintedDate!.Value)
                .DefaultIfEmpty()
                .Max();

            var latestIndicatorApprovalDate = indicators
                .Where(i => i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved && i.ApprovalDate.HasValue)
                .Select(i => i.ApprovalDate!.Value)
                .DefaultIfEmpty()
                .Max();

            dtos.Add(new QualityManagementTaskDto
            {
                Id = task.Id,
                TestRequestId = task.TestRequestId,
                ContractNumber = task.ContractNumber,
                TaskType = task.TaskType,
                TotalSampleCount = task.TotalSampleCount,
                TotalIndicatorCount = activeSampleIndicatorsByRequest[task.TestRequestId].Count(),
                PendingApprovalIndicatorCount = activeQualityIndicators.Count(i =>
                    i.ApprovalStatus == QualityIndicatorApprovalStatus.PendingApproval),
                ApprovedIndicatorCount = activeQualityIndicators.Count(i =>
                    i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved),
                LaboratoryNames = labNames,
                TransferDate = testRequest?.UnderReviewDate,
                RequestCompletionDate = task.RequestCompletionDate,
                Status = task.Status,
                HandoverDate = task.HandoverDate,
                HandoverByUserName = task.HandoverByUserName,
                HandoverNote = task.HandoverNote,
                CustomerName = testRequest?.CustomerName,
                TestRequestStatus = testRequest?.Status,
                TechnicalManagerNames = managerNames,
                ChangeHistoryId = task.ChangeHistoryId,
                LatestApprovalDate = latestPrintedDate == default ? null : latestPrintedDate,
                LatestIndicatorApprovalDate = latestIndicatorApprovalDate == default ? null : latestIndicatorApprovalDate,
                CreationTime = task.CreationTime,
                CreatorId = task.CreatorId,
                LastModificationTime = task.LastModificationTime,
                LastModifierId = task.LastModifierId
            });
        }

        return dtos;
    }

    private async Task<QualityManagementTaskDto> MapToDetailDtoAsync(QualityManagementTask task)
    {
        var dto = await MapToListDtoAsync(task);

        // Load indicators (batch)
        var indicators = await _indicatorRepository.GetListAsync(i => i.QualityManagementTaskId == task.Id);
        dto.Indicators = await MapIndicatorsToDtosAsync(indicators);

        // Load ChangeHistory for ChangeApproval tasks
        if (task.TaskType == QualityTaskType.ChangeApproval && task.ChangeHistoryId.HasValue)
        {
            var changeHistory = await _changeHistoryRepository.FindAsync(task.ChangeHistoryId.Value);
            if (changeHistory != null)
            {
                var createdByName = await _userNameProvider.GetUserNameAsync(changeHistory.CreatorId);

                dto.ChangeHistory = new ChangeHistoryInfoDto
                {
                    Id = changeHistory.Id,
                    FieldName = changeHistory.FieldName ?? "",
                    OldValue = changeHistory.OldValue,
                    NewValue = changeHistory.NewValue,
                    RejectionReason = changeHistory.RejectionReason,
                    CreationTime = changeHistory.CreationTime,
                    CreatedById = changeHistory.CreatorId,
                    CreatedByName = createdByName
                };
            }
        }

        return dto;
    }

    private async Task<QualityManagementIndicatorDto> MapIndicatorToDto(QualityManagementIndicator indicator)
    {
        // Dùng chung logic với bản batch để không thể lệch nhau
        var dtos = await MapIndicatorsToDtosAsync(new List<QualityManagementIndicator> { indicator });
        return dtos[0];
    }

    // Batch toàn bộ dữ liệu liên quan cho danh sách indicators trong ~14 query
    // (thay vì ~14 query cho MỖI indicator như trước)
    private async Task<List<QualityManagementIndicatorDto>> MapIndicatorsToDtosAsync(List<QualityManagementIndicator> indicators)
    {
        var result = new List<QualityManagementIndicatorDto>();
        if (indicators.Count == 0)
        {
            return result;
        }

        var labIndicatorIds = indicators.Select(i => i.LaboratoryTaskIndicatorId).Distinct().ToList();
        var labIndicatorById = (await _laboratoryTaskIndicatorRepository.GetListAsync(li => labIndicatorIds.Contains(li.Id)))
            .ToDictionary(li => li.Id);

        var sampleIndicatorIds = labIndicatorById.Values.Select(li => li.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicatorById = sampleIndicatorIds.Count == 0
            ? new Dictionary<Guid, TestRequestSampleIndicator>()
            : (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id))).ToDictionary(si => si.Id);

        var sampleIds = sampleIndicatorById.Values.Select(si => si.TestRequestSampleId).Distinct().ToList();
        var sampleById = sampleIds.Count == 0
            ? new Dictionary<Guid, TestRequestSample>()
            : (await _sampleRepository.GetListAsync(s => sampleIds.Contains(s.Id))).ToDictionary(s => s.Id);

        // Master data tra gồm cả bản ghi đã xóa mềm — chứng từ cũ không lỗi/mất dòng khi danh mục bị xóa
        var masterIndicatorById = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            sampleIndicatorById.Values.Select(si => si.IndicatorId));

        var labTaskIds = labIndicatorById.Values.Select(li => li.LaboratoryTaskId).Distinct().ToList();
        var labTaskById = labTaskIds.Count == 0
            ? new Dictionary<Guid, LaboratoryTask>()
            : (await _laboratoryTaskRepository.GetListAsync(lt => labTaskIds.Contains(lt.Id))).ToDictionary(lt => lt.Id);

        var labNameById = await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(
            labTaskById.Values.Where(lt => string.IsNullOrWhiteSpace(lt.LaboratoryName)).Select(lt => lt.LaboratoryId));

        var testRequestIds = labTaskById.Values.Select(lt => lt.TestRequestId).Distinct().ToList();
        var testRequestById = testRequestIds.Count == 0
            ? new Dictionary<Guid, TestRequest>()
            : (await _testRequestRepository.GetListAsync(tr => testRequestIds.Contains(tr.Id))).ToDictionary(tr => tr.Id);

        var methodById = await Snapshot.GetDictionaryIncludingDeletedAsync<TestMethod>(
            labIndicatorById.Values.Select(li => li.MethodId));

        var allStandardIds = indicators
            .Select(i => labIndicatorById.TryGetValue(i.LaboratoryTaskIndicatorId, out var li)
                ? (li.StandardId ?? i.StandardId)
                : i.StandardId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        var standardById = await Snapshot.GetDictionaryIncludingDeletedAsync<Standard>(allStandardIds);
        var allStandardIndicators = allStandardIds.Count == 0
            ? new List<StandardIndicator>()
            : await _standardIndicatorRepository.GetListAsync(si => allStandardIds.Contains(si.StandardId));

        var approverNames = await _userNameProvider.GetUserNamesAsync(indicators.Select(i => i.ApprovedById));

        var specimenTypeById = await Snapshot.GetDictionaryIncludingDeletedAsync<SpecimenType>(
            sampleById.Values.Select(s => s.SpecimenTypeId));

        var imagesByLabIndicator = (await _indicatorImageRepository.GetListAsync(x => labIndicatorIds.Contains(x.LaboratoryTaskIndicatorId)))
            .ToLookup(x => x.LaboratoryTaskIndicatorId);

        var allNoteIds = labIndicatorById.Values
            .SelectMany(li => ParseMasterDataNoteIds(li.MasterDataNoteIds))
            .Distinct()
            .ToList();
        var noteById = await Snapshot.GetDictionaryIncludingDeletedAsync<Note>(allNoteIds);

        var mapContext = new QmIndicatorMapContext(
            labIndicatorById, sampleIndicatorById, sampleById, masterIndicatorById,
            labTaskById, labNameById, testRequestById, methodById,
            standardById, allStandardIndicators, approverNames, specimenTypeById,
            imagesByLabIndicator, noteById);

        foreach (var indicator in indicators)
        {
            result.Add(MapIndicatorToDtoCore(indicator, mapContext));
        }

        return result;
    }

    // Gom dữ liệu đã batch-load để map từng indicator mà không cần query thêm
    private sealed record QmIndicatorMapContext(
        Dictionary<Guid, LaboratoryTaskIndicator> LabIndicatorById,
        Dictionary<Guid, TestRequestSampleIndicator> SampleIndicatorById,
        Dictionary<Guid, TestRequestSample> SampleById,
        Dictionary<Guid, Indicator> MasterIndicatorById,
        Dictionary<Guid, LaboratoryTask> LabTaskById,
        Dictionary<Guid, string> LabNameById,
        Dictionary<Guid, TestRequest> TestRequestById,
        Dictionary<Guid, TestMethod> MethodById,
        Dictionary<Guid, Standard> StandardById,
        List<StandardIndicator> AllStandardIndicators,
        Dictionary<Guid, string> ApproverNames,
        Dictionary<Guid, SpecimenType> SpecimenTypeById,
        ILookup<Guid, IndicatorImage> ImagesByLabIndicator,
        Dictionary<Guid, Note> NoteById);

    private QualityManagementIndicatorDto MapIndicatorToDtoCore(
        QualityManagementIndicator indicator,
        QmIndicatorMapContext context)
    {
        var (labIndicatorById, sampleIndicatorById, sampleById, masterIndicatorById,
            labTaskById, labNameById, testRequestById, methodById,
            standardById, allStandardIndicators, approverNames, specimenTypeById,
            imagesByLabIndicator, noteById) = context;

        // Giữ nguyên semantics GetAsync: thiếu entity bắt buộc -> EntityNotFoundException
        var labIndicator = labIndicatorById.GetValueOrDefault(indicator.LaboratoryTaskIndicatorId)
            ?? throw new AbpEntityNotFoundException(typeof(LaboratoryTaskIndicator), indicator.LaboratoryTaskIndicatorId);
        var sampleIndicator = sampleIndicatorById.GetValueOrDefault(labIndicator.TestRequestSampleIndicatorId)
            ?? throw new AbpEntityNotFoundException(typeof(TestRequestSampleIndicator), labIndicator.TestRequestSampleIndicatorId);
        var sample = sampleById.GetValueOrDefault(sampleIndicator.TestRequestSampleId)
            ?? throw new AbpEntityNotFoundException(typeof(TestRequestSample), sampleIndicator.TestRequestSampleId);
        // Master (chỉ tiêu, phòng) không throw: snapshot trước, master gồm cả đã xóa mềm sau
        var masterIndicator = masterIndicatorById.GetValueOrDefault(sampleIndicator.IndicatorId);

        var labTask = labTaskById.GetValueOrDefault(labIndicator.LaboratoryTaskId)
            ?? throw new AbpEntityNotFoundException(typeof(LaboratoryTask), labIndicator.LaboratoryTaskId);
        var laboratoryName = MasterDataSnapshotService.Pick(labTask.LaboratoryName, labNameById.GetValueOrDefault(labTask.LaboratoryId));

        string? methodName = null;
        string? methodFormattedName = null;
        if (labIndicator.MethodId.HasValue)
        {
            var method = methodById.GetValueOrDefault(labIndicator.MethodId.Value);
            methodName = MasterDataSnapshotService.Pick(labIndicator.MethodName, method?.Name);
            methodFormattedName = MasterDataSnapshotService.Pick(labIndicator.MethodFormattedName, method?.FormattedName);
        }

        if (!string.IsNullOrWhiteSpace(labIndicator.SubContractMethodName))
        {
            methodName = labIndicator.SubContractMethodName;
            methodFormattedName = null;
        }

        string? standardName = null;
        string? comparisonOperator = null;
        string? allowedLimit = null;
        string? lowerOperator = null;
        string? lowerLimit = null;
        string? upperOperator = null;
        string? upperLimit = null;

        // Try to get standard info from LaboratoryTaskIndicator first (KTV's selection)
        var standardId = labIndicator.StandardId ?? indicator.StandardId;
        if (standardId.HasValue)
        {
            standardName = labIndicator.StandardId.HasValue
                ? MasterDataSnapshotService.Pick(labIndicator.StandardName, standardById.GetValueOrDefault(standardId.Value)?.Name)
                : standardById.GetValueOrDefault(standardId.Value)?.Name;

            // Get comparison operator and allowed limit from StandardIndicator
            StandardIndicator? standardIndicator = null;

            if (labIndicator.MethodId.HasValue)
            {
                // First try with exact method match
                standardIndicator = allStandardIndicators.FirstOrDefault(si =>
                    si.StandardId == standardId.Value &&
                    si.IndicatorId == sampleIndicator.IndicatorId &&
                    si.TestMethodId == labIndicator.MethodId.Value);
            }

            // If not found with method, try matching by indicator only
            if (standardIndicator == null)
            {
                standardIndicator = allStandardIndicators.FirstOrDefault(si =>
                    si.StandardId == standardId.Value &&
                    si.IndicatorId == sampleIndicator.IndicatorId);
            }

            if (standardIndicator != null)
            {
                comparisonOperator = standardIndicator.ComparisonOperator;
                allowedLimit = standardIndicator.AllowedLimit;
                lowerOperator = standardIndicator.LowerOperator;
                lowerLimit = standardIndicator.LowerLimit;
                upperOperator = standardIndicator.UpperOperator;
                upperLimit = standardIndicator.UpperLimit;
            }
        }

        // Giữ semantics GetUserNameAsync: null nếu không có id hoặc user không tồn tại
        var approvedByName = indicator.ApprovedById.HasValue && approverNames.TryGetValue(indicator.ApprovedById.Value, out var an)
            ? an
            : null;

        string? specimenTypeName = null;
        if (sample.SpecimenTypeId.HasValue)
        {
            specimenTypeName = MasterDataSnapshotService.Pick(
                sample.SpecimenTypeName,
                specimenTypeById.GetValueOrDefault(sample.SpecimenTypeId.Value)?.Name);
        }

        // Get indicator images
        var indicatorImages = imagesByLabIndicator[indicator.LaboratoryTaskIndicatorId].ToList();

        return new QualityManagementIndicatorDto
        {
            Id = indicator.Id,
            QualityManagementIndicatorId = indicator.Id,
            TestRequestSampleIndicatorId = sampleIndicator.Id,
            LaboratoryTaskIndicatorId = indicator.LaboratoryTaskIndicatorId,
            LaboratoryTaskId = labTask.Id,
            LaboratoryId = labTask.LaboratoryId,
            LaboratoryName = laboratoryName,
            SampleId = sample.Id,
            SampleCode = sample.SampleCode,
            SampleName = sample.SampleName,
            SpecimenTypeName = specimenTypeName,
            SpecimenTypeId = sampleIndicator.SpecimenTypeId,
            IndicatorId = sampleIndicator.IndicatorId,
            IndicatorCode = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorCode, masterIndicator?.Code),
            IndicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, masterIndicator?.Name),
            IndicatorFormattedName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorFormattedName, masterIndicator?.FormattedName),
            MethodId = labIndicator.MethodId,
            MethodName = methodName,
            MethodFormattedName = methodFormattedName,
            Unit = labIndicator.Unit,
            Result = labIndicator.Result,
            ResultSentDate = labIndicator.EntryDate,
            ApprovalDate = indicator.ApprovalDate,
            StandardId = standardId,
            StandardName = standardName,
            ReferenceLimit = indicator.ReferenceLimit,
            ComparisonOperator = comparisonOperator,
            AllowedLimit = allowedLimit,
            LowerOperator = lowerOperator,
            LowerLimit = lowerLimit,
            UpperOperator = upperOperator,
            UpperLimit = upperLimit,
            ApprovalStatus = indicator.ApprovalStatus,
            RejectionReason = indicator.RejectionReason,
            IsResultSent = indicator.IsResultSent,
            QualityResultSentDate = indicator.ResultSentDate,
            IsPrinted = indicator.IsPrinted,
            PrintedDate = indicator.PrintedDate,
            ApprovedById = indicator.ApprovedById,
            ApprovedByName = approvedByName,
            Images = indicatorImages.OrderBy(x => x.CreationTime).Select(x => new IndicatorImageDto
            {
                Id = x.Id,
                LaboratoryTaskIndicatorId = x.LaboratoryTaskIndicatorId,
                FileId = x.FileId,
                FileName = x.FileName,
                FileSize = x.FileSize,
                Url = $"/api/v1/files/{x.FileId}",
                CreationTime = x.CreationTime,
                CreatorId = x.CreatorId
            }).ToList(),
            FreeTextNote = labIndicator.FreeTextNote,
            MasterDataNotes = GetMasterDataNoteContentsFromDict(labIndicator.MasterDataNoteIds, noteById),
            ParentIndicatorId = masterIndicator?.ParentIndicatorId,
            TechnicalManagerName = null,
            TechnicianId = labIndicator.TechnicianId,
            QlktApprovalDate = labIndicator.ApprovalDate,
            IndicatorApprovalStatus = labIndicator.ApprovalStatus,
            TestingStatus = DetermineTestingStatus(
                labIndicator.ApprovalStatus,
                labIndicator.TestDate,
                labIndicator.Result),
            QlclDisplayStatus = MapQLCLDisplayStatus(
                (testRequestById.GetValueOrDefault(labTask.TestRequestId)
                    ?? throw new AbpEntityNotFoundException(typeof(TestRequest), labTask.TestRequestId)).Status,
                labIndicator.ApprovalStatus,
                indicator.ApprovalStatus,
                indicator.IsPrinted,
                labIndicator.TechnicianId,
                labIndicator.MethodId,
                labIndicator.TestDate,
                labIndicator.Result),
            IsInQualityScope = true
        };
    }

    // Parse MasterDataNoteIds (JSON array hoặc comma-separated) rồi lấy content từ dict đã batch-load;
    // giữ thứ tự note theo chuỗi gốc, bỏ note không tồn tại hoặc content rỗng
    private static List<string> GetMasterDataNoteContentsFromDict(string? masterDataNoteIds, Dictionary<Guid, Note> noteById)
    {
        if (string.IsNullOrWhiteSpace(masterDataNoteIds))
        {
            return new List<string>();
        }

        var noteContents = new List<string>();

        var noteIdStrings = masterDataNoteIds.Contains("[")
            ? JsonSerializer.Deserialize<List<string>>(masterDataNoteIds) ?? new List<string>()
            : masterDataNoteIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();

        foreach (var idStr in noteIdStrings)
        {
            if (Guid.TryParse(idStr, out var noteId))
            {
                var note = noteById.GetValueOrDefault(noteId);
                if (note != null && !string.IsNullOrWhiteSpace(note.Content))
                {
                    noteContents.Add(note.Content);
                }
            }
        }

        return noteContents;
    }

    private async Task<List<QualityManagementIndicatorDto>> MapAllIndicatorsToDtoAsync(QualityManagementTask task)
    {
        var qualityIndicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var labIndicatorQuery = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
        var labTaskQuery = await _laboratoryTaskRepository.GetQueryableAsync();
        var sampleIndicatorQuery = await _sampleIndicatorRepository.GetQueryableAsync();
        var sampleQuery = await _sampleRepository.GetQueryableAsync();
        var testRequestQuery = await _testRequestRepository.GetQueryableAsync();
        var userQuery = await _userRepository.GetQueryableAsync();

        // Không join master (chỉ tiêu, phương pháp) trong query: inner join làm mất dòng khi master bị xóa mềm.
        // Master tra riêng (gồm cả đã xóa mềm), tên ưu tiên snapshot trên chứng từ.
        var rawItems = (
            from si in sampleIndicatorQuery
            join s in sampleQuery on si.TestRequestSampleId equals s.Id
            join tr in testRequestQuery on s.TestRequestId equals tr.Id
            where tr.Id == task.TestRequestId
            join li in labIndicatorQuery on si.Id equals li.TestRequestSampleIndicatorId into liJoin
            from li in liJoin.DefaultIfEmpty()
            join lt in labTaskQuery on li.LaboratoryTaskId equals lt.Id into ltJoin
            from lt in ltJoin.DefaultIfEmpty()
            join qi in qualityIndicatorQuery.Where(q => q.QualityManagementTaskId == task.Id)
                on li.Id equals qi.LaboratoryTaskIndicatorId into qiJoin
            from qi in qiJoin.DefaultIfEmpty()
            join technician in userQuery on li.TechnicianId equals technician.Id into technicianJoin
            from technician in technicianJoin.DefaultIfEmpty()
            select new
            {
                SampleIndicator = si,
                Sample = s,
                TestRequestStatus = tr.Status,
                LaboratoryTaskIndicator = li,
                LaboratoryTask = lt,
                QualityIndicator = qi,
                Technician = technician
            }).ToList();

        var masterIndicatorMap = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            rawItems.Select(x => x.SampleIndicator.IndicatorId));
        var methodMap = await Snapshot.GetDictionaryIncludingDeletedAsync<TestMethod>(
            rawItems.Select(x => x.LaboratoryTaskIndicator != null ? x.LaboratoryTaskIndicator.MethodId : x.SampleIndicator.TestMethodId));

        // Phương pháp hiển thị: có LTI → PP được gán trên LTI; chưa có LTI → PP trên phiếu yêu cầu
        (string? Name, string? FormattedName) ResolveMethod(LaboratoryTaskIndicator? li, TestRequestSampleIndicator si)
        {
            if (li != null)
            {
                if (!li.MethodId.HasValue)
                {
                    return (null, null);
                }

                var method = methodMap.GetValueOrDefault(li.MethodId.Value);
                return (MasterDataSnapshotService.Pick(li.MethodName, method?.Name),
                    MasterDataSnapshotService.Pick(li.MethodFormattedName, method?.FormattedName));
            }

            if (!si.TestMethodId.HasValue)
            {
                return (null, null);
            }

            var requestMethod = methodMap.GetValueOrDefault(si.TestMethodId.Value);
            return (MasterDataSnapshotService.Pick(si.TestMethodName, requestMethod?.Name),
                MasterDataSnapshotService.Pick(si.TestMethodFormattedName, requestMethod?.FormattedName));
        }

        string? ResolveIndicatorName(TestRequestSampleIndicator si)
            => MasterDataSnapshotService.Pick(si.IndicatorName, masterIndicatorMap.GetValueOrDefault(si.IndicatorId)?.Name);

        var labNameMap = await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(rawItems
            .Select(x => x.LaboratoryTask?.LaboratoryId ?? x.SampleIndicator.LaboratoryId));

        var specimenTypeMap = (await Snapshot.GetDictionaryIncludingDeletedAsync<SpecimenType>(
                rawItems.Select(x => x.Sample.SpecimenTypeId)))
            .ToDictionary(x => x.Key, x => x.Value.Name);

        var approvedByIds = rawItems
            .Where(x => x.QualityIndicator?.ApprovedById.HasValue == true)
            .Select(x => (Guid?)x.QualityIndicator!.ApprovedById!.Value);
        var approvedByNames = await _userNameProvider.GetUserNamesAsync(approvedByIds);
        var technicalManagerNames = await _userNameProvider.GetUserNamesAsync(rawItems
            .Where(x => x.LaboratoryTask != null)
            .SelectMany(x => x.LaboratoryTask!.TechnicalManagerIds)
            .Select(id => (Guid?)id));

        // TNV theo phân công mẫu thử
        var trialAssigneeIds = await TrialAssigneeLookup.GetAssigneeIdsAsync(rawItems
            .Where(x => x.LaboratoryTaskIndicator != null)
            .Select(x => x.LaboratoryTaskIndicator!.Id));
        var trialAssigneeNames = await _userNameProvider.GetUserNamesAsync(
            trialAssigneeIds.Values.SelectMany(ids => ids).Select(id => (Guid?)id));

        var labIndicatorIds = rawItems
            .Where(x => x.LaboratoryTaskIndicator != null)
            .Select(x => x.LaboratoryTaskIndicator!.Id)
            .Distinct()
            .ToList();
        var indicatorImages = labIndicatorIds.Any()
            ? await _indicatorImageRepository.GetListAsync(x => labIndicatorIds.Contains(x.LaboratoryTaskIndicatorId))
            : new List<IndicatorImage>();
        var indicatorImageMap = indicatorImages
            .GroupBy(x => x.LaboratoryTaskIndicatorId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.CreationTime).Select(x => new IndicatorImageDto
                {
                    Id = x.Id,
                    LaboratoryTaskIndicatorId = x.LaboratoryTaskIndicatorId,
                    FileId = x.FileId,
                    FileName = x.FileName,
                    FileSize = x.FileSize,
                    Url = $"/api/v1/files/{x.FileId}",
                    CreationTime = x.CreationTime,
                    CreatorId = x.CreatorId
                }).ToList());

        var standardIds = rawItems
            .Select(x => x.LaboratoryTaskIndicator?.StandardId ?? x.QualityIndicator?.StandardId)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();
        var standardMap = (await Snapshot.GetDictionaryIncludingDeletedAsync<Standard>(standardIds))
            .ToDictionary(x => x.Key, x => x.Value.Name);

        var masterIndicatorIds = rawItems.Select(x => x.SampleIndicator.IndicatorId).Distinct().ToList();
        var standardIndicators = standardIds.Any()
            ? await _standardIndicatorRepository.GetListAsync(si =>
                standardIds.Contains(si.StandardId) &&
                masterIndicatorIds.Contains(si.IndicatorId))
            : new List<StandardIndicator>();

        var allNoteIds = rawItems
            .Where(x => x.LaboratoryTaskIndicator != null)
            .SelectMany(x => ParseMasterDataNoteIds(x.LaboratoryTaskIndicator!.MasterDataNoteIds))
            .Distinct()
            .ToList();
        var notes = (await Snapshot.GetDictionaryIncludingDeletedAsync<Note>(allNoteIds)).Values;
        var noteMap = notes
            .Where(x => !string.IsNullOrWhiteSpace(x.Content))
            .ToDictionary(x => x.Id, x => x.Content!);

        return rawItems
            .OrderBy(x => x.Sample.SampleCode)
            .ThenBy(x => x.Sample.SampleName)
            .ThenBy(x => ResolveIndicatorName(x.SampleIndicator))
            .ThenBy(x => ResolveMethod(x.LaboratoryTaskIndicator, x.SampleIndicator).Name ?? x.LaboratoryTaskIndicator?.SubContractMethodName)
            .Select(x =>
            {
                var labIndicator = x.LaboratoryTaskIndicator;
                var qualityIndicator = x.QualityIndicator;
                var masterIndicator = masterIndicatorMap.GetValueOrDefault(x.SampleIndicator.IndicatorId);
                var method = ResolveMethod(labIndicator, x.SampleIndicator);
                var standardId = labIndicator?.StandardId ?? qualityIndicator?.StandardId;
                var standardName = standardId.HasValue && standardMap.TryGetValue(standardId.Value, out var foundStandardName)
                    ? foundStandardName
                    : null;
                if (labIndicator?.StandardId.HasValue == true)
                {
                    standardName = MasterDataSnapshotService.Pick(labIndicator.StandardName, standardName);
                }

                var effectiveMethodId = labIndicator?.MethodId ?? x.SampleIndicator.TestMethodId;
                var matchingStandardIndicator = standardId.HasValue
                    ? standardIndicators.FirstOrDefault(si =>
                        si.StandardId == standardId.Value &&
                        si.IndicatorId == x.SampleIndicator.IndicatorId &&
                        effectiveMethodId.HasValue &&
                        si.TestMethodId == effectiveMethodId.Value)
                    : null;

                matchingStandardIndicator ??= standardId.HasValue
                    ? standardIndicators.FirstOrDefault(si =>
                        si.StandardId == standardId.Value &&
                        si.IndicatorId == x.SampleIndicator.IndicatorId)
                    : null;

                var effectiveLaboratoryId = x.LaboratoryTask?.LaboratoryId ?? x.SampleIndicator.LaboratoryId;
                var laboratoryName = MasterDataSnapshotService.Pick(
                    x.LaboratoryTask != null ? x.LaboratoryTask.LaboratoryName : x.SampleIndicator.LaboratoryName,
                    effectiveLaboratoryId.HasValue && labNameMap.TryGetValue(effectiveLaboratoryId.Value, out var departmentName)
                        ? departmentName
                        : null);

                var approvedByName = qualityIndicator?.ApprovedById.HasValue == true &&
                                     approvedByNames.TryGetValue(qualityIndicator.ApprovedById.Value, out var name)
                    ? name
                    : null;

                var noteContents = labIndicator != null
                    ? ParseMasterDataNoteIds(labIndicator.MasterDataNoteIds)
                        .Where(noteId => noteMap.ContainsKey(noteId))
                        .Select(noteId => noteMap[noteId])
                        .ToList()
                    : new List<string>();

                var technicalManagerName = x.LaboratoryTask != null
                    ? technicalManagerNames.JoinNames(x.LaboratoryTask.TechnicalManagerIds)
                    : null;

                var technicianName = labIndicator != null && trialAssigneeIds.ContainsKey(labIndicator.Id)
                    ? SampleTrialAssigneeLookup.ResolveTechnicianNames(labIndicator.Id, null, trialAssigneeIds, trialAssigneeNames)
                    : x.Technician != null
                        ? string.IsNullOrWhiteSpace($"{x.Technician.Surname} {x.Technician.Name}".Trim())
                            ? x.Technician.UserName
                            : $"{x.Technician.Surname} {x.Technician.Name}".Trim()
                        : null;

                var testingStatus = labIndicator != null
                    ? DetermineTestingStatus(labIndicator.ApprovalStatus, labIndicator.TestDate, labIndicator.Result)
                    : null;

                var qlclDisplayStatus = MapQLCLDisplayStatus(
                    x.TestRequestStatus,
                    labIndicator?.ApprovalStatus,
                    qualityIndicator?.ApprovalStatus,
                    qualityIndicator?.IsPrinted ?? false,
                    labIndicator?.TechnicianId,
                    labIndicator?.MethodId,
                    labIndicator?.TestDate,
                    labIndicator?.Result);

                return new QualityManagementIndicatorDto
                {
                    Id = qualityIndicator?.Id ?? x.SampleIndicator.Id,
                    QualityManagementIndicatorId = qualityIndicator?.Id,
                    TestRequestSampleIndicatorId = x.SampleIndicator.Id,
                    LaboratoryTaskIndicatorId = labIndicator?.Id,
                    LaboratoryTaskId = x.LaboratoryTask?.Id,
                    LaboratoryId = effectiveLaboratoryId ?? Guid.Empty,
                    LaboratoryName = laboratoryName,
                    SampleId = x.Sample.Id,
                    SampleCode = x.Sample.SampleCode,
                    SampleName = x.Sample.SampleName,
                    SpecimenTypeName = x.Sample.SpecimenTypeId.HasValue
                        ? MasterDataSnapshotService.Pick(
                            x.Sample.SpecimenTypeName,
                            specimenTypeMap.TryGetValue(x.Sample.SpecimenTypeId.Value, out var specimenTypeName) ? specimenTypeName : null)
                        : null,
                    SpecimenTypeId = x.SampleIndicator.SpecimenTypeId,
                    IndicatorId = x.SampleIndicator.IndicatorId,
                    IndicatorCode = MasterDataSnapshotService.Pick(x.SampleIndicator.IndicatorCode, masterIndicator?.Code),
                    IndicatorName = MasterDataSnapshotService.Pick(x.SampleIndicator.IndicatorName, masterIndicator?.Name),
                    IndicatorFormattedName = MasterDataSnapshotService.Pick(x.SampleIndicator.IndicatorFormattedName, masterIndicator?.FormattedName),
                    MethodId = effectiveMethodId,
                    MethodName = !string.IsNullOrWhiteSpace(labIndicator?.SubContractMethodName)
                        ? labIndicator!.SubContractMethodName
                        : method.Name,
                    MethodFormattedName = !string.IsNullOrWhiteSpace(labIndicator?.SubContractMethodName)
                        ? null
                        : method.FormattedName,
                    Unit = labIndicator?.Unit,
                    Result = labIndicator?.Result,
                    ResultSentDate = labIndicator?.EntryDate,
                    ApprovalDate = qualityIndicator?.ApprovalDate,
                    StandardId = standardId,
                    StandardName = standardName,
                    ReferenceLimit = qualityIndicator?.ReferenceLimit,
                    ComparisonOperator = matchingStandardIndicator?.ComparisonOperator,
                    AllowedLimit = matchingStandardIndicator?.AllowedLimit,
                    LowerOperator = matchingStandardIndicator?.LowerOperator,
                    LowerLimit = matchingStandardIndicator?.LowerLimit,
                    UpperOperator = matchingStandardIndicator?.UpperOperator,
                    UpperLimit = matchingStandardIndicator?.UpperLimit,
                    ApprovalStatus = qualityIndicator?.ApprovalStatus,
                    RejectionReason = qualityIndicator?.RejectionReason,
                    IsResultSent = qualityIndicator?.IsResultSent ?? false,
                    QualityResultSentDate = qualityIndicator?.ResultSentDate,
                    IsPrinted = qualityIndicator?.IsPrinted ?? false,
                    PrintedDate = qualityIndicator?.PrintedDate,
                    ApprovedById = qualityIndicator?.ApprovedById,
                    ApprovedByName = approvedByName,
                    Images = labIndicator != null && indicatorImageMap.TryGetValue(labIndicator.Id, out var images)
                        ? images
                        : new List<IndicatorImageDto>(),
                    FreeTextNote = labIndicator?.FreeTextNote,
                    MasterDataNotes = noteContents,
                    ParentIndicatorId = masterIndicator?.ParentIndicatorId,
                    TechnicalManagerName = technicalManagerName,
                    TechnicianId = labIndicator?.TechnicianId,
                    TechnicianName = technicianName,
                    QlktApprovalDate = labIndicator?.ApprovalDate,
                    IndicatorApprovalStatus = labIndicator?.ApprovalStatus,
                    TestingStatus = testingStatus,
                    QlclDisplayStatus = qlclDisplayStatus,
                    IsInQualityScope = qualityIndicator != null
                };
            })
            .ToList();
    }

    private static List<Guid> ParseMasterDataNoteIds(string? masterDataNoteIds)
    {
        if (string.IsNullOrWhiteSpace(masterDataNoteIds))
        {
            return new List<Guid>();
        }

        var rawIds = masterDataNoteIds.Contains("[")
            ? JsonSerializer.Deserialize<List<string>>(masterDataNoteIds) ?? new List<string>()
            : masterDataNoteIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();

        return rawIds
            .Select(id => Guid.TryParse(id, out var noteId) ? noteId : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();
    }

    private async Task UpdateTaskStatusAsync(Guid taskId)
    {
        var task = await _taskRepository.GetAsync(taskId);
        var allIndicators = await _indicatorRepository.GetListAsync(i => i.QualityManagementTaskId == taskId);

        if (!allIndicators.Any())
        {
            return;
        }

        // Filter out parent indicators with children - only count sub-indicators and standalone indicators
        var indicators = await FilterQualityIndicatorsForStatusCalculationAsync(allIndicators);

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

        // Update TestRequest approval info when all indicators become approved
        if (allApproved && previousStatus != QualityManagementStatus.PendingPublish)
        {
            var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);

            // Only update if not already set (to preserve first approval info)
            if (!testRequest.ApprovedDate.HasValue)
            {
                var currentUserName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);

                testRequest.ApprovedDate = DateTime.Now;
                testRequest.ApprovedByUserId = CurrentUser.Id;
                testRequest.ApprovedByUserName = currentUserName;
                // Không cập nhật TestRequest.Status ở đây nữa - sẽ cập nhật khi QLCL giao BPGN
                await _testRequestRepository.UpdateAsync(testRequest);
            }
        }
    }

    /// <summary>
    /// Cập nhật trạng thái task sau khi in kết quả
    /// Đồng thời cập nhật TestRequest.Status = ReportPublished ngay khi có chỉ tiêu được in
    /// </summary>
    private async Task UpdateTaskStatusAfterPrintAsync(QualityManagementTask task)
    {
        var allIndicators = await _indicatorRepository.GetListAsync(i => i.QualityManagementTaskId == task.Id);

        // Filter out parent indicators with children - only count sub-indicators and standalone indicators
        var filteredIndicators = await FilterQualityIndicatorsForStatusCalculationAsync(allIndicators);

        // Kiểm tra còn chỉ tiêu chờ phê duyệt không
        var pendingApprovalIndicators = filteredIndicators.Where(i =>
            i.ApprovalStatus == QualityIndicatorApprovalStatus.PendingApproval).ToList();

        var approvedIndicators = filteredIndicators.Where(i =>
            i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved).ToList();

        // ƯU TIÊN 1: Còn chỉ tiêu chờ phê duyệt -> giữ PendingApproval
        if (pendingApprovalIndicators.Any())
        {
            // Nếu có chỉ tiêu đã được in nhưng vẫn còn chỉ tiêu chờ duyệt
            // -> ưu tiên giữ status PendingApproval
            task.Status = QualityManagementStatus.PendingApproval;
            await _taskRepository.UpdateAsync(task);

            // Vẫn cập nhật TestRequest nếu có chỉ tiêu đã được in
            var printedCount = approvedIndicators.Count(i => i.IsPrinted);
            if (printedCount > 0)
            {
                var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
                if (testRequest.Status != TestRequestStatus.ReportPublished)
                {
                    testRequest.Status = TestRequestStatus.ReportPublished;
                    testRequest.ReportPublishedDate = DateTime.Now;
                    testRequest.ReportPublishedByUserId = CurrentUser.Id;
                    testRequest.ReportPublishedByUserName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);
                    await _testRequestRepository.UpdateAsync(testRequest);
                }
            }
            return;
        }

        // Không còn chỉ tiêu chờ duyệt -> tính status dựa vào số lượng đã in
        if (!approvedIndicators.Any())
        {
            return;
        }

        if (!approvedIndicators.Any(i => i.IsPrinted))
        {
            // Chưa in gì - giữ PendingPublish
            return;
        }

        task.Status = await ResolvePublishStatusAsync(task, approvedIndicators);

        await _taskRepository.UpdateAsync(task);

        // Cập nhật TestRequest.Status = ReportPublished ngay khi có chỉ tiêu được in
        var testRequest2 = await _testRequestRepository.GetAsync(task.TestRequestId);
        if (testRequest2.Status != TestRequestStatus.ReportPublished)
        {
            testRequest2.Status = TestRequestStatus.ReportPublished;
            testRequest2.ReportPublishedDate = DateTime.Now;
            testRequest2.ReportPublishedByUserId = CurrentUser.Id;
            testRequest2.ReportPublishedByUserName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);
            await _testRequestRepository.UpdateAsync(testRequest2);
        }
    }

    /// <summary>
    /// Xác nhận đã giao kết quả cho BPGN
    /// </summary>
    public async Task ConfirmHandoverAsync(Guid taskId, ConfirmHandoverInput? input)
    {
        var task = await _taskRepository.GetAsync(taskId);

        // Chỉ cho phép khi đã phát hành (1 phần hoặc full)
        if (task.Status != QualityManagementStatus.PartialPublished &&
            task.Status != QualityManagementStatus.FullyPublished)
        {
            throw new System.InvalidOperationException("Chỉ có thể giao BPGN khi đã phát hành kết quả.");
        }

        // Cập nhật task
        task.Status = QualityManagementStatus.HandedOver;
        task.HandoverDate = DateTime.Now;
        task.HandoverByUserId = CurrentUser.Id;
        task.HandoverByUserName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);
        task.HandoverNote = input?.Note;
        await _taskRepository.UpdateAsync(task);

        // Cập nhật TestRequest → ReportPublished
        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);

        // Kiểm tra tất cả quality tasks đã HandedOver chưa
        var allQualityTasks = await _taskRepository.GetListAsync(qt => qt.TestRequestId == task.TestRequestId);
        var allHandedOver = allQualityTasks.All(qt => qt.Status == QualityManagementStatus.HandedOver);

        if (allHandedOver && testRequest.Status != TestRequestStatus.ReportPublished)
        {
            testRequest.Status = TestRequestStatus.ReportPublished;
            testRequest.ReportPublishedDate = DateTime.Now;
            testRequest.ReportPublishedByUserId = CurrentUser.Id;
            testRequest.ReportPublishedByUserName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);
            await _testRequestRepository.UpdateAsync(testRequest);

            // Notify BPGN (SampleReceiver)
            if (testRequest.CreatorId.HasValue)
            {
                await _notificationCreator.NotifySampleReturnReminderAsync(
                    testRequest.CreatorId.Value,
                    testRequest.ContractNumber ?? "",
                    testRequest.Id);
            }
        }
    }

    /// <summary>
    /// Lọc các QualityManagementIndicator để tính status.
    /// Loại bỏ các parent indicators có children trong cùng task.
    /// Chỉ tính status dựa trên sub-indicators và standalone indicators.
    /// </summary>
    private async Task<List<QualityManagementIndicator>> FilterQualityIndicatorsForStatusCalculationAsync(
        List<QualityManagementIndicator> qualityIndicators)
    {
        if (!qualityIndicators.Any())
        {
            return qualityIndicators;
        }

        // Bước 1: Lấy tất cả LaboratoryTaskIndicator IDs
        var labIndicatorIds = qualityIndicators.Select(qi => qi.LaboratoryTaskIndicatorId).Distinct().ToList();

        // Bước 2: Query tất cả LaboratoryTaskIndicators một lần
        var labIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            li => labIndicatorIds.Contains(li.Id));
        var labIndicatorMap = labIndicators.ToDictionary(li => li.Id, li => li);

        // Bước 3: Lấy tất cả TestRequestSampleIndicator IDs
        var sampleIndicatorIds = labIndicators.Select(li => li.TestRequestSampleIndicatorId).Distinct().ToList();

        // Bước 4: Query tất cả SampleIndicators một lần
        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(
            si => sampleIndicatorIds.Contains(si.Id));
        var sampleIndicatorById = sampleIndicators.ToDictionary(si => si.Id);

        // Bước 5: Lấy tất cả IndicatorIds
        var indicatorIds = sampleIndicators.Select(si => si.IndicatorId).Distinct().ToList();

        // Bước 6: Query tất cả Master Indicators một lần (gồm cả đã xóa mềm — giữ cấu trúc combo của phiếu cũ)
        var indicatorMap = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(indicatorIds);

        // Bước 7: Dòng (mẫu + chỉ tiêu + PP + nền mẫu) để ghép cha/con (cha/con chỉ xét trong cùng 1 mẫu)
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

        // Bước 8: Xác định các dòng cha có chỉ tiêu phụ trong cùng task
        var parentRowIdsWithSubs = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(rows);

        // Bước 9: Loại bỏ các dòng cha có children; sub-indicator, standalone và dòng không tìm thấy mapping (edge case) giữ lại
        return qualityIndicators.Where(qi => !parentRowIdsWithSubs.Contains(qi.Id)).ToList();
    }

    /// <summary>
    /// Trạng thái phát hành khi tất cả chỉ tiêu đã duyệt: dựa vào số chỉ tiêu đã in
    /// so với tổng chỉ tiêu thực tế của phiếu yêu cầu (không chỉ QM indicators)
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
        var indicatorMap = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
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

    #endregion

    #region Sample Assignment Log

    public async Task<PagedResultDto<SampleAssignmentLogDto>> GetSampleAssignmentLogAsync(GetSampleAssignmentLogInput input)
    {
        // Build base query starting from TestRequestSampleIndicator (để lấy TẤT CẢ phiếu yêu cầu)
        var qualityIndicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var labIndicatorQuery = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
        var labTaskQuery = await _laboratoryTaskRepository.GetQueryableAsync();
        var sampleIndicatorQuery = await _sampleIndicatorRepository.GetQueryableAsync();
        var sampleQuery = await _sampleRepository.GetQueryableAsync();
        var testRequestQuery = await _testRequestRepository.GetQueryableAsync();
        var qualityTaskQuery = await _taskRepository.GetQueryableAsync();
        var masterIndicatorQuery = await _masterIndicatorRepository.GetQueryableAsync();
        var testMethodQuery = await _testMethodRepository.GetQueryableAsync();
        var userQuery = await _userRepository.GetQueryableAsync();

        // Join all tables starting from TestRequestSampleIndicator with LEFT JOINs
        // Điều này cho phép hiển thị TẤT CẢ phiếu yêu cầu, kể cả chưa gửi KTN/QLKT
        var query = from si in sampleIndicatorQuery
                    join s in sampleQuery on si.TestRequestSampleId equals s.Id
                    join tr in testRequestQuery on s.TestRequestId equals tr.Id
                    // LEFT JOIN master chỉ tiêu — master bị xóa mềm thì dòng vẫn hiển thị, tên lấy từ snapshot
                    join mi in masterIndicatorQuery on si.IndicatorId equals mi.Id into miJoin
                    from mi in miJoin.DefaultIfEmpty()
                    // Chỉ tiêu cha (nếu là chỉ tiêu phụ) — tên dự phòng khi dòng cha không có trong danh sách
                    join pmi in masterIndicatorQuery on mi.ParentIndicatorId equals (Guid?)pmi.Id into pmiJoin
                    from pmi in pmiJoin.DefaultIfEmpty()
                    // LEFT JOIN với LaboratoryTaskIndicator (có thể chưa gửi KTN)
                    join li in labIndicatorQuery on si.Id equals li.TestRequestSampleIndicatorId into liJoin
                    from li in liJoin.DefaultIfEmpty()
                    // LEFT JOIN với LaboratoryTask
                    join lt in labTaskQuery on li.LaboratoryTaskId equals lt.Id into ltJoin
                    from lt in ltJoin.DefaultIfEmpty()
                    // LEFT JOIN với QualityManagementIndicator (có thể chưa gửi QLKT)
                    join qi in qualityIndicatorQuery on li.Id equals qi.LaboratoryTaskIndicatorId into qiJoin
                    from qi in qiJoin.DefaultIfEmpty()
                    // LEFT JOIN với QualityManagementTask
                    join qt in qualityTaskQuery on qi.QualityManagementTaskId equals qt.Id into qtJoin
                    from qt in qtJoin.DefaultIfEmpty()
                    // LEFT JOIN với TestMethod
                    join tm in testMethodQuery on (li != null ? li.MethodId : si.TestMethodId) equals tm.Id into tmJoin
                    from tm in tmJoin.DefaultIfEmpty()
                    // LEFT JOIN với User (Technician)
                    join technician in userQuery on li.TechnicianId equals technician.Id into technicianJoin
                    from technician in technicianJoin.DefaultIfEmpty()
                    select new
                    {
                        // TestRequest info
                        TestRequestId = tr.Id,
                        QualityTaskId = qt != null ? (Guid?)qt.Id : null,
                        LaboratoryTaskId = lt != null ? (Guid?)lt.Id : null,
                        ContractNumber = tr.ContractNumber,
                        ContractDate = tr.ContractDate,
                        TestRequestStatus = tr.Status,
                        RequestCompletionDate = si.RequestDate ?? tr.ExpectedCompletionDate ?? (lt != null ? lt.RequestCompletionDate : null),

                        // Sample info
                        SampleId = s.Id,
                        SampleCode = s.SampleCode,
                        SampleName = s.SampleName,
                        SampleQuantity = s.SampleQuantity,
                        SampleStatusText = s.StatusText,

                        // Indicator info
                        TestRequestSampleIndicatorId = si.Id,
                        LaboratoryTaskIndicatorId = li != null ? (Guid?)li.Id : null,
                        // Ưu tiên snapshot trên chứng từ, fallback master
                        IndicatorName = si.IndicatorName != null && si.IndicatorName != ""
                            ? si.IndicatorName
                            : (mi != null ? mi.Name : null),
                        IndicatorFormattedName = si.IndicatorFormattedName != null && si.IndicatorFormattedName != ""
                            ? si.IndicatorFormattedName
                            : (mi != null ? mi.FormattedName : null),
                        MethodName = li != null && li.SubContractMethodName != null && li.SubContractMethodName.Trim() != ""
                            ? li.SubContractMethodName
                            : li != null
                                ? (li.MethodName != null && li.MethodName != "" ? li.MethodName : (tm != null ? tm.Name : null))
                                : (si.TestMethodName != null && si.TestMethodName != "" ? si.TestMethodName : (tm != null ? tm.Name : null)),
                        MethodFormattedName = li != null && li.SubContractMethodName != null && li.SubContractMethodName.Trim() != ""
                            ? null
                            : li != null
                                ? (li.MethodFormattedName != null && li.MethodFormattedName != "" ? li.MethodFormattedName : (tm != null ? tm.FormattedName : null))
                                : (si.TestMethodFormattedName != null && si.TestMethodFormattedName != "" ? si.TestMethodFormattedName : (tm != null ? tm.FormattedName : null)),
                        Unit = li != null ? li.Unit : null,
                        // Ngày nhận mẫu = ngày in phiếu thử nghiệm (BM05)
                        TransferDate = tr.FormPrintedDate,
                        TestDate = li != null ? li.TestDate : null,
                        Result = li != null ? li.Result : null,

                        // Assignment info
                        TechnicalManagerIds = lt != null ? lt.TechnicalManagerIds : null,
                        AssignedById = li != null ? li.AssignedById : null,
                        TechnicianName = technician != null ? (technician.Name ?? technician.UserName) : null,
                        EntryDate = li != null ? li.EntryDate : null,
                        QlktApprovalDate = li != null ? li.ApprovalDate : null,

                        // Status for highlighting
                        IndicatorApprovalStatus = li != null ? (IndicatorApprovalStatus?)li.ApprovalStatus : null,
                        QualityApprovalStatus = qi != null ? (QualityIndicatorApprovalStatus?)qi.ApprovalStatus : null,
                        IsReportPublished = qi != null && qi.IsPrinted,

                        // Additional fields for QLCLDisplayStatus mapping
                        TechnicianId = li != null ? (Guid?)li.TechnicianId : null,
                        MethodId = li != null ? (Guid?)li.MethodId : null,

                        // Phòng lab (lọc): đã gửi PTN thì theo công việc phòng, chưa gửi thì theo phòng chọn trên phiếu YC
                        LaboratoryId = lt != null ? (Guid?)lt.LaboratoryId : si.LaboratoryId,

                        // Lọc chỉ tiêu / phương pháp (phương pháp: theo PTN nếu đã gửi, ngược lại theo phiếu YC)
                        IndicatorId = si.IndicatorId,
                        ParentIndicatorId = mi != null ? mi.ParentIndicatorId : null,
                        ParentIndicatorName = pmi != null ? pmi.Name : null,
                        ParentIndicatorFormattedName = pmi != null ? pmi.FormattedName : null,
                        FilterMethodId = li != null ? li.MethodId : si.TestMethodId
                    };

        // Apply filters
        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            // Tìm theo đúng nội dung hiển thị: Số HĐ, Mã mẫu, Tên mẫu, Chỉ tiêu (gồm tên chỉ tiêu cha trên dòng con), Phương pháp
            var searchLower = input.Search.Trim().ToLower();
            query = query.Where(x =>
                (x.ContractNumber != null && x.ContractNumber.ToLower().Contains(searchLower)) ||
                (x.SampleCode != null && x.SampleCode.ToLower().Contains(searchLower)) ||
                (x.SampleName != null && x.SampleName.ToLower().Contains(searchLower)) ||
                (x.IndicatorName != null && x.IndicatorName.ToLower().Contains(searchLower)) ||
                (x.ParentIndicatorName != null && x.ParentIndicatorName.ToLower().Contains(searchLower)) ||
                (x.MethodName != null && x.MethodName.ToLower().Contains(searchLower)));
        }

        if (input.TestRequestStatus.HasValue)
        {
            query = query.Where(x => x.TestRequestStatus == input.TestRequestStatus.Value);
        }

        if (input.FromDate.HasValue)
        {
            query = query.Where(x => x.TransferDate >= input.FromDate.Value);
        }

        if (input.ToDate.HasValue)
        {
            var toDateEnd = input.ToDate.Value.Date.AddDays(1);
            query = query.Where(x => x.TransferDate < toDateEnd);
        }

        if (input.LaboratoryIds != null && input.LaboratoryIds.Count > 0)
        {
            query = query.Where(x => x.LaboratoryId.HasValue && input.LaboratoryIds.Contains(x.LaboratoryId.Value));
        }

        // Chọn chỉ tiêu cha thì hiện kèm chỉ tiêu phụ
        if (input.IndicatorIds is { Count: > 0 })
        {
            var indicatorIds = input.IndicatorIds.ToList();
            query = query.Where(x =>
                indicatorIds.Contains(x.IndicatorId) ||
                (x.ParentIndicatorId.HasValue && indicatorIds.Contains(x.ParentIndicatorId.Value)));
        }

        if (input.MethodIds is { Count: > 0 })
        {
            var methodIds = input.MethodIds.ToList();
            query = query.Where(x => x.FilterMethodId.HasValue && methodIds.Contains(x.FilterMethodId.Value));
        }

        // Apply sorting - CRITICAL: Must sort by ContractNumber then SampleId first to ensure row spanning works correctly
        var sortingKey = string.IsNullOrWhiteSpace(input.Sorting) ? SortingFields.ContractDateDesc : input.Sorting.ToLower();

        var sortedQuery = sortingKey switch
        {
            SortingFields.RequestCompletionDate => query.OrderBy(x => x.RequestCompletionDate).ThenBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            SortingFields.RequestCompletionDateDesc => query.OrderByDescending(x => x.RequestCompletionDate).ThenBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            SortingFields.ContractNumber => query.OrderBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            SortingFields.ContractNumberDesc => query.OrderByDescending(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            SortingFields.TransferDate => query.OrderBy(x => x.TransferDate).ThenBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            SortingFields.TransferDateDesc => query.OrderByDescending(x => x.TransferDate).ThenBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            SortingFields.ContractDate => query.OrderBy(x => x.ContractDate).ThenBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            SortingFields.ContractDateDesc => query.OrderByDescending(x => x.ContractDate).ThenBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName),
            _ => query.OrderByDescending(x => x.ContractDate).ThenBy(x => x.ContractNumber).ThenBy(x => x.SampleId).ThenBy(x => x.IndicatorName)
        };

        // Pagination by contract count (not row count)
        // skipCount and maxResultCount refer to number of contracts, not rows
        var allItems = sortedQuery.ToList();

        // Filter by QLCLDisplayStatus if specified (computed in-memory)
        if (input.QlclDisplayStatuses != null && input.QlclDisplayStatuses.Count > 0)
        {
            var statusSet = new HashSet<int>(input.QlclDisplayStatuses);
            allItems = allItems.Where(x =>
            {
                var status = MapQLCLDisplayStatus(
                    x.TestRequestStatus,
                    x.IndicatorApprovalStatus,
                    x.QualityApprovalStatus,
                    x.IsReportPublished,
                    x.TechnicianId,
                    x.MethodId,
                    x.TestDate,
                    x.Result);
                return status.HasValue && statusSet.Contains((int)status.Value);
            }).ToList();
        }

        // Count unique contracts (not rows) for pagination - after QLCLDisplayStatus filtering
        var totalContractCount = allItems.Select(x => x.ContractNumber).Distinct().Count();

        var items = GetItemsByContractPagination(allItems, input.SkipCount, input.MaxResultCount);
        var technicalManagerNames = await _userNameProvider.GetUserNamesAsync(items
            .SelectMany(x => (x.TechnicalManagerIds ?? new List<Guid>()).Select(id => (Guid?)id).Append(x.AssignedById)));

        // TNV theo phân công mẫu thử
        var trialAssigneeIds = await TrialAssigneeLookup.GetAssigneeIdsAsync(items
            .Where(x => x.LaboratoryTaskIndicatorId.HasValue)
            .Select(x => x.LaboratoryTaskIndicatorId!.Value));
        var trialAssigneeNames = await _userNameProvider.GetUserNamesAsync(
            trialAssigneeIds.Values.SelectMany(ids => ids).Select(id => (Guid?)id));

        // Map to DTOs
        var dtos = items.Select(x => new SampleAssignmentLogDto
        {
            TestRequestId = x.TestRequestId,
            QualityTaskId = x.QualityTaskId,
            LaboratoryTaskId = x.LaboratoryTaskId,
            ContractNumber = x.ContractNumber,
            TestRequestStatus = x.TestRequestStatus,
            RequestCompletionDate = x.RequestCompletionDate,
            ContractDate = x.ContractDate,
            SampleId = x.SampleId,
            SampleCode = x.SampleCode,
            SampleName = x.SampleName,
            SampleQuantity = x.SampleQuantity,
            SampleStatusText = x.SampleStatusText,
            TestRequestSampleIndicatorId = x.TestRequestSampleIndicatorId,
            LaboratoryTaskIndicatorId = x.LaboratoryTaskIndicatorId,
            IndicatorName = x.IndicatorName,
            IndicatorFormattedName = x.IndicatorFormattedName,
            MasterIndicatorId = x.IndicatorId,
            MethodId = x.FilterMethodId,
            ParentIndicatorId = x.ParentIndicatorId,
            ParentIndicatorName = x.ParentIndicatorName,
            ParentIndicatorFormattedName = x.ParentIndicatorFormattedName,
            MethodName = x.MethodName,
            MethodFormattedName = x.MethodFormattedName,
            Unit = x.Unit,
            TransferDate = x.TransferDate,
            TestDate = x.TestDate,
            Result = x.Result,
            TechnicalManagerName = technicalManagerNames.TechnicalManagerNameOf(x.AssignedById, x.TechnicalManagerIds),
            TechnicianName = x.LaboratoryTaskIndicatorId.HasValue && trialAssigneeIds.ContainsKey(x.LaboratoryTaskIndicatorId.Value)
                ? SampleTrialAssigneeLookup.ResolveTechnicianNames(x.LaboratoryTaskIndicatorId.Value, null, trialAssigneeIds, trialAssigneeNames)
                : x.TechnicianName,
            EntryDate = x.EntryDate,
            QlktApprovalDate = x.QlktApprovalDate,
            IndicatorApprovalStatus = x.IndicatorApprovalStatus,
            // TestingStatus will be determined based on IndicatorApprovalStatus
            TestingStatus = x.IndicatorApprovalStatus.HasValue
                ? DetermineTestingStatus(x.IndicatorApprovalStatus.Value, x.TestDate, x.Result)
                : null,
            // QLCLDisplayStatus - trạng thái hiển thị cho trang QLCL
            QLCLDisplayStatus = MapQLCLDisplayStatus(
                x.TestRequestStatus,
                x.IndicatorApprovalStatus,
                x.QualityApprovalStatus,
                x.IsReportPublished,
                x.TechnicianId,
                x.MethodId,
                x.TestDate,
                x.Result),
            QualityApprovalStatus = x.QualityApprovalStatus,
            IsReportPublished = x.IsReportPublished
        }).ToList();

        return new PagedResultDto<SampleAssignmentLogDto>(totalContractCount, SampleLogSubIndicatorGrouping.Apply(dtos));
    }

    public async Task<QLCLSampleAssignmentLogStatisticsDto> GetSampleAssignmentLogStatisticsAsync()
    {
        // Reuse the same base query as GetSampleAssignmentLogAsync but without filters/pagination
        var qualityIndicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var labIndicatorQuery = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
        var labTaskQuery = await _laboratoryTaskRepository.GetQueryableAsync();
        var sampleIndicatorQuery = await _sampleIndicatorRepository.GetQueryableAsync();
        var sampleQuery = await _sampleRepository.GetQueryableAsync();
        var testRequestQuery = await _testRequestRepository.GetQueryableAsync();

        // Build base query - same JOIN structure as GetSampleAssignmentLogAsync
        var query = from si in sampleIndicatorQuery
                    join s in sampleQuery on si.TestRequestSampleId equals s.Id
                    join tr in testRequestQuery on s.TestRequestId equals tr.Id
                    // LEFT JOIN với LaboratoryTaskIndicator (có thể chưa gửi KTN)
                    join li in labIndicatorQuery on si.Id equals li.TestRequestSampleIndicatorId into liJoin
                    from li in liJoin.DefaultIfEmpty()
                    // LEFT JOIN với LaboratoryTask
                    join lt in labTaskQuery on li.LaboratoryTaskId equals lt.Id into ltJoin
                    from lt in ltJoin.DefaultIfEmpty()
                    // LEFT JOIN với QualityManagementIndicator (có thể chưa gửi QLKT)
                    join qi in qualityIndicatorQuery on li.Id equals qi.LaboratoryTaskIndicatorId into qiJoin
                    from qi in qiJoin.DefaultIfEmpty()
                    select new
                    {
                        TestRequestStatus = tr.Status,
                        IndicatorApprovalStatus = li != null ? (IndicatorApprovalStatus?)li.ApprovalStatus : null,
                        QualityApprovalStatus = qi != null ? (QualityIndicatorApprovalStatus?)qi.ApprovalStatus : null,
                        IsReportPublished = qi != null && qi.IsPrinted,
                        TechnicianId = li != null ? (Guid?)li.TechnicianId : null,
                        MethodId = li != null ? (Guid?)li.MethodId : null,
                        TestDate = li != null ? li.TestDate : (DateTime?)null,
                        Result = li != null ? li.Result : null,
                    };

        var allItems = query.ToList();

        var statusCounts = allItems
            .Select(x => MapQLCLDisplayStatus(
                x.TestRequestStatus,
                x.IndicatorApprovalStatus,
                x.QualityApprovalStatus,
                x.IsReportPublished,
                x.TechnicianId,
                x.MethodId,
                x.TestDate,
                x.Result))
            .Where(s => s.HasValue)
            .Select(s => s!.Value)
            .ToList();

        return new QLCLSampleAssignmentLogStatisticsDto
        {
            Total = statusCounts.Count,
            ToDo = statusCounts.Count(s => s == QLCLDisplayStatus.ToDo || s == QLCLDisplayStatus.Testing),
            WaitingQLKTApproval = statusCounts.Count(s => s == QLCLDisplayStatus.WaitingQLKTApproval),
            WaitingQLCLApproval = statusCounts.Count(s => s == QLCLDisplayStatus.WaitingQLCLApproval),
            WaitingForPublishing = statusCounts.Count(s => s == QLCLDisplayStatus.WaitingForPublishing),
            Published = statusCounts.Count(s => s == QLCLDisplayStatus.Published),
        };
    }

    /// <summary>
    /// Determine TestingStatus based on IndicatorApprovalStatus and other fields
    /// </summary>
    private static TestingStatus? DetermineTestingStatus(
        IndicatorApprovalStatus approvalStatus,
        DateTime? testDate,
        string? result)
    {
        // If already has result, it's completed or pending approval
        if (!string.IsNullOrWhiteSpace(result))
        {
            return approvalStatus == IndicatorApprovalStatus.Approved
                ? TestingStatus.Completed
                : TestingStatus.PendingApproval;
        }

        // If test date is set but no result, it's in progress
        if (testDate.HasValue)
        {
            return TestingStatus.InProgress;
        }

        // Otherwise, not started
        return approvalStatus == IndicatorApprovalStatus.AcceptedForTesting
            ? TestingStatus.NotStarted
            : null;
    }

    /// <summary>
    /// Map to QLCLDisplayStatus for QLCL page - Sổ nhận việc
    /// Flow: Mới → Chờ thanh toán → Đang xem xét YC → Từ chối/Chờ giao việc → Cần làm → Đang TN → Chờ QLKT duyệt → Chờ QLCL duyệt → Chờ phát hành → Đã phát hành
    /// </summary>
    private static QLCLDisplayStatus? MapQLCLDisplayStatus(
        TestRequestStatus testRequestStatus,
        IndicatorApprovalStatus? indicatorApprovalStatus,
        QualityIndicatorApprovalStatus? qualityApprovalStatus,
        bool isReportPublished,
        Guid? technicianId,
        Guid? methodId,
        DateTime? testDate,
        string? result)
    {
        if (testRequestStatus == TestRequestStatus.Cancelled)
        {
            return QLCLDisplayStatus.RequestCancelled;
        }

        // 1. Đã phát hành báo cáo
        if (isReportPublished)
        {
            return QLCLDisplayStatus.Published;
        }

        // 2. Chờ phát hành - QLCL đã duyệt nhưng chưa phát hành
        if (qualityApprovalStatus == QualityIndicatorApprovalStatus.Approved)
        {
            return QLCLDisplayStatus.WaitingForPublishing;
        }

        // 3. QLCL từ chối kết quả
        if (qualityApprovalStatus == QualityIndicatorApprovalStatus.Rejected)
        {
            return QLCLDisplayStatus.QLCLRejected;
        }

        // 4. Chờ QLCL duyệt - QLKT đã duyệt, chờ QLCL
        // Bao gồm cả trường hợp qualityApprovalStatus == null (edge case khi QLKT duyệt nhưng chưa tạo QualityManagementIndicator)
        if (indicatorApprovalStatus == IndicatorApprovalStatus.Approved &&
            (qualityApprovalStatus == QualityIndicatorApprovalStatus.PendingApproval || qualityApprovalStatus == null))
        {
            return QLCLDisplayStatus.WaitingQLCLApproval;
        }

        // 5. QLKT từ chối kết quả
        if (indicatorApprovalStatus == IndicatorApprovalStatus.Rejected)
        {
            return QLCLDisplayStatus.ResultRejected;
        }

        // 6. Chờ QLKT duyệt - KTV đã gửi kết quả
        if (indicatorApprovalStatus == IndicatorApprovalStatus.Entered)
        {
            return QLCLDisplayStatus.WaitingQLKTApproval;
        }

        // 7. Đang thử nghiệm - đã có testDate hoặc đã bắt đầu TN
        if (indicatorApprovalStatus == IndicatorApprovalStatus.AcceptedForTesting &&
            (testDate.HasValue || !string.IsNullOrWhiteSpace(result)))
        {
            return QLCLDisplayStatus.Testing;
        }

        // 8. Cần làm - đã giao việc (có TechnicianId và MethodId)
        if (indicatorApprovalStatus == IndicatorApprovalStatus.AcceptedForTesting &&
            technicianId.HasValue && methodId.HasValue)
        {
            return QLCLDisplayStatus.ToDo;
        }

        // 9. Chờ giao việc - đã chấp nhận nhưng chưa giao KTV
        if (indicatorApprovalStatus == IndicatorApprovalStatus.AcceptedForTesting)
        {
            return QLCLDisplayStatus.WaitingForAssignment;
        }

        // 10. QLCL/QLKT từ chối yêu cầu TN
        if (indicatorApprovalStatus == IndicatorApprovalStatus.TestingRejected)
        {
            return QLCLDisplayStatus.Rejected;
        }

        // 11. Kiểm tra theo TestRequestStatus
        switch (testRequestStatus)
        {
            case TestRequestStatus.New:
                return QLCLDisplayStatus.New;

            case TestRequestStatus.PendingPayment:
                return QLCLDisplayStatus.WaitingForPayment;

            case TestRequestStatus.UnderReview:
            case TestRequestStatus.WaitingCustomerConfirm:
                return QLCLDisplayStatus.UnderReview;

            case TestRequestStatus.Completed:
                return QLCLDisplayStatus.Published;

            default:
                // Các trạng thái khác map về UnderReview nếu chưa có IndicatorApprovalStatus
                if (!indicatorApprovalStatus.HasValue)
                {
                    return QLCLDisplayStatus.UnderReview;
                }
                return QLCLDisplayStatus.ToDo;
        }
    }

    /// <summary>
    /// Get items by contract pagination.
    /// skipCount and maxResultCount refer to number of contracts, not rows.
    /// Returns all rows belonging to the selected contracts.
    /// </summary>
    private static List<T> GetItemsByContractPagination<T>(List<T> allItems, int skipCount, int maxResultCount) where T : class
    {
        if (allItems.Count == 0 || maxResultCount <= 0)
            return new List<T>();

        // Get ContractNumber property via reflection (works for anonymous types)
        var contractNumberProperty = typeof(T).GetProperty("ContractNumber");
        if (contractNumberProperty == null)
        {
            // Fallback to standard pagination if no ContractNumber property
            return allItems.Skip(skipCount).Take(maxResultCount).ToList();
        }

        Func<T, string?> getContractNumber = item => contractNumberProperty.GetValue(item) as string;

        // Get unique contract numbers in order of appearance
        var uniqueContracts = new List<string?>();
        string? lastContract = null;
        foreach (var item in allItems)
        {
            var contract = getContractNumber(item);
            if (contract != lastContract)
            {
                uniqueContracts.Add(contract);
                lastContract = contract;
            }
        }

        // Apply pagination to contracts (skip and take by contract count)
        var selectedContracts = uniqueContracts
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToHashSet();

        // Return all rows belonging to the selected contracts
        return allItems
            .Where(item => selectedContracts.Contains(getContractNumber(item)))
            .ToList();
    }

    #endregion

    // ── Bug #69: trim lý do từ chối, bắt buộc ≥ 10 ký tự sau khi trim ──────

    private const int RejectReasonMinLength = 10;

    private static string NormalizeRejectReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            throw new ValidationException("reason", "Vui lòng nhập lý do từ chối.");
        if (trimmed.Length < RejectReasonMinLength)
            throw new ValidationException("reason", $"Lý do từ chối phải có ít nhất {RejectReasonMinLength} ký tự.");
        return trimmed;
    }

    private static string NormalizeSpaces(string? value) =>
        string.Join(' ', (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
