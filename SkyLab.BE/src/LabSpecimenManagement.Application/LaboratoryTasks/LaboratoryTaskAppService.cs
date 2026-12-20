using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Indicators;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.Testing;
using LabSpecimenManagement.TestRequests;
using LabSpecimenManagement.Users;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace LabSpecimenManagement.LaboratoryTasks;

[Authorize]
public partial class LaboratoryTaskAppService : ApplicationService, ILaboratoryTaskAppService
{
    // Support both English role names (from seed data) and Vietnamese role names (from production)
    private static readonly string[] QualityManagerRoleNames = { "QualityManager", "Quản lý chất lượng" };

    // Positions that are considered as technicians (for dropdown filtering)
    private static readonly string[] TechnicianPositions = BranchConsts.TechnicianPositions;

    private UserBranchProfileProvider BranchProfiles => LazyServiceProvider.LazyGetRequiredService<UserBranchProfileProvider>();

    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly IRepository<LaboratoryTaskSupporter, Guid> _supporterRepository;
    private readonly IRepository<IndicatorRejectionHistory, Guid> _rejectionHistoryRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;
    private readonly IRepository<Indicator, Guid> _indicatorRepository;
    private readonly IRepository<IndicatorGroup, Guid> _indicatorGroupRepository;
    private readonly IRepository<TestMethod, Guid> _testMethodRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IUserNameProvider _userNameProvider;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly ITestRequestAppService _testRequestAppService;
    private readonly IRepository<QualityManagementTask, Guid> _qualityTaskRepository;
    private readonly IRepository<QualityManagementIndicator, Guid> _qualityIndicatorRepository;
    private readonly IRepository<QualityIndicatorStatusHistory, Guid> _qualityIndicatorHistoryRepository;
    private readonly INotificationCreator _notificationCreator;
    private readonly IRepository<Standard, Guid> _standardRepository;
    private readonly IRepository<StandardIndicator, Guid> _standardIndicatorRepository;
    private readonly IRepository<IndicatorImage, Guid> _indicatorImageRepository;
    private readonly IRepository<SampleIndicatorNote, Guid> _sampleIndicatorNoteRepository;
    private readonly IRepository<MethodChangeHistory, Guid> _methodChangeHistoryRepository;
    private IRepository<TechnicianAssignmentHistory, Guid> TechnicianAssignmentHistoryRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<TechnicianAssignmentHistory, Guid>>();
    private readonly IRepository<Note, Guid> _noteRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<LaboratoryDepartmentSupporter, Guid> _departmentSupporterRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;

    /// <summary>Snapshot master data cho chứng từ (lấy lazy, không đổi constructor)</summary>
    private MasterDataSnapshotService Snapshot => LazyServiceProvider.LazyGetRequiredService<MasterDataSnapshotService>();

    public LaboratoryTaskAppService(
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        IRepository<LaboratoryTaskSupporter, Guid> supporterRepository,
        IRepository<IndicatorRejectionHistory, Guid> rejectionHistoryRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        IRepository<Laboratory, Guid> laboratoryRepository,
        IRepository<Indicator, Guid> indicatorRepository,
        IRepository<IndicatorGroup, Guid> indicatorGroupRepository,
        IRepository<TestMethod, Guid> testMethodRepository,
        IIdentityUserRepository userRepository,
        IUserNameProvider userNameProvider,
        IIdentityRoleRepository roleRepository,
        ITestRequestAppService testRequestAppService,
        IRepository<QualityManagementTask, Guid> qualityTaskRepository,
        IRepository<QualityManagementIndicator, Guid> qualityIndicatorRepository,
        IRepository<QualityIndicatorStatusHistory, Guid> qualityIndicatorHistoryRepository,
        INotificationCreator notificationCreator,
        IRepository<Standard, Guid> standardRepository,
        IRepository<StandardIndicator, Guid> standardIndicatorRepository,
        IRepository<IndicatorImage, Guid> indicatorImageRepository,
        IRepository<SampleIndicatorNote, Guid> sampleIndicatorNoteRepository,
        IRepository<MethodChangeHistory, Guid> methodChangeHistoryRepository,
        IRepository<Note, Guid> noteRepository,
        IRepository<Department, Guid> departmentRepository,
        IRepository<LaboratoryDepartmentSupporter, Guid> departmentSupporterRepository,
        IRepository<SpecimenType, Guid> specimenTypeRepository)
    {
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _supporterRepository = supporterRepository;
        _rejectionHistoryRepository = rejectionHistoryRepository;
        _testRequestRepository = testRequestRepository;
        _sampleRepository = sampleRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _laboratoryRepository = laboratoryRepository;
        _indicatorRepository = indicatorRepository;
        _indicatorGroupRepository = indicatorGroupRepository;
        _testMethodRepository = testMethodRepository;
        _userRepository = userRepository;
        _userNameProvider = userNameProvider;
        _roleRepository = roleRepository;
        _testRequestAppService = testRequestAppService;
        _qualityTaskRepository = qualityTaskRepository;
        _qualityIndicatorRepository = qualityIndicatorRepository;
        _qualityIndicatorHistoryRepository = qualityIndicatorHistoryRepository;
        _notificationCreator = notificationCreator;
        _standardRepository = standardRepository;
        _standardIndicatorRepository = standardIndicatorRepository;
        _indicatorImageRepository = indicatorImageRepository;
        _sampleIndicatorNoteRepository = sampleIndicatorNoteRepository;
        _methodChangeHistoryRepository = methodChangeHistoryRepository;
        _noteRepository = noteRepository;
        _departmentRepository = departmentRepository;
        _departmentSupporterRepository = departmentSupporterRepository;
        _specimenTypeRepository = specimenTypeRepository;
    }

    public async Task<LaboratoryTaskDto> GetAsync(Guid id)
    {
        var task = await _laboratoryTaskRepository.GetAsync(id);
        return await MapToDetailDtoAsync(task);
    }

    public async Task<PagedResultDto<LaboratoryTaskDto>> GetFilteredListAsync(GetLaboratoryTaskListDto input)
    {
        var queryable = await _laboratoryTaskRepository.GetQueryableAsync();

        // Filter by current user's access (admin sees all, others see tasks where they are QLKT or supporter)
        var currentUserId = CurrentUser.Id;
        if (currentUserId.HasValue && !CurrentUser.IsInRole(AppConstants.RoleAdmin))
        {
            // Get task IDs where current user is a supporter (chỉ cho incomplete tasks)
            var supporterTaskIds = (await _supporterRepository.GetListAsync(s => s.UserId == currentUserId.Value))
                .Select(s => s.LaboratoryTaskId)
                .ToHashSet();

            // Lấy danh sách LaboratoryId mà user là QLKT của phòng ban
            var managedLaboratoryIds = (await _laboratoryRepository.GetListAsync(
                lab => lab.TechnicalManagerIds.Contains(currentUserId.Value)))
                .Select(lab => lab.Id)
                .ToHashSet();

            // Lấy danh sách LaboratoryId mà user là department supporter (chưa hết hạn)
            var departmentSupporterLabIds = (await _departmentSupporterRepository.GetListAsync(
                ds => ds.UserId == currentUserId.Value && ds.ExpirationDate > DateTime.UtcNow))
                .Select(ds => ds.LaboratoryId)
                .ToHashSet();

            // Filter: current user is QLKT của phòng ban OR QLKT của task OR supporter OR department supporter
            // Supporter chỉ thấy task chưa hoàn thành (status != SentToQuality)
            queryable = queryable.Where(x =>
                managedLaboratoryIds.Contains(x.LaboratoryId) ||
                x.TechnicalManagerIds.Contains(currentUserId.Value) ||
                (supporterTaskIds.Contains(x.Id) && x.Status != LaboratoryTaskStatus.SentToQuality) ||
                departmentSupporterLabIds.Contains(x.LaboratoryId));
        }

        // Apply search filter - search by ContractNumber and TechnicalManager name
        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.Trim();

            // Get list of TechnicalManagerIds that match the search term
            var matchingUserIds = (await _userRepository.GetListAsync())
                .Where(u => u.Name.ContainsIgnoreCase(search) ||
                           u.Surname.ContainsIgnoreCase(search) ||
                           u.UserName.ContainsIgnoreCase(search))
                .Select(u => u.Id)
                .ToList();

            var searchLower = search.ToLower();
            queryable = queryable.Where(x =>
                (x.ContractNumber != null && x.ContractNumber.ToLower().Contains(searchLower)) ||
                x.TechnicalManagerIds.Any(id => matchingUserIds.Contains(id)));
        }

        if (input.LaboratoryId.HasValue)
        {
            queryable = queryable.Where(x => x.LaboratoryId == input.LaboratoryId.Value);
        }

        if (input.TechnicalManagerId.HasValue)
        {
            queryable = queryable.Where(x => x.TechnicalManagerIds.Contains(input.TechnicalManagerId.Value));
        }

        if (input.Status.HasValue)
        {
            if (input.Status.Value == LaboratoryTaskStatus.FullyAccepted)
            {
                queryable = queryable.Where(x =>
                    x.Status == LaboratoryTaskStatus.FullyAccepted ||
                    x.Status == LaboratoryTaskStatus.PartialAccepted);
            }
            else
            {
                queryable = queryable.Where(x => x.Status == input.Status.Value);
            }
        }

        if (input.TestRequestStatus.HasValue)
        {
            var testRequestQueryable = await _testRequestRepository.GetQueryableAsync();
            var testRequestIds = testRequestQueryable
                .Where(tr => tr.Status == input.TestRequestStatus.Value)
                .Select(tr => tr.Id);

            queryable = queryable.Where(x => testRequestIds.Contains(x.TestRequestId));
        }

        // Filter TransferDate = UnderReviewDate từ TestRequest
        if (input.TransferDateFrom.HasValue || input.TransferDateTo.HasValue)
        {
            var trDateQuery = await _testRequestRepository.GetQueryableAsync();
            if (input.TransferDateFrom.HasValue)
            {
                trDateQuery = trDateQuery.Where(tr => tr.UnderReviewDate >= input.TransferDateFrom.Value);
            }
            if (input.TransferDateTo.HasValue)
            {
                var transferDateEnd = input.TransferDateTo.Value.Date.AddDays(1);
                trDateQuery = trDateQuery.Where(tr => tr.UnderReviewDate < transferDateEnd);
            }
            var matchingIds = trDateQuery.Select(tr => tr.Id);
            queryable = queryable.Where(x => matchingIds.Contains(x.TestRequestId));
        }

        if (input.RequestCompletionDateFrom.HasValue)
        {
            queryable = queryable.Where(x => x.RequestCompletionDate >= input.RequestCompletionDateFrom.Value);
        }

        if (input.RequestCompletionDateTo.HasValue)
        {
            queryable = queryable.Where(x => x.RequestCompletionDate <= input.RequestCompletionDateTo.Value);
        }

        // Get total count
        var totalCount = queryable.Count();

        // Apply sorting
        var trQueryable = await _testRequestRepository.GetQueryableAsync();
        var sortingKey = string.IsNullOrWhiteSpace(input.Sorting) ? SortingFields.ContractDateDesc : input.Sorting.ToLower();
        queryable = sortingKey switch
        {
            SortingFields.TransferDate => queryable.OrderBy(x => trQueryable.Where(tr => tr.Id == x.TestRequestId).Select(tr => tr.UnderReviewDate).FirstOrDefault()),
            SortingFields.TransferDateDesc => queryable.OrderByDescending(x => trQueryable.Where(tr => tr.Id == x.TestRequestId).Select(tr => tr.UnderReviewDate).FirstOrDefault()),
            SortingFields.RequestCompletionDate => queryable.OrderBy(x => x.RequestCompletionDate),
            SortingFields.RequestCompletionDateDesc => queryable.OrderByDescending(x => x.RequestCompletionDate),
            SortingFields.Status => queryable.OrderBy(x => x.Status),
            SortingFields.StatusDesc => queryable.OrderByDescending(x => x.Status),
            SortingFields.ContractDate => queryable.OrderBy(x => trQueryable.Where(tr => tr.Id == x.TestRequestId).Select(tr => tr.ContractDate).FirstOrDefault()),
            SortingFields.ContractDateDesc => queryable.OrderByDescending(x => trQueryable.Where(tr => tr.Id == x.TestRequestId).Select(tr => tr.ContractDate).FirstOrDefault()),
            _ => queryable.OrderByDescending(x => trQueryable.Where(tr => tr.Id == x.TestRequestId).Select(tr => tr.ContractDate).FirstOrDefault())
        };

        // Apply paging
        var tasks = queryable
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        // Map to DTOs (batch)
        var dtos = await MapToListDtosAsync(tasks);

        return new PagedResultDto<LaboratoryTaskDto>(totalCount, dtos);
    }

    [Authorize]
    public async Task<LaboratoryTaskDto> UpdateAsync(Guid id, UpdateLaboratoryTaskDto input)
    {
        var task = await _laboratoryTaskRepository.GetAsync(id);

        task.TestDate = input.TestDate;
        task.Status = input.Status;
        task.Notes = input.Notes;

        await _laboratoryTaskRepository.UpdateAsync(task);

        return await MapToDetailDtoAsync(task);
    }

    public async Task<ListResultDto<LaboratoryTaskDto>> GetMyLaboratoryTasksAsync()
    {
        var currentUserId = CurrentUser.Id;
        if (!currentUserId.HasValue)
        {
            return new ListResultDto<LaboratoryTaskDto>();
        }

        var queryable = await _laboratoryTaskRepository.GetQueryableAsync();
        var tasks = queryable
            .Where(x => x.TechnicalManagerIds.Contains(currentUserId.Value))
            .OrderByDescending(x => x.CreationTime)
            .ToList();

        var dtos = await MapToListDtosAsync(tasks);

        return new ListResultDto<LaboratoryTaskDto>(dtos);
    }

    public async Task<ListResultDto<LaboratoryTaskDto>> GetByLaboratoryAsync(Guid laboratoryId)
    {
        var queryable = await _laboratoryTaskRepository.GetQueryableAsync();
        var tasks = queryable
            .Where(x => x.LaboratoryId == laboratoryId)
            .OrderByDescending(x => x.CreationTime)
            .ToList();

        var dtos = await MapToListDtosAsync(tasks);

        return new ListResultDto<LaboratoryTaskDto>(dtos);
    }

    [Authorize]
    public async Task<LaboratoryTaskDto> UpdateStatusAsync(Guid id, LaboratoryTaskStatus newStatus)
    {
        var task = await _laboratoryTaskRepository.GetAsync(id);
        task.Status = newStatus;
        await _laboratoryTaskRepository.UpdateAsync(task);
        return await MapToDetailDtoAsync(task);
    }

    [Authorize]
    public async Task<LaboratoryTaskDto> SetTestDateAsync(Guid id, DateTime testDate)
    {
        var task = await _laboratoryTaskRepository.GetAsync(id);
        task.TestDate = testDate;
        await _laboratoryTaskRepository.UpdateAsync(task);
        return await MapToDetailDtoAsync(task);
    }

    #region Private Methods

    private async Task<LaboratoryTaskDto> MapToListDtoAsync(LaboratoryTask task)
    {
        // Dùng chung logic với bản batch để không thể lệch nhau
        var dtos = await MapToListDtosAsync(new List<LaboratoryTask> { task });
        return dtos[0];
    }

    // Batch toàn bộ dữ liệu liên quan cho cả trang trong ~7 query
    // (thay vì 7-8 query cho MỖI task như trước)
    private async Task<List<LaboratoryTaskDto>> MapToListDtosAsync(List<LaboratoryTask> tasks)
    {
        var dtos = new List<LaboratoryTaskDto>();
        if (tasks.Count == 0)
        {
            return dtos;
        }

        var taskIds = tasks.Select(t => t.Id).ToList();

        var allTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(x => taskIds.Contains(x.LaboratoryTaskId));
        var indicatorsByTask = allTaskIndicators.ToLookup(x => x.LaboratoryTaskId);

        var priorTaskIds = tasks.Where(t => t.PriorLabTaskId.HasValue).Select(t => t.PriorLabTaskId!.Value).Distinct().ToList();
        var priorTaskById = priorTaskIds.Count == 0
            ? new Dictionary<Guid, LaboratoryTask>()
            : (await _laboratoryTaskRepository.GetListAsync(t => priorTaskIds.Contains(t.Id))).ToDictionary(t => t.Id);

        var testRequestIds = tasks.Select(t => t.TestRequestId).Distinct().ToList();
        var testRequestById = (await _testRequestRepository.GetListAsync(tr => testRequestIds.Contains(tr.Id))).ToDictionary(tr => tr.Id);

        var laboratoryIds = tasks.Select(t => t.LaboratoryId).Distinct().ToList();
        // Snapshot: tra cứu phòng bao gồm bản ghi đã xóa mềm (task cũ không mất mã/tên khoa)
        var laboratoryById = await Snapshot.GetDictionaryIncludingDeletedAsync<Laboratory>(laboratoryIds);

        var departmentIds = laboratoryById.Values.Select(l => l.DepartmentId).Distinct().ToList();
        var departmentById = await Snapshot.GetDictionaryIncludingDeletedAsync<Department>(departmentIds);

        var managerNames = await _userNameProvider.GetUserNamesAsync(tasks.SelectMany(t => t.TechnicalManagerIds).Select(id => (Guid?)id));

        var currentUserId = CurrentUser.Id;
        var supportersByTask = Enumerable.Empty<LaboratoryTaskSupporter>().ToLookup(s => s.LaboratoryTaskId);
        var supportedLaboratoryIds = new HashSet<Guid>();
        if (currentUserId.HasValue)
        {
            var allSupporters = await _supporterRepository.GetListAsync(s => taskIds.Contains(s.LaboratoryTaskId));
            supportersByTask = allSupporters.ToLookup(s => s.LaboratoryTaskId);

            supportedLaboratoryIds = (await _departmentSupporterRepository.GetListAsync(
                ds => ds.UserId == currentUserId.Value &&
                      laboratoryIds.Contains(ds.LaboratoryId) &&
                      ds.ExpirationDate > DateTime.UtcNow))
                .Select(ds => ds.LaboratoryId)
                .ToHashSet();
        }

        foreach (var task in tasks)
        {
            // Tính Min(TestDate) - Max(SubmitDate) giống báo cáo (ResultFormAppService.CalculateTimeOfTesting)
            var taskIndicators = indicatorsByTask[task.Id].ToList();
            var earliestTestDate = taskIndicators
                .Where(ti => ti.TestDate.HasValue)
                .Select(ti => ti.TestDate!.Value)
                .DefaultIfEmpty()
                .Min();
            var latestSubmitDate = taskIndicators
                .Where(ti => ti.SubmitDate.HasValue)
                .Select(ti => ti.SubmitDate!.Value)
                .DefaultIfEmpty()
                .Max();

            // Calculate TestDateRange: "dd/MM/yyyy - dd/MM/yyyy"
            var testDateRange = CalculateTestDateRange(
                earliestTestDate == default ? null : earliestTestDate,
                latestSubmitDate == default ? null : latestSubmitDate);

            var dto = new LaboratoryTaskDto
            {
                Id = task.Id,
                TestRequestId = task.TestRequestId,
                LaboratoryId = task.LaboratoryId,
                ContractNumber = task.ContractNumber,
                TotalSampleCount = task.TotalSampleCount,
                TechnicalManagerIds = task.TechnicalManagerIds,
                TransferDate = null,
                RequestCompletionDate = task.RequestCompletionDate,
                TestDate = earliestTestDate != default ? earliestTestDate : task.TestDate,
                TestDateRange = testDateRange, // Khoảng ngày: Min - Max
                Status = task.Status,
                Notes = task.Notes,
                ResultRejectionReason = task.ResultRejectionReason,
                CreationTime = task.CreationTime,
                LastModificationTime = task.LastModificationTime,
                // Shared Sample Fields
                IsSharedSampleTask = task.IsSharedSampleTask,
                IsWaitingForPriorLab = task.IsWaitingForPriorLab,
                SampleSentToNextLab = task.SampleSentToNextLab,
                SampleSentDate = task.SampleSentDate,
                SampleReceivedDate = task.SampleReceivedDate,
                SampleReceivedNote = task.SampleReceivedNote,
                PriorLabTaskId = task.PriorLabTaskId,
                // Check if prior lab has sent sample (for Lab Hóa waiting for Vi Sinh)
                PriorLabSentSample = false // Will be set below if applicable
            };

            // Check if prior lab has sent sample (for Lab Hóa to know when Vi Sinh sent)
            if (task.PriorLabTaskId.HasValue && priorTaskById.TryGetValue(task.PriorLabTaskId.Value, out var priorTask))
            {
                dto.PriorLabSentSample = priorTask.SampleSentToNextLab;
            }

            // Get TestRequest info
            if (testRequestById.TryGetValue(task.TestRequestId, out var testRequest))
            {
                dto.TestRequestNumber = testRequest.RequestNumber;
                dto.TestRequestStatus = testRequest.Status;
                dto.CustomerName = testRequest.CustomerName;
                dto.SampleSentDate = testRequest.SampleSentDate ?? task.SampleSentDate;
                dto.UnderReviewDate = testRequest.UnderReviewDate;
                dto.TransferDate = testRequest.UnderReviewDate;
            }

            // Get Laboratory info
            if (laboratoryById.TryGetValue(task.LaboratoryId, out var laboratory))
            {
                dto.LaboratoryCode = laboratory.Code;
                dto.LaboratoryName = departmentById.TryGetValue(laboratory.DepartmentId, out var department)
                    ? department.Name ?? ""
                    : "";
            }
            // Ưu tiên tên phòng snapshot trên task
            if (!string.IsNullOrWhiteSpace(task.LaboratoryName))
            {
                dto.LaboratoryName = task.LaboratoryName;
            }

            // Tên các QLKT nối ", " (null nếu không có QLKT nào còn tồn tại)
            dto.TechnicalManagerName = managerNames.JoinNames(task.TechnicalManagerIds);

            // Set current user role flags
            if (currentUserId.HasValue)
            {
                dto.IsCurrentUserTechnicalManager = task.TechnicalManagerIds.Contains(currentUserId.Value);
                dto.IsCurrentUserSupporter = supportersByTask[task.Id].Any(s => s.UserId == currentUserId.Value);
                dto.IsCurrentUserDepartmentSupporter = supportedLaboratoryIds.Contains(task.LaboratoryId);
            }

            dtos.Add(dto);
        }

        return dtos;
    }

    private async Task<LaboratoryTaskDto> MapToDetailDtoAsync(LaboratoryTask task)
    {
        var dto = await MapToListDtoAsync(task);

        // Nạp + đồng bộ mẫu thử (theo Số mẫu lấy) trước khi đọc chỉ tiêu
        var trialCtx = await TrialManager.LoadAsync(task.Id);
        var trialDtos = await TrialManager.BuildDtosAsync(trialCtx, await CanManageTaskAsync(task));
        var taskIndicators = trialCtx.Indicators;

        // Batch fetch all user names needed for indicators
        var allUserIds = taskIndicators
            .SelectMany(ti => new[] { ti.TechnicianId, ti.EnteredById, ti.ApprovedById })
            .ToList();
        var userNames = await _userNameProvider.GetUserNamesAsync(allUserIds);

        // Batch load all Master Data Notes
        var allNoteIds = taskIndicators
            .Where(ti => !string.IsNullOrEmpty(ti.MasterDataNoteIds))
            .SelectMany(ti => ParseNoteIds(ti.MasterDataNoteIds))
            .Distinct()
            .ToList();
        var masterDataNotes = await Snapshot.GetDictionaryIncludingDeletedAsync<Note>(allNoteIds);

        var specimenTypeNameCache = new Dictionary<Guid, string?>();

        // Batch load dữ liệu liên quan cho toàn bộ indicators (thay vì ~9 query mỗi indicator)
        var taskIndicatorIds = taskIndicators.Select(ti => ti.Id).ToList();
        var sampleIndicatorIds = taskIndicators.Select(ti => ti.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicatorById = sampleIndicatorIds.Count == 0
            ? new Dictionary<Guid, TestRequestSampleIndicator>()
            : (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id))).ToDictionary(si => si.Id);

        var sampleIds = sampleIndicatorById.Values.Select(si => si.TestRequestSampleId).Distinct().ToList();
        var sampleById = sampleIds.Count == 0
            ? new Dictionary<Guid, TestRequestSample>()
            : (await _sampleRepository.GetListAsync(s => sampleIds.Contains(s.Id))).ToDictionary(s => s.Id);

        // Snapshot: master tra cứu bao gồm bản ghi đã xóa mềm (chỉ tiêu/PP/tiêu chuẩn bị xóa vẫn hiển thị trên task cũ)
        var indicatorIds = sampleIndicatorById.Values.Select(si => si.IndicatorId).Distinct().ToList();
        var indicatorById = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(indicatorIds);

        var groupIds = indicatorById.Values.Select(i => i.IndicatorGroupId).Distinct().ToList();
        var groupById = await Snapshot.GetDictionaryIncludingDeletedAsync<IndicatorGroup>(groupIds);

        var methodIds = taskIndicators.Where(ti => ti.MethodId.HasValue).Select(ti => ti.MethodId!.Value).Distinct().ToList();
        var methodById = await Snapshot.GetDictionaryIncludingDeletedAsync<TestMethod>(methodIds);

        var standardIds = taskIndicators.Where(ti => ti.StandardId.HasValue).Select(ti => ti.StandardId!.Value).Distinct().ToList();
        var standardById = await Snapshot.GetDictionaryIncludingDeletedAsync<Standard>(standardIds);
        var standardIndicators = standardIds.Count == 0
            ? new List<StandardIndicator>()
            : await Snapshot.GetListIncludingDeletedAsync<StandardIndicator>(si => standardIds.Contains(si.StandardId));

        var imagesByIndicator = (await _indicatorImageRepository.GetListAsync(x => taskIndicatorIds.Contains(x.LaboratoryTaskIndicatorId)))
            .ToLookup(x => x.LaboratoryTaskIndicatorId);
        var historiesByIndicator = (await _methodChangeHistoryRepository.GetListAsync(h => taskIndicatorIds.Contains(h.IndicatorId)))
            .ToLookup(h => h.IndicatorId);

        foreach (var taskIndicator in taskIndicators)
        {
            if (!sampleIndicatorById.TryGetValue(taskIndicator.TestRequestSampleIndicatorId, out var sampleIndicator))
            {
                continue;
            }

            var sample = sampleById.GetValueOrDefault(sampleIndicator.TestRequestSampleId);
            var indicator = indicatorById.GetValueOrDefault(sampleIndicator.IndicatorId);

            string? indicatorGroupName = sampleIndicator.IndicatorGroupName;
            if (string.IsNullOrWhiteSpace(indicatorGroupName) && indicator != null)
            {
                indicatorGroupName = indicator.IndicatorGroupId is Guid groupId
                    ? groupById.GetValueOrDefault(groupId)?.Name
                    : null;
            }

            // Get user names from batch-fetched dictionary
            string? technicianName = taskIndicator.TechnicianId.HasValue && userNames.TryGetValue(taskIndicator.TechnicianId.Value, out var tn) ? tn : null;
            string? enteredByName = taskIndicator.EnteredById.HasValue && userNames.TryGetValue(taskIndicator.EnteredById.Value, out var en) ? en : null;
            string? approvedByName = taskIndicator.ApprovedById.HasValue && userNames.TryGetValue(taskIndicator.ApprovedById.Value, out var an) ? an : null;
            string? methodName = null;
            string? unit = taskIndicator.Unit;
            string? methodFormattedName = null;
            var isSubContractMethod = !string.IsNullOrWhiteSpace(taskIndicator.SubContractMethodName);
            if (taskIndicator.MethodId.HasValue)
            {
                var method = methodById.GetValueOrDefault(taskIndicator.MethodId.Value);
                var pickedMethodName = MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name);
                if (!isSubContractMethod)
                {
                    methodName = pickedMethodName;
                    methodFormattedName = MasterDataSnapshotService.Pick(taskIndicator.MethodFormattedName, method?.FormattedName);
                }
                isSubContractMethod = isSubContractMethod || IsDashMethodName(pickedMethodName);
                // Fallback to TestMethod.Unit if LaboratoryTaskIndicator.Unit is not set
                if (string.IsNullOrEmpty(unit) && method != null)
                {
                    unit = method.FormattedUnit ?? method.Unit ?? "";
                }
            }

            if (!string.IsNullOrWhiteSpace(taskIndicator.SubContractMethodName))
            {
                methodName = taskIndicator.SubContractMethodName;
                methodFormattedName = null;
            }

            // Get standard info if StandardId is set
            string? standardName = null;
            string? comparisonOperator = null;
            string? allowedLimit = null;
            string? lowerOperator = null;
            string? lowerLimit = null;
            string? upperOperator = null;
            string? upperLimit = null;
            if (taskIndicator.StandardId.HasValue)
            {
                standardName = MasterDataSnapshotService.Pick(
                    taskIndicator.StandardName,
                    standardById.GetValueOrDefault(taskIndicator.StandardId.Value)?.Name);

                // Get StandardIndicator to get comparison operator and allowed limit
                var standardIndicator = standardIndicators.FirstOrDefault(
                    si => si.StandardId == taskIndicator.StandardId.Value &&
                          si.IndicatorId == sampleIndicator.IndicatorId &&
                          si.TestMethodId == taskIndicator.MethodId);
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

            // Get indicator images
            var indicatorImages = imagesByIndicator[taskIndicator.Id].ToList();

            // Get method change histories for this indicator
            var methodChangeHistories = historiesByIndicator[taskIndicator.Id].ToList();

            dto.Indicators.Add(new LaboratoryTaskIndicatorDto
            {
                Id = taskIndicator.Id,
                TestRequestSampleIndicatorId = taskIndicator.TestRequestSampleIndicatorId,
                SampleId = sampleIndicator.TestRequestSampleId,
                SampleCode = sample?.SampleCode,
                SampleName = sample?.SampleName,
                SampleQuantity = sample?.SampleQuantity,
                SampleStatusText = sample?.StatusText,
                SpecimenTypeId = sample?.SpecimenTypeId,
                SpecimenTypeName = MasterDataSnapshotService.Pick(
                    sample?.SpecimenTypeName,
                    await ResolveSpecimenTypeNameAsync(sample?.SpecimenTypeId, specimenTypeNameCache)),
                IndicatorId = sampleIndicator.IndicatorId,
                IndicatorCode = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorCode, indicator?.Code),
                IndicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, indicator?.Name),
                IndicatorFormattedName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorFormattedName, indicator?.FormattedName),
                IndicatorGroupName = indicatorGroupName,
                ParentIndicatorId = indicator?.ParentIndicatorId,
                UnitPrice = sampleIndicator.UnitPrice,
                // Phase 6 workflow fields
                MethodId = taskIndicator.MethodId,
                MethodName = methodName,
                MethodFormattedName = methodFormattedName,
                IsSubContractMethod = isSubContractMethod,
                SubContractMethodName = taskIndicator.SubContractMethodName,
                SubContractNumber = taskIndicator.SubContractNumber,
                SubContractCost = taskIndicator.SubContractCost,
                TechnicianId = taskIndicator.TechnicianId,
                TechnicianName = technicianName,
                AssignedDate = taskIndicator.AssignedDate,
                TestDate = taskIndicator.TestDate,
                Result = taskIndicator.Result,
                FreeTextNote = taskIndicator.FreeTextNote,
                MasterDataNoteIds = taskIndicator.MasterDataNoteIds,
                MasterDataNoteContents = GetMasterDataNoteContentsFromCache(taskIndicator.MasterDataNoteIds, masterDataNotes),
                Unit = unit,
                EntryDate = taskIndicator.EntryDate,
                EnteredById = taskIndicator.EnteredById,
                EnteredByName = enteredByName,
                ApprovalStatus = taskIndicator.ApprovalStatus,
                ApprovalDate = taskIndicator.ApprovalDate,
                ApprovedById = taskIndicator.ApprovedById,
                ApprovedByName = approvedByName,
                RejectionReason = taskIndicator.RejectionReason,
                IsSentToQuality = taskIndicator.IsSentToQuality,
                IsRejectedByQuality = taskIndicator.IsRejectedByQuality,
                // Phase 7 - Standard comparison fields
                StandardId = taskIndicator.StandardId,
                StandardName = standardName,
                ComparisonOperator = comparisonOperator,
                AllowedLimit = allowedLimit,
                LowerOperator = lowerOperator,
                LowerLimit = lowerLimit,
                UpperOperator = upperOperator,
                UpperLimit = upperLimit,
                // Indicator images
                Images = indicatorImages.OrderBy(x => x.CreationTime).Select(x => new Testing.IndicatorImageDto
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
                // Workflow Redesign - Testing Rejection Fields
                TestingRejectionReason = taskIndicator.TestingRejectionReason,
                TestingRejectionDate = taskIndicator.TestingRejectionDate,
                TestingRejectedById = taskIndicator.TestingRejectedById,
                TestingRejectedByName = taskIndicator.TestingRejectedByName,
                // Workflow Redesign - Customer Confirmation Fields
                CustomerConfirmationDate = taskIndicator.CustomerConfirmationDate,
                CustomerConfirmedById = taskIndicator.CustomerConfirmedById,
                CustomerConfirmedByName = taskIndicator.CustomerConfirmedByName,
                // Workflow Redesign - Method Change Histories
                MethodChangeHistories = methodChangeHistories
                    .OrderByDescending(h => h.RequestedDate)
                    .Select(h => new MethodChangeHistoryDto
                    {
                        Id = h.Id,
                        IndicatorId = h.IndicatorId,
                        OldMethodId = h.OldMethodId,
                        OldMethodName = h.OldMethodName,
                        NewMethodId = h.NewMethodId,
                        NewMethodName = h.NewMethodName,
                        Reason = h.Reason,
                        RequestedDate = h.RequestedDate,
                        RequestedByUserId = h.RequestedByUserId,
                        RequestedByUserName = h.RequestedByUserName,
                        ConfirmedDate = h.ConfirmedDate,
                        ConfirmedByUserId = h.ConfirmedByUserId,
                        ConfirmedByUserName = h.ConfirmedByUserName,
                        IsApproved = h.IsApproved
                    })
                    .ToList(),
                // Shared Sample - waiting flag
                IsWaitingForSharedSample = taskIndicator.IsWaitingForSharedSample,
                // Mẫu thử
                TakenSampleCount = sample?.TakenSampleCount,
                Trials = trialDtos.GetValueOrDefault(taskIndicator.Id) ?? new List<SampleTrialDto>(),
                SelectedResultTrialId = taskIndicator.SelectedResultTrialId,
                MaxResultTrialId = trialDtos.GetValueOrDefault(taskIndicator.Id)?.FirstOrDefault(t => t.IsMaxResult)?.Id
            });
        }

        // Get supporters
        dto.Supporters = await GetSupportersAsync(task.Id);

        return dto;
    }

    #endregion

    public async Task DeleteAsync(Guid id)
    {
        var task = await _laboratoryTaskRepository.GetAsync(id);

        // Validation: Không cho xóa khi đang thí nghiệm trở đi
        if (!CanEditTask(task.Status))
        {
            throw new Common.Exceptions.InvalidOperationException($"Không thể xóa công việc khi trạng thái là '{GetStatusLabel(task.Status)}'", "task");
        }

        // Delete junction records first
        var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(ti => ti.LaboratoryTaskId == id);
        foreach (var taskIndicator in taskIndicators)
        {
            await _laboratoryTaskIndicatorRepository.DeleteAsync(taskIndicator);
        }

        // Delete the task
        await _laboratoryTaskRepository.DeleteAsync(id);
    }

    #region Phase 6 - Workflow Methods

    [Authorize]
    public async Task<LaboratoryTaskDto> AssignSampleIndicatorsAsync(Guid taskId, Guid sampleId, List<AssignIndicatorDto> assignments)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);

        // Get all task indicators for this sample
        var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(x => x.LaboratoryTaskId == taskId);

        // Filter by sampleId through junction
        var indicatorsForSample = new List<LaboratoryTaskIndicator>();
        foreach (var ti in taskIndicators)
        {
            var sampleIndicator = await _sampleIndicatorRepository.FindAsync(ti.TestRequestSampleIndicatorId);
            if (sampleIndicator != null && sampleIndicator.TestRequestSampleId == sampleId)
            {
                indicatorsForSample.Add(ti);
            }
        }

        // Filter assignments: chỉ lấy các chỉ tiêu có thể giao việc
        // Bỏ qua (skip) các chỉ tiêu đã được duyệt, đang chờ duyệt, hoặc đã bị hủy
        var validAssignments = new List<AssignIndicatorDto>();
        foreach (var assignment in assignments)
        {
            // Validate that indicator exists in this sample
            var taskIndicator = indicatorsForSample.FirstOrDefault(ti => ti.Id == assignment.IndicatorId);
            if (taskIndicator == null)
            {
                // Chỉ tiêu không thuộc mẫu này - bỏ qua
                continue;
            }

            // Bỏ qua chỉ tiêu đã được duyệt, đang chờ duyệt, hoặc đã bị hủy
            if (taskIndicator.ApprovalStatus == IndicatorApprovalStatus.Approved ||
                taskIndicator.ApprovalStatus == IndicatorApprovalStatus.Entered ||
                taskIndicator.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled)
            {
                continue;
            }

            // Chỉ validate method + technician cho các chỉ tiêu hợp lệ
            if (!assignment.MethodId.HasValue || !assignment.TechnicianId.HasValue)
            {
                throw new ValidationException("assignment", "Vui lòng chọn phương pháp và Thử nghiệm viên cho tất cả chỉ tiêu được chọn");
            }

            validAssignments.Add(assignment);
        }

        // Apply assignments - chỉ xử lý các chỉ tiêu hợp lệ
        var assignmentHistories = new List<TechnicianAssignmentHistory>();
        foreach (var assignment in validAssignments)
        {
            var taskIndicator = indicatorsForSample.FirstOrDefault(ti => ti.Id == assignment.IndicatorId);
            if (taskIndicator != null)
            {
                // Set AssignedDate when technician is assigned for the first time
                if (!taskIndicator.TechnicianId.HasValue && assignment.TechnicianId.HasValue)
                {
                    taskIndicator.AssignedDate = DateTime.Now;
                }
                // Giao lần đầu / đổi KTV → ghi người giao (cột QL kỹ thuật) + log. Lưu lại cùng KTV thì giữ nguyên.
                if (taskIndicator.TechnicianId != assignment.TechnicianId)
                {
                    assignmentHistories.Add(new TechnicianAssignmentHistory(
                        GuidGenerator.Create(),
                        taskIndicator.Id,
                        taskIndicator.TechnicianId,
                        assignment.TechnicianId,
                        CurrentUser.Id,
                        DateTime.Now));
                    taskIndicator.AssignedById = CurrentUser.Id;
                }
                var methodChanged = taskIndicator.MethodId != assignment.MethodId;
                taskIndicator.MethodId = assignment.MethodId;
                taskIndicator.TechnicianId = assignment.TechnicianId;
                if (methodChanged)
                {
                    await RefreshMethodSnapshotAsync(taskIndicator);
                }
                await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);
            }
        }

        if (assignmentHistories.Count > 0)
        {
            await TechnicianAssignmentHistoryRepository.InsertManyAsync(assignmentHistories);
        }

        // Giao việc kiểu cũ → người thực hiện của các mẫu thử còn phân công được
        var assignedIds = validAssignments.Select(a => a.IndicatorId).ToHashSet();
        await SyncLegacyAssignmentToTrialsAsync(taskId, indicatorsForSample.Where(ti => assignedIds.Contains(ti.Id)));

        // Update task status based on all indicators
        await UpdateTaskStatusAsync(task);

        // Notify technicians about assigned indicators (Case 1 & 2 KTV)
        // Chỉ notify cho các chỉ tiêu thực sự được giao việc (validAssignments)
        await NotifyTechniciansOnAssignAsync(task, indicatorsForSample, validAssignments);

        return await MapToDetailDtoAsync(task);
    }

    /// <summary>
    /// Notify technicians when indicators are assigned to them
    /// Groups notifications by technician
    /// </summary>
    private async Task NotifyTechniciansOnAssignAsync(
        LaboratoryTask task,
        List<LaboratoryTaskIndicator> indicatorsForSample,
        List<AssignIndicatorDto> assignments)
    {
        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        var contractNumber = testRequest.ContractNumber ?? task.ContractNumber ?? "";
        var technicalManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý kỹ thuật";

        // Group assignments by TechnicianId
        var assignmentsByTechnician = assignments
            .Where(a => a.TechnicianId.HasValue)
            .GroupBy(a => a.TechnicianId!.Value)
            .ToList();

        foreach (var group in assignmentsByTechnician)
        {
            var technicianId = group.Key;
            var technicianAssignments = group.ToList();
            var indicatorCount = technicianAssignments.Count;

            if (indicatorCount == 1)
            {
                // Case 2: Single indicator - include details
                var assignment = technicianAssignments.First();
                var taskIndicator = indicatorsForSample.FirstOrDefault(ti => ti.Id == assignment.IndicatorId);
                if (taskIndicator != null)
                {
                    var sampleIndicator = await _sampleIndicatorRepository.FindAsync(taskIndicator.TestRequestSampleIndicatorId);
                    var sample = sampleIndicator != null ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId) : null;
                    var indicator = sampleIndicator != null ? await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId) : null;
                    var method = assignment.MethodId.HasValue ? await Snapshot.FindIncludingDeletedAsync<TestMethod>(assignment.MethodId.Value) : null;

                    await _notificationCreator.NotifySingleIndicatorAssignedToTechnicianAsync(
                        technicianId,
                        contractNumber,
                        task.Id,
                        technicalManagerName,
                        sample?.SampleName ?? "",
                        MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, indicator?.Name) ?? "",
                        MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name) ?? "",
                        task.RequestCompletionDate
                    );
                }
            }
            else
            {
                // Case 1: Multiple indicators
                await _notificationCreator.NotifyMultipleIndicatorsAssignedToTechnicianAsync(
                    technicianId,
                    contractNumber,
                    task.Id,
                    indicatorCount,
                    task.RequestCompletionDate
                );
            }
        }
    }

    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> UpdateIndicatorResultAsync(Guid indicatorId, UpdateIndicatorResultDto input)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);

        // Validation: Must have method assigned
        if (!taskIndicator.MethodId.HasValue)
        {
            throw new ValidationException("method", "Chỉ tiêu chưa được gán phương pháp");
        }

        taskIndicator.Result = input.Result;
        taskIndicator.Unit = input.Unit;
        taskIndicator.EntryDate = DateTime.Now;
        taskIndicator.EnteredById = CurrentUser.Id;
        taskIndicator.ApprovalStatus = IndicatorApprovalStatus.Entered;

        // Set TestDate on first result entry (when technician starts testing)
        if (!taskIndicator.TestDate.HasValue)
        {
            taskIndicator.TestDate = DateTime.Now;
        }

        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);

        // Update task status
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);
        await UpdateTaskStatusAsync(task);

        // Đồng bộ trạng thái TestRequest
        await UpdateTestRequestStatusAsync(task.TestRequestId);

        // Notify các QLKT about new result submitted (Case 1 & 6)
        if (task.TechnicalManagerIds.Count > 0)
        {
            var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
            var sampleIndicator = await _sampleIndicatorRepository.FindAsync(taskIndicator.TestRequestSampleIndicatorId);
            var sample = sampleIndicator != null ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId) : null;
            var indicator = sampleIndicator != null ? await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId) : null;
            var method = taskIndicator.MethodId.HasValue ? await Snapshot.FindIncludingDeletedAsync<TestMethod>(taskIndicator.MethodId.Value) : null;

            var senderName = CurrentUser.Name ?? CurrentUser.UserName ?? "Thử nghiệm viên";

            foreach (var managerId in task.TechnicalManagerIds)
            {
                await _notificationCreator.NotifyIndicatorSubmittedToTechnicalManagerAsync(
                    managerId,
                    testRequest.ContractNumber ?? task.ContractNumber ?? "",
                    task.Id,
                    senderName,
                    1, // Single indicator
                    task.RequestCompletionDate,
                    sample?.SampleName,
                    MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, indicator?.Name),
                    MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name));
            }
        }

        return await MapToIndicatorDtoAsync(taskIndicator);
    }

    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> ApproveIndicatorAsync(Guid indicatorId, ApproveIndicatorDto input)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);

        // Validate: Only QLKT or supporter can approve
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền phê duyệt kết quả");
        }

        // Chỉ tiêu có mẫu thử: duyệt / từ chối mọi mẫu thử hợp lệ của chỉ tiêu (dòng cha combo không có mẫu thử → luồng cũ)
        var trialCtx = await TrialManager.LoadAsync(task.Id);
        var indicatorTrials = trialCtx.TrialsOf(indicatorId);
        if (indicatorTrials.Count > 0)
        {
            var actionable = indicatorTrials.Where(t => IsTrialActionable(trialCtx, t, input.Approve)).ToList();
            await ProcessTrialApprovalAsync(task, trialCtx, actionable, input.Approve, input.RejectionReason,
                new Dictionary<Guid, Guid?> { [indicatorId] = input.StandardId });
            return await MapToIndicatorDtoAsync(trialCtx.IndicatorById[indicatorId]);
        }

        // Validate: Check if there are any quality managers before approving
        if (input.Approve)
        {
            var qualityManagerIds = await GetQualityManagerIdsAsync(task);
            if (!qualityManagerIds.Any())
            {
                throw new Common.Exceptions.InvalidOperationException(
                    "Không thể duyệt kết quả vì không có Quản lý chất lượng nào trong hệ thống. Vui lòng liên hệ quản trị viên để thêm người dùng có vai trò Quản lý chất lượng.", "qualityManager");
            }
        }

        // Lưu StandardId nếu có
        var standardChanged = taskIndicator.StandardId != input.StandardId;
        taskIndicator.StandardId = input.StandardId;
        if (standardChanged)
        {
            await RefreshStandardSnapshotAsync(taskIndicator);
        }

        if (input.Approve)
        {
            // Approve
            taskIndicator.ApprovalStatus = IndicatorApprovalStatus.Approved;
            taskIndicator.ApprovalDate = DateTime.Now;
            taskIndicator.ApprovedById = CurrentUser.Id;
            taskIndicator.RejectionReason = null;
            taskIndicator.IsRejectedByQuality = false;

            // Auto send to QLCL - set IsSentToQuality = true
            taskIndicator.IsSentToQuality = true;
        }
        else
        {
            // Reject - reset to Pending for re-entry
            if (string.IsNullOrWhiteSpace(input.RejectionReason))
            {
                throw new ValidationException("reason", "Vui lòng nhập lý do từ chối");
            }

            taskIndicator.ApprovalStatus = IndicatorApprovalStatus.Rejected;
            taskIndicator.RejectionReason = input.RejectionReason;
            taskIndicator.IsRejectedByQuality = false;
            // Không set ApprovalDate khi từ chối - chỉ set khi duyệt thành công
            taskIndicator.ApprovedById = CurrentUser.Id;
            // Giữ lại Result và Unit để user có thể sửa và gửi lại

            // Save rejection history
            var rejectionHistory = new IndicatorRejectionHistory(
                GuidGenerator.Create(),
                indicatorId,
                input.RejectionReason,
                CurrentUser.Id!.Value,
                Clock.Now
            );
            await _rejectionHistoryRepository.InsertAsync(rejectionHistory, autoSave: true);
        }

        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator, autoSave: true);

        // Nếu approve, tạo QualityManagementIndicator và gửi thông báo đến tất cả QLCL
        if (input.Approve)
        {
            // Auto-approve parent indicator nếu đây là sub-indicator
            var indicatorsToSendToQuality = new List<LaboratoryTaskIndicator> { taskIndicator };
            var autoApprovedParent = await AutoApproveParentIndicatorIfNeededAsync(taskIndicator, task);
            if (autoApprovedParent != null)
            {
                indicatorsToSendToQuality.Add(autoApprovedParent);
            }

            await CreateQualityManagementTaskAsync(task, indicatorsToSendToQuality);

            // Update task status
            await UpdateTaskStatusAsync(task);

            // Update TestRequest status
            await TryUpdateTestRequestToPendingApprovalAsync(task.TestRequestId);

            // Gửi thông báo đến tất cả QLCL
            await NotifyAllQualityManagersOnApproveAsync(task, taskIndicator);
        }
        else
        {
            // Update task status
            await UpdateTaskStatusAsync(task);

            // Đồng bộ trạng thái TestRequest
            await UpdateTestRequestStatusAsync(task.TestRequestId);

            // Notify technician when result is rejected (Case 5 KTV - single rejection)
            if (taskIndicator.EnteredById.HasValue)
            {
                var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
                var contractNumber = testRequest.ContractNumber ?? task.ContractNumber ?? "";
                var technicalManagerName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý kỹ thuật";

                var sampleIndicator = await _sampleIndicatorRepository.FindAsync(taskIndicator.TestRequestSampleIndicatorId);
                var sample = sampleIndicator != null ? await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId) : null;
                var indicator = sampleIndicator != null ? await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId) : null;
                var method = taskIndicator.MethodId.HasValue ? await Snapshot.FindIncludingDeletedAsync<TestMethod>(taskIndicator.MethodId.Value) : null;

                await _notificationCreator.NotifySingleResultRejectedByTechnicalManagerAsync(
                    taskIndicator.EnteredById.Value,
                    contractNumber,
                    task.Id,
                    technicalManagerName,
                    sample?.SampleName ?? "",
                    MasterDataSnapshotService.Pick(sampleIndicator?.IndicatorName, indicator?.Name) ?? "",
                    MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name) ?? ""
                );
            }
        }

        return await MapToIndicatorDtoAsync(taskIndicator);
    }

    /// <summary>
    /// Cập nhật tiêu chuẩn so sánh cho chỉ tiêu
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> UpdateIndicatorStandardAsync(Guid indicatorId, Guid? standardId)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);

        // Validate: Only QLKT or supporter can update standard
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền cập nhật tiêu chuẩn");
        }

        // Validate: Not allow update when indicator is in certain statuses
        var notAllowedStatuses = new[]
        {
            IndicatorApprovalStatus.Approved,              // Đã duyệt - không cho đổi
            IndicatorApprovalStatus.CustomerCancelled,     // KH hủy - không cho đổi
            IndicatorApprovalStatus.MethodChangeRequested, // Đang yêu cầu đổi PP - không cho đổi
            IndicatorApprovalStatus.TestingRejected        // QLKT từ chối thử nghiệm - không cho đổi
        };
        if (notAllowedStatuses.Contains(taskIndicator.ApprovalStatus))
        {
            throw new Common.Exceptions.InvalidOperationException("Không thể thay đổi tiêu chuẩn ở trạng thái hiện tại", "indicator");
        }

        var standardChanged = taskIndicator.StandardId != standardId;
        taskIndicator.StandardId = standardId;
        if (standardChanged)
        {
            await RefreshStandardSnapshotAsync(taskIndicator);
        }
        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);

        return await MapToIndicatorDtoAsync(taskIndicator);
    }

    /// <summary>
    /// Cập nhật phương pháp cho chỉ tiêu
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> UpdateIndicatorMethodAsync(Guid indicatorId, Guid? methodId)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);
        TestMethod? selectedMethod = null;

        // Validate: Only QLKT or supporter can update method
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền cập nhật phương pháp");
        }

        // Validate: Cannot update when indicator is CustomerCancelled
        if (taskIndicator.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled)
        {
            throw new Common.Exceptions.InvalidOperationException("Không thể cập nhật phương pháp cho chỉ tiêu đã bị hủy", "indicator");
        }

        // Validate method existence when provided
        if (methodId.HasValue)
        {
            selectedMethod = await _testMethodRepository.FindAsync(methodId.Value);
            if (selectedMethod == null)
            {
                throw new ValidationException("methodId", "Phương pháp không tồn tại");
            }
        }

        var keepSubContractMethod = IsDashMethodName(selectedMethod?.Name);
        if (!keepSubContractMethod)
        {
            taskIndicator.SubContractMethodName = null;
            taskIndicator.SubContractNumber = null;
            taskIndicator.SubContractCost = null;
        }

        var methodChanged = taskIndicator.MethodId != methodId;
        taskIndicator.MethodId = methodId;
        if (methodChanged)
        {
            await RefreshMethodSnapshotAsync(taskIndicator);
        }
        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);

        // Recalculate task status after changing method
        await UpdateTaskStatusAsync(task);

        return await MapToIndicatorDtoAsync(taskIndicator);
    }

    /// <summary>
    /// Cập nhật phương pháp cho nhiều chỉ tiêu cùng lúc
    /// </summary>
    [Authorize]
    public async Task<List<LaboratoryTaskIndicatorDto>> BulkUpdateIndicatorMethodAsync(Guid taskId, BulkUpdateIndicatorMethodDto input)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);

        if (!await CanManageTaskAsync(task))
            throw new ForbiddenAccessException("Bạn không có quyền cập nhật phương pháp");

        TestMethod? selectedMethod = null;
        if (input.MethodId.HasValue)
        {
            selectedMethod = await _testMethodRepository.FindAsync(input.MethodId.Value);
            if (selectedMethod == null)
                throw new ValidationException("methodId", "Phương pháp không tồn tại");
        }

        var keepSubContractMethod = IsDashMethodName(selectedMethod?.Name);
        var updatedIndicators = new List<LaboratoryTaskIndicatorDto>();

        foreach (var indicatorId in input.IndicatorIds)
        {
            var taskIndicator = await _laboratoryTaskIndicatorRepository.FindAsync(indicatorId);
            if (taskIndicator == null || taskIndicator.LaboratoryTaskId != task.Id) continue;
            if (taskIndicator.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled) continue;

            if (!keepSubContractMethod)
            {
                taskIndicator.SubContractMethodName = null;
                taskIndicator.SubContractNumber = null;
                taskIndicator.SubContractCost = null;
            }

            var methodChanged = taskIndicator.MethodId != input.MethodId;
            taskIndicator.MethodId = input.MethodId;
            if (methodChanged)
            {
                await RefreshMethodSnapshotAsync(taskIndicator);
            }
            await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);
            updatedIndicators.Add(await MapToIndicatorDtoAsync(taskIndicator));
        }

        await UpdateTaskStatusAsync(task);

        return updatedIndicators;
    }

    /// <summary>
    /// Cập nhật thông tin phương pháp phụ cho chỉ tiêu có phương pháp gốc là "-"
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> UpdateSubContractMethodAsync(Guid indicatorId, UpdateSubContractMethodDto input)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);

        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền cập nhật phương pháp phụ");
        }

        if (taskIndicator.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled)
        {
            throw new Common.Exceptions.InvalidOperationException("Không thể cập nhật phương pháp phụ cho chỉ tiêu đã bị hủy", "indicator");
        }

        var subContractMethodName = input.SubContractMethodName?.Trim();
        var subContractNumber = input.SubContractNumber?.Trim();

        if (string.IsNullOrWhiteSpace(subContractMethodName))
        {
            throw new ValidationException("subContractMethodName", "Tên phương pháp không được để trống");
        }

        if (string.IsNullOrWhiteSpace(subContractNumber))
        {
            throw new ValidationException("subContractNumber", "Số hợp đồng phụ không được để trống");
        }

        // Chỉ cho phép cập nhật cho chỉ tiêu có phương pháp gốc "-" hoặc đã có dữ liệu phương pháp phụ
        var canUpdateSubContractMethod = !string.IsNullOrWhiteSpace(taskIndicator.SubContractMethodName);
        if (!canUpdateSubContractMethod && taskIndicator.MethodId.HasValue)
        {
            var method = await Snapshot.FindIncludingDeletedAsync<TestMethod>(taskIndicator.MethodId.Value);
            canUpdateSubContractMethod = IsDashMethodName(MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name));
        }

        if (!canUpdateSubContractMethod)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ tiêu này không thuộc luồng cập nhật phương pháp phụ", "indicator");
        }

        taskIndicator.SubContractMethodName = subContractMethodName;
        taskIndicator.SubContractNumber = subContractNumber;
        taskIndicator.SubContractCost = input.SubContractCost;

        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);

        return await MapToIndicatorDtoAsync(taskIndicator);
    }

    /// <summary>
    /// Cập nhật đơn vị tính cho chỉ tiêu (không cập nhật ngược master data)
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> UpdateIndicatorUnitAsync(Guid indicatorId, string? unit)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);

        // Validate: Only QLKT or supporter can update unit
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền cập nhật đơn vị tính");
        }

        // Validate: Cannot update when indicator is CustomerCancelled
        if (taskIndicator.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled)
        {
            throw new Common.Exceptions.InvalidOperationException("Không thể cập nhật đơn vị tính cho chỉ tiêu đã bị hủy", "indicator");
        }

        taskIndicator.Unit = unit;
        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);

        return await MapToIndicatorDtoAsync(taskIndicator);
    }

    /// <summary>
    /// Cập nhật ghi chú cho chỉ tiêu
    /// </summary>
    [Authorize]
    public async Task<LaboratoryTaskIndicatorDto> UpdateIndicatorNoteAsync(Guid indicatorId, string? note)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);

        // Validate: Only QLKT or supporter can update note
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền cập nhật ghi chú");
        }

        // Validate: Cannot update when indicator is Approved
        if (taskIndicator.ApprovalStatus == IndicatorApprovalStatus.Approved)
        {
            throw new Common.Exceptions.InvalidOperationException("Không thể cập nhật ghi chú cho chỉ tiêu đã duyệt", "indicator");
        }

        taskIndicator.FreeTextNote = note;
        await _laboratoryTaskIndicatorRepository.UpdateAsync(taskIndicator);

        return await MapToIndicatorDtoAsync(taskIndicator);
    }

    /// <summary>
    /// Cập nhật ghi chú cho nhiều chỉ tiêu cùng lúc
    /// </summary>
    [Authorize]
    public async Task BulkUpdateIndicatorNoteAsync(Guid taskId, BulkUpdateNoteDto input)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);

        // Validate: Only QLKT or supporter can update note
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền cập nhật ghi chú");
        }

        // Get indicators belonging to this task - chỉ cần lấy selectedIndicatorIds
        // Vì cả FreeTextNote và MasterDataNoteIds đều áp dụng cho từng chỉ tiêu được chọn
        var indicators = await _laboratoryTaskIndicatorRepository
            .GetListAsync(x => input.SelectedIndicatorIds.Contains(x.Id) && x.LaboratoryTaskId == taskId);

        // Convert Master Data Note IDs to comma-separated string
        var masterDataNoteIdsString = input.MasterDataNoteIds != null && input.MasterDataNoteIds.Any()
            ? string.Join(",", input.MasterDataNoteIds)
            : null;

        foreach (var indicator in indicators)
        {
            // Skip approved/cancelled indicators
            if (indicator.ApprovalStatus == IndicatorApprovalStatus.Approved ||
                indicator.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled)
                continue;

            // 1. Update FreeTextNote for selected indicators only
            if (input.AppendMode && !string.IsNullOrEmpty(indicator.FreeTextNote) && !string.IsNullOrEmpty(input.FreeTextNote))
            {
                indicator.FreeTextNote = $"{indicator.FreeTextNote}\n{input.FreeTextNote}";
            }
            else
            {
                indicator.FreeTextNote = input.FreeTextNote;
            }

            // 2. Update MasterDataNoteIds for selected indicators
            // Skip if SkipMasterDataUpdate is true (giữ nguyên MasterDataNoteIds)
            if (!input.SkipMasterDataUpdate)
            {
                if (input.AppendMode && !string.IsNullOrEmpty(indicator.MasterDataNoteIds) && masterDataNoteIdsString != null)
                {
                    // Append: Merge existing and new note IDs (avoid duplicates)
                    var existingIds = indicator.MasterDataNoteIds.Split(',').ToHashSet();
                    var newIds = input.MasterDataNoteIds!.Select(id => id.ToString()).ToList();
                    foreach (var id in newIds)
                    {
                        existingIds.Add(id);
                    }
                    indicator.MasterDataNoteIds = string.Join(",", existingIds);
                }
                else
                {
                    // Replace mode hoặc không có MasterDataNoteIds cũ
                    // Nếu masterDataNoteIdsString là null hoặc empty thì xóa MasterDataNoteIds
                    indicator.MasterDataNoteIds = masterDataNoteIdsString;
                }
            }
        }

        await _laboratoryTaskIndicatorRepository.UpdateManyAsync(indicators);
    }

    [Authorize]
    public async Task<LaboratoryTaskDto> SendResultsAsync(Guid taskId)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);
        var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(x => x.LaboratoryTaskId == taskId);

        // Filter out finalized indicators - they should not block sending results
        // - CustomerCancelled: KH đã hủy chỉ tiêu
        // - TestingRejected với CustomerConfirmationDate: QLKT từ chối TN và KH đã xác nhận
        var activeIndicators = taskIndicators
            .Where(ti => ti.ApprovalStatus != IndicatorApprovalStatus.CustomerCancelled &&
                        !(ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected && ti.CustomerConfirmationDate.HasValue))
            .ToList();

        // Validate: Must have at least one active indicator
        if (!activeIndicators.Any())
        {
            throw new ValidationException("indicator", "Không có chỉ tiêu nào để gửi kết quả");
        }

        // Validate: All active indicators must be approved
        var allApproved = activeIndicators.All(ti => ti.ApprovalStatus == IndicatorApprovalStatus.Approved);
        if (!allApproved)
        {
            throw new Common.Exceptions.InvalidOperationException("Tất cả chỉ tiêu phải được duyệt trước khi gửi kết quả", "indicator");
        }

        task.Status = LaboratoryTaskStatus.SentToQuality;
        ClearResultRejectionIfResolved(task, activeIndicators);
        await _laboratoryTaskRepository.UpdateAsync(task);

        // Create QualityManagementTask for QLCL to approve results
        await CreateQualityManagementTaskAsync(task, activeIndicators);

        // Update TestRequest status to PendingApproval when all tasks for this TestRequest have sent results
        // In new flow: InProgress → PendingApproval directly (no TestingCompleted status)
        await TryUpdateTestRequestToPendingApprovalAsync(task.TestRequestId);

        return await MapToDetailDtoAsync(task);
    }

    /// <summary>
    /// Tạo hoặc cập nhật QualityManagementTask khi QLKT gửi kết quả
    /// - Nếu chỉ tiêu đã có record QLCL (bị từ chối trước đó): update record hiện tại + lưu lịch sử
    /// - Nếu chưa có: thêm vào task hiện có hoặc tạo mới nếu chưa có task nào
    /// Mỗi TestRequest chỉ có DUY NHẤT 1 QualityManagementTask loại ResultApproval
    /// </summary>
    /// <returns>QualityManagementTask ID</returns>
    private async Task<Guid> CreateQualityManagementTaskAsync(LaboratoryTask labTask, List<LaboratoryTaskIndicator> indicators, Guid? qualityManagerId = null)
    {
        var testRequest = await _testRequestRepository.GetAsync(labTask.TestRequestId);

        // Find existing ResultApproval task for this TestRequest (should be unique)
        var existingTask = (await _qualityTaskRepository.GetListAsync(
            t => t.TestRequestId == labTask.TestRequestId && t.TaskType == QualityTaskType.ResultApproval))
            .FirstOrDefault();

        // Check existing QualityManagementIndicators for these lab indicators (for resubmission case)
        var labIndicatorIds = indicators.Select(i => i.Id).ToList();
        var existingQualityIndicators = await _qualityIndicatorRepository.GetListAsync(
            qi => labIndicatorIds.Contains(qi.LaboratoryTaskIndicatorId));

        // Separate indicators: those that need resubmission vs new ones
        var indicatorsToResubmit = new List<(LaboratoryTaskIndicator LabIndicator, QualityManagementIndicator QualityIndicator)>();
        var indicatorsToCreate = new List<LaboratoryTaskIndicator>();

        foreach (var labIndicator in indicators)
        {
            var existingQI = existingQualityIndicators.FirstOrDefault(qi => qi.LaboratoryTaskIndicatorId == labIndicator.Id);
            if (existingQI != null && existingQI.ApprovalStatus == QualityIndicatorApprovalStatus.Rejected)
            {
                // This indicator was rejected before, need to resubmit (update existing record)
                indicatorsToResubmit.Add((labIndicator, existingQI));
            }
            else if (existingQI == null)
            {
                // New indicator, need to create
                indicatorsToCreate.Add(labIndicator);
            }
            // If existingQI exists with Approved/PendingApproval status, skip (already handled)
        }

        // Handle resubmission: update existing QualityManagementIndicator records
        if (indicatorsToResubmit.Any())
        {
            foreach (var (labIndicator, qualityIndicator) in indicatorsToResubmit)
            {
                var oldStatus = qualityIndicator.ApprovalStatus;

                // Update status back to PendingApproval
                qualityIndicator.ApprovalStatus = QualityIndicatorApprovalStatus.PendingApproval;
                qualityIndicator.RejectionReason = null; // Clear rejection reason
                qualityIndicator.ApprovalDate = null;
                qualityIndicator.ApprovedById = null;
                await _qualityIndicatorRepository.UpdateAsync(qualityIndicator, autoSave: true);

                // Create history record for resubmission
                var history = new QualityIndicatorStatusHistory(
                    GuidGenerator.Create(),
                    qualityIndicator.Id,
                    oldStatus,
                    QualityIndicatorApprovalStatus.PendingApproval,
                    "Gửi lại kết quả sau khi bị từ chối"
                );
                await _qualityIndicatorHistoryRepository.InsertAsync(history, autoSave: true);
            }

            // Update QualityManagementTask status back to PendingApproval
            if (existingTask != null && existingTask.Status == QualityManagementStatus.Rejected)
            {
                existingTask.Status = QualityManagementStatus.PendingApproval;
                await _qualityTaskRepository.UpdateAsync(existingTask, autoSave: true);
            }
        }

        // Handle new indicators: add to existing task or create new task
        if (indicatorsToCreate.Any())
        {
            QualityManagementTask qualityTask;

            if (existingTask != null)
            {
                // Use existing task - update indicator count and status
                qualityTask = existingTask;
                qualityTask.TotalIndicatorCount += indicatorsToCreate.Count;

                // Update AssignedQualityManagerId if provided
                if (qualityManagerId.HasValue)
                {
                    qualityTask.AssignedQualityManagerId = qualityManagerId;
                }

                // If task was rejected/approved, reset to PendingApproval since new indicators added
                if (qualityTask.Status != QualityManagementStatus.PendingApproval)
                {
                    qualityTask.Status = QualityManagementStatus.PendingApproval;
                }
                await _qualityTaskRepository.UpdateAsync(qualityTask, autoSave: true);
            }
            else
            {
                // Create new task (first time for this TestRequest)
                // Get all tasks for this TestRequest to calculate totals
                var allTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == labTask.TestRequestId);

                // Get max RequestCompletionDate from all tasks
                DateTime? maxCompletionDate = allTasks
                    .Where(t => t.RequestCompletionDate.HasValue)
                    .Select(t => t.RequestCompletionDate!.Value)
                    .DefaultIfEmpty()
                    .Max();

                // Get samples count
                var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == labTask.TestRequestId);

                qualityTask = new QualityManagementTask(
                    GuidGenerator.Create(),
                    labTask.TestRequestId,
                    testRequest.ContractNumber ?? "",
                    QualityTaskType.ResultApproval,
                    samples.Count,
                    indicatorsToCreate.Count,
                    labTask.TransferDate,
                    maxCompletionDate
                );
                qualityTask.Status = QualityManagementStatus.PendingApproval;
                qualityTask.AssignedQualityManagerId = qualityManagerId;
                await _qualityTaskRepository.InsertAsync(qualityTask, autoSave: true);
            }

            // Create QualityManagementIndicator for each new indicator
            foreach (var labIndicator in indicatorsToCreate)
            {
                var qualityIndicator = new QualityManagementIndicator(
                    GuidGenerator.Create(),
                    qualityTask.Id,
                    labIndicator.Id
                );
                qualityIndicator.ApprovalStatus = QualityIndicatorApprovalStatus.PendingApproval;

                // Copy StandardId from LaboratoryTaskIndicator (ReferenceLimit not used - we use comparisonOperator + allowedLimit from LaboratoryTaskIndicator)
                if (labIndicator.StandardId.HasValue)
                {
                    qualityIndicator.StandardId = labIndicator.StandardId;
                }

                await _qualityIndicatorRepository.InsertAsync(qualityIndicator, autoSave: true);
            }

            return qualityTask.Id;
        }

        // Return existing task ID (if no new indicators were created)
        if (existingTask != null)
        {
            return existingTask.Id;
        }

        // Should not reach here, but return Guid.Empty as fallback
        return Guid.Empty;
    }

    public async Task<ListResultDto<MethodLookupDto>> GetMethodsByIndicatorAsync(Guid? indicatorId)
    {
        // For now, return all active methods
        // indicatorId is optional - later can add filtering logic based on indicator-method relationship
        var methods = await _testMethodRepository.GetListAsync(x => x.IsActive);
        var dtos = methods
            .OrderBy(m => m.SortOrder)
            .ThenBy(m => m.Name)
            .Select(m => new MethodLookupDto
            {
                Id = m.Id,
                Code = m.Code,
                Name = m.Name,
                Description = ""  // Description removed from TestMethod entity
            })
            .ToList();

        return new ListResultDto<MethodLookupDto>(dtos);
    }

    public async Task<ListResultDto<UserLookupDto>> GetTechniciansByLaboratoryAsync(Guid? laboratoryId)
    {
        // Get all active users filtered by Position (Nhân viên, Thử nghiệm viên) tại chi nhánh đang chọn
        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        var profiles = await BranchProfiles.GetManyAsync(users);
        var technicians = new List<UserLookupDto>();

        foreach (var user in users)
        {
            var profile = profiles[user.Id];
            if (!profile.IsMember)
            {
                continue;
            }

            // Filter by position
            var position = profile.Position;
            if (string.IsNullOrWhiteSpace(position) || !TechnicianPositions.Contains(position))
            {
                continue;
            }

            technicians.Add(new UserLookupDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Name = user.Name,
                Surname = user.Surname,
                DisplayName = !string.IsNullOrWhiteSpace(user.Name)
                    ? $"{user.Surname} {user.Name}".Trim()
                    : user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                IsActive = user.IsActive
            });
        }

        return new ListResultDto<UserLookupDto>(technicians.OrderBy(u => u.DisplayName).ToList());
    }

    public async Task<ListResultDto<UserLookupDto>> GetTechniciansByTaskAsync(Guid taskId)
    {
        // Get task to find QLKT's department
        var task = await _laboratoryTaskRepository.GetAsync(taskId);
        var qlktDepartmentIds = await GetTechnicalManagerDepartmentIdsAsync(task);

        // Get all active users thuộc chi nhánh của task
        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        var profiles = await BranchProfiles.GetManyAsync(users, task.BranchId);
        var technicians = new List<UserLookupDto>();

        foreach (var user in users)
        {
            var profile = profiles[user.Id];
            if (!profile.IsMember)
            {
                continue;
            }

            // Filter by position: only "Nhân viên" or "Thử nghiệm viên"
            var position = profile.Position;
            if (string.IsNullOrWhiteSpace(position) || !TechnicianPositions.Contains(position))
            {
                continue;
            }

            // Filter by same department as one of the QLKTs (if they have department)
            if (qlktDepartmentIds.Count > 0)
            {
                var userDepartmentId = profile.DepartmentId;
                if (!userDepartmentId.HasValue || !qlktDepartmentIds.Contains(userDepartmentId.Value))
                {
                    continue;
                }
            }

            technicians.Add(new UserLookupDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Name = user.Name,
                Surname = user.Surname,
                DisplayName = !string.IsNullOrWhiteSpace(user.Name)
                    ? $"{user.Surname} {user.Name}".Trim()
                    : user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                IsActive = user.IsActive
            });
        }

        return new ListResultDto<UserLookupDto>(technicians.OrderBy(u => u.DisplayName).ToList());
    }

    #endregion

    #region Private Helper Methods

    /// <summary>
    /// Tự động cập nhật trạng thái task dựa trên trạng thái các indicators.
    /// Thứ tự ưu tiên BA: xem LaboratoryTaskStatusCalculator.Calculate (dùng chung với TestingAppService).
    /// </summary>
    private async Task UpdateTaskStatusAsync(LaboratoryTask task)
    {
        var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(x => x.LaboratoryTaskId == task.Id);

        if (!taskIndicators.Any())
        {
            return;
        }

        // Loại CustomerCancelled + TestingRejected đã được KH xác nhận, rồi loại chỉ tiêu cha có con (chỉ để hiển thị)
        var filteredIndicators = LaboratoryTaskStatusCalculator.ExcludeFinalized(taskIndicators);
        var activeIndicators = await FilterIndicatorsForStatusCalculationAsync(filteredIndicators);

        // Bug #12: hết chỉ tiêu đang bị QLCL từ chối (đã gửi lại / đã trả KTV) → bỏ cảnh báo "Kết quả bị từ chối"
        var clearedRejection = ClearResultRejectionIfResolved(task, activeIndicators);

        // Logic ưu tiên BA dùng chung với TestingAppService → 2 trang luôn đồng bộ
        var calculated = LaboratoryTaskStatusCalculator.Calculate(activeIndicators);
        if (!calculated.HasValue || task.Status == calculated.Value)
        {
            if (clearedRejection)
            {
                await _laboratoryTaskRepository.UpdateAsync(task);
            }
            return;
        }

        var oldStatus = task.Status;
        var newStatus = calculated.Value;
        task.Status = newStatus;
        await _laboratoryTaskRepository.UpdateAsync(task);

        // Send notifications for shared sample status changes
        await SendSharedSampleStatusNotificationAsync(task, oldStatus, newStatus);
    }

    /// <summary>
    /// Xoá lý do QLCL từ chối của công việc khi không còn chỉ tiêu nào đang bị QLCL từ chối.
    /// Trả về true nếu có thay đổi (cần lưu task).
    /// </summary>
    private static bool ClearResultRejectionIfResolved(LaboratoryTask task, IEnumerable<LaboratoryTaskIndicator> activeIndicators)
    {
        if (task.ResultRejectionReason == null || activeIndicators.Any(i => i.IsRejectedByQuality))
        {
            return false;
        }

        task.ResultRejectionReason = null;
        return true;
    }

    /// <summary>
    /// Gửi notification cho Lab Hóa khi Lab Vi Sinh thay đổi trạng thái (shared sample)
    /// </summary>
    private async Task SendSharedSampleStatusNotificationAsync(LaboratoryTask task, LaboratoryTaskStatus oldStatus, LaboratoryTaskStatus newStatus)
    {
        // Only send for shared sample tasks from microbiology lab
        if (!task.IsSharedSampleTask)
        {
            return;
        }

        // Check if this is the microbiology lab (priority lab)
        // Snapshot: phòng có thể đã bị xóa mềm → tra cứu bao gồm bản ghi đã xóa
        var laboratory = await Snapshot.FindIncludingDeletedAsync<Laboratory>(task.LaboratoryId);
        if (laboratory == null)
        {
            return;
        }
        var labDepartment = await Snapshot.FindIncludingDeletedAsync<Department>(laboratory.DepartmentId);
        var labName = MasterDataSnapshotService.Pick(task.LaboratoryName, labDepartment?.Name) ?? "";
        var isMicrobiologyLab = laboratory.Code?.Equals("LVS", StringComparison.OrdinalIgnoreCase) == true ||
                                labName.Contains("Vi sinh", StringComparison.OrdinalIgnoreCase) ||
                                labName.Contains("Vi Sinh", StringComparison.OrdinalIgnoreCase);

        if (!isMicrobiologyLab)
        {
            return; // Only microbiology lab sends notifications to other labs
        }

        // Get waiting tasks (Lab Hóa) that reference this task
        var waitingTasks = await _laboratoryTaskRepository.GetListAsync(
            t => t.PriorLabTaskId == task.Id);

        if (!waitingTasks.Any())
        {
            return;
        }

        // Get sample codes for notification message
        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequest.Id && s.IsSharedSample);
        var sampleCodes = string.Join(", ", samples.Select(s => s.SampleCode));

        // Determine notification message based on status change
        string? notificationType = null;
        string? title = null;
        string? message = null;

        if (newStatus == LaboratoryTaskStatus.UnderEvaluation && oldStatus != LaboratoryTaskStatus.UnderEvaluation)
        {
            notificationType = "SharedSampleUnderReview";
            title = "Mẫu chung đang được xem xét";
            message = $"{sampleCodes} mẫu chung đang được xem xét yêu cầu thử nghiệm";
        }
        else if (newStatus == LaboratoryTaskStatus.InProgress)
        {
            notificationType = "SharedSampleInProgress";
            title = "Mẫu chung đang được thử nghiệm";
            message = $"{sampleCodes} mẫu chung đang được thử nghiệm";
        }
        else if (newStatus == LaboratoryTaskStatus.Approved)
        {
            notificationType = "SharedSampleCompleted";
            title = "Mẫu chung đã thử nghiệm xong";
            message = $"{sampleCodes} mẫu chung đã thử nghiệm xong";
        }

        // TODO: Add notification for shared sample status change when INotificationCreator interface is updated
        // Notification types: SharedSampleUnderReview, SharedSampleInProgress, SharedSampleCompleted
    }

    /// <summary>
    /// Đồng bộ trạng thái TestRequest dựa trên trạng thái các indicators của tất cả tasks
    /// Logic: Chỉ chuyển SampleSent → InProgress khi có KTV check-in (có testDate)
    /// PendingApproval chỉ được set khi QLKT gửi KQ cho QLCL (TryUpdateTestRequestToPendingApprovalAsync)
    /// </summary>
    private async Task UpdateTestRequestStatusAsync(Guid testRequestId)
    {
        var testRequest = await _testRequestRepository.FindAsync(testRequestId);
        if (testRequest == null) return;

        // Chỉ cập nhật khi status đang ở SampleSent
        // Không thay đổi nếu đã ở: InProgress, PendingChangeApproval, PendingApproval, Approved, ResultSent, Completed
        if (testRequest.Status != TestRequestStatus.SampleSent)
        {
            return;
        }

        // Lấy tất cả tasks của TestRequest này
        var tasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == testRequestId);
        if (!tasks.Any()) return;

        var taskIds = tasks.Select(t => t.Id).ToList();

        // Lấy tất cả indicators của các tasks
        var allIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            ti => taskIds.Contains(ti.LaboratoryTaskId));

        // Loại trừ các chỉ tiêu đã "finalized":
        // - CustomerCancelled: KH đã hủy chỉ tiêu
        // - TestingRejected với CustomerConfirmationDate: QLKT từ chối TN và KH đã xác nhận
        var activeIndicators = allIndicators
            .Where(ti => ti.ApprovalStatus != IndicatorApprovalStatus.CustomerCancelled &&
                        !(ti.ApprovalStatus == IndicatorApprovalStatus.TestingRejected && ti.CustomerConfirmationDate.HasValue))
            .ToList();

        if (!activeIndicators.Any()) return;

        // Chỉ chuyển sang InProgress khi có ≥1 KTV đã check-in (có testDate)
        var anyTesting = activeIndicators.Any(ti => ti.TestDate.HasValue);

        if (anyTesting)
        {
            testRequest.Status = TestRequestStatus.InProgress;
            await _testRequestRepository.UpdateAsync(testRequest);
        }
    }

    /// <summary>
    /// Kiểm tra xem task có thể chỉnh sửa không dựa trên trạng thái
    /// Cho phép edit khi: Chưa giao việc, Đã giao việc
    /// Không cho edit khi đang Testing trở đi
    /// </summary>
    private static bool CanEditTask(LaboratoryTaskStatus status)
    {
        return status == LaboratoryTaskStatus.UnderEvaluation ||
               status == LaboratoryTaskStatus.Assigned;
    }

    /// <summary>
    /// Lấy nhãn tiếng Việt cho trạng thái
    /// </summary>
    private static string GetStatusLabel(LaboratoryTaskStatus status)
    {
        return status switch
        {
            LaboratoryTaskStatus.UnderEvaluation => "Chưa giao việc",
            LaboratoryTaskStatus.Assigned => "Đã giao việc",
            LaboratoryTaskStatus.InProgress => "Đang thử nghiệm",
            LaboratoryTaskStatus.WaitingApproval => "Chờ duyệt kết quả",
            LaboratoryTaskStatus.Approved => "Đã duyệt",
            LaboratoryTaskStatus.SentToQuality => "Đã gửi QL Chất lượng",
            _ => status.ToString()
        };
    }

    private static bool IsDashMethodName(string? methodName)
    {
        return string.Equals(methodName?.Trim(), "-", StringComparison.Ordinal);
    }

    /// <summary>
    /// Ghi lại snapshot phương pháp (MethodId vừa đổi) — giữ nguyên snapshot tiêu chuẩn.
    /// </summary>
    private Task RefreshMethodSnapshotAsync(LaboratoryTaskIndicator taskIndicator)
    {
        taskIndicator.MethodCode = null;
        taskIndicator.MethodName = null;
        taskIndicator.MethodFormattedName = null;
        return Snapshot.SnapshotAsync(taskIndicator);
    }

    /// <summary>
    /// Ghi lại snapshot tiêu chuẩn (StandardId vừa đổi) — giữ nguyên snapshot phương pháp.
    /// </summary>
    private Task RefreshStandardSnapshotAsync(LaboratoryTaskIndicator taskIndicator)
    {
        taskIndicator.StandardName = null;
        return Snapshot.SnapshotAsync(taskIndicator);
    }

    private async Task<string?> ResolveSpecimenTypeNameAsync(Guid? specimenTypeId, Dictionary<Guid, string?> cache)
    {
        if (!specimenTypeId.HasValue) return null;
        if (cache.TryGetValue(specimenTypeId.Value, out var cached)) return cached;
        var st = await Snapshot.FindIncludingDeletedAsync<SpecimenType>(specimenTypeId.Value);
        cache[specimenTypeId.Value] = st?.Name;
        return st?.Name;
    }

    /// <summary>
    /// Cập nhật TestRequest sang PendingApproval khi có chỉ tiêu được gửi đến QLCL
    /// Chỉ cần gửi một số chỉ tiêu là chuyển sang PendingApproval ngay
    /// </summary>
    private async Task TryUpdateTestRequestToPendingApprovalAsync(Guid testRequestId)
    {
        // Chuyển sang PendingApproval ngay khi có chỉ tiêu được gửi đến QLCL
        await _testRequestAppService.UpdateToPendingApprovalAsync(testRequestId);
    }

    private async Task<LaboratoryTaskIndicatorDto> MapToIndicatorDtoAsync(LaboratoryTaskIndicator taskIndicator)
    {
        var sampleIndicator = await _sampleIndicatorRepository.FindAsync(taskIndicator.TestRequestSampleIndicatorId);
        if (sampleIndicator == null)
        {
            throw new EntityNotFoundException("SampleIndicator", taskIndicator.TestRequestSampleIndicatorId);
        }

        var sample = await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId);
        // Snapshot: ưu tiên tên lưu trên phiếu, master tra cứu cả bản ghi đã xóa mềm
        var indicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);

        string? indicatorGroupName = sampleIndicator.IndicatorGroupName;
        if (string.IsNullOrWhiteSpace(indicatorGroupName) && indicator != null)
        {
            var indicatorGroup = await Snapshot.FindIncludingDeletedAsync<IndicatorGroup>(indicator.IndicatorGroupId);
            indicatorGroupName = indicatorGroup?.Name;
        }

        // Get user names for workflow fields (batch fetch)
        var userIds = new[] { taskIndicator.TechnicianId, taskIndicator.EnteredById, taskIndicator.ApprovedById };
        var userNames = await _userNameProvider.GetUserNamesAsync(userIds);

        string? technicianName = taskIndicator.TechnicianId.HasValue && userNames.TryGetValue(taskIndicator.TechnicianId.Value, out var tn) ? tn : null;
        string? enteredByName = taskIndicator.EnteredById.HasValue && userNames.TryGetValue(taskIndicator.EnteredById.Value, out var en) ? en : null;
        string? approvedByName = taskIndicator.ApprovedById.HasValue && userNames.TryGetValue(taskIndicator.ApprovedById.Value, out var an) ? an : null;
        string? methodName = null;
        string? methodFormattedName = null;
        string? unit = taskIndicator.Unit;
        var isSubContractMethod = !string.IsNullOrWhiteSpace(taskIndicator.SubContractMethodName);
        if (taskIndicator.MethodId.HasValue)
        {
            var method = await Snapshot.FindIncludingDeletedAsync<TestMethod>(taskIndicator.MethodId.Value);
            var pickedMethodName = MasterDataSnapshotService.Pick(taskIndicator.MethodName, method?.Name);
            if (!isSubContractMethod)
            {
                methodName = pickedMethodName;
                methodFormattedName = MasterDataSnapshotService.Pick(taskIndicator.MethodFormattedName, method?.FormattedName);
            }
            isSubContractMethod = isSubContractMethod || IsDashMethodName(pickedMethodName);
            // Fallback to TestMethod.FormattedUnit/Unit if LaboratoryTaskIndicator.Unit is not set
            if (string.IsNullOrEmpty(unit) && method != null)
            {
                unit = method.FormattedUnit ?? method.Unit;
            }
        }

        if (!string.IsNullOrWhiteSpace(taskIndicator.SubContractMethodName))
        {
            methodName = taskIndicator.SubContractMethodName;
            methodFormattedName = null;
        }

        // Get indicator images
        var indicatorImages = await _indicatorImageRepository.GetListAsync(x =>
            x.LaboratoryTaskIndicatorId == taskIndicator.Id);

        return new LaboratoryTaskIndicatorDto
        {
            Id = taskIndicator.Id,
            TestRequestSampleIndicatorId = taskIndicator.TestRequestSampleIndicatorId,
            SampleId = sampleIndicator.TestRequestSampleId,
            SampleCode = sample?.SampleCode,
            SampleName = sample?.SampleName,
            SampleQuantity = sample?.SampleQuantity,
            SampleStatusText = sample?.StatusText,
            // Cùng nguồn với GetAsync (MapToDetailDtoAsync: nền mẫu của mẫu) — FE thay cả object sau khi cập nhật,
            // FE dùng để lọc quy chuẩn nên phải giữ đúng như danh sách
            SpecimenTypeId = sample?.SpecimenTypeId,
            IndicatorId = sampleIndicator.IndicatorId,
            IndicatorCode = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorCode, indicator?.Code),
            IndicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, indicator?.Name),
            IndicatorFormattedName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorFormattedName, indicator?.FormattedName),
            IndicatorGroupName = indicatorGroupName,
            ParentIndicatorId = indicator?.ParentIndicatorId,
            UnitPrice = sampleIndicator.UnitPrice,
            // Phase 6 workflow fields
            MethodId = taskIndicator.MethodId,
            MethodName = methodName,
            MethodFormattedName = methodFormattedName,
            IsSubContractMethod = isSubContractMethod,
            SubContractMethodName = taskIndicator.SubContractMethodName,
            SubContractNumber = taskIndicator.SubContractNumber,
            SubContractCost = taskIndicator.SubContractCost,
            TechnicianId = taskIndicator.TechnicianId,
            TechnicianName = technicianName,
            AssignedDate = taskIndicator.AssignedDate,
            TestDate = taskIndicator.TestDate,
            Result = taskIndicator.Result,
            FreeTextNote = taskIndicator.FreeTextNote,
            MasterDataNoteIds = taskIndicator.MasterDataNoteIds,
            MasterDataNoteContents = await GetMasterDataNoteContentsAsync(taskIndicator.MasterDataNoteIds),
            Unit = unit,
            EntryDate = taskIndicator.EntryDate,
            EnteredById = taskIndicator.EnteredById,
            EnteredByName = enteredByName,
            ApprovalStatus = taskIndicator.ApprovalStatus,
            ApprovalDate = taskIndicator.ApprovalDate,
            ApprovedById = taskIndicator.ApprovedById,
            ApprovedByName = approvedByName,
            RejectionReason = taskIndicator.RejectionReason,
            IsSentToQuality = taskIndicator.IsSentToQuality,
            IsRejectedByQuality = taskIndicator.IsRejectedByQuality,
            // Supplementary Request fields
            SupplementaryRequestReason = taskIndicator.SupplementaryRequestReason,
            SupplementaryRequestDate = taskIndicator.SupplementaryRequestDate,
            SupplementaryRequestedById = taskIndicator.SupplementaryRequestedById,
            SupplementaryRequestedByName = taskIndicator.SupplementaryRequestedByName,
            Images = indicatorImages.OrderBy(x => x.CreationTime).Select(x => new Testing.IndicatorImageDto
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
            // Shared Sample - waiting flag
            IsWaitingForSharedSample = taskIndicator.IsWaitingForSharedSample,
            // Mẫu thử: DTO 1 chỉ tiêu không kèm danh sách mẫu thử (màn hình nạp lại chi tiết task)
            TakenSampleCount = sample?.TakenSampleCount,
            SelectedResultTrialId = taskIndicator.SelectedResultTrialId
        };
    }

    /// <summary>
    /// Lấy danh sách nội dung Master Data Notes từ comma-separated IDs
    /// </summary>
    private async Task<List<string>?> GetMasterDataNoteContentsAsync(string? masterDataNoteIds)
    {
        if (string.IsNullOrEmpty(masterDataNoteIds))
            return null;

        var noteIdStrings = masterDataNoteIds.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var noteIds = noteIdStrings
            .Select(s => Guid.TryParse(s.Trim(), out var id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

        if (!noteIds.Any())
            return null;

        var notes = await Snapshot.GetListIncludingDeletedAsync<Note>(n => noteIds.Contains(n.Id));
        return notes.OrderBy(n => noteIds.IndexOf(n.Id)).Select(n => n.Content).ToList();
    }

    /// <summary>
    /// Parse comma-separated note IDs string to list of Guids
    /// </summary>
    private static List<Guid> ParseNoteIds(string? noteIdsString)
    {
        if (string.IsNullOrEmpty(noteIdsString))
            return new List<Guid>();

        return noteIdsString
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Guid.TryParse(s.Trim(), out var id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();
    }

    /// <summary>
    /// Get Master Data Note contents from pre-loaded cache dictionary
    /// </summary>
    private static List<string>? GetMasterDataNoteContentsFromCache(string? masterDataNoteIds, Dictionary<Guid, Note> notesCache)
    {
        if (string.IsNullOrEmpty(masterDataNoteIds))
            return null;

        var noteIds = ParseNoteIds(masterDataNoteIds);
        if (noteIds.Count == 0)
            return null;

        var contents = noteIds
            .Where(id => notesCache.ContainsKey(id))
            .Select(id => notesCache[id].Content)
            .ToList();

        return contents.Count > 0 ? contents : null;
    }

    /// <summary>
    /// Calculate Test Date Range from Min/Max test dates
    /// Returns: "dd/MM/yyyy - dd/MM/yyyy" where:
    /// - Start date = Min(TestDate) of all indicators (thời gian thử nghiệm sớm nhất)
    /// - End date = Max(TestDate) of all indicators (thời gian thử nghiệm muộn nhất)
    /// Always displays both dates even if they are the same (e.g., "07/01/2025 - 07/01/2025")
    /// Giống logic trong ResultFormAppService.CalculateTimeOfTesting
    /// </summary>
    private static string? CalculateTestDateRange(DateTime? minTestDate, DateTime? maxTestDate)
    {
        if (!minTestDate.HasValue && !maxTestDate.HasValue)
        {
            return null;
        }

        if (!minTestDate.HasValue)
        {
            // Only have max date, show it twice
            return $"{maxTestDate:dd/MM/yyyy} - {maxTestDate:dd/MM/yyyy}";
        }

        if (!maxTestDate.HasValue)
        {
            // Only have min date, show it twice
            return $"{minTestDate:dd/MM/yyyy} - {minTestDate:dd/MM/yyyy}";
        }

        // Always show both dates (even if same day: "07/01/2025 - 07/01/2025")
        return $"{minTestDate:dd/MM/yyyy} - {maxTestDate:dd/MM/yyyy}";
    }

    /// <summary>
    /// Tự động duyệt chỉ tiêu cha khi chỉ tiêu phụ được duyệt.
    /// Logic: Khi duyệt sub-indicator, cần auto-approve parent để QLCL có thể group đúng.
    /// </summary>
    /// <param name="subIndicatorTaskIndicator">LaboratoryTaskIndicator của chỉ tiêu phụ vừa được duyệt</param>
    /// <param name="task">LaboratoryTask hiện tại</param>
    /// <returns>Parent LaboratoryTaskIndicator nếu được auto-approve, null nếu không cần</returns>
    private async Task<LaboratoryTaskIndicator?> AutoApproveParentIndicatorIfNeededAsync(
        LaboratoryTaskIndicator subIndicatorTaskIndicator,
        LaboratoryTask task)
    {
        // 1. Lấy TestRequestSampleIndicator để biết IndicatorId và SampleId
        var sampleIndicator = await _sampleIndicatorRepository.FindAsync(subIndicatorTaskIndicator.TestRequestSampleIndicatorId);
        if (sampleIndicator == null) return null;

        // Lưu lại SampleId của sub-indicator để tìm parent cùng sample
        var subIndicatorSampleId = sampleIndicator.TestRequestSampleId;

        // 2. Lấy Indicator và kiểm tra có ParentIndicatorId không
        // Bao gồm chỉ tiêu đã xóa mềm để giữ cấu trúc cha/con của phiếu cũ
        var indicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);
        if (indicator == null || !indicator.ParentIndicatorId.HasValue) return null;

        var parentIndicatorId = indicator.ParentIndicatorId.Value;

        // 3. Tìm tất cả LaboratoryTaskIndicator của task với cùng method
        var allTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            ti => ti.LaboratoryTaskId == task.Id &&
                  ti.MethodId == subIndicatorTaskIndicator.MethodId);

        // 4. Tìm parent's LaboratoryTaskIndicator CÙNG SAMPLE với sub-indicator (check cả IndicatorId VÀ cùng SampleId)
        var candidateSiIds = allTaskIndicators.Select(ti => ti.TestRequestSampleIndicatorId).Distinct().ToList();
        var candidateSiById = (await _sampleIndicatorRepository.GetListAsync(si => candidateSiIds.Contains(si.Id)))
            .ToDictionary(si => si.Id);
        var parentCandidates = new List<(LaboratoryTaskIndicator TaskIndicator, SubIndicatorParentMatcher.Row Row)>();
        foreach (var taskIndicator in allTaskIndicators)
        {
            var si = candidateSiById.GetValueOrDefault(taskIndicator.TestRequestSampleIndicatorId);
            if (si != null && si.IndicatorId == parentIndicatorId && si.TestRequestSampleId == subIndicatorSampleId)
            {
                parentCandidates.Add((taskIndicator, new SubIndicatorParentMatcher.Row(
                    taskIndicator.Id, si.TestRequestSampleId, si.IndicatorId, null, taskIndicator.MethodId, si.SpecimenTypeId)));
            }
        }

        // Nhiều dòng cha cùng chỉ tiêu + PP (khác nền mẫu) → ưu tiên dòng cùng nền mẫu với sub; 1 dòng → như cũ
        var subRow = new SubIndicatorParentMatcher.Row(
            subIndicatorTaskIndicator.Id, subIndicatorSampleId, sampleIndicator.IndicatorId, parentIndicatorId,
            subIndicatorTaskIndicator.MethodId, sampleIndicator.SpecimenTypeId);
        var parentRowId = SubIndicatorParentMatcher
            .FindParentCandidates(subRow, parentCandidates.Select(x => x.Row))
            .Select(r => (Guid?)r.Id)
            .FirstOrDefault();
        var parentTaskIndicator = parentCandidates.FirstOrDefault(x => x.TaskIndicator.Id == parentRowId).TaskIndicator;

        // Nếu parent chưa được approve, auto-approve nó
        if (parentTaskIndicator != null && parentTaskIndicator.ApprovalStatus != IndicatorApprovalStatus.Approved)
        {
            parentTaskIndicator.ApprovalStatus = IndicatorApprovalStatus.Approved;
            parentTaskIndicator.ApprovalDate = DateTime.Now;
            parentTaskIndicator.ApprovedById = CurrentUser.Id;
            parentTaskIndicator.RejectionReason = null;
            parentTaskIndicator.IsSentToQuality = true;

            await _laboratoryTaskIndicatorRepository.UpdateAsync(parentTaskIndicator, autoSave: true);
            return parentTaskIndicator;
        }

        return null;
    }

    /// <summary>
    /// Lọc ra các chỉ tiêu cần tính toán status (loại bỏ parent indicators có children).
    /// Parent indicators có children chỉ để hiển thị, không cần xử lý (testing, approve).
    /// Chỉ tính: sub-indicators và standalone indicators (không có children).
    /// </summary>
    /// <param name="taskIndicators">Danh sách tất cả LaboratoryTaskIndicator của task</param>
    /// <returns>Danh sách các indicators cần tính toán status</returns>
    private async Task<List<LaboratoryTaskIndicator>> FilterIndicatorsForStatusCalculationAsync(
        List<LaboratoryTaskIndicator> taskIndicators)
    {
        if (!taskIndicators.Any())
        {
            return taskIndicators;
        }

        // Bước 1: Lấy tất cả TestRequestSampleIndicator IDs
        var sampleIndicatorIds = taskIndicators.Select(ti => ti.TestRequestSampleIndicatorId).Distinct().ToList();

        // Bước 2: Query tất cả SampleIndicators một lần
        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(
            si => sampleIndicatorIds.Contains(si.Id));
        var sampleIndicatorById = sampleIndicators.ToDictionary(si => si.Id);

        // Bước 3: Lấy tất cả IndicatorIds
        var indicatorIds = sampleIndicators.Select(si => si.IndicatorId).Distinct().ToList();

        // Bước 4: Query tất cả Indicators một lần (bao gồm đã xóa mềm để giữ cấu trúc cha/con của phiếu cũ)
        var indicators = await Snapshot.GetListIncludingDeletedAsync<Indicator>(ind => indicatorIds.Contains(ind.Id));
        var indicatorMap = indicators.ToDictionary(ind => ind.Id, ind => ind);

        // Bước 5: Dòng (mẫu + chỉ tiêu + PP + nền mẫu) để ghép cha/con.
        // Cha/con chỉ xét trong cùng 1 mẫu: mẫu đã xoá hết chỉ tiêu phụ thì cha là chỉ tiêu thường
        var rows = new List<SubIndicatorParentMatcher.Row>();
        foreach (var ti in taskIndicators)
        {
            if (!sampleIndicatorById.TryGetValue(ti.TestRequestSampleIndicatorId, out var si)) continue;
            rows.Add(new SubIndicatorParentMatcher.Row(
                ti.Id,
                si.TestRequestSampleId,
                si.IndicatorId,
                indicatorMap.GetValueOrDefault(si.IndicatorId)?.ParentIndicatorId,
                ti.MethodId,
                si.SpecimenTypeId));
        }

        // Bước 6: Xác định các dòng cha có chỉ tiêu phụ trong cùng task
        var parentRowIdsWithSubs = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(rows);

        // Bước 7: Loại bỏ các dòng cha có children; sub-indicator, standalone và dòng không tìm thấy mapping (edge case) giữ lại
        return taskIndicators.Where(ti => !parentRowIdsWithSubs.Contains(ti.Id)).ToList();
    }

    #endregion

    // Supporter Management methods moved to LaboratoryTaskAppService.Supporters.cs

    #region Bulk Approval

    [Authorize]
    public async Task<List<LaboratoryTaskIndicatorDto>> BulkApproveIndicatorsAsync(Guid taskId, BulkApproveIndicatorsDto input)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);

        // Validate: Only QLKT or supporter can approve
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền phê duyệt kết quả");
        }

        if (!input.Approve && string.IsNullOrWhiteSpace(input.RejectionReason))
        {
            throw new ValidationException("reason", "Vui lòng nhập lý do từ chối");
        }

        // Duyệt / từ chối theo mẫu thử: mọi mẫu thử hợp lệ của các chỉ tiêu đã chọn.
        // Dòng cha combo không có mẫu thử: được duyệt theo chỉ tiêu phụ (AutoApproveParent) như cũ.
        var trialCtx = await TrialManager.LoadAsync(taskId);
        var selectedIndicatorIds = input.IndicatorIds.ToHashSet();
        var actionableTrials = trialCtx.Trials
            .Where(t => selectedIndicatorIds.Contains(t.LaboratoryTaskIndicatorId))
            .Where(t => IsTrialActionable(trialCtx, t, input.Approve))
            .ToList();
        var processed = await ProcessTrialApprovalAsync(task, trialCtx, actionableTrials, input.Approve, input.RejectionReason, input.StandardIds);
        var processedResults = new List<LaboratoryTaskIndicatorDto>();
        foreach (var indicator in processed)
        {
            processedResults.Add(await MapToIndicatorDtoAsync(indicator));
        }

        return processedResults;
    }

    #endregion

    #region Send to Quality Management

    [Authorize]
    public async Task<LaboratoryTaskDto> SendToQualityAsync(Guid taskId, SendToQualityDto input)
    {
        var task = await _laboratoryTaskRepository.GetAsync(taskId);

        // Validate: Only QLKT or supporter can send
        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền gửi kết quả");
        }

        // Get selected indicators
        var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(x => x.LaboratoryTaskId == taskId);
        var selectedIndicators = taskIndicators
            .Where(ti => input.IndicatorIds.Contains(ti.Id))
            .ToList();

        if (!selectedIndicators.Any())
        {
            throw new ValidationException("indicatorIds", "Vui lòng chọn ít nhất một chỉ tiêu để gửi");
        }

        // Validate: All selected indicators must be approved
        var notApproved = selectedIndicators.Where(ti => ti.ApprovalStatus != IndicatorApprovalStatus.Approved).ToList();
        if (notApproved.Any())
        {
            throw new Common.Exceptions.InvalidOperationException("Tất cả chỉ tiêu được chọn phải được duyệt trước khi gửi", "indicator");
        }

        // Mark selected indicators as sent to quality and save/update notes
        foreach (var indicator in selectedIndicators)
        {
            indicator.IsSentToQuality = true;

            // Check if note already exists for this TestRequestSampleIndicatorId
            var existingNote = await _sampleIndicatorNoteRepository.FirstOrDefaultAsync(
                x => x.TestRequestSampleIndicatorId == indicator.TestRequestSampleIndicatorId
            );

            if (existingNote != null)
            {
                // Update existing note
                existingNote.NoteContent = input.NoteContent;
                existingNote.SelectedNoteIds = input.SelectedNoteIds != null && input.SelectedNoteIds.Any()
                    ? System.Text.Json.JsonSerializer.Serialize(input.SelectedNoteIds)
                    : null;
                existingNote.CreatedDate = Clock.Now;
                existingNote.CreatedBy = CurrentUser.Id.Value;

                await _sampleIndicatorNoteRepository.UpdateAsync(existingNote);
            }
            else
            {
                // Create new note
                var sampleIndicatorNote = new SampleIndicatorNote(
                    GuidGenerator.Create(),
                    indicator.TestRequestSampleIndicatorId,
                    input.NoteContent,
                    input.SelectedNoteIds != null && input.SelectedNoteIds.Any()
                        ? System.Text.Json.JsonSerializer.Serialize(input.SelectedNoteIds)
                        : null,
                    Clock.Now,
                    CurrentUser.Id.Value
                );
                await _sampleIndicatorNoteRepository.InsertAsync(sampleIndicatorNote);
            }
        }
        await _laboratoryTaskIndicatorRepository.UpdateManyAsync(selectedIndicators);

        // Create or update QualityManagementTask with assigned quality manager
        await CreateQualityManagementTaskAsync(task, selectedIndicators, input.QualityManagerId);

        // Update task status using priority chain
        await UpdateTaskStatusAsync(task);

        // Update TestRequest status if all tasks sent
        await TryUpdateTestRequestToPendingApprovalAsync(task.TestRequestId);

        // Notify QLCL about submitted results (Case 1 & 2 QLCL)
        await NotifyQualityManagerOnSendResultsAsync(task, selectedIndicators, input.QualityManagerId);

        // Reload task to ensure we return the latest data
        task = await _laboratoryTaskRepository.GetAsync(taskId);
        return await MapToDetailDtoAsync(task);
    }

    /// <summary>
    /// Gửi thông báo cho QLCL khi QLKT gửi kết quả
    /// </summary>
    private async Task NotifyQualityManagerOnSendResultsAsync(
        LaboratoryTask task,
        List<LaboratoryTaskIndicator> sentIndicators,
        Guid qualityManagerId)
    {
        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        var senderName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý kỹ thuật";
        var indicatorCount = sentIndicators.Count;

        string? sampleName = null;
        string? indicatorName = null;
        string? methodName = null;

        // For single indicator, get details
        if (indicatorCount == 1)
        {
            var indicator = sentIndicators.First();
            var sampleIndicator = await _sampleIndicatorRepository.FindAsync(indicator.TestRequestSampleIndicatorId);
            if (sampleIndicator != null)
            {
                var sample = await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId);
                var masterIndicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);
                sampleName = sample?.SampleName;
                indicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, masterIndicator?.Name);
            }
            if (indicator.MethodId.HasValue)
            {
                var method = await Snapshot.FindIncludingDeletedAsync<TestMethod>(indicator.MethodId.Value);
                methodName = MasterDataSnapshotService.Pick(indicator.MethodName, method?.Name);
            }
        }

        // Get QualityManagementTask ID for navigation
        var qualityTask = (await _qualityTaskRepository.GetListAsync(
            t => t.TestRequestId == task.TestRequestId && t.TaskType == QualityTaskType.ResultApproval))
            .FirstOrDefault();
        var qualityTaskId = qualityTask?.Id ?? Guid.Empty;

        await _notificationCreator.NotifyResultSubmittedToQualityManagerAsync(
            qualityManagerId,
            testRequest.ContractNumber ?? task.ContractNumber ?? "",
            qualityTaskId,
            senderName,
            indicatorCount,
            sampleName,
            indicatorName,
            methodName
        );
    }

    /// <summary>
    /// Gửi thông báo cho TẤT CẢ QLCL trong nhóm khi QLKT duyệt kết quả (auto send)
    /// Chỉ cần 1 người trong nhóm QLCL duyệt/từ chối là xong
    /// </summary>
    private async Task NotifyAllQualityManagersOnApproveAsync(LaboratoryTask task, LaboratoryTaskIndicator indicator)
    {
        // Get all quality managers for this task
        var qualityManagers = await GetQualityManagerIdsAsync(task);
        if (!qualityManagers.Any())
        {
            return;
        }

        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        var senderName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý kỹ thuật";

        // Get indicator details
        string? sampleName = null;
        string? indicatorName = null;
        string? methodName = null;

        var sampleIndicator = await _sampleIndicatorRepository.FindAsync(indicator.TestRequestSampleIndicatorId);
        if (sampleIndicator != null)
        {
            var sample = await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId);
            var masterIndicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);
            sampleName = sample?.SampleName;
            indicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, masterIndicator?.Name);
        }
        if (indicator.MethodId.HasValue)
        {
            var method = await Snapshot.FindIncludingDeletedAsync<TestMethod>(indicator.MethodId.Value);
            methodName = MasterDataSnapshotService.Pick(indicator.MethodName, method?.Name);
        }

        // Get QualityManagementTask ID for navigation
        var qualityTask = (await _qualityTaskRepository.GetListAsync(
            t => t.TestRequestId == task.TestRequestId && t.TaskType == QualityTaskType.ResultApproval))
            .FirstOrDefault();
        var qualityTaskId = qualityTask?.Id ?? Guid.Empty;

        // Notify all quality managers
        foreach (var qualityManagerId in qualityManagers)
        {
            await _notificationCreator.NotifyResultSubmittedToQualityManagerAsync(
                qualityManagerId,
                testRequest.ContractNumber ?? task.ContractNumber ?? "",
                qualityTaskId,
                senderName,
                1, // Single indicator
                sampleName,
                indicatorName,
                methodName
            );
        }
    }

    /// <summary>
    /// Gửi thông báo cho TẤT CẢ QLCL khi duyệt nhiều chỉ tiêu (bulk approve)
    /// </summary>
    private async Task NotifyAllQualityManagersOnBulkApproveAsync(LaboratoryTask task, List<LaboratoryTaskIndicator> indicators)
    {
        var qualityManagers = await GetQualityManagerIdsAsync(task);
        if (!qualityManagers.Any())
        {
            return;
        }

        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        var senderName = CurrentUser.Name ?? CurrentUser.UserName ?? "Quản lý kỹ thuật";
        var indicatorCount = indicators.Count;

        string? sampleName = null;
        string? indicatorName = null;
        string? methodName = null;

        // For single indicator, get details
        if (indicatorCount == 1)
        {
            var indicator = indicators.First();
            var sampleIndicator = await _sampleIndicatorRepository.FindAsync(indicator.TestRequestSampleIndicatorId);
            if (sampleIndicator != null)
            {
                var sample = await _sampleRepository.FindAsync(sampleIndicator.TestRequestSampleId);
                var masterIndicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);
                sampleName = sample?.SampleName;
                indicatorName = MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, masterIndicator?.Name);
            }
            if (indicator.MethodId.HasValue)
            {
                var method = await Snapshot.FindIncludingDeletedAsync<TestMethod>(indicator.MethodId.Value);
                methodName = MasterDataSnapshotService.Pick(indicator.MethodName, method?.Name);
            }
        }

        // Get QualityManagementTask ID for navigation
        var qualityTask = (await _qualityTaskRepository.GetListAsync(
            t => t.TestRequestId == task.TestRequestId && t.TaskType == QualityTaskType.ResultApproval))
            .FirstOrDefault();
        var qualityTaskId = qualityTask?.Id ?? Guid.Empty;

        // Notify all quality managers
        foreach (var qualityManagerId in qualityManagers)
        {
            await _notificationCreator.NotifyResultSubmittedToQualityManagerAsync(
                qualityManagerId,
                testRequest.ContractNumber ?? task.ContractNumber ?? "",
                qualityTaskId,
                senderName,
                indicatorCount,
                sampleName,
                indicatorName,
                methodName
            );
        }
    }

    /// <summary>
    /// Lấy danh sách ID của tất cả QLCL (role QualityManager và IsActive)
    /// </summary>
    private async Task<List<Guid>> GetQualityManagerIdsAsync(LaboratoryTask task)
    {
        // TODO: Nếu cần lọc theo phòng ban trong tương lai, uncomment đoạn code bên dưới
        // Guid? qlktDepartmentId = null;
        // if (task.TechnicalManagerId.HasValue)
        // {
        //     var qlktUser = await _userRepository.GetAsync(task.TechnicalManagerId.Value);
        //     qlktDepartmentId = qlktUser.GetProperty<Guid?>("DepartmentId");
        // }

        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        var profiles = await BranchProfiles.GetManyAsync(users, task.BranchId);
        var qualityManagerIds = new List<Guid>();

        foreach (var user in users)
        {
            // Chỉ QLCL làm việc tại chi nhánh của task
            var profile = profiles[user.Id];
            if (!profile.IsMember || !profile.RoleNames.Any(r => QualityManagerRoleNames.Contains(r)))
            {
                continue;
            }

            // TODO: Nếu cần lọc theo phòng ban trong tương lai, uncomment đoạn code bên dưới
            // if (qlktDepartmentId.HasValue)
            // {
            //     var userDepartmentId = user.GetProperty<Guid?>("DepartmentId");
            //     if (userDepartmentId != qlktDepartmentId)
            //     {
            //         continue;
            //     }
            // }

            qualityManagerIds.Add(user.Id);
        }

        return qualityManagerIds;
    }

    [Authorize]
    public async Task<ListResultDto<UserLookupDto>> GetQualityManagersAsync(Guid taskId)
    {
        // Get task to find QLKT's department
        var task = await _laboratoryTaskRepository.GetAsync(taskId);
        var qlktDepartmentIds = await GetTechnicalManagerDepartmentIdsAsync(task);

        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        var profiles = await BranchProfiles.GetManyAsync(users, task.BranchId);
        var qualityManagers = new List<UserLookupDto>();

        foreach (var user in users)
        {
            var profile = profiles[user.Id];

            // Check if user has QualityManager role tại chi nhánh của task
            if (!profile.IsMember || !profile.RoleNames.Any(r => QualityManagerRoleNames.Contains(r)))
            {
                continue;
            }

            // Filter by same department as one of the QLKTs (if they have department)
            if (qlktDepartmentIds.Count > 0)
            {
                var userDepartmentId = profile.DepartmentId;
                if (!userDepartmentId.HasValue || !qlktDepartmentIds.Contains(userDepartmentId.Value))
                {
                    continue;
                }
            }

            qualityManagers.Add(new UserLookupDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Name = user.Name,
                Surname = user.Surname,
                DisplayName = !string.IsNullOrWhiteSpace(user.Name)
                    ? $"{user.Surname} {user.Name}".Trim()
                    : user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                IsActive = user.IsActive
            });
        }

        return new ListResultDto<UserLookupDto>(qualityManagers.OrderBy(u => u.DisplayName).ToList());
    }

    #endregion

    #region Work Reminder

    /// <summary>
    /// Lấy danh sách công việc cần làm cho Lab Technical Manager (popup reminder)
    /// Task name priority: "Cần duyệt kết quả" > "Cần phân công công việc" > "Sắp tới ngày trả kết quả"
    /// </summary>
    public async Task<List<LabTechManagerPendingTaskDto>> GetLabTechManagerPendingTasksAsync()
    {
        var currentUserId = CurrentUser.Id;
        if (!currentUserId.HasValue)
        {
            return new List<LabTechManagerPendingTaskDto>();
        }

        var today = DateTime.Today;
        var queryable = await _laboratoryTaskRepository.GetQueryableAsync();

        // Get tasks where current user is TechnicalManager
        var tasks = queryable
            .Where(x => x.TechnicalManagerIds.Contains(currentUserId.Value))
            .Where(x =>
                // Condition 1: Cần phân công (NotAssigned)
                x.Status == LaboratoryTaskStatus.UnderEvaluation ||
                // Condition 2: Cần duyệt (PendingApproval)
                x.Status == LaboratoryTaskStatus.WaitingApproval ||
                // Condition 3: Sắp tới ngày trả kết quả (trong 5 ngày) và chưa hoàn thành
                (x.RequestCompletionDate != null &&
                 x.Status != LaboratoryTaskStatus.Approved &&
                 x.Status != LaboratoryTaskStatus.SentToQuality))
            .ToList();

        var result = new List<LabTechManagerPendingTaskDto>();

        foreach (var task in tasks)
        {
            // Calculate days until deadline
            int? daysUntilDeadline = null;
            if (task.RequestCompletionDate.HasValue)
            {
                daysUntilDeadline = (int)(task.RequestCompletionDate.Value.Date - today).TotalDays;
            }

            // Determine task name based on priority
            // Priority: "Cần duyệt kết quả" > "Cần phân công công việc" > "Sắp tới ngày trả kết quả"
            string taskName;

            if (task.Status == LaboratoryTaskStatus.WaitingApproval)
            {
                taskName = "Cần duyệt kết quả";
            }
            else if (task.Status == LaboratoryTaskStatus.UnderEvaluation)
            {
                taskName = "Cần phân công công việc";
            }
            else if (daysUntilDeadline.HasValue && daysUntilDeadline.Value <= 5 &&
                     task.Status != LaboratoryTaskStatus.Approved &&
                     task.Status != LaboratoryTaskStatus.SentToQuality)
            {
                taskName = "Sắp tới ngày trả kết quả thử nghiệm";
            }
            else
            {
                continue;
            }

            var testRequest = await _testRequestRepository.FindAsync(task.TestRequestId);

            result.Add(new LabTechManagerPendingTaskDto
            {
                Id = task.Id,
                ContractNumber = task.ContractNumber ?? "",
                TaskName = taskName,
                TransferDate = testRequest?.UnderReviewDate,
                RequestCompletionDate = task.RequestCompletionDate,
                Status = task.Status,
                DaysUntilDeadline = daysUntilDeadline,
                CreationTime = task.CreationTime,
            });
        }

        // --- Indicators needing method setup (only have "-" placeholder method) ---
        await AppendIndicatorsNeedingMethodSetupAsync(currentUserId.Value, result);

        return result
            .OrderByDescending(x => x.CreationTime)
            .ToList();
    }

    private async Task AppendIndicatorsNeedingMethodSetupAsync(
        Guid currentUserId, List<LabTechManagerPendingTaskDto> result)
    {
        var managedLabIds = (await _laboratoryRepository.GetQueryableAsync())
            .Where(l => l.TechnicalManagerIds.Contains(currentUserId))
            .Select(l => l.Id)
            .ToList();

        if (managedLabIds.Count == 0) return;


        var indicators = (await _indicatorRepository.GetQueryableAsync())
            .Where(i => i.NeedsMethodSetup
                        && i.IsActive
                        && i.ParentIndicatorId == null
                        && managedLabIds.Contains(i.LaboratoryId))
            .Select(i => new { i.Id, i.Code, i.Name, i.CreationTime })
            .ToList();

        foreach (var ind in indicators)
        {
            result.Add(new LabTechManagerPendingTaskDto
            {
                Id = ind.Id,
                ContractNumber = ind.Code,
                TaskName = $"Cần cập nhật phương pháp: {ind.Name}",
                TaskType = "IndicatorMethodSetup",
                CreationTime = ind.CreationTime,
            });
        }
    }

    /// <summary>
    /// Lấy danh sách công việc cần làm cho Lab Technician (KTV) (popup reminder)
    /// Task name priority: "Có kết quả cần thực hiện lại" > "Có kết quả chỉ tiêu cần gửi" > "Có chỉ tiêu cần thực hiện"
    /// </summary>
    public async Task<List<LabTechnicianPendingTaskDto>> GetLabTechnicianPendingTasksAsync()
    {
        var currentUserId = CurrentUser.Id;
        if (!currentUserId.HasValue)
        {
            return new List<LabTechnicianPendingTaskDto>();
        }

        // Get all indicators assigned to current user with actionable status
        var indicatorQueryable = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
        var taskQueryable = await _laboratoryTaskRepository.GetQueryableAsync();

        var userId = currentUserId.Value;
        var actionableStatuses = new List<IndicatorApprovalStatus>
        {
            IndicatorApprovalStatus.Pending,
            IndicatorApprovalStatus.AcceptedForTesting,
            IndicatorApprovalStatus.Entered,
            IndicatorApprovalStatus.Rejected
        };
        var assigneeQueryable = await TrialAssigneeRepository.GetQueryableAsync();
        var trialQueryable = await TrialRepository.GetQueryableAsync();

        // Dữ liệu cũ: chỉ tiêu gán KTV trực tiếp, chưa có phân công mẫu thử
        var legacyIndicators = await AsyncExecuter.ToListAsync(indicatorQueryable
            .Where(x => x.TechnicianId == userId &&
                        actionableStatuses.Contains(x.ApprovalStatus) &&
                        !assigneeQueryable.Any(a => a.LaboratoryTaskIndicatorId == x.Id)));

        // Mẫu thử được phân công cho user (chỉ xét mẫu thử của chính user)
        var myTrials = await AsyncExecuter.ToListAsync(
            from a in assigneeQueryable
            join t in trialQueryable on a.TrialId equals t.Id
            join ti in indicatorQueryable on a.LaboratoryTaskIndicatorId equals ti.Id
            where a.UserId == userId && actionableStatuses.Contains(ti.ApprovalStatus)
            select new
            {
                IndicatorId = ti.Id,
                ti.LaboratoryTaskId,
                t.Status,
                t.IsRejectedByQuality,
                t.Result,
                t.TestDate
            });

        // Mỗi chỉ tiêu quy về 1 loại việc: 0 = làm lại, 1 = cần gửi, 2 = cần làm
        var items = legacyIndicators
            .Select(x => (x.LaboratoryTaskId, Kind: x.ApprovalStatus == IndicatorApprovalStatus.Rejected ? 0
                : x.ApprovalStatus == IndicatorApprovalStatus.Entered ? 1 : 2))
            .ToList();

        foreach (var g in myTrials.GroupBy(x => new { x.IndicatorId, x.LaboratoryTaskId }))
        {
            int? kind = null;
            if (g.Any(t => t.Status == SampleTrialStatus.Rejected && !t.IsRejectedByQuality))
                kind = 0;
            else if (g.Any(t => t.Status == SampleTrialStatus.Pending && !string.IsNullOrWhiteSpace(t.Result)))
                kind = 1;
            else if (g.Any(t => t.Status == SampleTrialStatus.Pending))
                kind = 2;

            if (kind.HasValue)
                items.Add((g.Key.LaboratoryTaskId, kind.Value));
        }

        if (!items.Any())
        {
            return new List<LabTechnicianPendingTaskDto>();
        }

        // Group by LaboratoryTaskId
        var groupedByTask = items
            .GroupBy(x => x.LaboratoryTaskId)
            .ToList();

        // Get task details
        var taskIds = groupedByTask.Select(g => g.Key).ToList();
        var tasks = taskQueryable
            .Where(x => taskIds.Contains(x.Id))
            .ToList()
            .ToDictionary(x => x.Id);

        var result = new List<LabTechnicianPendingTaskDto>();

        foreach (var group in groupedByTask)
        {
            if (!tasks.TryGetValue(group.Key, out var task))
            {
                continue;
            }

            var pendingCount = group.Count(x => x.Kind == 2);
            var enteredCount = group.Count(x => x.Kind == 1);
            var rejectedCount = group.Count(x => x.Kind == 0);

            // Determine task name based on priority
            // Priority: "Có kết quả cần thực hiện lại" > "Có kết quả chỉ tiêu cần gửi" > "Có chỉ tiêu cần thực hiện"
            string taskName;

            if (rejectedCount > 0)
            {
                taskName = "Có kết quả cần thực hiện lại";
            }
            else if (enteredCount > 0)
            {
                taskName = "Có kết quả chỉ tiêu cần gửi";
            }
            else
            {
                taskName = "Có chỉ tiêu cần thực hiện";
            }

            var techTestRequest = await _testRequestRepository.FindAsync(task.TestRequestId);

            result.Add(new LabTechnicianPendingTaskDto
            {
                Id = task.Id,
                ContractNumber = task.ContractNumber ?? "",
                TaskName = taskName,
                TransferDate = techTestRequest?.UnderReviewDate,
                RequestCompletionDate = task.RequestCompletionDate,
                PendingCount = pendingCount,
                EnteredCount = enteredCount,
                RejectedCount = rejectedCount
            });
        }

        // Sort: Rejected first, then Entered, then Pending, then by RequestCompletionDate
        return result
            .OrderBy(x => x.RejectedCount > 0 ? 0 : (x.EnteredCount > 0 ? 1 : 2))
            .ThenBy(x => x.RequestCompletionDate ?? DateTime.MaxValue)
            .ToList();
    }

    #endregion

    #region Sample Assignment Log (Sổ nhận mẫu giao việc)

    /// <summary>
    /// Lấy thống kê số lượng công việc theo trạng thái (không filter, chỉ filter theo quyền truy cập)
    /// </summary>
    [Authorize]
    public async Task<TaskStatusStatisticsDto> GetTaskStatusStatisticsAsync()
    {
        var queryable = await _laboratoryTaskRepository.GetQueryableAsync();

        // Filter by current user's access (same logic as GetFilteredListAsync)
        var currentUserId = CurrentUser.Id;
        if (currentUserId.HasValue && !CurrentUser.IsInRole(AppConstants.RoleAdmin))
        {
            var supporterTaskIds = (await _supporterRepository.GetListAsync(s => s.UserId == currentUserId.Value))
                .Select(s => s.LaboratoryTaskId)
                .ToHashSet();

            var managedLaboratoryIds = (await _laboratoryRepository.GetListAsync(
                lab => lab.TechnicalManagerIds.Contains(currentUserId.Value)))
                .Select(lab => lab.Id)
                .ToHashSet();

            var departmentSupporterLabIds = (await _departmentSupporterRepository.GetListAsync(
                ds => ds.UserId == currentUserId.Value && ds.ExpirationDate > DateTime.UtcNow))
                .Select(ds => ds.LaboratoryId)
                .ToHashSet();

            queryable = queryable.Where(x =>
                managedLaboratoryIds.Contains(x.LaboratoryId) ||
                x.TechnicalManagerIds.Contains(currentUserId.Value) ||
                (supporterTaskIds.Contains(x.Id) && x.Status != LaboratoryTaskStatus.SentToQuality) ||
                departmentSupporterLabIds.Contains(x.LaboratoryId));
        }

        var tasks = queryable.ToList();

        return new TaskStatusStatisticsDto
        {
            Total = tasks.Count,
            UnderEvaluation = tasks.Count(t => t.Status == LaboratoryTaskStatus.UnderEvaluation),
            WaitingCustomerResponse = tasks.Count(t => t.Status == LaboratoryTaskStatus.WaitingCustomerResponse),
            PartialAccepted = tasks.Count(t => t.Status == LaboratoryTaskStatus.PartialAccepted),
            FullyAccepted = tasks.Count(t => t.Status == LaboratoryTaskStatus.FullyAccepted),
            Assigned = tasks.Count(t => t.Status == LaboratoryTaskStatus.Assigned),
            InProgress = tasks.Count(t => t.Status == LaboratoryTaskStatus.InProgress),
            WaitingApproval = tasks.Count(t => t.Status == LaboratoryTaskStatus.WaitingApproval),
            Approved = tasks.Count(t => t.Status == LaboratoryTaskStatus.Approved),
            SentToQuality = tasks.Count(t => t.Status == LaboratoryTaskStatus.SentToQuality),
        };
    }

    /// <summary>
    /// Lấy danh sách Sổ nhận mẫu giao việc cho QLKT - hiển thị tất cả chỉ tiêu của Lab mà user quản lý,
    /// kể cả chỉ tiêu chưa gửi PTN (giống Sổ của trang Quản lý báo cáo kết quả, nhưng chỉ trong Lab của user).
    /// </summary>
    [Authorize]
    public async Task<PagedResultDto<SampleAssignmentLogDto>> GetSampleAssignmentLogAsync(GetSampleAssignmentLogInput input)
    {
        // Get queryables
        var labIndicatorQuery = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
        var labTaskQuery = await _laboratoryTaskRepository.GetQueryableAsync();
        var sampleIndicatorQuery = await _sampleIndicatorRepository.GetQueryableAsync();
        var sampleQuery = await _sampleRepository.GetQueryableAsync();
        var testRequestQuery = await _testRequestRepository.GetQueryableAsync();
        var masterIndicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var testMethodQuery = await _testMethodRepository.GetQueryableAsync();
        var qualityIndicatorQuery = await _qualityIndicatorRepository.GetQueryableAsync();

        // Đi từ chỉ tiêu trên phiếu YC, LEFT JOIN chỉ tiêu PTN → có cả chỉ tiêu chưa gửi PTN
        var query = from si in sampleIndicatorQuery
                    join s in sampleQuery on si.TestRequestSampleId equals s.Id
                    join tr in testRequestQuery on s.TestRequestId equals tr.Id
                    // Left join: chỉ tiêu master bị xóa mềm vẫn giữ dòng, tên lấy từ snapshot
                    join mi in masterIndicatorQuery on si.IndicatorId equals mi.Id into miJoin
                    from mi in miJoin.DefaultIfEmpty()
                    // Chỉ tiêu cha (nếu là chỉ tiêu phụ) — tên dự phòng khi dòng cha không có trong danh sách
                    join pmi in masterIndicatorQuery on mi.ParentIndicatorId equals (Guid?)pmi.Id into pmiJoin
                    from pmi in pmiJoin.DefaultIfEmpty()
                    // Chỉ tiêu PTN (chưa gửi PTN thì null)
                    join li in labIndicatorQuery on si.Id equals li.TestRequestSampleIndicatorId into liJoin
                    from li in liJoin.DefaultIfEmpty()
                    join lt in labTaskQuery on li.LaboratoryTaskId equals lt.Id into ltJoin
                    from lt in ltJoin.DefaultIfEmpty()
                    // Phương pháp: theo PTN nếu đã gửi, ngược lại theo phiếu YC
                    join tm in testMethodQuery on (li != null ? li.MethodId : si.TestMethodId) equals tm.Id into tmJoin
                    from tm in tmJoin.DefaultIfEmpty()
                    join qi in qualityIndicatorQuery on li.Id equals qi.LaboratoryTaskIndicatorId into qiJoin
                    from qi in qiJoin.DefaultIfEmpty()
                    select new
                    {
                        // TestRequest info
                        TestRequestId = tr.Id,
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
                        IndicatorId = li != null ? li.Id : si.Id,
                        // Snapshot trước, thiếu mới lấy master
                        IndicatorName = si.IndicatorName ?? (mi != null ? mi.Name : null),
                        IndicatorFormattedName = si.IndicatorFormattedName ?? (mi != null ? mi.FormattedName : null),
                        MasterIndicatorId = si.IndicatorId,
                        ParentIndicatorId = mi != null ? mi.ParentIndicatorId : null,
                        ParentIndicatorName = pmi != null ? pmi.Name : null,
                        ParentIndicatorFormattedName = pmi != null ? pmi.FormattedName : null,
                        MethodId = li != null ? li.MethodId : si.TestMethodId,
                        MethodName = li != null
                            ? li.MethodName ?? (tm != null ? tm.Name : null)
                            : (si.TestMethodName != null && si.TestMethodName != "" ? si.TestMethodName : (tm != null ? tm.Name : null)),
                        MethodFormattedName = li != null
                            ? li.MethodFormattedName ?? (tm != null ? tm.FormattedName : null)
                            : (si.TestMethodFormattedName != null && si.TestMethodFormattedName != "" ? si.TestMethodFormattedName : (tm != null ? tm.FormattedName : null)),
                        Unit = li != null ? li.Unit : null,
                        // Ngày nhận mẫu = ngày in phiếu thử nghiệm (BM05)
                        TransferDate = tr.FormPrintedDate,
                        TestDate = li != null ? li.TestDate : null,
                        Result = li != null ? li.Result : null,

                        // Assignment info
                        TechnicalManagerIds = lt != null ? lt.TechnicalManagerIds : null,
                        AssignedById = li != null ? li.AssignedById : null,
                        TechnicianId = li != null ? li.TechnicianId : null,
                        EntryDate = li != null ? li.EntryDate : null,
                        QlktApprovalDate = li != null ? li.ApprovalDate : null,

                        // Status
                        IndicatorApprovalStatus = li != null ? (IndicatorApprovalStatus?)li.ApprovalStatus : null,
                        QualityApprovalStatus = qi != null ? (QualityIndicatorApprovalStatus?)qi.ApprovalStatus : null,

                        // Phòng lab: đã gửi PTN thì theo công việc phòng, chưa gửi thì theo phòng chọn trên phiếu YC
                        LaboratoryId = lt != null ? (Guid?)lt.LaboratoryId : si.LaboratoryId
                    };

        // Phân quyền: Lab user quản lý / hỗ trợ phòng ban (theo phòng lab ở trên), hoặc công việc user được thêm hỗ trợ
        var accessScope = await GetSampleLogAccessScopeAsync();
        if (accessScope != null)
        {
            var labIds = accessScope.LaboratoryIds;
            var supporterTaskIds = accessScope.SupporterTaskIds;
            query = query.Where(x =>
                (x.LaboratoryId.HasValue && labIds.Contains(x.LaboratoryId.Value)) ||
                (x.LaboratoryTaskId.HasValue && supporterTaskIds.Contains(x.LaboratoryTaskId.Value)));
        }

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

        if (input.LaboratoryIds is { Count: > 0 })
        {
            var laboratoryIds = input.LaboratoryIds.ToList();
            query = query.Where(x => x.LaboratoryId.HasValue && laboratoryIds.Contains(x.LaboratoryId.Value));
        }

        // Filter by IndicatorIds (multi-select) — chọn chỉ tiêu cha thì hiện kèm chỉ tiêu phụ
        if (input.IndicatorIds != null && input.IndicatorIds.Count > 0)
        {
            var indicatorIds = input.IndicatorIds.ToList();
            query = query.Where(x =>
                indicatorIds.Contains(x.MasterIndicatorId) ||
                (x.ParentIndicatorId.HasValue && indicatorIds.Contains(x.ParentIndicatorId.Value)));
        }

        // Phương pháp: theo PTN nếu đã gửi, ngược lại theo phiếu YC
        if (input.MethodIds is { Count: > 0 })
        {
            var methodIds = input.MethodIds.ToList();
            query = query.Where(x => x.MethodId.HasValue && methodIds.Contains(x.MethodId.Value));
        }

        // Filter by TechnicianIds (multi-select)
        if (input.TechnicianIds != null && input.TechnicianIds.Count > 0)
        {
            // TNV = người được gán chỉ tiêu (dữ liệu cũ) hoặc được phân công ít nhất 1 mẫu thử
            var technicianIds = input.TechnicianIds.ToList();
            var trialAssigneeQuery = await TrialAssigneeLookup.GetQueryableAsync();
            query = query.Where(x =>
                (x.TechnicianId.HasValue && technicianIds.Contains(x.TechnicianId.Value)) ||
                trialAssigneeQuery.Any(a => a.LaboratoryTaskIndicatorId == x.LaboratoryTaskIndicatorId && technicianIds.Contains(a.UserId)));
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

        // Filter by QLKTDisplayStatus if specified (computed in-memory)
        if (input.QlktDisplayStatuses != null && input.QlktDisplayStatuses.Count > 0)
        {
            var statusSet = new HashSet<int>(input.QlktDisplayStatuses);
            allItems = allItems.Where(x =>
            {
                var status = MapSampleLogQLKTDisplayStatus(
                    x.IndicatorApprovalStatus,
                    x.MethodId,
                    x.TechnicianId,
                    x.TestDate,
                    x.Result,
                    x.QualityApprovalStatus,
                    x.TestRequestStatus);
                return statusSet.Contains((int)status);
            }).ToList();
        }

        // Count unique contracts AFTER filtering
        var totalContractCount = allItems.Select(x => x.ContractNumber).Distinct().Count();

        var items = GetItemsByContractPagination(allItems, input.SkipCount, input.MaxResultCount);

        // TNV theo phân công mẫu thử (chỉ chỉ tiêu đã gửi PTN)
        var trialAssigneeIds = await TrialAssigneeLookup.GetAssigneeIdsAsync(
            items.Where(x => x.LaboratoryTaskIndicatorId.HasValue).Select(x => x.LaboratoryTaskIndicatorId!.Value));

        // Resolve user names
        var userIds = items
            .SelectMany(x => (x.TechnicalManagerIds ?? new List<Guid>()).Select(id => (Guid?)id).Append(x.TechnicianId).Append(x.AssignedById))
            .Concat(trialAssigneeIds.Values.SelectMany(ids => ids).Select(id => (Guid?)id))
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var userNameMap = new Dictionary<Guid, string>();
        foreach (var userId in userIds)
        {
            var userName = await _userNameProvider.GetUserNameAsync(userId);
            if (userName != null) userNameMap[userId] = userName;
        }

        // Map to DTOs
        var dtos = items.Select(x => new SampleAssignmentLogDto
        {
            TestRequestId = x.TestRequestId,
            QualityTaskId = Guid.Empty,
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
            IndicatorId = x.IndicatorId,
            IndicatorName = x.IndicatorName,
            IndicatorFormattedName = x.IndicatorFormattedName,
            MasterIndicatorId = x.MasterIndicatorId,
            MethodId = x.MethodId,
            ParentIndicatorId = x.ParentIndicatorId,
            ParentIndicatorName = x.ParentIndicatorName,
            ParentIndicatorFormattedName = x.ParentIndicatorFormattedName,
            MethodName = x.MethodName,
            MethodFormattedName = x.MethodFormattedName,
            Unit = x.Unit,
            TransferDate = x.TransferDate,
            TestDate = x.TestDate,
            Result = x.Result,
            TechnicalManagerName = userNameMap.TechnicalManagerNameOf(x.AssignedById, x.TechnicalManagerIds),
            TechnicianName = x.LaboratoryTaskIndicatorId.HasValue
                ? SampleTrialAssigneeLookup.ResolveTechnicianNames(
                    x.LaboratoryTaskIndicatorId.Value, x.TechnicianId, trialAssigneeIds, userNameMap)
                : null,
            EntryDate = x.EntryDate,
            QlktApprovalDate = x.QlktApprovalDate,
            IndicatorApprovalStatus = x.IndicatorApprovalStatus,
            TestingStatus = x.IndicatorApprovalStatus.HasValue
                ? MapSampleAssignmentTestingStatus(x.IndicatorApprovalStatus.Value, x.TestDate, x.Result)
                : null,
            QLKTDisplayStatus = MapSampleLogQLKTDisplayStatus(
                x.IndicatorApprovalStatus,
                x.MethodId,
                x.TechnicianId,
                x.TestDate,
                x.Result,
                x.QualityApprovalStatus,
                x.TestRequestStatus),
            QualityApprovalStatus = x.QualityApprovalStatus,
            IsReportPublished = false
        }).ToList();

        return new PagedResultDto<SampleAssignmentLogDto>(totalContractCount, SampleLogSubIndicatorGrouping.Apply(dtos));
    }

    /// <summary>
    /// Thống kê Sổ nhận mẫu giao việc cho QLKT theo QLKTDisplayStatus (không phụ thuộc filter)
    /// </summary>
    [Authorize]
    public async Task<SampleAssignmentLogStatisticsDto> GetSampleAssignmentLogStatisticsAsync()
    {
        // Get queryables
        var labIndicatorQuery = await _laboratoryTaskIndicatorRepository.GetQueryableAsync();
        var labTaskQuery = await _laboratoryTaskRepository.GetQueryableAsync();
        var sampleIndicatorQuery = await _sampleIndicatorRepository.GetQueryableAsync();
        var sampleQuery = await _sampleRepository.GetQueryableAsync();
        var qualityIndicatorQuery = await _qualityIndicatorRepository.GetQueryableAsync();
        var testRequestQuery = await _testRequestRepository.GetQueryableAsync();

        // Cùng nguồn dữ liệu với GetSampleAssignmentLogAsync: có cả chỉ tiêu chưa gửi PTN
        var query = from si in sampleIndicatorQuery
                    join s in sampleQuery on si.TestRequestSampleId equals s.Id
                    join tr in testRequestQuery on s.TestRequestId equals tr.Id
                    join li in labIndicatorQuery on si.Id equals li.TestRequestSampleIndicatorId into liJoin
                    from li in liJoin.DefaultIfEmpty()
                    join lt in labTaskQuery on li.LaboratoryTaskId equals lt.Id into ltJoin
                    from lt in ltJoin.DefaultIfEmpty()
                    join qi in qualityIndicatorQuery on li.Id equals qi.LaboratoryTaskIndicatorId into qiJoin
                    from qi in qiJoin.DefaultIfEmpty()
                    select new
                    {
                        LaboratoryTaskId = lt != null ? (Guid?)lt.Id : null,
                        LaboratoryId = lt != null ? (Guid?)lt.LaboratoryId : si.LaboratoryId,
                        IndicatorApprovalStatus = li != null ? (IndicatorApprovalStatus?)li.ApprovalStatus : null,
                        MethodId = li != null ? li.MethodId : si.TestMethodId,
                        TechnicianId = li != null ? li.TechnicianId : null,
                        TestDate = li != null ? li.TestDate : null,
                        Result = li != null ? li.Result : null,
                        QualityApprovalStatus = qi != null ? (QualityIndicatorApprovalStatus?)qi.ApprovalStatus : null,
                        TestRequestStatus = tr.Status,
                    };

        // Cùng phân quyền với GetSampleAssignmentLogAsync (QLKT)
        var accessScope = await GetSampleLogAccessScopeAsync();
        if (accessScope != null)
        {
            var labIds = accessScope.LaboratoryIds;
            var supporterTaskIds = accessScope.SupporterTaskIds;
            query = query.Where(x =>
                (x.LaboratoryId.HasValue && labIds.Contains(x.LaboratoryId.Value)) ||
                (x.LaboratoryTaskId.HasValue && supporterTaskIds.Contains(x.LaboratoryTaskId.Value)));
        }

        // Materialize and compute display status
        var allItems = query.ToList();
        var statusCounts = allItems
            .Select(x => MapSampleLogQLKTDisplayStatus(
                x.IndicatorApprovalStatus, x.MethodId, x.TechnicianId,
                x.TestDate, x.Result, x.QualityApprovalStatus, x.TestRequestStatus))
            .ToList();

        return new SampleAssignmentLogStatisticsDto
        {
            Total = statusCounts.Count,
            UnderReview = statusCounts.Count(s => s == QLKTDisplayStatus.UnderReview),
            ToDo = statusCounts.Count(s => s == QLKTDisplayStatus.ToDo),
            Testing = statusCounts.Count(s => s == QLKTDisplayStatus.Testing),
            WaitingApproval = statusCounts.Count(s => s == QLKTDisplayStatus.WaitingQLKTApproval),
            ResultRejected = statusCounts.Count(s => s == QLKTDisplayStatus.ResultRejected),
            Completed = statusCounts.Count(s => s == QLKTDisplayStatus.Completed),
        };
    }

    /// <summary>
    /// Phòng lab cho bộ lọc Sổ nhận mẫu giao việc (QLKT): chỉ các Lab user được xem trong Sổ; Admin thấy mọi Lab đang hoạt động.
    /// </summary>
    [Authorize]
    public async Task<ListResultDto<LaboratoryLookupDto>> GetSampleAssignmentLogLaboratoriesAsync()
    {
        var accessScope = await GetSampleLogAccessScopeAsync();
        List<Laboratory> labs;
        if (accessScope == null)
        {
            labs = await _laboratoryRepository.GetListAsync(l => l.IsActive);
        }
        else
        {
            var labIds = accessScope.LaboratoryIds.ToHashSet();
            if (accessScope.SupporterTaskIds.Count > 0)
            {
                var supporterTaskIds = accessScope.SupporterTaskIds;
                labIds.UnionWith((await _laboratoryTaskRepository.GetListAsync(t => supporterTaskIds.Contains(t.Id)))
                    .Select(t => t.LaboratoryId));
            }
            labs = await _laboratoryRepository.GetListAsync(l => l.IsActive && labIds.Contains(l.Id));
        }

        var departmentIds = labs.Select(l => l.DepartmentId).Distinct().ToList();
        var departmentNames = (await _departmentRepository.GetListAsync(d => departmentIds.Contains(d.Id)))
            .ToDictionary(d => d.Id, d => d.Name);

        var items = labs
            .Select(l => new LaboratoryLookupDto
            {
                Id = l.Id,
                Code = l.Code,
                Name = departmentNames.TryGetValue(l.DepartmentId, out var name) && !string.IsNullOrWhiteSpace(name)
                    ? name
                    : l.Code,
                SortOrder = l.SortOrder,
            })
            .OrderBy(l => l.SortOrder)
            .ThenBy(l => l.Name)
            .ToList();

        return new ListResultDto<LaboratoryLookupDto>(items);
    }

    /// <summary>Phạm vi dữ liệu Sổ nhận mẫu giao việc (QLKT) của user.</summary>
    private sealed class SampleLogAccessScope
    {
        /// <summary>Lab user là QLKT hoặc được hỗ trợ phòng ban (còn hạn) — xem mọi chỉ tiêu của Lab, kể cả chưa gửi PTN.</summary>
        public HashSet<Guid> LaboratoryIds { get; init; } = new();

        /// <summary>Công việc phòng user được thêm hỗ trợ — chỉ xem chỉ tiêu đã gửi PTN của công việc đó.</summary>
        public HashSet<Guid> SupporterTaskIds { get; init; } = new();
    }

    /// <summary>Phạm vi Sổ nhận mẫu giao việc của user hiện tại; null = không giới hạn (Admin).</summary>
    private async Task<SampleLogAccessScope?> GetSampleLogAccessScopeAsync()
    {
        var currentUserId = CurrentUser.Id;
        if (!currentUserId.HasValue || CurrentUser.IsInRole(AppConstants.RoleAdmin))
        {
            return null;
        }
        var userId = currentUserId.Value;

        var laboratoryIds = (await _laboratoryRepository.GetListAsync(lab => lab.TechnicalManagerIds.Contains(userId)))
            .Select(lab => lab.Id)
            .ToHashSet();
        laboratoryIds.UnionWith((await _departmentSupporterRepository.GetListAsync(
                ds => ds.UserId == userId && ds.ExpirationDate > DateTime.UtcNow))
            .Select(ds => ds.LaboratoryId));

        var supporterTaskIds = (await _supporterRepository.GetListAsync(s => s.UserId == userId))
            .Select(s => s.LaboratoryTaskId)
            .ToHashSet();

        return new SampleLogAccessScope { LaboratoryIds = laboratoryIds, SupporterTaskIds = supporterTaskIds };
    }

    /// <summary>
    /// Trạng thái QLKT của 1 dòng Sổ nhận mẫu giao việc (QLCV). Chỉ tiêu chưa gửi PTN lấy theo trạng thái phiếu YC,
    /// giống Sổ của trang Quản lý báo cáo kết quả: Mới / Chờ thanh toán / Đang xem xét YC / Hủy bỏ.
    /// </summary>
    private static QLKTDisplayStatus MapSampleLogQLKTDisplayStatus(
        IndicatorApprovalStatus? approvalStatus,
        Guid? methodId,
        Guid? technicianId,
        DateTime? testDate,
        string? result,
        QualityIndicatorApprovalStatus? qualityApprovalStatus,
        TestRequestStatus testRequestStatus)
    {
        if (approvalStatus.HasValue)
        {
            return MapQLKTDisplayStatus(
                approvalStatus.Value, methodId, technicianId, testDate, result, qualityApprovalStatus, testRequestStatus);
        }

        return testRequestStatus switch
        {
            TestRequestStatus.Cancelled => QLKTDisplayStatus.RequestCancelled,
            TestRequestStatus.New => QLKTDisplayStatus.New,
            TestRequestStatus.PendingPayment => QLKTDisplayStatus.WaitingForPayment,
            TestRequestStatus.Completed => QLKTDisplayStatus.Completed,
            _ => QLKTDisplayStatus.UnderReview,
        };
    }

    /// <summary>
    /// Helper method to paginate by contract (not by row)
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

    private static TestingStatus? MapSampleAssignmentTestingStatus(
        IndicatorApprovalStatus approvalStatus,
        DateTime? testDate,
        string? result)
    {
        // Handle Rejected and CannotTest first - these are terminal states
        if (approvalStatus == IndicatorApprovalStatus.Rejected)
        {
            return TestingStatus.Rejected;
        }

        if (approvalStatus == IndicatorApprovalStatus.CannotTest)
        {
            return TestingStatus.CannotTest;
        }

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

        // Pending or AcceptedForTesting → NotStarted
        // (indicator is waiting to be processed/tested)
        return TestingStatus.NotStarted;
    }

    /// <summary>
    /// Map indicator data to QLKTDisplayStatus for "Sổ nhận việc" tab
    /// Based on KH flow diagram
    /// </summary>
    internal static QLKTDisplayStatus MapQLKTDisplayStatus(
        IndicatorApprovalStatus approvalStatus,
        Guid? methodId,
        Guid? technicianId,
        DateTime? testDate,
        string? result,
        QualityIndicatorApprovalStatus? qualityApprovalStatus,
        TestRequestStatus testRequestStatus = TestRequestStatus.New)
    {
        if (testRequestStatus == TestRequestStatus.Cancelled)
        {
            return QLKTDisplayStatus.RequestCancelled;
        }

        // 1. Handle special statuses first (terminal or special states)
        switch (approvalStatus)
        {
            case IndicatorApprovalStatus.MethodChangeRequested:
                return QLKTDisplayStatus.MethodChangeRequested;

            case IndicatorApprovalStatus.MethodChanged:
                // Theo flow KH: sau khi đổi PP xong → quay lại xem xét YC
                return QLKTDisplayStatus.UnderReview;

            case IndicatorApprovalStatus.TestingRejected:
                return QLKTDisplayStatus.TestingRejected;

            case IndicatorApprovalStatus.SupplementaryRequested:
                return QLKTDisplayStatus.SupplementaryRequested;

            case IndicatorApprovalStatus.CustomerCancelled:
                return QLKTDisplayStatus.CustomerCancelled;

            case IndicatorApprovalStatus.CannotTest:
                return QLKTDisplayStatus.CannotTest;

            case IndicatorApprovalStatus.Rejected:
                return QLKTDisplayStatus.ResultRejected;

            case IndicatorApprovalStatus.Pending:
                // Đang xem xét YC - QLKT chưa đánh giá
                return QLKTDisplayStatus.UnderReview;
        }

        // 2. Handle Approved status - check QLCL approval
        if (approvalStatus == IndicatorApprovalStatus.Approved)
        {
            if (qualityApprovalStatus == QualityIndicatorApprovalStatus.Approved)
            {
                return QLKTDisplayStatus.Completed;
            }
            if (qualityApprovalStatus == QualityIndicatorApprovalStatus.Rejected)
            {
                return QLKTDisplayStatus.QLCLRejected;
            }
            // PendingApproval or null (not yet sent to QLCL)
            return QLKTDisplayStatus.WaitingQLCLApproval;
        }

        // 3. Handle Entered status - Chờ QLKT phê duyệt
        if (approvalStatus == IndicatorApprovalStatus.Entered)
        {
            return QLKTDisplayStatus.WaitingQLKTApproval;
        }

        // 4. Handle AcceptedForTesting - check assignment and testing progress
        if (approvalStatus == IndicatorApprovalStatus.AcceptedForTesting)
        {
            // Chưa có KTV hoặc PP → Chờ giao việc
            if (!technicianId.HasValue || !methodId.HasValue)
            {
                return QLKTDisplayStatus.WaitingForAssignment;
            }

            // Có KTV + PP nhưng chưa có testDate → Cần làm
            if (!testDate.HasValue)
            {
                return QLKTDisplayStatus.ToDo;
            }

            // Có testDate → Đang thử nghiệm
            return QLKTDisplayStatus.Testing;
        }

        // Fallback (should not reach here)
        return QLKTDisplayStatus.UnderReview;
    }

    #endregion
}
