using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Text.Json;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Files;
using LabSpecimenManagement.MasterData.Indicators;
using LabSpecimenManagement.Receipts;
using Microsoft.Extensions.Logging;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.PublishedReports;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.ReportVersions;
using LabSpecimenManagement.ResultForms;
using LabSpecimenManagement.Testing;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;
// Alias vì dự án có LabSpecimenManagement.Common.Exceptions.EntityNotFoundException riêng;
// repository.GetAsync throw loại của ABP nên phải trỏ đúng loại đó
using AbpEntityNotFoundException = Volo.Abp.Domain.Entities.EntityNotFoundException;

namespace LabSpecimenManagement.TestRequests;

[RemoteService(IsEnabled = false)]
public partial class TestRequestAppService :
    CrudAppService<
        TestRequest,
        TestRequestDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateTestRequestDto,
        UpdateTestRequestDto>,
    ITestRequestAppService
{
    // Số HĐ tạm khi mở form lúc mất mạng - khớp với FE useTestRequestFormData: OFFLINE-YYYYMMDD-XXXX
    internal const string OfflineContractNumberPrefix = "OFFLINE-";

    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly IRepository<Indicator, Guid> _indicatorRepository;
    private readonly IRepository<Organization, Guid> _organizationRepository;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;
    private readonly IRepository<TestMethod, Guid> _testMethodRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly IRepository<TestRequestChangeHistory, Guid> _changeHistoryRepository;
    private readonly IRepository<QualityManagementTask, Guid> _qualityTaskRepository;
    private readonly IRepository<QualityManagementIndicator, Guid> _qualityIndicatorRepository;
    private readonly IRepository<TestRequestSampleAttachment, Guid> _attachmentRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly IRepository<SpecimenTypeIndicator, Guid> _specimenTypeIndicatorRepository;
    private readonly IRepository<SampleTestingImage, Guid> _sampleTestingImageRepository;
    private readonly IRepository<IndicatorImage, Guid> _indicatorImageRepository;
    private readonly INotificationAppService _notificationAppService;
    private readonly INotificationCreator _notificationCreator;
    private readonly ICurrentUser _currentUser;
    private readonly ICodeGeneratorService _codeGenerator;
    private readonly IUserNameProvider _userNameProvider;
    private readonly IResultFormAppService _resultFormAppService;
    private readonly IRepository<Receipt, Guid> _receiptRepository;
    private readonly IRepository<MethodChangeHistory, Guid> _methodChangeHistoryRepository;
    private readonly IPublishedReportRepository _publishedReportRepository;
    private readonly IRepository<CostChangeHistory, Guid> _costChangeHistoryRepository;
    private readonly IRepository<TestRequestDeliveryHistory, Guid> _deliveryHistoryRepository;
    private readonly IRepository<IndicatorGroup, Guid> _indicatorGroupRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<StandardIndicator, Guid> _standardIndicatorRepository;
    private readonly IRepository<TestMethodIndicator, Guid> _testMethodIndicatorRepository;
    private readonly IDataFilter _dataFilter;

    public TestRequestAppService(
        IRepository<TestRequest, Guid> repository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        IRepository<Indicator, Guid> indicatorRepository,
        IRepository<Organization, Guid> organizationRepository,
        IRepository<Laboratory, Guid> laboratoryRepository,
        IRepository<Department, Guid> departmentRepository,
        IRepository<TestMethod, Guid> testMethodRepository,
        IIdentityUserRepository userRepository,
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        IRepository<TestRequestChangeHistory, Guid> changeHistoryRepository,
        IRepository<QualityManagementTask, Guid> qualityTaskRepository,
        IRepository<QualityManagementIndicator, Guid> qualityIndicatorRepository,
        IRepository<TestRequestSampleAttachment, Guid> attachmentRepository,
        IRepository<SpecimenType, Guid> specimenTypeRepository,
        IRepository<SpecimenTypeIndicator, Guid> specimenTypeIndicatorRepository,
        IRepository<SampleTestingImage, Guid> sampleTestingImageRepository,
        IRepository<IndicatorImage, Guid> indicatorImageRepository,
        INotificationAppService notificationAppService,
        INotificationCreator notificationCreator,
        ICurrentUser currentUser,
        ICodeGeneratorService codeGenerator,
        IUserNameProvider userNameProvider,
        IResultFormAppService resultFormAppService,
        IRepository<Receipt, Guid> receiptRepository,
        IRepository<MethodChangeHistory, Guid> methodChangeHistoryRepository,
        IPublishedReportRepository publishedReportRepository,
        IRepository<CostChangeHistory, Guid> costChangeHistoryRepository,
        IRepository<TestRequestDeliveryHistory, Guid> deliveryHistoryRepository,
        IRepository<IndicatorGroup, Guid> indicatorGroupRepository,
        IRepository<StandardIndicator, Guid> standardIndicatorRepository,
        IRepository<TestMethodIndicator, Guid> testMethodIndicatorRepository,
        IDataFilter dataFilter)
        : base(repository)
    {
        _sampleRepository = sampleRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _indicatorRepository = indicatorRepository;
        _organizationRepository = organizationRepository;
        _laboratoryRepository = laboratoryRepository;
        _departmentRepository = departmentRepository;
        _testMethodRepository = testMethodRepository;
        _userRepository = userRepository;
        _codeGenerator = codeGenerator;
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _changeHistoryRepository = changeHistoryRepository;
        _qualityTaskRepository = qualityTaskRepository;
        _qualityIndicatorRepository = qualityIndicatorRepository;
        _attachmentRepository = attachmentRepository;
        _specimenTypeRepository = specimenTypeRepository;
        _specimenTypeIndicatorRepository = specimenTypeIndicatorRepository;
        _sampleTestingImageRepository = sampleTestingImageRepository;
        _indicatorImageRepository = indicatorImageRepository;
        _notificationAppService = notificationAppService;
        _notificationCreator = notificationCreator;
        _currentUser = currentUser;
        _codeGenerator = codeGenerator;
        _userNameProvider = userNameProvider;
        _resultFormAppService = resultFormAppService;
        _receiptRepository = receiptRepository;
        _methodChangeHistoryRepository = methodChangeHistoryRepository;
        _publishedReportRepository = publishedReportRepository;
        _costChangeHistoryRepository = costChangeHistoryRepository;
        _deliveryHistoryRepository = deliveryHistoryRepository;
        _indicatorGroupRepository = indicatorGroupRepository;
        _standardIndicatorRepository = standardIndicatorRepository;
        _testMethodIndicatorRepository = testMethodIndicatorRepository;
        _dataFilter = dataFilter;
    }

    /// <summary>Snapshot master data cho chứng từ (lazy, không đổi constructor)</summary>
    private MasterDataSnapshotService Snapshot => LazyServiceProvider.LazyGetRequiredService<MasterDataSnapshotService>();
    private LaboratoryTaskStatusRefresher TaskStatusRefresher => LazyServiceProvider.LazyGetRequiredService<LaboratoryTaskStatusRefresher>();
    private SampleResultPrintGuard PrintGuard => LazyServiceProvider.LazyGetRequiredService<SampleResultPrintGuard>();
    private ReportVersionManager ReportVersions => LazyServiceProvider.LazyGetRequiredService<ReportVersionManager>();
    private QualityTaskStatusUpdater TaskStatusUpdater => LazyServiceProvider.LazyGetRequiredService<QualityTaskStatusUpdater>();

    /// <summary>Admin sửa tên chỉ tiêu trên phiếu (lazy, không đổi constructor)</summary>
    private IndicatorNameEditor IndicatorNames => LazyServiceProvider.LazyGetRequiredService<IndicatorNameEditor>();

    /// <summary>
    /// Điều kiện được ghi tên chỉ tiêu FE gửi lên (indicatorId, name, formattedName) → bool:
    /// - Admin: luôn được.
    /// - User khác: chỉ khi tên trùng tên đã sửa trên báo giá nguồn của phiếu (tạo phiếu từ báo giá).
    /// </summary>
    private async Task<Func<Guid, string?, string?, bool>> GetIndicatorNameGuardAsync(Guid? quotationId)
    {
        if (IndicatorNames.CanEdit)
        {
            return (_, _, _) => true;
        }
        if (!quotationId.HasValue)
        {
            return (_, _, _) => false;
        }

        var quotationSampleRepository = LazyServiceProvider.LazyGetRequiredService<IRepository<Quotations.QuotationSample, Guid>>();
        var quotationIndicatorRepository = LazyServiceProvider.LazyGetRequiredService<IRepository<Quotations.QuotationSampleIndicator, Guid>>();
        var sampleIds = (await quotationSampleRepository.GetQueryableAsync())
            .Where(s => s.QuotationId == quotationId.Value)
            .Select(s => s.Id);
        var quotationNames = await AsyncExecuter.ToListAsync((await quotationIndicatorRepository.GetQueryableAsync())
            .Where(i => sampleIds.Contains(i.QuotationSampleId))
            .Select(i => new { i.IndicatorId, i.IndicatorName, i.IndicatorFormattedName }));
        var allowed = quotationNames
            .Select(x => (x.IndicatorId, Normalized: IndicatorNameEditor.Normalize(x.IndicatorName, x.IndicatorFormattedName)))
            .Where(x => x.Normalized != null)
            .Select(x => (x.IndicatorId, x.Normalized!.Value.FormattedName.Normalize()))
            .ToHashSet();

        return (indicatorId, name, formattedName) =>
        {
            var normalized = IndicatorNameEditor.Normalize(name, formattedName);
            return normalized != null && allowed.Contains((indicatorId, normalized.Value.FormattedName.Normalize()));
        };
    }

    /// <summary>
    /// Cập nhật snapshot cho chỉ tiêu mẫu đã tồn tại: chỉ làm mới phần có FK vừa đổi
    /// (phòng / phương pháp / loại mẫu), giữ nguyên snapshot tên chỉ tiêu.
    /// </summary>
    private async Task SnapshotSampleIndicatorAsync(
        TestRequestSampleIndicator indicator, Guid? oldLaboratoryId, Guid? oldTestMethodId, Guid? oldSpecimenTypeId)
    {
        if (oldLaboratoryId != indicator.LaboratoryId)
        {
            indicator.LaboratoryName = null;
        }
        if (oldTestMethodId != indicator.TestMethodId)
        {
            indicator.TestMethodCode = null;
            indicator.TestMethodName = null;
            indicator.TestMethodFormattedName = null;
            indicator.TestMethodUnit = null;
            indicator.TestMethodFormattedUnit = null;
        }
        if (oldSpecimenTypeId != indicator.SpecimenTypeId)
        {
            indicator.SpecimenTypeName = null;
        }

        // overwrite = false: chỉ điền phần đang trống (vừa xóa ở trên hoặc dữ liệu cũ chưa có snapshot)
        await Snapshot.SnapshotAsync(indicator);
    }

    /// <summary>Cập nhật snapshot loại mẫu cho mẫu đã tồn tại khi đổi loại mẫu</summary>
    private async Task SnapshotSampleAsync(TestRequestSample sample, Guid? oldSpecimenTypeId)
    {
        if (oldSpecimenTypeId != sample.SpecimenTypeId)
        {
            sample.SpecimenTypeName = null;
        }

        await Snapshot.SnapshotAsync(sample);
    }

    public override async Task<TestRequestDto> GetAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);
        var dto = ObjectMapper.Map<TestRequest, TestRequestDto>(entity);

        // Map postal delivery images if exists
        if (!string.IsNullOrEmpty(entity.PostalDeliveryImageFileIds))
        {
            try
            {
                var fileIds = JsonSerializer.Deserialize<List<string>>(entity.PostalDeliveryImageFileIds);
                if (fileIds != null)
                {
                    dto.PostalDeliveryImages = fileIds.Select(id => new PostalDeliveryImageDto
                    {
                        FileId = id,
                        Url = $"/api/v1/files/{id}"
                    }).ToList();
                }
            }
            catch
            {
                // Ignore JSON parse errors
            }
        }

        // Load samples with indicators
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == id);
        dto.Samples = new List<TestRequestSampleDto>();

        decimal calculatedTotalCost = 0;

        // Batch load dữ liệu liên quan cho toàn bộ samples/indicators (thay vì ~7 query mỗi indicator)
        var detailSampleIds = samples.Select(s => s.Id).ToList();
        var allSampleIndicators = await _sampleIndicatorRepository.GetListAsync(i => detailSampleIds.Contains(i.TestRequestSampleId));
        var indicatorsBySample = allSampleIndicators.ToLookup(i => i.TestRequestSampleId);

        var detailIndicatorIds = allSampleIndicators.Select(i => i.IndicatorId).Distinct().ToList();
        // Master tra cứu BAO GỒM bản ghi đã xóa mềm — phiếu cũ không lỗi/mất dòng khi danh mục bị xóa
        var indicatorEntityById = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(detailIndicatorIds);

        var detailGroupIds = indicatorEntityById.Values
            .Where(i => i.IndicatorGroupId.HasValue && i.IndicatorGroupId != Guid.Empty)
            .Select(i => i.IndicatorGroupId!.Value).Distinct().ToList();
        var groupById = await Snapshot.GetDictionaryIncludingDeletedAsync<IndicatorGroup>(detailGroupIds);

        var labNameById = await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(allSampleIndicators.Select(i => i.LaboratoryId));

        var methodById = await Snapshot.GetDictionaryIncludingDeletedAsync<TestMethod>(allSampleIndicators.Select(i => i.TestMethodId));

        var detailSpecimenTypeIds = samples.Where(s => s.SpecimenTypeId.HasValue).Select(s => s.SpecimenTypeId!.Value)
            .Concat(allSampleIndicators.Where(i => i.SpecimenTypeId.HasValue).Select(i => i.SpecimenTypeId!.Value))
            .Distinct().ToList();
        var specimenTypeById = await Snapshot.GetDictionaryIncludingDeletedAsync<SpecimenType>(detailSpecimenTypeIds);

        var sampleIndicatorIdList = allSampleIndicators.Select(i => i.Id).ToList();
        var allLabTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            lti => sampleIndicatorIdList.Contains(lti.TestRequestSampleIndicatorId));
        var labTaskIndicatorsBySampleIndicator = allLabTaskIndicators.ToLookup(lti => lti.TestRequestSampleIndicatorId);
        dto.HasIndicatorsPendingConfirmation = allLabTaskIndicators.Any(LaboratoryTaskStatusRefresher.IsAwaitingCustomerConfirmation);

        var labTaskIndicatorIds = allLabTaskIndicators.Select(lti => lti.Id).ToList();
        var imagesByLabTaskIndicator = (await _indicatorImageRepository.GetListAsync(
            x => labTaskIndicatorIds.Contains(x.LaboratoryTaskIndicatorId))).ToLookup(x => x.LaboratoryTaskIndicatorId);

        var attachmentsBySample = (await _attachmentRepository.GetListAsync(a => detailSampleIds.Contains(a.TestRequestSampleId)))
            .ToLookup(a => a.TestRequestSampleId);
        var testingImagesBySample = (await _sampleTestingImageRepository.GetListAsync(img => img.SampleId.HasValue && detailSampleIds.Contains(img.SampleId.Value)))
            .ToLookup(img => img.SampleId!.Value);

        foreach (var sample in samples.OrderBy(s => s.SortOrder))
        {
            var sampleDto = ObjectMapper.Map<TestRequestSample, TestRequestSampleDto>(sample);

            // Load specimen type name if assigned
            if (sample.SpecimenTypeId.HasValue)
            {
                sampleDto.SpecimenTypeName = MasterDataSnapshotService.Pick(
                    sample.SpecimenTypeName, specimenTypeById.GetValueOrDefault(sample.SpecimenTypeId.Value)?.Name);
            }

            // Load indicators for this sample
            var indicators = indicatorsBySample[sample.Id].ToList();
            sampleDto.Indicators = new List<TestRequestSampleIndicatorDto>();

            decimal sampleIndicatorCost = 0;
            foreach (var indicator in indicators)
            {
                // Snapshot trước, master (kể cả đã xóa mềm) làm fallback — không throw khi chỉ tiêu đã bị xóa
                var indicatorEntity = indicatorEntityById.GetValueOrDefault(indicator.IndicatorId);

                // Get indicator group name
                string? indicatorGroupName = null;
                if (indicatorEntity?.IndicatorGroupId is Guid groupId && groupId != Guid.Empty)
                {
                    var indicatorGroup = groupById.GetValueOrDefault(groupId);
                    if (indicatorGroup != null)
                    {
                        indicatorGroupName = indicatorGroup.Name;
                    }
                }
                indicatorGroupName = MasterDataSnapshotService.Pick(indicator.IndicatorGroupName, indicatorGroupName);

                // Get laboratory name if assigned
                string? laboratoryName = null;
                if (indicator.LaboratoryId.HasValue)
                {
                    laboratoryName = MasterDataSnapshotService.Pick(
                        indicator.LaboratoryName, labNameById.GetValueOrDefault(indicator.LaboratoryId.Value));
                }

                // Get test method info if assigned
                string? testMethodCode = null;
                string? testMethodName = null;
                string? testMethodFormattedName = null;
                if (indicator.TestMethodId.HasValue)
                {
                    var testMethod = methodById.GetValueOrDefault(indicator.TestMethodId.Value);
                    testMethodCode = MasterDataSnapshotService.Pick(indicator.TestMethodCode, testMethod?.Code);
                    testMethodName = MasterDataSnapshotService.Pick(indicator.TestMethodName, testMethod?.Name);
                    testMethodFormattedName = MasterDataSnapshotService.Pick(indicator.TestMethodFormattedName, testMethod?.FormattedName);
                }

                // Get specimen type name if assigned (for indicator-level specimen type)
                string? indicatorSpecimenTypeName = null;
                if (indicator.SpecimenTypeId.HasValue)
                {
                    indicatorSpecimenTypeName = MasterDataSnapshotService.Pick(
                        indicator.SpecimenTypeName, specimenTypeById.GetValueOrDefault(indicator.SpecimenTypeId.Value)?.Name);
                }

                // Get approval status and test date from LaboratoryTaskIndicator if exists
                IndicatorApprovalStatus? approvalStatus = null;
                DateTime? testDate = null;
                Guid? labTaskIndicatorId = null;
                var labTaskIndicator = labTaskIndicatorsBySampleIndicator[indicator.Id].FirstOrDefault();
                if (labTaskIndicator != null)
                {
                    approvalStatus = labTaskIndicator.ApprovalStatus;
                    testDate = labTaskIndicator.TestDate;
                    labTaskIndicatorId = labTaskIndicator.Id;
                }

                // Get indicator images from LaboratoryTaskIndicator
                List<Testing.IndicatorImageDto> indicatorImages = new();
                if (labTaskIndicatorId.HasValue)
                {
                    indicatorImages = imagesByLabTaskIndicator[labTaskIndicatorId.Value]
                        .OrderBy(x => x.CreationTime).Select(x => new Testing.IndicatorImageDto
                    {
                        Id = x.Id,
                        LaboratoryTaskIndicatorId = x.LaboratoryTaskIndicatorId,
                        FileId = x.FileId,
                        FileName = x.FileName,
                        FileSize = x.FileSize,
                        Url = $"/api/v1/files/{x.FileId}",
                        CreationTime = x.CreationTime,
                        CreatorId = x.CreatorId
                    }).ToList();
                }

                sampleDto.Indicators.Add(new TestRequestSampleIndicatorDto
                {
                    Id = indicator.Id,
                    TestRequestSampleId = indicator.TestRequestSampleId,
                    IndicatorId = indicator.IndicatorId,
                    IndicatorCode = MasterDataSnapshotService.Pick(indicator.IndicatorCode, indicatorEntity?.Code),
                    IndicatorName = MasterDataSnapshotService.Pick(indicator.IndicatorName, indicatorEntity?.Name),
                    IndicatorFormattedName = MasterDataSnapshotService.Pick(indicator.IndicatorFormattedName, indicatorEntity?.FormattedName),
                    IndicatorGroupName = indicatorGroupName,
                    IndicatorDefaultLaboratoryId = indicatorEntity != null && indicatorEntity.LaboratoryId != Guid.Empty ? indicatorEntity.LaboratoryId : null,
                    TestMethodId = indicator.TestMethodId,
                    TestMethodCode = testMethodCode,
                    TestMethodName = testMethodName,
                    TestMethodFormattedName = testMethodFormattedName,
                    SpecimenTypeId = indicator.SpecimenTypeId,
                    SpecimenTypeName = indicatorSpecimenTypeName,
                    UnitPrice = indicator.UnitPrice,
                    OriginalUnitPrice = indicator.OriginalUnitPrice,
                    Notes = indicator.Notes,
                    LaboratoryId = indicator.LaboratoryId,
                    LaboratoryName = laboratoryName,
                    TransferDate = indicator.TransferDate,
                    RequestDate = indicator.RequestDate,
                    // Derive từ LaboratoryTaskIndicator (nguồn sự thật), không đọc cột cờ trong DB
                    SentToDepartment = labTaskIndicator != null,
                    ApprovalStatus = approvalStatus,
                    TestDate = testDate,
                    ParentIndicatorId = indicatorEntity?.ParentIndicatorId,
                    Images = indicatorImages,
                    IsSentToQLKT = labTaskIndicator != null,
                    IsRejectionConfirmed = labTaskIndicator?.IsTestingRejectionConfirmed() == true,
                    IsSubcontract = indicator.IsSubcontract
                });
                if (labTaskIndicator == null || !labTaskIndicator.IsExcludedFromCost())
                {
                    sampleIndicatorCost += indicator.UnitPrice;
                }
            }

            // Calculate sample total cost from indicators
            sampleDto.TotalIndicatorCost = sampleIndicatorCost;
            calculatedTotalCost += sampleIndicatorCost;

            // Load attachments for this sample
            var attachments = attachmentsBySample[sample.Id].ToList();
            sampleDto.Attachments = attachments.Select(a => new Files.SampleAttachmentDto
            {
                Id = a.Id,
                FileId = a.FileId,
                FileName = a.FileName,
                FileSize = a.FileSize,
                Url = $"/api/v1/files/{a.FileId}"
            }).ToList();

            // Load testing images (before/after) for this sample
            var testingImages = testingImagesBySample[sample.Id].ToList();
            sampleDto.BeforeTestingImages = testingImages
                .Where(img => img.ImageType == SampleTestingImageType.BeforeTesting)
                .Select(img => new SampleTestingImageDto
                {
                    Id = img.Id,
                    FileId = img.FileId,
                    FileName = img.FileName,
                    FileSize = img.FileSize,
                    Url = $"/api/v1/files/{img.FileId}",
                    ImageType = img.ImageType,
                    CreationTime = img.CreationTime
                })
                .OrderBy(img => img.CreationTime)
                .ToList();

            sampleDto.AfterTestingImages = testingImages
                .Where(img => img.ImageType == SampleTestingImageType.AfterTesting)
                .Select(img => new SampleTestingImageDto
                {
                    Id = img.Id,
                    FileId = img.FileId,
                    FileName = img.FileName,
                    FileSize = img.FileSize,
                    Url = $"/api/v1/files/{img.FileId}",
                    ImageType = img.ImageType,
                    CreationTime = img.CreationTime
                })
                .OrderBy(img => img.CreationTime)
                .ToList();

            dto.Samples.Add(sampleDto);
        }

        // Set total cost from calculated value
        dto.TotalCost = calculatedTotalCost + entity.OtherServiceCost;

        await LoadCustomerRequirementChildrenAsync(dto);

        // Load user names (batch fetch)
        var userNames = await _userNameProvider.GetUserNamesAsync(new[] { dto.SupervisorId, dto.DirectorId });
        if (dto.SupervisorId.HasValue && userNames.TryGetValue(dto.SupervisorId.Value, out var supervisorName))
        {
            dto.SupervisorName = supervisorName;
        }
        if (dto.DirectorId.HasValue && userNames.TryGetValue(dto.DirectorId.Value, out var directorName))
        {
            dto.DirectorName = directorName;
        }

        // Trạng thái phiếu thu: PaymentReceived chỉ true khi thu đủ, cần status để FE hiện "Đã thanh toán 1 phần" (bug #16)
        var receipt = await _receiptRepository.FirstOrDefaultAsync(r => r.TestRequestId == id);
        dto.ReceiptStatus = receipt?.Status;

        return dto;
    }

    public async Task<PagedResultDto<TestRequestDto>> GetFilteredListAsync(GetTestRequestListDto input)
    {
        var queryable = await Repository.GetQueryableAsync();

        // Apply search filter
        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.ToLower();
            queryable = queryable.Where(x =>
                x.RequestNumber.ToLower().Contains(search) ||
                x.CustomerName.ToLower().Contains(search) ||
                (x.ContractNumber != null && x.ContractNumber.ToLower().Contains(search)) ||
                (x.ContactPerson != null && x.ContactPerson.ToLower().Contains(search)) ||
                (x.Phone != null && x.Phone.ToLower().Contains(search)));
        }

        // Apply status filter
        if (input.Status.HasValue)
        {
            queryable = queryable.Where(x => x.Status == input.Status.Value);
        }

        // Apply date range filter
        if (input.FromDate.HasValue)
        {
            queryable = queryable.Where(x => x.RequestDate >= input.FromDate.Value);
        }

        if (input.ToDate.HasValue)
        {
            queryable = queryable.Where(x => x.RequestDate <= input.ToDate.Value);
        }

        // Apply customer name filter
        if (!string.IsNullOrWhiteSpace(input.CustomerName))
        {
            var customerName = input.CustomerName.ToLower();
            queryable = queryable.Where(x => x.CustomerName.ToLower().Contains(customerName));
        }

        // Apply expected completion date range filter
        if (input.ExpectedCompletionDateFrom.HasValue)
        {
            queryable = queryable.Where(x => x.ExpectedCompletionDate.HasValue && x.ExpectedCompletionDate.Value >= input.ExpectedCompletionDateFrom.Value);
        }

        if (input.ExpectedCompletionDateTo.HasValue)
        {
            queryable = queryable.Where(x => x.ExpectedCompletionDate.HasValue && x.ExpectedCompletionDate.Value <= input.ExpectedCompletionDateTo.Value);
        }

        // Get total count
        var totalCount = await AsyncExecuter.CountAsync(queryable);

        // Apply sorting
        queryable = input.Sorting?.ToLower() switch
        {
            "expectedcompletiondate asc" => queryable.OrderBy(x => x.ExpectedCompletionDate).ThenByDescending(x => x.CreationTime),
            "expectedcompletiondate desc" => queryable.OrderByDescending(x => x.ExpectedCompletionDate).ThenByDescending(x => x.CreationTime),
            _ => queryable.OrderByDescending(x => x.ContractDate).ThenByDescending(x => x.CreationTime),
        };

        // Apply paging
        queryable = queryable
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount);

        var entities = await AsyncExecuter.ToListAsync(queryable);
        var dtos = ObjectMapper.Map<List<TestRequest>, List<TestRequestDto>>(entities);

        // Batch 2 query cho cả trang thay vì 1+N*M query trong vòng lặp
        var dtoEnricher = LazyServiceProvider.LazyGetRequiredService<TestRequestDtoEnricher>();
        await dtoEnricher.EnrichWithTotalCostsAsync(dtos);

        return new PagedResultDto<TestRequestDto>(totalCount, dtos);
    }

    protected override async Task<TestRequest> MapToEntityAsync(CreateTestRequestDto createInput)
    {
        // Generate request number automatically
        var requestNumber = await GenerateRequestNumberAsync();

        var entity = new TestRequest(
            // Tạo từ sync offline → dùng ClientId làm Id (chống tạo trùng khi gửi lặp)
            Sync.SyncCreateContext.TakePreferredId() ?? GuidGenerator.Create(),
            requestNumber,
            createInput.RequestDate,
            createInput.CustomerName
        );

        // Quotation reference (when created from quotation)
        entity.QuotationId = createInput.QuotationId;

        // Contract info
        entity.ContractNumber = createInput.ContractNumber;
        entity.ContractDate = createInput.ContractDate;
        entity.SentToAccounting = createInput.SentToAccounting;
        entity.PaymentReceived = createInput.PaymentReceived;
        entity.SentToDepartment = createInput.SentToDepartment;
        entity.ResultReturned = createInput.ResultReturned;
        entity.ProvinceCode = createInput.ProvinceCode;
        entity.Province = createInput.Province;
        entity.DistrictCode = createInput.DistrictCode;
        entity.District = createInput.District;
        entity.WardCode = createInput.WardCode;
        entity.Ward = createInput.Ward;
        // Toàn khoảng trắng → coi như bỏ trống (không lưu "   "); KHÔNG throw vì sync offline đi qua đây (bug whitespace)
        entity.Address = NormalizeOptionalText(createInput.Address);
        entity.TaxCode = createInput.TaxCode;
        entity.ContactPerson = NormalizeOptionalText(createInput.ContactPerson);
        entity.Phone = createInput.Phone;
        entity.Email = createInput.Email;
        entity.Fax = createInput.Fax;

        // Method info
        entity.TotalSampleCount = createInput.TotalSampleCount;
        entity.MethodWestHighlandInstitute = createInput.MethodWestHighlandInstitute;
        entity.MethodCustomer = createInput.MethodCustomer;
        entity.MethodCustomerDetail = createInput.MethodCustomerDetail;
        entity.ResultLanguage = createInput.ResultLanguage;
        entity.ResultCopyCount = createInput.ResultCopyCount;
        entity.SeparatePassedResults = createInput.SeparatePassedResults;
        entity.ConformityDeclaration = createInput.ConformityDeclaration;
        entity.OtherRequirements = createInput.OtherRequirements;
        entity.SubContract = createInput.SubContract;
        entity.SamplingRequirement = createInput.SamplingRequirement;
        entity.SamplingMethod = createInput.SamplingMethod;
        entity.DeliveryDirectPickup = createInput.DeliveryDirectPickup;
        entity.DeliveryPostal = createInput.DeliveryPostal;
        entity.ReturnStoredSample = createInput.ReturnStoredSample;
        entity.SampleTypeService = createInput.SampleTypeService;
        entity.SampleTypeContract = createInput.SampleTypeContract;
        entity.SampleTypeTask = createInput.SampleTypeTask;
        entity.SampleTypeSubContract = createInput.SampleTypeSubContract;
        entity.SampleTypeSurveillance = createInput.SampleTypeSurveillance;
        entity.ResultDeliveryDate = createInput.ResultDeliveryDate;
        entity.SampleStorage = createInput.SampleStorage;
        entity.TotalCost = createInput.TotalCost;
        entity.TotalCostInWords = createInput.TotalCostInWords;
        entity.ReceiptNumber = createInput.ReceiptNumber;
        entity.SupervisorId = createInput.SupervisorId;
        entity.DirectorId = createInput.DirectorId;
        entity.ChangeRequest = createInput.ChangeRequest;
        entity.AgreeTerms = createInput.AgreeTerms;

        // Legacy fields
        entity.Notes = createInput.Notes;
        entity.ExpectedCompletionDate = createInput.ExpectedCompletionDate;
        entity.Subcontractor = createInput.Subcontractor;

        // Đơn vị nhận báo cáo / xuất hóa đơn / yêu cầu KH / tổng dịch vụ khác
        NormalizeAndValidateCustomerRequirements(createInput);
        ApplyCustomerRequirementFields(entity, createInput);

        return entity;
    }

    private static bool HasAnySampleTypeSelection(
        bool sampleTypeService,
        bool sampleTypeContract,
        bool sampleTypeTask,
        bool sampleTypeSubContract,
        bool sampleTypeSurveillance)
    {
        return sampleTypeService || sampleTypeContract || sampleTypeTask || sampleTypeSubContract || sampleTypeSurveillance;
    }

    private static bool HasAnySampleTypeSelection(TestRequest entity)
    {
        return HasAnySampleTypeSelection(
            entity.SampleTypeService,
            entity.SampleTypeContract,
            entity.SampleTypeTask,
            entity.SampleTypeSubContract,
            entity.SampleTypeSurveillance);
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static void NormalizeAndValidateSampleType(CreateTestRequestDto input)
    {
        if (!HasAnySampleTypeSelection(
                input.SampleTypeService,
                input.SampleTypeContract,
                input.SampleTypeTask,
                input.SampleTypeSubContract,
                input.SampleTypeSurveillance))
        {
            throw new TestRequestValidationException("sampleType", "Vui lòng chọn ít nhất một loại hình mẫu");
        }

        input.SubContract = input.SampleTypeSubContract
            ? NormalizeOptionalText(input.SubContract)
            : null;

        if (input.SampleTypeSubContract && string.IsNullOrWhiteSpace(input.SubContract))
        {
            throw new TestRequestValidationException("subContract", "Vui lòng nhập hợp đồng phụ");
        }
    }

    private static void NormalizeAndValidateSampleType(UpdateTestRequestDto input, TestRequest existingEntity)
    {
        var hasAnySelectionInInput = HasAnySampleTypeSelection(
            input.SampleTypeService,
            input.SampleTypeContract,
            input.SampleTypeTask,
            input.SampleTypeSubContract,
            input.SampleTypeSurveillance);

        // Backward compatibility for old clients/data payloads: keep existing selection
        // when incoming payload sends all flags false but existing record already has a valid selection.
        if (!hasAnySelectionInInput && HasAnySampleTypeSelection(existingEntity))
        {
            input.SampleTypeService = existingEntity.SampleTypeService;
            input.SampleTypeContract = existingEntity.SampleTypeContract;
            input.SampleTypeTask = existingEntity.SampleTypeTask;
            input.SampleTypeSubContract = existingEntity.SampleTypeSubContract;
            input.SampleTypeSurveillance = existingEntity.SampleTypeSurveillance;
            hasAnySelectionInInput = true;
        }

        if (!hasAnySelectionInInput)
        {
            throw new TestRequestValidationException("sampleType", "Vui lòng chọn ít nhất một loại hình mẫu");
        }

        input.SubContract = input.SampleTypeSubContract
            ? NormalizeOptionalText(input.SubContract)
            : null;

        if (input.SampleTypeSubContract && string.IsNullOrWhiteSpace(input.SubContract))
        {
            throw new TestRequestValidationException("subContract", "Vui lòng nhập hợp đồng phụ");
        }
    }

    public override async Task<TestRequestDto> CreateAsync(CreateTestRequestDto input)
    {
        NormalizeAndValidateSampleType(input);
        NormalizeAndValidateCustomerRequirements(input);

        // Form mở lúc mất mạng nhưng bấm lưu khi đã có mạng → số tạm OFFLINE-... đi thẳng vào đây (không qua sync)
        // → cấp số thật theo dãy tuần tự, không lưu số tạm
        var contractNumber = input.ContractNumber?.Trim();
        if (contractNumber != null && contractNumber.StartsWith(OfflineContractNumberPrefix, StringComparison.OrdinalIgnoreCase))
        {
            ReplaceContractNumber(input, contractNumber, await GenerateContractNumberAsync());
        }

        // Contract number must be unique; return validation error when duplicate.
        if (!string.IsNullOrWhiteSpace(input.ContractNumber))
        {
            var contractExists = await CheckContractNumberExistsAsync(input.ContractNumber);
            if (contractExists)
            {
                throw new TestRequestValidationException("contractNumber", "Số hợp đồng đã tồn tại trong hệ thống");
            }
        }

        // Auto-create Organization if customerName doesn't exist
        await EnsureOrganizationExistsAsync(
            input.CustomerName,
            input.ProvinceCode,
            input.WardCode,
            input.Address,
            input.TaxCode,
            input.ContactPerson,
            input.Phone);

        // Validate indicator and test method IDs before inserting
        if (input.Samples != null && input.Samples.Any())
        {
            var createIndicators = input.Samples
                .Where(s => s.Indicators != null)
                .SelectMany(s => s.Indicators)
                .ToList();
            await EnsureIndicatorsAndMethodsUsableAsync(
                createIndicators.Select(i => i.IndicatorId),
                createIndicators.Where(i => i.TestMethodId.HasValue).Select(i => i.TestMethodId!.Value));
        }

        var entity = await MapToEntityAsync(input);
        try
        {
            await Repository.InsertAsync(entity, autoSave: true);
        }
        catch (Exception ex) when (IsContractNumberDuplicateException(ex))
        {
            throw new TestRequestValidationException("contractNumber", "Số hợp đồng đã tồn tại trong hệ thống");
        }

        await ReplaceCustomerRequirementChildrenAsync(entity, input);

        var canSetIndicatorName = await GetIndicatorNameGuardAsync(input.QuotationId);

        // Tổng tiền = tổng chỉ tiêu + dịch vụ khác (BE tính lại, không tin số FE gửi)
        decimal totalCost = 0;

        // Create samples
        if (input.Samples != null && input.Samples.Any())
        {
            foreach (var sampleDto in input.Samples)
            {
                var sample = new TestRequestSample(
                    GuidGenerator.Create(),
                    entity.Id,
                    sampleDto.SampleCode,
                    sampleDto.SampleName
                );
                sample.SortOrder = sampleDto.SortOrder;
                sample.SamplingAddress = sampleDto.SamplingAddress;
                sample.SampleQuantity = sampleDto.SampleQuantity;
                sample.Status = sampleDto.Status;
                sample.StatusText = sampleDto.StatusText;
                sample.ProcessingStatus = sampleDto.ProcessingStatus;
                sample.Notes = sampleDto.Notes;
                sample.StorageLocation = sampleDto.StorageLocation;
                sample.IsSharedSample = sampleDto.IsSharedSample;
                sample.ApplyExtraInfo(sampleDto, isNew: true);
                // Resolve SpecimenTypeName to ID (create new if not exists)
                sample.SpecimenTypeId = await ResolveSpecimenTypeIdAsync(sampleDto.SpecimenTypeName, sampleDto.SpecimenTypeId);
                await Snapshot.SnapshotAsync(sample);

                await _sampleRepository.InsertAsync(sample, autoSave: true);

                // Create sample indicators
                decimal sampleIndicatorCost = 0;
                if (sampleDto.Indicators != null && sampleDto.Indicators.Any())
                {
                    foreach (var indicatorDto in sampleDto.Indicators)
                    {
                        var sampleIndicator = new TestRequestSampleIndicator(
                            GuidGenerator.Create(),
                            sample.Id,
                            indicatorDto.IndicatorId
                        );
                        sampleIndicator.UnitPrice = indicatorDto.UnitPrice;
                        sampleIndicator.OriginalUnitPrice = indicatorDto.OriginalUnitPrice;
                        sampleIndicator.Notes = indicatorDto.Notes;
                        sampleIndicator.TestMethodId = indicatorDto.TestMethodId;
                        sampleIndicator.SpecimenTypeId = indicatorDto.SpecimenTypeId;
                        sampleIndicator.TransferDate = indicatorDto.TransferDate;
                        sampleIndicator.RequestDate = indicatorDto.RequestDate;
                        // SentToDepartment không nhận từ FE - khi đọc DTO derive từ LaboratoryTaskIndicator
                        sampleIndicator.LaboratoryId = indicatorDto.LaboratoryId;
                        sampleIndicator.IsSubcontract = indicatorDto.IsSubcontract;
                        await Snapshot.SnapshotAsync(sampleIndicator);
                        await IndicatorNames.ApplyAsync(sampleIndicator, entity.Id,
                            indicatorDto.IndicatorName, indicatorDto.IndicatorFormattedName,
                            canSetIndicatorName(indicatorDto.IndicatorId, indicatorDto.IndicatorName, indicatorDto.IndicatorFormattedName));

                        await _sampleIndicatorRepository.InsertAsync(sampleIndicator, autoSave: true);
                        sampleIndicatorCost += indicatorDto.UnitPrice;
                    }
                }

                // Update sample total cost
                sample.TotalIndicatorCost = sampleIndicatorCost;
                await _sampleRepository.UpdateAsync(sample, autoSave: true);
                totalCost += sampleIndicatorCost;

                // Create sample attachments
                if (sampleDto.Attachments != null && sampleDto.Attachments.Any())
                {
                    foreach (var attachmentInput in sampleDto.Attachments)
                    {
                        // Check if FileId already exists (avoid duplicate key error)
                        var existingAttachment = await _attachmentRepository.FirstOrDefaultAsync(a => a.FileId == attachmentInput.FileId);
                        if (existingAttachment != null)
                        {
                            // Skip if already exists - file was already uploaded
                            continue;
                        }

                        var attachment = new TestRequestSampleAttachment(
                            GuidGenerator.Create(),
                            sample.Id,
                            attachmentInput.FileId,
                            attachmentInput.FileName,
                            $"uploads/samples/{attachmentInput.FileId}",
                            attachmentInput.FileSize
                        );
                        await _attachmentRepository.InsertAsync(attachment, autoSave: true);
                    }
                }
            }

        }

        var expectedTotalCost = totalCost + entity.OtherServiceCost;
        if (entity.TotalCost != expectedTotalCost)
        {
            entity.TotalCost = expectedTotalCost;
            await Repository.UpdateAsync(entity, autoSave: true);
        }

        // LaboratoryTasks are now created when user clicks "Gửi mẫu" (SendSampleAsync)
        // instead of when creating the test request

        return await GetAsync(entity.Id);
    }

    /// <summary>
    /// Chặn dùng chỉ tiêu / phương pháp đã bị xóa (soft delete) hoặc không tồn tại cho các dòng MỚI.
    /// Dòng cũ đã lưu snapshot thì không đi qua hàm này nên vẫn sửa/lưu bình thường.
    /// </summary>
    private async Task EnsureIndicatorsAndMethodsUsableAsync(IEnumerable<Guid> indicatorIds, IEnumerable<Guid> testMethodIds)
    {
        var allIndicatorIds = indicatorIds.Distinct().ToList();
        if (allIndicatorIds.Any())
        {
            var existingIndicatorIds = (await _indicatorRepository.GetListAsync(i => allIndicatorIds.Contains(i.Id)))
                .Select(i => i.Id).ToHashSet();
            var missingIds = allIndicatorIds.Where(id => !existingIndicatorIds.Contains(id)).ToList();
            if (missingIds.Any())
            {
                var deleted = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(missingIds);
                var labels = missingIds.Select(id => deleted.TryGetValue(id, out var ind)
                    ? $"{ind.Code} - {ind.Name}"
                    : id.ToString());
                throw new Volo.Abp.BusinessException(
                    message: $"Chỉ tiêu đã bị xóa hoặc không tồn tại trong danh mục: {string.Join(", ", labels)}. Vui lòng bỏ chỉ tiêu này khỏi phiếu hoặc chọn chỉ tiêu khác.");
            }
        }

        var allTestMethodIds = testMethodIds.Distinct().ToList();
        if (allTestMethodIds.Any())
        {
            var existingMethodIds = (await _testMethodRepository.GetListAsync(m => allTestMethodIds.Contains(m.Id)))
                .Select(m => m.Id).ToHashSet();
            var missingIds = allTestMethodIds.Where(id => !existingMethodIds.Contains(id)).ToList();
            if (missingIds.Any())
            {
                var deleted = await Snapshot.GetDictionaryIncludingDeletedAsync<TestMethod>(missingIds);
                var labels = missingIds.Select(id => deleted.TryGetValue(id, out var tm)
                    ? $"{tm.Code} - {tm.Name}"
                    : id.ToString());
                throw new Volo.Abp.BusinessException(
                    message: $"Phương pháp thử đã bị xóa hoặc không tồn tại trong danh mục: {string.Join(", ", labels)}. Vui lòng chọn phương pháp khác.");
            }
        }
    }

    /// <summary>
    /// Khi sửa phiếu: chỉ kiểm tra dòng chỉ tiêu mới thêm, hoặc dòng cũ bị đổi sang phương pháp khác.
    /// Dòng cũ giữ nguyên chỉ tiêu/phương pháp (kể cả đã bị xóa khỏi danh mục) vẫn cho lưu — tên lấy từ snapshot.
    /// </summary>
    private async Task EnsureUpdatedIndicatorsUsableAsync(UpdateTestRequestDto input)
    {
        var inputIndicators = (input.Samples ?? new List<UpdateTestRequestSampleDto>())
            .Where(s => s.Indicators != null)
            .SelectMany(s => s.Indicators)
            .ToList();
        if (!inputIndicators.Any()) return;

        var existingIds = inputIndicators.Where(i => i.Id.HasValue).Select(i => i.Id!.Value).Distinct().ToList();
        var existingMethodById = existingIds.Any()
            ? (await _sampleIndicatorRepository.GetListAsync(i => existingIds.Contains(i.Id)))
                .ToDictionary(i => i.Id, i => i.TestMethodId)
            : new Dictionary<Guid, Guid?>();

        var newIndicators = inputIndicators.Where(i => !i.Id.HasValue || !existingMethodById.ContainsKey(i.Id.Value)).ToList();
        var changedMethodIds = inputIndicators
            .Where(i => i.TestMethodId.HasValue)
            .Where(i => !i.Id.HasValue
                || !existingMethodById.TryGetValue(i.Id.Value, out var oldMethodId)
                || oldMethodId != i.TestMethodId)
            .Select(i => i.TestMethodId!.Value);

        await EnsureIndicatorsAndMethodsUsableAsync(newIndicators.Select(i => i.IndicatorId), changedMethodIds);
    }

    public override async Task<TestRequestDto> UpdateAsync(Guid id, UpdateTestRequestDto input)
    {
        var entity = await Repository.GetAsync(id);
        NormalizeAndValidateSampleType(input, entity);
        NormalizeAndValidateCustomerRequirements(input);
        var deletedConfirmedRejected = false;

        // [TEMPORARY] Tạm tắt approval flow
        // var previousStatus = entity.Status;
        // var requiresApproval = CanEditLimitedInfo(entity.Status);

        // Validate contract number is unique (exclude current record)
        if (!string.IsNullOrWhiteSpace(input.ContractNumber))
        {
            var contractExists = await CheckContractNumberExistsAsync(input.ContractNumber, id);
            if (contractExists)
            {
                throw new TestRequestValidationException("contractNumber", "Số hợp đồng đã tồn tại trong hệ thống");
            }
        }

        // Validate edit permission based on status
        if (!CanEditFullInfo(entity.Status))
        {
            throw new Common.Exceptions.InvalidOperationException($"Không thể chỉnh sửa phiếu yêu cầu khi trạng thái là '{GetStatusLabel(entity.Status)}'", "status");
        }

        await EnsureUpdatedIndicatorsUsableAsync(input);

        // [TEMPORARY] Tạm tắt validate locked fields - cho phép edit tất cả fields
        // [OLD LOGIC] Validate limited update - check locked fields
        // if (!CanEditFullInfo(entity.Status))
        // {
        //     ValidateLimitedUpdate(entity, input);
        // }

        // [TEMPORARY] Tạm tắt approval flow - luôn update trực tiếp
        // [OLD LOGIC] If requires approval (SampleSent/InProgress), save change history
        // if (requiresApproval)
        // {
        //     var changeHistoryId = await SaveChangeHistoryAsync(entity, input, previousStatus);
        //     if (changeHistoryId.HasValue)
        //     {
        //         entity.Status = TestRequestStatus.PendingChangeApproval;
        //         await Repository.UpdateAsync(entity, autoSave: true);
        //         await CreateQualityManagementTaskForChangeApprovalAsync(entity, changeHistoryId.Value);
        //     }
        //     return await GetAsync(id);
        // }

        // === Update trực tiếp cho tất cả trạng thái ===

        // Auto-create Organization if customerName doesn't exist
        await EnsureOrganizationExistsAsync(
            input.CustomerName,
            input.ProvinceCode,
            input.WardCode,
            input.Address,
            input.TaxCode,
            input.ContactPerson,
            input.Phone);

        // Update contract info
        entity.ContractNumber = input.ContractNumber;
        entity.ContractDate = input.ContractDate;
        entity.SentToAccounting = input.SentToAccounting;
        entity.PaymentReceived = input.PaymentReceived;
        entity.SentToDepartment = input.SentToDepartment;
        entity.ResultReturned = input.ResultReturned;
        entity.CustomerName = input.CustomerName;
        entity.ProvinceCode = input.ProvinceCode;
        entity.Province = input.Province;
        entity.DistrictCode = input.DistrictCode;
        entity.District = input.District;
        entity.WardCode = input.WardCode;
        entity.Ward = input.Ward;
        // Toàn khoảng trắng → coi như bỏ trống (không lưu "   "); KHÔNG throw vì sync offline đi qua đây (bug whitespace)
        entity.Address = NormalizeOptionalText(input.Address);
        entity.TaxCode = input.TaxCode;
        entity.ContactPerson = NormalizeOptionalText(input.ContactPerson);
        entity.Phone = input.Phone;
        entity.Email = input.Email;
        entity.Fax = input.Fax;

        // Method info
        entity.TotalSampleCount = input.TotalSampleCount;
        entity.MethodWestHighlandInstitute = input.MethodWestHighlandInstitute;
        entity.MethodCustomer = input.MethodCustomer;
        entity.MethodCustomerDetail = input.MethodCustomerDetail;
        entity.ResultLanguage = input.ResultLanguage;
        entity.ResultCopyCount = input.ResultCopyCount;
        entity.SeparatePassedResults = input.SeparatePassedResults;
        entity.ConformityDeclaration = input.ConformityDeclaration;
        entity.OtherRequirements = input.OtherRequirements;
        entity.SubContract = input.SubContract;
        entity.SamplingRequirement = input.SamplingRequirement;
        entity.SamplingMethod = input.SamplingMethod;
        entity.DeliveryDirectPickup = input.DeliveryDirectPickup;
        entity.DeliveryPostal = input.DeliveryPostal;
        entity.ReturnStoredSample = input.ReturnStoredSample;
        entity.SampleTypeService = input.SampleTypeService;
        entity.SampleTypeContract = input.SampleTypeContract;
        entity.SampleTypeTask = input.SampleTypeTask;
        entity.SampleTypeSubContract = input.SampleTypeSubContract;
        entity.SampleTypeSurveillance = input.SampleTypeSurveillance;
        entity.ResultDeliveryDate = input.ResultDeliveryDate;
        entity.SampleStorage = input.SampleStorage;
        entity.TotalCost = input.TotalCost;
        entity.TotalCostInWords = input.TotalCostInWords;
        entity.ReceiptNumber = input.ReceiptNumber;
        entity.SupervisorId = input.SupervisorId;
        entity.DirectorId = input.DirectorId;
        entity.ChangeRequest = input.ChangeRequest;
        entity.AgreeTerms = input.AgreeTerms;

        // Legacy fields
        entity.RequestDate = input.RequestDate;
        entity.Notes = input.Notes;
        entity.ExpectedCompletionDate = input.ExpectedCompletionDate;
        entity.Subcontractor = input.Subcontractor;

        // Đơn vị nhận báo cáo / xuất hóa đơn / yêu cầu KH / tổng dịch vụ khác
        ApplyCustomerRequirementFields(entity, input);

        // Note: When not requiring approval (New/Pending status), keep current status
        // Status transitions are handled by dedicated methods like PrintTestRequestAsync, SendSampleAsync, etc.

        try
        {
            await Repository.UpdateAsync(entity, autoSave: true);
        }
        catch (Exception ex) when (IsContractNumberDuplicateException(ex))
        {
            throw new TestRequestValidationException("contractNumber", "Số hợp đồng đã tồn tại trong hệ thống");
        }

        // Sync ContractNumber to related LaboratoryTasks and QualityManagementTasks
        await SyncContractNumberToRelatedTasksAsync(id, entity.ContractNumber);

        await ReplaceCustomerRequirementChildrenAsync(entity, input);

        // Update samples
        if (input.Samples != null)
        {
            // Get existing samples
            var existingSamples = await _sampleRepository.GetListAsync(s => s.TestRequestId == id);
            var inputSampleIds = input.Samples.Where(s => s.Id.HasValue).Select(s => s.Id!.Value).ToList();

            // Handle samples not in input - delete or mark as CustomerCancelled
            foreach (var existingSample in existingSamples)
            {
                if (!inputSampleIds.Contains(existingSample.Id))
                {
                    var indicators = await _sampleIndicatorRepository.GetListAsync(i => i.TestRequestSampleId == existingSample.Id);
                    bool hasLabTask = false;
                    var deletedIndicatorIds = new HashSet<Guid>();

                    foreach (var indicator in indicators)
                    {
                        // Check if indicator has LaboratoryTaskIndicator (shouldn't happen for New/Pending status, but check for safety)
                        var labTaskIndicator = await _laboratoryTaskIndicatorRepository.FirstOrDefaultAsync(
                            lti => lti.TestRequestSampleIndicatorId == indicator.Id
                        );

                        // Từ chối TN đã được KH xác nhận → xóa hẳn; mẫu chỉ còn loại này thì xóa luôn mẫu
                        if (labTaskIndicator != null && labTaskIndicator.IsTestingRejectionConfirmed())
                        {
                            await DeleteConfirmedRejectedIndicatorAsync(labTaskIndicator, indicator);
                            deletedIndicatorIds.Add(indicator.Id);
                            deletedConfirmedRejected = true;
                            continue;
                        }

                        if (labTaskIndicator != null)
                        {
                            hasLabTask = true;
                            // Mark as CustomerCancelled
                            labTaskIndicator.ApprovalStatus = IndicatorApprovalStatus.CustomerCancelled;
                            await _laboratoryTaskIndicatorRepository.UpdateAsync(labTaskIndicator, autoSave: true);
                        }
                    }

                    // Only delete sample if no LaboratoryTask exists
                    if (!hasLabTask)
                    {
                        foreach (var indicator in indicators.Where(i => !deletedIndicatorIds.Contains(i.Id)))
                        {
                            await _sampleIndicatorRepository.DeleteAsync(indicator);
                        }
                        await _sampleRepository.DeleteAsync(existingSample);
                    }
                }
            }

            decimal totalCost = 0;
            var canSetIndicatorName = await GetIndicatorNameGuardAsync(entity.QuotationId);

            // Update or create samples
            foreach (var sampleDto in input.Samples)
            {
                TestRequestSample sample;
                if (sampleDto.Id.HasValue)
                {
                    // Update existing sample
                    sample = await _sampleRepository.GetAsync(sampleDto.Id.Value);
                    sample.SortOrder = sampleDto.SortOrder;
                    sample.SampleCode = sampleDto.SampleCode;
                    sample.SampleName = sampleDto.SampleName;
                    sample.SamplingAddress = sampleDto.SamplingAddress;
                    sample.SampleQuantity = sampleDto.SampleQuantity;
                    sample.Status = sampleDto.Status;
                    sample.StatusText = sampleDto.StatusText;
                    sample.ProcessingStatus = sampleDto.ProcessingStatus;
                    sample.Notes = sampleDto.Notes;
                    sample.StorageLocation = sampleDto.StorageLocation;
                    sample.IsSharedSample = sampleDto.IsSharedSample;
                    sample.ApplyExtraInfo(sampleDto, isNew: false);
                    // Resolve SpecimenTypeName to ID (create new if not exists)
                    var oldSpecimenTypeId = sample.SpecimenTypeId;
                    sample.SpecimenTypeId = await ResolveSpecimenTypeIdAsync(sampleDto.SpecimenTypeName, sampleDto.SpecimenTypeId);
                    await SnapshotSampleAsync(sample, oldSpecimenTypeId);
                }
                else
                {
                    // Create new sample
                    sample = new TestRequestSample(
                        GuidGenerator.Create(),
                        id,
                        sampleDto.SampleCode,
                        sampleDto.SampleName
                    );
                    sample.SortOrder = sampleDto.SortOrder;
                    sample.SamplingAddress = sampleDto.SamplingAddress;
                    sample.SampleQuantity = sampleDto.SampleQuantity;
                    sample.Status = sampleDto.Status;
                    sample.StatusText = sampleDto.StatusText;
                    sample.ProcessingStatus = sampleDto.ProcessingStatus;
                    sample.Notes = sampleDto.Notes;
                    sample.StorageLocation = sampleDto.StorageLocation;
                    sample.IsSharedSample = sampleDto.IsSharedSample;
                    sample.ApplyExtraInfo(sampleDto, isNew: true);
                    // Resolve SpecimenTypeName to ID (create new if not exists)
                    sample.SpecimenTypeId = await ResolveSpecimenTypeIdAsync(sampleDto.SpecimenTypeName, sampleDto.SpecimenTypeId);
                    await Snapshot.SnapshotAsync(sample);
                    await _sampleRepository.InsertAsync(sample, autoSave: true);
                }

                // Update indicators
                var existingIndicators = await _sampleIndicatorRepository.GetListAsync(i => i.TestRequestSampleId == sample.Id);
                var inputIndicatorIds = sampleDto.Indicators?.Where(i => i.Id.HasValue).Select(i => i.Id!.Value).ToList() ?? new List<Guid>();

                // Handle indicators not in input - cancel or throw error based on testing status
                foreach (var existingIndicator in existingIndicators)
                {
                    if (!inputIndicatorIds.Contains(existingIndicator.Id))
                    {
                        // Check if indicator is being tested in laboratory
                        var labTaskIndicator = await _laboratoryTaskIndicatorRepository.FirstOrDefaultAsync(
                            lti => lti.TestRequestSampleIndicatorId == existingIndicator.Id
                        );

                        if (labTaskIndicator != null && labTaskIndicator.IsTestingRejectionConfirmed())
                        {
                            await DeleteConfirmedRejectedIndicatorAsync(labTaskIndicator, existingIndicator);
                            deletedConfirmedRejected = true;
                            continue;
                        }

                        if (labTaskIndicator != null)
                        {
                            // Check if indicator is being tested or already has results
                            // Cannot delete if: Entered (has result), Approved (already approved), Rejected (already reviewed)
                            if (labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Entered ||
                                labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Approved ||
                                labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Rejected)
                            {
                                throw new Common.Exceptions.InvalidOperationException("Không thể xóa chỉ tiêu đang được thử nghiệm hoặc đã có kết quả.", "indicator");
                            }

                            // If status is Pending (not yet tested), mark as CustomerCancelled
                            labTaskIndicator.ApprovalStatus = IndicatorApprovalStatus.CustomerCancelled;
                            await _laboratoryTaskIndicatorRepository.UpdateAsync(labTaskIndicator, autoSave: true);
                        }

                        // Don't delete from TestRequestSampleIndicator, keep for history
                        // Only delete if no lab task exists (sample not yet sent)
                        if (labTaskIndicator == null)
                        {
                            await _sampleIndicatorRepository.DeleteAsync(existingIndicator);
                        }
                    }
                }

                var costExcludedIndicatorIds = await GetCostExcludedSampleIndicatorIdsAsync(existingIndicators.Select(i => i.Id).ToList());
                decimal sampleIndicatorCost = 0;
                if (sampleDto.Indicators != null)
                {
                    foreach (var indicatorDto in sampleDto.Indicators)
                    {
                        if (indicatorDto.Id.HasValue)
                        {
                            // Update existing indicator
                            var indicator = await _sampleIndicatorRepository.GetAsync(indicatorDto.Id.Value);
                            var oldLaboratoryId = indicator.LaboratoryId;
                            var oldTestMethodId = indicator.TestMethodId;
                            var oldIndicatorSpecimenTypeId = indicator.SpecimenTypeId;
                            indicator.UnitPrice = indicatorDto.UnitPrice;
                            indicator.OriginalUnitPrice = indicatorDto.OriginalUnitPrice;
                            indicator.Notes = indicatorDto.Notes;
                            indicator.LaboratoryId = indicatorDto.LaboratoryId;
                            indicator.TestMethodId = indicatorDto.TestMethodId;
                            indicator.SpecimenTypeId = indicatorDto.SpecimenTypeId;
                            indicator.TransferDate = indicatorDto.TransferDate;
                            indicator.RequestDate = indicatorDto.RequestDate;
                            // SentToDepartment không nhận từ FE - khi đọc DTO derive từ LaboratoryTaskIndicator
                            await SnapshotSampleIndicatorAsync(indicator, oldLaboratoryId, oldTestMethodId, oldIndicatorSpecimenTypeId);
                            await IndicatorNames.ApplyAsync(indicator, id,
                                indicatorDto.IndicatorName, indicatorDto.IndicatorFormattedName,
                                canSetIndicatorName(indicator.IndicatorId, indicatorDto.IndicatorName, indicatorDto.IndicatorFormattedName));
                            await _sampleIndicatorRepository.UpdateAsync(indicator, autoSave: true);

                            // Move LaboratoryTaskIndicator when lab changes and status is Pending
                            if (oldLaboratoryId != indicatorDto.LaboratoryId
                                && oldLaboratoryId.HasValue && indicatorDto.LaboratoryId.HasValue)
                            {
                                var labTaskIndicator = await _laboratoryTaskIndicatorRepository.FirstOrDefaultAsync(
                                    lti => lti.TestRequestSampleIndicatorId == indicator.Id);

                                if (labTaskIndicator != null
                                    && labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Pending)
                                {
                                    var newLabId = indicatorDto.LaboratoryId.Value;

                                    // Find or create LaboratoryTask for the new lab
                                    var newLabTask = await _laboratoryTaskRepository.FirstOrDefaultAsync(
                                        t => t.TestRequestId == entity.Id && t.LaboratoryId == newLabId);

                                    if (newLabTask == null)
                                    {
                                        var laboratory = await _laboratoryRepository.GetAsync(newLabId);
                                        newLabTask = new LaboratoryTask(
                                            GuidGenerator.Create(),
                                            entity.Id,
                                            newLabId,
                                            entity.ContractNumber,
                                            1,
                                            laboratory.TechnicalManagerIds,
                                            indicator.TransferDate,
                                            indicator.RequestDate
                                        );
                                        newLabTask.SampleSentDate = entity.SampleSentDate;
                                        await Snapshot.SnapshotAsync(newLabTask);
                                        await _laboratoryTaskRepository.InsertAsync(newLabTask, autoSave: true);
                                    }

                                    // Move indicator to new task
                                    labTaskIndicator.LaboratoryTaskId = newLabTask.Id;
                                    await _laboratoryTaskIndicatorRepository.UpdateAsync(labTaskIndicator, autoSave: true);
                                }
                            }
                        }
                        else
                        {
                            // Create new indicator
                            var indicator = new TestRequestSampleIndicator(
                                GuidGenerator.Create(),
                                sample.Id,
                                indicatorDto.IndicatorId
                            );
                            indicator.UnitPrice = indicatorDto.UnitPrice;
                            indicator.OriginalUnitPrice = indicatorDto.OriginalUnitPrice;
                            indicator.Notes = indicatorDto.Notes;
                            indicator.TestMethodId = indicatorDto.TestMethodId;
                            indicator.SpecimenTypeId = indicatorDto.SpecimenTypeId;
                            indicator.TransferDate = indicatorDto.TransferDate;
                            indicator.RequestDate = indicatorDto.RequestDate;
                            // SentToDepartment không nhận từ FE - khi đọc DTO derive từ LaboratoryTaskIndicator
                            indicator.LaboratoryId = indicatorDto.LaboratoryId;
                            indicator.IsSubcontract = indicatorDto.IsSubcontract;
                            await Snapshot.SnapshotAsync(indicator);
                            await IndicatorNames.ApplyAsync(indicator, id,
                                indicatorDto.IndicatorName, indicatorDto.IndicatorFormattedName,
                                canSetIndicatorName(indicatorDto.IndicatorId, indicatorDto.IndicatorName, indicatorDto.IndicatorFormattedName));

                            await _sampleIndicatorRepository.InsertAsync(indicator, autoSave: true);
                        }
                        if (!indicatorDto.Id.HasValue || !costExcludedIndicatorIds.Contains(indicatorDto.Id.Value))
                        {
                            sampleIndicatorCost += indicatorDto.UnitPrice;
                        }
                    }
                }

                sample.TotalIndicatorCost = sampleIndicatorCost;
                await _sampleRepository.UpdateAsync(sample, autoSave: true);
                totalCost += sampleIndicatorCost;

                // Update sample attachments
                if (sampleDto.Attachments != null)
                {
                    // Get existing attachments
                    var existingAttachments = await _attachmentRepository.GetListAsync(a => a.TestRequestSampleId == sample.Id);
                    var existingFileIds = existingAttachments.Select(a => a.FileId).ToList();
                    var inputFileIds = sampleDto.Attachments.Select(a => a.FileId).ToList();

                    // Delete attachments not in input
                    foreach (var existingAttachment in existingAttachments)
                    {
                        if (!inputFileIds.Contains(existingAttachment.FileId))
                        {
                            await _attachmentRepository.DeleteAsync(existingAttachment);
                        }
                    }

                    // Add new attachments
                    foreach (var attachmentInput in sampleDto.Attachments)
                    {
                        if (!existingFileIds.Contains(attachmentInput.FileId))
                        {
                            // Check if FileId already exists globally (avoid duplicate key error)
                            var globalExisting = await _attachmentRepository.FirstOrDefaultAsync(a => a.FileId == attachmentInput.FileId);
                            if (globalExisting != null)
                            {
                                // Skip if already exists globally
                                continue;
                            }

                            var attachment = new TestRequestSampleAttachment(
                                GuidGenerator.Create(),
                                sample.Id,
                                attachmentInput.FileId,
                                attachmentInput.FileName,
                                $"uploads/samples/{attachmentInput.FileId}",
                                attachmentInput.FileSize
                            );
                            await _attachmentRepository.InsertAsync(attachment, autoSave: true);
                        }
                    }
                }
            }

            // Update total cost if changed (tổng chỉ tiêu + dịch vụ khác)
            totalCost += entity.OtherServiceCost;
            if (entity.TotalCost != totalCost)
            {
                entity.TotalCost = totalCost;
                await Repository.UpdateAsync(entity, autoSave: true);
            }
        }

        // Migrate mismatched LaboratoryTaskIndicator (SampleIndicator.LaboratoryId != Task.LaboratoryId)
        // Handles edge case: updateIndicatorsLaboratory saved but sendToQLKT didn't run
        var allLabTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == id);
        var hasMigration = false;

        foreach (var labTask in allLabTasks.ToList())
        {
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                ti => ti.LaboratoryTaskId == labTask.Id);

            foreach (var ti in taskIndicators)
            {
                if (ti.ApprovalStatus != IndicatorApprovalStatus.Pending
                    && ti.ApprovalStatus != IndicatorApprovalStatus.AcceptedForTesting)
                    continue;

                var si = await _sampleIndicatorRepository.FindAsync(ti.TestRequestSampleIndicatorId);
                if (si == null || !si.LaboratoryId.HasValue || si.LaboratoryId.Value == labTask.LaboratoryId)
                    continue;

                var targetLabId = si.LaboratoryId.Value;
                var targetTask = allLabTasks.FirstOrDefault(t => t.LaboratoryId == targetLabId);

                if (targetTask == null)
                {
                    var laboratory = await _laboratoryRepository.GetAsync(targetLabId);
                    targetTask = new LaboratoryTask(
                        GuidGenerator.Create(),
                        id,
                        targetLabId,
                        entity.ContractNumber,
                        1,
                        laboratory.TechnicalManagerIds,
                        si.TransferDate,
                        si.RequestDate
                    );
                    targetTask.SampleSentDate = entity.SampleSentDate;
                    await Snapshot.SnapshotAsync(targetTask);
                    await _laboratoryTaskRepository.InsertAsync(targetTask, autoSave: true);
                    allLabTasks.Add(targetTask);
                }

                ti.LaboratoryTaskId = targetTask.Id;
                await _laboratoryTaskIndicatorRepository.UpdateAsync(ti, autoSave: true);
                hasMigration = true;
            }
        }

        // Recalculate TotalSampleCount + delete empty tasks
        if (hasMigration)
        {
            allLabTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == id);
        }
        foreach (var labTask in allLabTasks)
        {
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                ti => ti.LaboratoryTaskId == labTask.Id);

            if (taskIndicators.Count == 0)
            {
                await _laboratoryTaskRepository.DeleteAsync(labTask, autoSave: true);
                continue;
            }

            var distinctSampleIds = new HashSet<Guid>();
            foreach (var ti in taskIndicators)
            {
                var si = await _sampleIndicatorRepository.FindAsync(ti.TestRequestSampleIndicatorId);
                if (si != null) distinctSampleIds.Add(si.TestRequestSampleId);
            }
            if (labTask.TotalSampleCount != distinctSampleIds.Count)
            {
                labTask.TotalSampleCount = distinctSampleIds.Count;
                await _laboratoryTaskRepository.UpdateAsync(labTask, autoSave: true);
            }
        }

        // Xoá chỉ tiêu từ chối TN đã KH xác nhận: phòng đã tính lại trạng thái lúc xoá, phòng rỗng đã dọn ở trên
        // → phiếu đang "Chờ KH xác nhận" tính lại theo các phòng còn lại
        if (deletedConfirmedRejected)
        {
            await UpdateTestRequestStatusFromTasksAsync(entity);
        }

        // Sync RequestCompletionDate on LaboratoryTasks & QualityManagementTasks
        await SyncRequestCompletionDateAsync(id);

        return await GetAsync(id);
    }

    private async Task<string> GenerateRequestNumberAsync()
    {
        // Disable soft delete filter to include deleted records (avoid duplicate codes)
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var prefix = _codeGenerator.GetTodayPrefix("REQ");
            var count = await Repository.CountAsync(x => x.RequestNumber.StartsWith(prefix));
            return _codeGenerator.GenerateCodeWithDate("REQ", count);
        }
    }

    /// <summary>
    /// Đổi số HĐ và tiền tố mã mẫu "&lt;số cũ&gt;/001" theo số mới.
    /// </summary>
    internal static void ReplaceContractNumber(CreateTestRequestDto dto, string oldNumber, string newNumber)
    {
        dto.ContractNumber = newNumber;

        var oldPrefix = oldNumber + "/";
        foreach (var sample in dto.Samples ?? new())
        {
            if (sample.SampleCode != null && sample.SampleCode.StartsWith(oldPrefix, StringComparison.Ordinal))
            {
                sample.SampleCode = newNumber + "/" + sample.SampleCode[oldPrefix.Length..];
            }
        }
    }

    /// <summary>
    /// Cấp Số HĐ tiếp theo dạng YYMM-xxxx (xem <see cref="ContractNumberSequence"/>).
    /// Đếm riêng từng chi nhánh nhờ global filter chi nhánh của query. Phiếu cũ dạng số thuần (26338...) giữ nguyên.
    /// </summary>
    public async Task<string> GenerateContractNumberAsync()
    {
        var prefix = ContractNumberSequence.GetPrefix(DateTimeOffset.UtcNow);

        var query = await Repository.GetQueryableAsync();
        var existingNumbers = await AsyncExecuter.ToListAsync(
            query.Where(x => x.ContractNumber != null && x.ContractNumber.StartsWith(prefix))
                 .Select(x => x.ContractNumber));

        return ContractNumberSequence.Next(prefix, existingNumbers);
    }

    private static bool IsDuplicateKeyException(Exception ex)
    {
        if (ex.GetType().Name == "DbUpdateException")
        {
            var innerMessage = ex.InnerException?.Message ?? string.Empty;
            if (innerMessage.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
                innerMessage.Contains("23505", StringComparison.OrdinalIgnoreCase) ||
                innerMessage.Contains("unique constraint", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return ex.InnerException != null && IsDuplicateKeyException(ex.InnerException);
    }

    private static bool IsContractNumberDuplicateException(Exception ex)
    {
        if (!IsDuplicateKeyException(ex))
        {
            return false;
        }

        var fullMessage = ex.ToString();
        return fullMessage.Contains("ContractNumber", StringComparison.OrdinalIgnoreCase) ||
               fullMessage.Contains("AppTestRequests", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Check if Organization exists by name, create if not exists
    /// </summary>
    private async Task EnsureOrganizationExistsAsync(
        string customerName,
        string? provinceCode = null,
        string? wardCode = null,
        string? address = null,
        string? taxCode = null,
        string? contactPerson = null,
        string? phone = null)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            return;
        }

        var normalizedName = customerName.Trim();
        var exists = await _organizationRepository.AnyAsync(o => o.Name.ToLower() == normalizedName.ToLower());

        if (!exists)
        {
            var organization = new Organization(GuidGenerator.Create(), normalizedName);
            organization.ProvinceCode = provinceCode ?? string.Empty;
            organization.WardCode = wardCode ?? string.Empty;
            organization.Address = address ?? string.Empty;
            organization.TaxCode = taxCode;
            organization.ContactPerson = contactPerson ?? string.Empty;
            organization.Phone = phone ?? string.Empty;
            await _organizationRepository.InsertAsync(organization, autoSave: true);
        }
    }

    /// <summary>
    /// Resolve SpecimenType name to ID (case-insensitive)
    /// Creates new SpecimenType if not exists
    /// Priority: specimenTypeName > specimenTypeId (user can change specimen type by entering new name)
    /// </summary>
    /// <param name="specimenTypeName">Name of the specimen type (prioritized if provided)</param>
    /// <param name="existingSpecimenTypeId">Existing specimen type ID (used as fallback if name is empty)</param>
    /// <returns>SpecimenType ID or null if both are empty</returns>
    private async Task<Guid?> ResolveSpecimenTypeIdAsync(string? specimenTypeName, Guid? existingSpecimenTypeId)
    {
        // If specimenTypeName is provided, use it to resolve (allows user to change specimen type)
        if (!string.IsNullOrWhiteSpace(specimenTypeName))
        {
            var normalizedName = specimenTypeName.Trim();

            // Try to find existing SpecimenType by name (case-insensitive)
            // Load all and filter in memory to avoid ToLower() translation issues
            var allSpecimenTypes = await _specimenTypeRepository.GetListAsync();
            var existingSpecimenType = allSpecimenTypes.FirstOrDefault(
                st => st.Name.Equals(normalizedName, StringComparison.OrdinalIgnoreCase));

            if (existingSpecimenType != null)
            {
                return existingSpecimenType.Id;
            }

            // Create new SpecimenType with auto-generated code
            // Use retry logic to handle race condition with unique constraint
            const int maxRetries = 3;
            for (int retry = 0; retry < maxRetries; retry++)
            {
                try
                {
                    var newCode = await GenerateSpecimenTypeCodeAsync();
                    var newSpecimenType = new SpecimenType(GuidGenerator.Create(), newCode, normalizedName);
                    await _specimenTypeRepository.InsertAsync(newSpecimenType, autoSave: true);
                    return newSpecimenType.Id;
                }
                catch (Exception ex) when (ex.InnerException?.Message?.Contains("duplicate key") == true ||
                                          ex.InnerException?.Message?.Contains("unique constraint") == true ||
                                          ex.Message?.Contains("duplicate key") == true ||
                                          ex.Message?.Contains("unique constraint") == true)
                {
                    // Duplicate code - retry with new code
                    if (retry == maxRetries - 1)
                    {
                        throw; // Last retry failed, rethrow
                    }
                    await Task.Delay(100 * (retry + 1)); // Small delay before retry
                }
            }
        }

        // Fallback to existing ID if no name provided
        if (existingSpecimenTypeId.HasValue)
        {
            return existingSpecimenTypeId;
        }

        return null;
    }

    /// <summary>
    /// Generate unique code for new SpecimenType (LM001, LM002, etc.)
    /// </summary>
    private async Task<string> GenerateSpecimenTypeCodeAsync()
    {
        const string prefix = "LM";
        var allSpecimenTypes = await _specimenTypeRepository.GetListAsync();
        var maxNumber = 0;

        foreach (var specimenType in allSpecimenTypes)
        {
            if (!string.IsNullOrEmpty(specimenType.Code) && specimenType.Code.StartsWith(prefix))
            {
                var numberPart = specimenType.Code.Substring(prefix.Length);
                if (int.TryParse(numberPart, out var number) && number > maxNumber)
                {
                    maxNumber = number;
                }
            }
        }

        // Add random suffix to avoid race condition
        var timestamp = DateTime.UtcNow.Ticks % 1000;
        return $"{prefix}{(maxNumber + 1):D3}";
    }

    /// <summary>
    /// Auto-create LaboratoryTask records grouped by Laboratory when TestRequest is sent to QLKT
    /// </summary>
    private async Task CreateLaboratoryTasksAsync(TestRequest testRequest)
    {
        // Get all samples for this TestRequest
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequest.Id);

        if (!samples.Any())
        {
            return;
        }

        // Get already-sent indicator IDs (exist in LaboratoryTaskIndicator) to skip them
        var existingTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == testRequest.Id);
        var alreadySentIndicatorIds = new HashSet<Guid>();
        foreach (var task in existingTasks)
        {
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                ti => ti.LaboratoryTaskId == task.Id);
            foreach (var ti in taskIndicators)
            {
                alreadySentIndicatorIds.Add(ti.TestRequestSampleIndicatorId);
            }
        }

        // Chỉ tiêu phụ chưa gửi → luôn theo phòng của chỉ tiêu cha (không lấy khoa mặc định riêng của chỉ tiêu phụ)
        var requestSampleIds = samples.Select(s => s.Id).ToList();
        var allSampleIndicators = await _sampleIndicatorRepository.GetListAsync(
            si => requestSampleIds.Contains(si.TestRequestSampleId));
        await AlignSubIndicatorLabsToParentAsync(
            allSampleIndicators.Where(si => !alreadySentIndicatorIds.Contains(si.Id)).ToList(),
            allSampleIndicators);

        // Detect and move LaboratoryTaskIndicator records whose SampleIndicator.LaboratoryId has changed
        var tasksNeedingRecalculation = new HashSet<Guid>();
        foreach (var existingTask in existingTasks)
        {
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                ti => ti.LaboratoryTaskId == existingTask.Id);

            foreach (var ti in taskIndicators)
            {
                var sampleIndicator = await _sampleIndicatorRepository.FindAsync(ti.TestRequestSampleIndicatorId);
                if (sampleIndicator == null || !sampleIndicator.LaboratoryId.HasValue ||
                    sampleIndicator.LaboratoryId.Value == existingTask.LaboratoryId)
                    continue;

                // Lab has changed - move this LaboratoryTaskIndicator to the correct task
                var targetLabId = sampleIndicator.LaboratoryId.Value;
                var targetTask = existingTasks.FirstOrDefault(t => t.LaboratoryId == targetLabId);

                if (targetTask != null)
                {
                    ti.LaboratoryTaskId = targetTask.Id;
                    await _laboratoryTaskIndicatorRepository.UpdateAsync(ti, autoSave: true);
                    tasksNeedingRecalculation.Add(targetTask.Id);
                }
                else
                {
                    // Target task doesn't exist yet - remove from current task and let it be recreated below
                    await _laboratoryTaskIndicatorRepository.DeleteAsync(ti, autoSave: true);
                    alreadySentIndicatorIds.Remove(ti.TestRequestSampleIndicatorId);
                }
                tasksNeedingRecalculation.Add(existingTask.Id);
            }
        }

        // Recalculate TotalSampleCount for affected tasks
        foreach (var taskId in tasksNeedingRecalculation)
        {
            var affectedTask = existingTasks.First(t => t.Id == taskId);
            var currentIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                ti => ti.LaboratoryTaskId == taskId);
            var sampleIds = new HashSet<Guid>();
            foreach (var ti in currentIndicators)
            {
                var si = await _sampleIndicatorRepository.FindAsync(ti.TestRequestSampleIndicatorId);
                if (si != null) sampleIds.Add(si.TestRequestSampleId);
            }
            affectedTask.TotalSampleCount = sampleIds.Count;
            await _laboratoryTaskRepository.UpdateAsync(affectedTask, autoSave: true);
        }

        // Group indicators by LaboratoryId
        var indicatorsByLab = new Dictionary<Guid, List<(Guid SampleIndicatorId, Guid SampleId, DateTime? TransferDate, DateTime? RequestDate, Guid? TestMethodId, bool IsSharedSample, Guid IndicatorId, Guid? SpecimenTypeId)>>();

        // Track which samples are shared samples and which labs they have
        var sharedSampleLabs = new Dictionary<Guid, HashSet<Guid>>(); // SampleId -> Set of LabIds

        foreach (var sample in samples)
        {
            var indicators = await _sampleIndicatorRepository.GetListAsync(
                i => i.TestRequestSampleId == sample.Id && i.LaboratoryId.HasValue);

            foreach (var indicator in indicators)
            {
                // Skip indicators that are already sent (exist in LaboratoryTaskIndicator)
                if (alreadySentIndicatorIds.Contains(indicator.Id))
                {
                    continue;
                }

                var labId = indicator.LaboratoryId!.Value;
                if (!indicatorsByLab.ContainsKey(labId))
                {
                    indicatorsByLab[labId] = new List<(Guid, Guid, DateTime?, DateTime?, Guid?, bool, Guid, Guid?)>();
                }

                indicatorsByLab[labId].Add((indicator.Id, sample.Id, indicator.TransferDate, indicator.RequestDate, indicator.TestMethodId, sample.IsSharedSample, indicator.IndicatorId, sample.SpecimenTypeId));

                // Track labs for shared samples
                if (sample.IsSharedSample)
                {
                    if (!sharedSampleLabs.ContainsKey(sample.Id))
                    {
                        sharedSampleLabs[sample.Id] = new HashSet<Guid>();
                    }
                    sharedSampleLabs[sample.Id].Add(labId);
                }
            }
        }

        // Nếu không có indicators mới để gửi (tất cả đã gửi), return early
        if (!indicatorsByLab.Any())
        {
            return;
        }

        // Identify Microbiology Lab (Lab Vi Sinh) - Priority lab for shared samples
        // Check by Code = "LVS" or Name contains "Vi sinh" (case-insensitive)
        Guid? microbiologyLabId = null;
        foreach (var labId in indicatorsByLab.Keys)
        {
            var lab = await _laboratoryRepository.GetAsync(labId);
            var labDept = await _departmentRepository.GetAsync(lab.DepartmentId);
            var labName = labDept.Name;
            if (lab.Code?.Equals("LVS", StringComparison.OrdinalIgnoreCase) == true ||
                labName.Contains("Vi sinh", StringComparison.OrdinalIgnoreCase) ||
                labName.Contains("Vi Sinh", StringComparison.OrdinalIgnoreCase))
            {
                microbiologyLabId = labId;
                break;
            }
        }

        // Validate shared samples: If marked as shared but only has 1 lab, auto-correct
        foreach (var (sampleId, labIds) in sharedSampleLabs)
        {
            if (labIds.Count < 2)
            {
                // Auto-correct: Set IsSharedSample = false
                var sample = samples.First(s => s.Id == sampleId);
                sample.IsSharedSample = false;
                await _sampleRepository.UpdateAsync(sample, autoSave: true);
            }
        }

        // Store created/existing tasks for linking PriorLabTaskId
        var createdTasks = new Dictionary<Guid, LaboratoryTask>(); // LabId -> Task

        // Create or reuse LaboratoryTask for each Laboratory
        foreach (var (labId, indicatorList) in indicatorsByLab)
        {
            var laboratory = await _laboratoryRepository.GetAsync(labId);

            // Check if this task has shared sample indicators
            var hasSharedSample = indicatorList.Any(i => i.IsSharedSample);
            var isSharedSampleTask = hasSharedSample && microbiologyLabId.HasValue;

            // Lab Hóa can work in parallel with Lab Vi Sinh - no blocking
            // PriorLabTaskId is still set for tracking sample transfer

            // Kiểm tra xem đã có LaboratoryTask cho TestRequest + Lab này chưa
            var existingTask = existingTasks.FirstOrDefault(t => t.LaboratoryId == labId);
            LaboratoryTask task;

            if (existingTask != null)
            {
                // Gộp vào task đã có - cập nhật SampleCount
                task = existingTask;
                var allSampleIds = new HashSet<Guid>();

                // Lấy sample IDs từ indicators hiện có trong task
                var currentTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                    ti => ti.LaboratoryTaskId == task.Id);
                foreach (var ti in currentTaskIndicators)
                {
                    var sampleIndicator = await _sampleIndicatorRepository.FindAsync(ti.TestRequestSampleIndicatorId);
                    if (sampleIndicator != null)
                    {
                        allSampleIds.Add(sampleIndicator.TestRequestSampleId);
                    }
                }

                // Thêm sample IDs từ indicators mới
                foreach (var ind in indicatorList)
                {
                    allSampleIds.Add(ind.SampleId);
                }

                task.TotalSampleCount = allSampleIds.Count;
                // New indicators require QLKT re-evaluation regardless of current task status
                task.Status = LaboratoryTaskStatus.UnderEvaluation;
                await _laboratoryTaskRepository.UpdateAsync(task, autoSave: true);
            }
            else
            {
                // Tạo task mới
                var sampleCount = indicatorList.Select(i => i.SampleId).Distinct().Count();
                var firstIndicator = indicatorList.First();

                task = new LaboratoryTask(
                    GuidGenerator.Create(),
                    testRequest.Id,
                    labId,
                    testRequest.ContractNumber,
                    sampleCount,
                    laboratory.TechnicalManagerIds,
                    firstIndicator.TransferDate,
                    firstIndicator.RequestDate
                );

                // Set shared sample flags - Lab Hóa không bị block, có thể làm song song
                task.IsSharedSampleTask = isSharedSampleTask;
                // IsWaitingForPriorLab = false - Lab Hóa làm song song với Vi Sinh
                // Status không cần set WaitingSharedSample - mặc định là UnderEvaluation

                // Set SampleSentDate from TestRequest so task page can display the send date
                task.SampleSentDate = testRequest.SampleSentDate;
                await Snapshot.SnapshotAsync(task);

                await _laboratoryTaskRepository.InsertAsync(task, autoSave: true);
            }

            createdTasks[labId] = task;

            // Create junction records linking LaboratoryTask to TestRequestSampleIndicator
            foreach (var indicator in indicatorList)
            {
                var taskIndicator = new LaboratoryTaskIndicator(
                    GuidGenerator.Create(),
                    task.Id,
                    indicator.SampleIndicatorId
                );

                // Lab Hóa làm song song - không cần set IsWaitingForSharedSample = true

                // Copy TestMethodId and Unit from TestRequestSampleIndicator if available
                if (indicator.TestMethodId.HasValue)
                {
                    taskIndicator.MethodId = indicator.TestMethodId;
                    var testMethod = await _testMethodRepository.FindAsync(indicator.TestMethodId.Value);
                    if (testMethod != null)
                    {
                        var tmi = await _testMethodIndicatorRepository.FirstOrDefaultAsync(x =>
                            x.TestMethodId == testMethod.Id && x.IndicatorId == indicator.IndicatorId);
                        taskIndicator.Unit = tmi?.FormattedUnit ?? tmi?.Unit
                            ?? testMethod.FormattedUnit ?? testMethod.Unit ?? "";
                    }
                }

                // Auto-set StandardId - lookup first standard for this indicator + method + specimenType
                var standardIndicator = await _standardIndicatorRepository.FirstOrDefaultAsync(
                    si => si.IndicatorId == indicator.IndicatorId
                          && si.IsActive
                          && (!indicator.TestMethodId.HasValue || si.TestMethodId == indicator.TestMethodId.Value)
                          && (!indicator.SpecimenTypeId.HasValue || !si.SpecimenTypeId.HasValue || si.SpecimenTypeId == indicator.SpecimenTypeId.Value));
                if (standardIndicator != null)
                {
                    taskIndicator.StandardId = standardIndicator.StandardId;
                }

                await Snapshot.SnapshotAsync(taskIndicator);
                await _laboratoryTaskIndicatorRepository.InsertAsync(taskIndicator, autoSave: true);
            }
        }

        // Link PriorLabTaskId for non-microbiology tasks (for sample transfer tracking)
        if (microbiologyLabId.HasValue && createdTasks.ContainsKey(microbiologyLabId.Value))
        {
            var microbiologyTask = createdTasks[microbiologyLabId.Value];
            foreach (var (labId, task) in createdTasks)
            {
                // Link all non-Vi Sinh shared sample tasks to Vi Sinh task for tracking
                if (task.IsSharedSampleTask && labId != microbiologyLabId && !task.PriorLabTaskId.HasValue)
                {
                    task.PriorLabTaskId = microbiologyTask.Id;
                    await _laboratoryTaskRepository.UpdateAsync(task, autoSave: true);
                }
            }
        }

        // Final safety net: recalculate TotalSampleCount for ALL tasks of this test request
        // Delete tasks that have no indicators left (all moved to another lab)
        var allTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == testRequest.Id);
        foreach (var t in allTasks)
        {
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                ti => ti.LaboratoryTaskId == t.Id);

            if (taskIndicators.Count == 0)
            {
                await _laboratoryTaskRepository.DeleteAsync(t, autoSave: true);
                continue;
            }

            var distinctSampleIds = new HashSet<Guid>();
            foreach (var ti in taskIndicators)
            {
                var si = await _sampleIndicatorRepository.FindAsync(ti.TestRequestSampleIndicatorId);
                if (si != null) distinctSampleIds.Add(si.TestRequestSampleId);
            }
            if (t.TotalSampleCount != distinctSampleIds.Count)
            {
                t.TotalSampleCount = distinctSampleIds.Count;
                await _laboratoryTaskRepository.UpdateAsync(t, autoSave: true);
            }
        }
    }

    /// <summary>
    /// Sếp chốt: chỉ tiêu QLKT từ chối TN đã được KH xác nhận thì cho xoá hẳn khỏi phiếu
    /// (mất khỏi phiếu TN in ra; tiền đã được trừ từ lúc KH xác nhận). Ảnh/ghi chú đi kèm xoá theo (cascade);
    /// công việc rỗng được dọn ở cuối UpdateAsync. Công việc còn chỉ tiêu thì tính lại trạng thái
    /// (vd "Chấp nhận 1 phần" → "Chấp nhận TN" khi xoá hết chỉ tiêu bị từ chối).
    /// </summary>
    private async Task DeleteConfirmedRejectedIndicatorAsync(
        LaboratoryTaskIndicator labTaskIndicator, TestRequestSampleIndicator sampleIndicator)
    {
        await _laboratoryTaskIndicatorRepository.DeleteAsync(labTaskIndicator, autoSave: true);
        await _sampleIndicatorRepository.DeleteAsync(sampleIndicator, autoSave: true);

        var task = await _laboratoryTaskRepository.FindAsync(labTaskIndicator.LaboratoryTaskId);
        if (task == null)
        {
            return;
        }

        var refreshed = await TaskStatusRefresher.CalculateAsync(task);
        if (refreshed != task.Status)
        {
            task.Status = refreshed;
            await _laboratoryTaskRepository.UpdateAsync(task, autoSave: true);
        }
    }

    #region Status Validation Helpers

    /// <summary>
    /// Check if full edit is allowed (all fields)
    /// [TEMPORARY] KH yêu cầu cho phép edit tất cả trạng thái trừ Completed & Cancelled
    /// </summary>
    private bool CanEditFullInfo(TestRequestStatus status)
    {
        // [OLD LOGIC] New, PendingPayment, Paid can be fully edited
        // return status == TestRequestStatus.New ||
        //        status == TestRequestStatus.PendingPayment ||
        //        status == TestRequestStatus.Paid;

        // [TEMPORARY] Cho phép edit tất cả trạng thái trừ Completed & Cancelled
        return status != TestRequestStatus.Completed &&
               status != TestRequestStatus.Cancelled;
    }

    /// <summary>
    /// Check if limited edit is allowed (some fields locked)
    /// [TEMPORARY] Tạm tắt - không cần approval, edit trực tiếp
    /// </summary>
    private bool CanEditLimitedInfo(TestRequestStatus status)
    {
        // [OLD LOGIC] For SampleSent and InProgress: limited edit with QLCL approval required
        // return status == TestRequestStatus.SampleSent || status == TestRequestStatus.InProgress;

        // [TEMPORARY] Không cần limited edit nữa
        return false;
    }

    /// <summary>
    /// Check if delete is allowed
    /// New, PendingPayment, Paid can be deleted
    /// </summary>
    private bool CanDelete(TestRequestStatus status)
    {
        return status == TestRequestStatus.New ||
               status == TestRequestStatus.PendingPayment ||
               status == TestRequestStatus.Paid;
    }

    /// <summary>
    /// Get status label for error messages
    /// </summary>
    private string GetStatusLabel(TestRequestStatus status)
    {
        return status switch
        {
            TestRequestStatus.New => "Mới",
            TestRequestStatus.PendingPayment => "Chờ thanh toán",
            TestRequestStatus.Paid => "Đã thanh toán",
            TestRequestStatus.SampleSent => "Đã gửi mẫu",
            TestRequestStatus.InProgress => "Đang thử nghiệm",
            TestRequestStatus.PendingChangeApproval => "Chờ phê duyệt thay đổi",
            TestRequestStatus.PendingApproval => "Chờ phê duyệt",
            TestRequestStatus.Approved => "Đã phê duyệt",
            TestRequestStatus.ResultSent => "Gửi khách hàng",
            TestRequestStatus.Completed => "Hoàn thành",
            TestRequestStatus.Cancelled => "Hủy phiếu yêu cầu",
            _ => status.ToString()
        };
    }

    /// <summary>
    /// Validate that locked fields are not changed when in limited edit mode
    /// </summary>
    private void ValidateLimitedUpdate(TestRequest entity, UpdateTestRequestDto input)
    {
        var errors = new List<string>();

        // Check locked fields
        if (!StringEquals(entity.ContractNumber, input.ContractNumber))
            errors.Add("Số hợp đồng");
        if (!DateEquals(entity.ContractDate, input.ContractDate))
            errors.Add("Ngày hợp đồng");
        if (!StringEquals(entity.CustomerName, input.CustomerName))
            errors.Add("Tên khách hàng");
        if (!StringEquals(entity.Address, input.Address))
            errors.Add("Địa chỉ");
        if (!StringEquals(entity.TaxCode, input.TaxCode))
            errors.Add("Mã số thuế");
        if (!StringEquals(entity.ContactPerson, input.ContactPerson))
            errors.Add("Người liên hệ");
        if (!StringEquals(entity.Phone, input.Phone))
            errors.Add("Số điện thoại");
        if (!StringEquals(entity.ProvinceCode, input.ProvinceCode))
            errors.Add("Tỉnh/Thành phố");
        if (!StringEquals(entity.DistrictCode, input.DistrictCode))
            errors.Add("Quận/Huyện");
        if (!StringEquals(entity.WardCode, input.WardCode))
            errors.Add("Phường/Xã");

        if (errors.Any())
        {
            throw new Common.Exceptions.InvalidOperationException(
                $"Không thể thay đổi các trường sau khi đang thử nghiệm: {string.Join(", ", errors)}", "fields"
            );
        }
    }

    /// <summary>
    /// Compare two nullable strings safely (null == "" == null)
    /// </summary>
    private static bool StringEquals(string? a, string? b)
    {
        return string.Equals(a ?? "", b ?? "", StringComparison.Ordinal);
    }

    /// <summary>
    /// Compare two nullable DateTimes by date only (ignoring time and timezone)
    /// </summary>
    private static bool DateEquals(DateTime? a, DateTime? b)
    {
        if (a == null && b == null) return true;
        if (a == null || b == null) return false;
        // Compare dates only (year, month, day)
        return a.Value.Date == b.Value.Date;
    }

    /// <summary>
    /// Determine the appropriate TestRequestStatus based on indicator approval statuses.
    /// Returns Completed if all indicators are approved or cancelled.
    /// Otherwise returns status based on priority:
    /// 1. Approved (if any indicator is approved)
    /// 2. PendingApproval (if any indicator is entered/waiting for approval)
    /// 3. InProgress (if any indicator is pending/testing)
    /// 4. SampleSent (fallback)
    /// </summary>
    private async Task<TestRequestStatus> DetermineStatusBasedOnIndicatorsAsync(Guid testRequestId)
    {
        // Get all sample IDs for this test request
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequestId && !s.IsCancelled);
        var sampleIds = samples.Select(s => s.Id).ToList();

        if (!sampleIds.Any())
        {
            // No samples - can complete
            return TestRequestStatus.Completed;
        }

        // Get all sample indicators for these samples
        var sampleIndicatorIds = await _sampleIndicatorRepository.GetListAsync(si => sampleIds.Contains(si.TestRequestSampleId));
        var sampleIndicatorIdList = sampleIndicatorIds.Select(si => si.Id).ToList();

        if (!sampleIndicatorIdList.Any())
        {
            // No indicators - can complete
            return TestRequestStatus.Completed;
        }

        // Get all laboratory task indicators for these sample indicators
        var labTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            lti => sampleIndicatorIdList.Contains(lti.TestRequestSampleIndicatorId));

        if (!labTaskIndicators.Any())
        {
            // No lab task indicators - can complete (samples haven't been sent to labs yet)
            return TestRequestStatus.Completed;
        }

        // Get all quality management indicators for the lab task indicators that were sent to QLCL
        var labTaskIndicatorIds = labTaskIndicators
            .Where(lti => lti.IsSentToQuality)
            .Select(lti => lti.Id)
            .ToList();

        var qualityIndicators = labTaskIndicatorIds.Any()
            ? await _qualityIndicatorRepository.GetListAsync(qi => labTaskIndicatorIds.Contains(qi.LaboratoryTaskIndicatorId))
            : new List<QualityManagementIndicator>();

        // Create a lookup for quick access to quality indicator status
        var qualityIndicatorLookup = qualityIndicators.ToDictionary(qi => qi.LaboratoryTaskIndicatorId, qi => qi);

        // Check indicator statuses
        var hasApproved = false;
        var hasEntered = false;
        var hasPending = false;
        var allCompletedOrCancelled = true;

        foreach (var indicator in labTaskIndicators)
        {
            switch (indicator.ApprovalStatus)
            {
                case IndicatorApprovalStatus.Approved:
                    // QLKT đã duyệt - kiểm tra đã gửi sang QLCL chưa
                    if (!indicator.IsSentToQuality)
                    {
                        // QLKT duyệt nhưng chưa gửi sang QLCL - chưa hoàn thành
                        allCompletedOrCancelled = false;
                        hasApproved = true;
                        continue;
                    }

                    // Đã gửi sang QLCL - kiểm tra QLCL đã duyệt và gửi kết quả chưa
                    if (qualityIndicatorLookup.TryGetValue(indicator.Id, out var qualityIndicator))
                    {
                        // Kiểm tra QLCL đã duyệt chưa
                        if (qualityIndicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
                        {
                            // QLCL chưa duyệt - chưa hoàn thành
                            allCompletedOrCancelled = false;
                            hasApproved = true;
                            continue;
                        }

                        // QLCL đã duyệt - kiểm tra đã gửi kết quả chưa (kiểm tra ở cấp indicator)
                        if (!qualityIndicator.IsResultSent)
                        {
                            // QLCL duyệt nhưng chưa gửi kết quả - chưa hoàn thành
                            allCompletedOrCancelled = false;
                            hasApproved = true;
                            continue;
                        }
                    }
                    hasApproved = true;
                    break;
                case IndicatorApprovalStatus.Entered:
                    hasEntered = true;
                    allCompletedOrCancelled = false;
                    break;
                case IndicatorApprovalStatus.Pending:
                    hasPending = true;
                    allCompletedOrCancelled = false;
                    break;
                case IndicatorApprovalStatus.Rejected:
                    // Rejected counts as not completed
                    allCompletedOrCancelled = false;
                    break;
                case IndicatorApprovalStatus.CustomerCancelled:
                    // Customer cancelled is considered completed (no action needed)
                    break;
            }
        }

        // If all indicators are approved (including QLCL approval) or cancelled, allow completion
        if (allCompletedOrCancelled)
        {
            return TestRequestStatus.Completed;
        }

        // Determine previous status based on priority
        if (hasApproved)
        {
            return TestRequestStatus.Approved;
        }
        if (hasEntered)
        {
            return TestRequestStatus.PendingApproval;
        }
        if (hasPending)
        {
            return TestRequestStatus.InProgress;
        }

        // Fallback to SampleSent
        return TestRequestStatus.SampleSent;
    }

    #endregion

    #region Status Transition Methods

    /// <summary>
    /// When printing test request form - log and verify status
    /// In new flow: print is allowed when status = Paid
    /// </summary>
    public async Task PrintTestRequestAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        Logger.LogInformation("PrintTestRequestAsync: TestRequest {Id}, Status = {Status}, CreatorId = {CreatorId}",
            id, entity.Status, entity.CreatorId);

        // In new flow, printing is available when Paid
        // We don't change status here, just log that printing occurred
        // Status changes: Paid → (gửi mẫu) → SampleSent
    }

    /// <summary>
    /// When user confirms sample sent - update status to SampleSent
    /// Also creates LaboratoryTasks for all samples grouped by Laboratory
    /// </summary>
    public async Task SendSampleAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        // Không còn kiểm tra trạng thái Paid - cho phép gửi mẫu từ nhiều trạng thái

        entity.Status = TestRequestStatus.SampleSent;
        entity.SampleSentDate = Clock.Now; // Lưu ngày gửi mẫu (ngày lưu kho)
        entity.SampleSentByUserId = _currentUser.Id;
        entity.SampleSentByUserName = _currentUser.Name ?? _currentUser.UserName;
        await Repository.UpdateAsync(entity);

        // Update SampleSentDate for all existing LaboratoryTasks of this TestRequest
        var existingTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == entity.Id);
        // #14: phòng đã nhận mẫu từ lần gửi trước → không báo "Mẫu mới cần thử nghiệm" lại
        var alreadySentTaskIds = existingTasks.Where(t => t.SampleSentDate.HasValue).Select(t => t.Id).ToHashSet();
        foreach (var t in existingTasks)
        {
            t.SampleSentDate = entity.SampleSentDate;
            await _laboratoryTaskRepository.UpdateAsync(t, autoSave: true);
        }

        // Create LaboratoryTasks grouped by Laboratory when sample is sent
        await CreateLaboratoryTasksAsync(entity);

        // Notify QLKT about sample sent (Case 2) — chỉ phòng chưa nhận mẫu lần nào
        await NotifyTechnicalManagersOnSampleSentAsync(entity, alreadySentTaskIds);
    }

    /// <summary>
    /// When QLKT assigns method + technician - update status to InProgress
    /// Called from LaboratoryTaskAppService.AssignSampleIndicatorsAsync
    /// Now transitions from SampleSent (instead of Pending) to InProgress
    /// </summary>
    public async Task UpdateToInProgressAsync(Guid testRequestId)
    {
        var entity = await Repository.GetAsync(testRequestId);

        // In new flow: SampleSent → InProgress when QLKT assigns PP + KTV
        if (entity.Status == TestRequestStatus.SampleSent)
        {
            entity.Status = TestRequestStatus.InProgress;
            entity.InProgressDate = Clock.Now;
            entity.InProgressByUserId = _currentUser.Id;
            entity.InProgressByUserName = _currentUser.Name ?? _currentUser.UserName;
            await Repository.UpdateAsync(entity);
        }
    }

    /// <summary>
    /// When printing test result form - update status to PendingApproval
    /// In new flow, this is triggered directly from InProgress status
    /// </summary>
    public async Task UpdateToPendingApprovalAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status == TestRequestStatus.InProgress)
        {
            entity.Status = TestRequestStatus.PendingApproval;
            entity.PendingApprovalDate = Clock.Now;
            entity.PendingApprovalByUserId = _currentUser.Id;
            entity.PendingApprovalByUserName = _currentUser.Name ?? _currentUser.UserName;
            await Repository.UpdateAsync(entity);
        }
    }

    /// <summary>
    /// When leader approves - update status to Approved
    /// </summary>
    public async Task ApproveAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status != TestRequestStatus.PendingApproval)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể phê duyệt khi trạng thái là 'Chờ Phê duyệt'", "status");
        }

        entity.Status = TestRequestStatus.Approved;
        entity.ApprovedDate = Clock.Now;
        entity.ApprovedByUserId = _currentUser.Id;
        entity.ApprovedByUserName = _currentUser.Name ?? _currentUser.UserName;
        await Repository.UpdateAsync(entity);
    }

    /// <summary>
    /// QLCL từ chối kết quả: PendingApproval → InProgress
    /// Trả lại cho QLKT xem xét
    /// </summary>
    public async Task RejectResultAsync(Guid id, string reason)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status != TestRequestStatus.PendingApproval)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể từ chối kết quả khi trạng thái là 'Chờ Phê duyệt'", "status");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationException("reason", "Vui lòng nhập lý do từ chối");
        }

        // Update TestRequest status back to InProgress for QLKT to review
        entity.Status = TestRequestStatus.InProgress;
        entity.ResultRejectionReason = reason;
        await Repository.UpdateAsync(entity);

        // Also update all LaboratoryTask status - recalculate based on indicator status
        var laboratoryTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == id);
        foreach (var task in laboratoryTasks)
        {
            // Only update tasks that have sent results (SentToQuality status)
            if (task.Status == LaboratoryTaskStatus.SentToQuality)
            {
                // Set back to Approved since QLCL rejected - QLKT needs to review and resend
                task.Status = LaboratoryTaskStatus.Approved;
                task.ResultRejectionReason = reason;
                await _laboratoryTaskRepository.UpdateAsync(task);
            }
        }
    }

    /// <summary>
    /// When sending result to customer - update status to ResultSent
    /// </summary>
    public async Task SendResultAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status != TestRequestStatus.Approved)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể gửi kết quả khi đã được phê duyệt", "status");
        }

        entity.Status = TestRequestStatus.ResultSent;
        entity.ResultSentDate = Clock.Now;
        entity.ResultSentByUserId = _currentUser.Id;
        entity.ResultSentByUserName = _currentUser.Name ?? _currentUser.UserName;
        await Repository.UpdateAsync(entity);

        // Notify the test request creator - Case 4 SampleReceiver (first notification)
        if (entity.CreatorId.HasValue)
        {
            await _notificationCreator.NotifySampleReturnReminderAsync(
                entity.CreatorId.Value,
                entity.ContractNumber ?? "",
                entity.Id);
        }

        // TODO: Send email to customer if requested
    }

    /// <summary>
    /// Complete the test request - update status to Completed
    /// If not all indicators are approved, update to previous status based on priority:
    /// 1. Approved (if any indicator is approved)
    /// 2. PendingApproval (if any indicator is entered)
    /// 3. InProgress (if any indicator is pending/testing)
    /// 4. SampleSent (fallback)
    /// </summary>
    public async Task CompleteAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status != TestRequestStatus.ResultSent)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể hoàn thành khi đã gửi kết quả", "status");
        }

        // Check if all indicators are completed (Approved)
        var newStatus = await DetermineStatusBasedOnIndicatorsAsync(id);

        if (newStatus == TestRequestStatus.Completed)
        {
            // All indicators are approved - complete normally
            entity.Status = TestRequestStatus.Completed;
            entity.CompletedDate = Clock.Now;
            entity.CompletedByUserId = _currentUser.Id;
            entity.CompletedByUserName = _currentUser.Name ?? _currentUser.UserName;
        }
        else
        {
            // Not all indicators completed - revert to previous status
            entity.Status = newStatus;
        }

        await Repository.UpdateAsync(entity);
    }

    /// <summary>
    /// Complete test request with postal delivery images
    /// Used when DeliveryPostal = true
    /// If not all indicators are approved, update to previous status based on priority
    /// </summary>
    public async Task CompleteWithImageAsync(Guid id, CompleteWithImageDto input)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status != TestRequestStatus.ResultSent)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể hoàn thành khi đã gửi kết quả", "status");
        }

        if (!entity.DeliveryPostal)
        {
            throw new Common.Exceptions.InvalidOperationException("Phiếu yêu cầu này không yêu cầu gửi bưu điện", "deliveryPostal");
        }

        if (input.ImageFileIds == null || input.ImageFileIds.Count == 0)
        {
            throw new ValidationException("imageFileIds", "Phải có ít nhất 1 hình ảnh");
        }

        if (input.ImageFileIds.Count > 5)
        {
            throw new ValidationException("imageFileIds", "Tối đa 5 hình ảnh");
        }

        // Save image file IDs as JSON array
        entity.PostalDeliveryImageFileIds = JsonSerializer.Serialize(input.ImageFileIds);

        // Check if all indicators are completed (Approved)
        var newStatus = await DetermineStatusBasedOnIndicatorsAsync(id);

        if (newStatus == TestRequestStatus.Completed)
        {
            // All indicators are approved - complete normally
            entity.Status = TestRequestStatus.Completed;
            entity.CompletedDate = Clock.Now;
            entity.CompletedByUserId = _currentUser.Id;
            entity.CompletedByUserName = _currentUser.Name ?? _currentUser.UserName;
        }
        else
        {
            // Not all indicators completed - revert to previous status
            entity.Status = newStatus;
        }

        await Repository.UpdateAsync(entity);
    }

    #endregion

    #region Change Approval Flow

    /// <summary>
    /// QLCL phê duyệt thay đổi: Apply changes from newValue and restore previous status
    /// </summary>
    public async Task ApproveChangesAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status != TestRequestStatus.PendingChangeApproval)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể phê duyệt thay đổi khi trạng thái là 'Chờ phê duyệt thay đổi'", "status");
        }

        // Get pending change history
        var pendingChanges = await _changeHistoryRepository.GetListAsync(
            c => c.TestRequestId == id && c.ApprovalStatus == ChangeApprovalStatus.Pending);

        if (!pendingChanges.Any())
        {
            throw new Common.Exceptions.EntityNotFoundException("ChangeHistory", id);
        }

        var currentUserId = _currentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");
        var previousStatus = pendingChanges.First().PreviousStatus ?? TestRequestStatus.InProgress;

        // Apply changes from newValue in change history (also restores previous status)
        await ApplyChangesFromHistoryAsync(entity, pendingChanges, previousStatus);

        // Update all pending changes to approved
        foreach (var change in pendingChanges)
        {
            change.ApprovalStatus = ChangeApprovalStatus.Approved;
            change.ApprovedById = currentUserId;
            change.ApprovalDate = DateTime.UtcNow;
        }
        await _changeHistoryRepository.UpdateManyAsync(pendingChanges);

        // TODO: QLCL notification will be added later
    }

    /// <summary>
    /// Apply changes from change history newValue to entity
    /// </summary>
    private async Task ApplyChangesFromHistoryAsync(TestRequest entity, List<TestRequestChangeHistory> changes, TestRequestStatus previousStatus)
    {
        foreach (var change in changes)
        {
            if (string.IsNullOrEmpty(change.FieldName)) continue;

            // Skip snapshot (no longer used)
            if (change.FieldName == "Snapshot") continue;

            // Handle Samples separately
            if (change.FieldName == "Samples")
            {
                await ApplySampleChangesAsync(entity.Id, change.NewValue, previousStatus);
                continue;
            }

            // Apply simple field changes
            ApplyFieldChange(entity, change.FieldName, change.NewValue);
        }

        // Restore previous status
        entity.Status = previousStatus;

        await Repository.UpdateAsync(entity, autoSave: true);

        // Sync ContractNumber if it was changed
        if (changes.Any(c => c.FieldName?.ToLower() == SortingFields.ContractNumber))
        {
            await SyncContractNumberToRelatedTasksAsync(entity.Id, entity.ContractNumber);
        }
    }

    /// <summary>
    /// Apply a single field change to entity
    /// </summary>
    private void ApplyFieldChange(TestRequest entity, string fieldName, string? newValue)
    {
        // Map field name (case insensitive) to entity property
        var lowerField = fieldName.ToLower();

        switch (lowerField)
        {
            case SortingFields.ContractNumber:
                entity.ContractNumber = newValue;
                break;
            case SortingFields.ContractDate:
                entity.ContractDate = string.IsNullOrEmpty(newValue) ? null : DateTime.Parse(newValue);
                break;
            case SortingFields.CustomerName:
                entity.CustomerName = newValue ?? "";
                break;
            case SortingFields.Address:
                entity.Address = newValue;
                break;
            case SortingFields.TaxCode:
                entity.TaxCode = newValue;
                break;
            case SortingFields.ContactPerson:
                entity.ContactPerson = newValue;
                break;
            case SortingFields.Phone:
                entity.Phone = newValue;
                break;
            case SortingFields.ProvinceCode:
                entity.ProvinceCode = newValue;
                break;
            case SortingFields.Province:
                entity.Province = newValue;
                break;
            case SortingFields.DistrictCode:
                entity.DistrictCode = newValue;
                break;
            case SortingFields.District:
                entity.District = newValue;
                break;
            case SortingFields.WardCode:
                entity.WardCode = newValue;
                break;
            case SortingFields.Ward:
                entity.Ward = newValue;
                break;
            case SortingFields.Notes:
                entity.Notes = newValue;
                break;
            case SortingFields.ExpectedCompletionDate:
                entity.ExpectedCompletionDate = string.IsNullOrEmpty(newValue) ? null : DateTime.Parse(newValue);
                break;
            case SortingFields.ResultDeliveryDate:
                entity.ResultDeliveryDate = string.IsNullOrEmpty(newValue) ? null : DateTime.Parse(newValue);
                break;
            case SortingFields.TotalCost:
                entity.TotalCost = string.IsNullOrEmpty(newValue) ? 0 : decimal.Parse(newValue);
                break;
            case SortingFields.TotalCostInWords:
                entity.TotalCostInWords = newValue;
                break;
            case SortingFields.MethodWestHighlandInstitute:
                entity.MethodWestHighlandInstitute = newValue?.ToLower() == "true";
                break;
            case SortingFields.MethodCustomer:
                entity.MethodCustomer = newValue?.ToLower() == "true";
                break;
            case SortingFields.MethodCustomerDetail:
                entity.MethodCustomerDetail = newValue;
                break;
            case SortingFields.ResultLanguage:
                entity.ResultLanguage = string.IsNullOrEmpty(newValue) ? ResultLanguage.Vietnamese : (ResultLanguage)int.Parse(newValue);
                break;
            case SortingFields.ResultCopyCount:
                entity.ResultCopyCount = newValue;
                break;
            case SortingFields.SeparatePassedResults:
                entity.SeparatePassedResults = newValue?.ToLower() == "true";
                break;
            case SortingFields.ConformityDeclaration:
                entity.ConformityDeclaration = newValue;
                break;
            case SortingFields.OtherRequirements:
                entity.OtherRequirements = newValue;
                break;
            case SortingFields.Subcontract:
                entity.SubContract = newValue;
                break;
            case SortingFields.SamplingRequirement:
                entity.SamplingRequirement = string.IsNullOrEmpty(newValue) ? SamplingRequirement.CustomerSampling : (SamplingRequirement)int.Parse(newValue);
                break;
            case SortingFields.SamplingMethod:
                entity.SamplingMethod = string.IsNullOrEmpty(newValue) ? SamplingMethod.DirectReceipt : (SamplingMethod)int.Parse(newValue);
                break;
            case SortingFields.DeliveryDirectPickup:
                entity.DeliveryDirectPickup = newValue?.ToLower() == "true";
                break;
            case SortingFields.DeliveryPostal:
                entity.DeliveryPostal = newValue?.ToLower() == "true";
                break;
            case SortingFields.ReturnStoredSample:
                entity.ReturnStoredSample = newValue?.ToLower() == "true";
                break;
            case SortingFields.SampleTypeService:
                entity.SampleTypeService = newValue?.ToLower() == "true";
                break;
            case SortingFields.SampleTypeContract:
                entity.SampleTypeContract = newValue?.ToLower() == "true";
                break;
            case SortingFields.SampleTypeTask:
                entity.SampleTypeTask = newValue?.ToLower() == "true";
                break;
            case SortingFields.SampleTypeSubcontract:
                entity.SampleTypeSubContract = newValue?.ToLower() == "true";
                break;
            case SortingFields.SampleTypeSurveillance:
                entity.SampleTypeSurveillance = newValue?.ToLower() == "true";
                break;
            case SortingFields.SampleStorage:
                entity.SampleStorage = string.IsNullOrEmpty(newValue) ? SampleStorageOption.No : (SampleStorageOption)int.Parse(newValue);
                break;
            case SortingFields.ReceiptNumber:
                entity.ReceiptNumber = newValue;
                break;
            case SortingFields.SentToAccounting:
                entity.SentToAccounting = newValue?.ToLower() == "true";
                break;
            case SortingFields.PaymentReceived:
                entity.PaymentReceived = newValue?.ToLower() == "true";
                break;
            case SortingFields.SentToDepartment:
                entity.SentToDepartment = newValue?.ToLower() == "true";
                break;
            case SortingFields.ResultReturned:
                entity.ResultReturned = newValue?.ToLower() == "true";
                break;
            case SortingFields.AgreeTerms:
                entity.AgreeTerms = newValue?.ToLower() == "true";
                break;
            case SortingFields.ChangeRequest:
                entity.ChangeRequest = newValue;
                break;
            case SortingFields.SupervisorId:
                entity.SupervisorId = string.IsNullOrEmpty(newValue) ? null : Guid.Parse(newValue);
                break;
            case SortingFields.DirectorId:
                entity.DirectorId = string.IsNullOrEmpty(newValue) ? null : Guid.Parse(newValue);
                break;
            case SortingFields.Subcontractor:
                entity.Subcontractor = newValue;
                break;
            case "email":
                entity.Email = newValue;
                break;
            case "fax":
                entity.Fax = newValue;
                break;
            // Yêu cầu của khách hàng (mock 1920)
            case "reportrecipientisother":
                entity.ReportRecipientIsOther = newValue?.ToLower() == "true";
                break;
            case "reportrecipientname":
                entity.ReportRecipientName = newValue;
                break;
            case "reportrecipientaddress":
                entity.ReportRecipientAddress = newValue;
                break;
            case "reportrecipientcontactperson":
                entity.ReportRecipientContactPerson = newValue;
                break;
            case "reportrecipientphone":
                entity.ReportRecipientPhone = newValue;
                break;
            case "reportrecipientemail":
                entity.ReportRecipientEmail = newValue;
                break;
            case "invoiceisother":
                entity.InvoiceIsOther = newValue?.ToLower() == "true";
                break;
            case "invoicecompanyname":
                entity.InvoiceCompanyName = newValue;
                break;
            case "invoicetaxcode":
                entity.InvoiceTaxCode = newValue;
                break;
            case "invoicecontactperson":
                entity.InvoiceContactPerson = newValue;
                break;
            case "invoicephone":
                entity.InvoicePhone = newValue;
                break;
            case "invoiceemail":
                entity.InvoiceEmail = newValue;
                break;
            case "deliveryemail":
                entity.DeliveryEmail = newValue?.ToLower() == "true";
                break;
            case "deliveryfax":
                entity.DeliveryFax = newValue?.ToLower() == "true";
                break;
            case "publicresultviaqr":
                entity.PublicResultViaQr = newValue?.ToLower() == "true";
                break;
            case "samplestoragedays":
                entity.SampleStorageDays = int.TryParse(newValue, out var days) && days > 0 ? days : null;
                break;
            // OtherServices / ComparisonStandards: lịch sử chỉ lưu chuỗi hiển thị (để QLCL xem),
            // không áp ngược được — luồng duyệt đang tắt nên danh sách được cập nhật trực tiếp khi lưu.
        }
    }

    /// <summary>
    /// Apply sample changes from JSON newValue
    /// </summary>
    private async Task ApplySampleChangesAsync(Guid testRequestId, string? newSamplesJson, TestRequestStatus previousStatus = TestRequestStatus.New)
    {
        if (string.IsNullOrEmpty(newSamplesJson)) return;

        var newSamples = JsonSerializer.Deserialize<List<SampleChangeDto>>(newSamplesJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (newSamples == null) return;

        // Get existing samples
        var existingSamples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequestId);
        var newSampleIds = newSamples.Where(s => s.Id != null).Select(s => s.Id!.Value).ToList();

        // Track cancelled samples/indicators for notification (Case 8.2)
        var cancelledSampleCodes = new List<string>();
        var cancelledIndicatorCountBySample = new Dictionary<string, int>();

        // Handle samples not in new list - mark as CustomerCancelled instead of deleting
        foreach (var existingSample in existingSamples)
        {
            if (!newSampleIds.Contains(existingSample.Id))
            {
                // Get all indicators for this sample
                var indicators = await _sampleIndicatorRepository.GetListAsync(i => i.TestRequestSampleId == existingSample.Id);
                bool hasLabTask = false;
                int cancelledIndicatorCount = 0;

                foreach (var indicator in indicators)
                {
                    // Check if indicator has LaboratoryTaskIndicator
                    var labTaskIndicator = await _laboratoryTaskIndicatorRepository.FirstOrDefaultAsync(
                        lti => lti.TestRequestSampleIndicatorId == indicator.Id
                    );

                    // Từ chối TN đã được KH xác nhận → xóa hẳn; mẫu chỉ còn loại này thì xóa luôn mẫu
                    if (labTaskIndicator != null && labTaskIndicator.IsTestingRejectionConfirmed())
                    {
                        await DeleteConfirmedRejectedIndicatorAsync(labTaskIndicator, indicator);
                        continue;
                    }

                    if (labTaskIndicator != null)
                    {
                        hasLabTask = true;
                        // Không cho phép hủy mẫu có chỉ tiêu đã có kết quả
                        if (labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Entered ||
                            labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Approved ||
                            labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Rejected)
                        {
                            throw new Common.Exceptions.InvalidOperationException("Không thể xóa mẫu có chỉ tiêu đang được thử nghiệm hoặc đã có kết quả.", "sample");
                        }
                        // Đánh dấu CustomerCancelled thay vì xóa
                        labTaskIndicator.ApprovalStatus = IndicatorApprovalStatus.CustomerCancelled;
                        await _laboratoryTaskIndicatorRepository.UpdateAsync(labTaskIndicator, autoSave: true);
                        cancelledIndicatorCount++;
                    }
                    else
                    {
                        // Nếu chưa có LaboratoryTaskIndicator (chưa gửi mẫu) thì xóa hẳn
                        await _sampleIndicatorRepository.DeleteAsync(indicator, autoSave: true);
                    }
                }

                // If sample has LaboratoryTask, keep sample for history (mark as customer cancelled)
                // Only delete sample if no LaboratoryTask exists (sample not yet sent)
                if (!hasLabTask)
                {
                    await _sampleRepository.DeleteAsync(existingSample);
                }
                else
                {
                    // Mark sample as customer cancelled (KH hủy sau khi đã gửi mẫu)
                    existingSample.IsCustomerCancelled = true;
                    existingSample.CustomerCancelledDate = DateTime.UtcNow;
                    await _sampleRepository.UpdateAsync(existingSample, autoSave: true);

                    // Track for notification (Case 8.2)
                    cancelledSampleCodes.Add(existingSample.SampleCode ?? existingSample.SampleName ?? "");
                    cancelledIndicatorCountBySample[existingSample.SampleCode ?? existingSample.SampleName ?? ""] = cancelledIndicatorCount;
                }
            }
        }

        decimal totalCost = 0;
        int sortOrder = 0;

        // Track new samples/indicators for notification (Case 8.1)
        int newSampleCount = 0;
        int newIndicatorCount = 0;

        // Collect new indicators for batch LaboratoryTask creation (grouped by laboratory)
        var newIndicatorsForTask = new List<TestRequestSampleIndicator>();

        // Update or create samples
        foreach (var sampleDto in newSamples)
        {
            sortOrder++;
            TestRequestSample sample;

            if (sampleDto.Id.HasValue && existingSamples.Any(s => s.Id == sampleDto.Id.Value))
            {
                // Update existing sample
                sample = await _sampleRepository.GetAsync(sampleDto.Id.Value);
                sample.SortOrder = sortOrder;
                sample.SampleCode = sampleDto.SampleCode ?? sample.SampleCode;
                sample.SampleName = sampleDto.SampleName ?? sample.SampleName;
                sample.SamplingAddress = sampleDto.SamplingAddress;
                sample.SampleQuantity = sampleDto.SampleQuantity;
                sample.StatusText = sampleDto.StatusText;
                sample.ProcessingStatus = sampleDto.ProcessingStatus;
                sample.Notes = sampleDto.Notes;
                sample.StorageLocation = sampleDto.StorageLocation;
                sample.IsSharedSample = sampleDto.IsSharedSample;
                sample.ApplyExtraInfo(sampleDto, isNew: false);
                // Resolve SpecimenTypeName to ID (create new if not exists)
                var oldSpecimenTypeId = sample.SpecimenTypeId;
                sample.SpecimenTypeId = await ResolveSpecimenTypeIdAsync(sampleDto.SpecimenTypeName, sampleDto.SpecimenTypeId);
                await SnapshotSampleAsync(sample, oldSpecimenTypeId);
            }
            else
            {
                // Create new sample
                sample = new TestRequestSample(
                    GuidGenerator.Create(),
                    testRequestId,
                    sampleDto.SampleCode ?? "",
                    sampleDto.SampleName ?? ""
                );
                sample.SortOrder = sortOrder;
                sample.SamplingAddress = sampleDto.SamplingAddress;
                sample.SampleQuantity = sampleDto.SampleQuantity;
                sample.StatusText = sampleDto.StatusText;
                sample.ProcessingStatus = sampleDto.ProcessingStatus;
                sample.Notes = sampleDto.Notes;
                sample.StorageLocation = sampleDto.StorageLocation;
                sample.IsSharedSample = sampleDto.IsSharedSample;
                sample.ApplyExtraInfo(sampleDto, isNew: true);
                // Resolve SpecimenTypeName to ID (create new if not exists)
                sample.SpecimenTypeId = await ResolveSpecimenTypeIdAsync(sampleDto.SpecimenTypeName, sampleDto.SpecimenTypeId);
                await Snapshot.SnapshotAsync(sample);
                await _sampleRepository.InsertAsync(sample, autoSave: true);

                // Track for notification (Case 8.1)
                newSampleCount++;
            }

            // Update indicators
            var existingIndicators = await _sampleIndicatorRepository.GetListAsync(i => i.TestRequestSampleId == sample.Id);
            var newIndicatorIds = sampleDto.Indicators?.Where(i => i.Id != null).Select(i => i.Id!.Value).ToList() ?? new List<Guid>();

            // Handle indicators not in new list - mark as CustomerCancelled instead of deleting
            foreach (var existingIndicator in existingIndicators)
            {
                if (!newIndicatorIds.Contains(existingIndicator.Id))
                {
                    var labTaskIndicator = await _laboratoryTaskIndicatorRepository.FirstOrDefaultAsync(
                        lti => lti.TestRequestSampleIndicatorId == existingIndicator.Id
                    );

                    if (labTaskIndicator != null && labTaskIndicator.IsTestingRejectionConfirmed())
                    {
                        await DeleteConfirmedRejectedIndicatorAsync(labTaskIndicator, existingIndicator);
                    }
                    else if (labTaskIndicator != null)
                    {
                        // Không cho phép hủy chỉ tiêu đã có kết quả (Entered, Approved, Rejected)
                        if (labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Entered ||
                            labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Approved ||
                            labTaskIndicator.ApprovalStatus == IndicatorApprovalStatus.Rejected)
                        {
                            throw new Common.Exceptions.InvalidOperationException("Không thể xóa chỉ tiêu đang được thử nghiệm hoặc đã có kết quả.", "indicator");
                        }
                        // Đánh dấu CustomerCancelled thay vì xóa (sau khi đã gửi mẫu)
                        labTaskIndicator.ApprovalStatus = IndicatorApprovalStatus.CustomerCancelled;
                        await _laboratoryTaskIndicatorRepository.UpdateAsync(labTaskIndicator, autoSave: true);
                    }
                    else
                    {
                        // Nếu chưa có LaboratoryTaskIndicator (chưa gửi mẫu) thì xóa hẳn
                        await _sampleIndicatorRepository.DeleteAsync(existingIndicator, autoSave: true);
                    }
                }
            }

            var costExcludedIndicatorIds = await GetCostExcludedSampleIndicatorIdsAsync(existingIndicators.Select(i => i.Id).ToList());
            decimal sampleIndicatorCost = 0;
            if (sampleDto.Indicators != null)
            {
                foreach (var indicatorDto in sampleDto.Indicators)
                {
                    if (indicatorDto.Id.HasValue && existingIndicators.Any(i => i.Id == indicatorDto.Id.Value))
                    {
                        // Update existing indicator
                        var indicator = await _sampleIndicatorRepository.GetAsync(indicatorDto.Id.Value);
                        var oldLaboratoryId = indicator.LaboratoryId;
                        var oldTestMethodId = indicator.TestMethodId;
                        var oldIndicatorSpecimenTypeId = indicator.SpecimenTypeId;
                        indicator.UnitPrice = indicatorDto.UnitPrice;
                        indicator.OriginalUnitPrice = indicatorDto.OriginalUnitPrice;
                        indicator.Notes = indicatorDto.Notes;
                        indicator.LaboratoryId = indicatorDto.LaboratoryId;
                        indicator.TestMethodId = indicatorDto.TestMethodId;
                        indicator.SpecimenTypeId = indicatorDto.SpecimenTypeId;
                        await SnapshotSampleIndicatorAsync(indicator, oldLaboratoryId, oldTestMethodId, oldIndicatorSpecimenTypeId);
                        await _sampleIndicatorRepository.UpdateAsync(indicator, autoSave: true);
                    }
                    else
                    {
                        // Create new indicator
                        var indicator = new TestRequestSampleIndicator(
                            GuidGenerator.Create(),
                            sample.Id,
                            indicatorDto.IndicatorId
                        );
                        indicator.UnitPrice = indicatorDto.UnitPrice;
                        indicator.OriginalUnitPrice = indicatorDto.OriginalUnitPrice;
                        indicator.Notes = indicatorDto.Notes;
                        indicator.TestMethodId = indicatorDto.TestMethodId;
                        indicator.SpecimenTypeId = indicatorDto.SpecimenTypeId;
                        indicator.LaboratoryId = indicatorDto.LaboratoryId;
                        indicator.IsSubcontract = indicatorDto.IsSubcontract;
                        await Snapshot.SnapshotAsync(indicator);

                        await _sampleIndicatorRepository.InsertAsync(indicator, autoSave: true);

                        // Collect new indicators for batch task creation
                        // Create LaboratoryTaskIndicator for new indicators when TestRequest is SampleSent or InProgress
                        // (i.e., when the sample has already been sent to laboratory)
                        if ((previousStatus == TestRequestStatus.SampleSent || previousStatus == TestRequestStatus.InProgress)
                            && indicatorDto.LaboratoryId.HasValue)
                        {
                            newIndicatorsForTask.Add(indicator);
                        }

                        // Track for notification (Case 8.1)
                        newIndicatorCount++;
                    }
                    if (!indicatorDto.Id.HasValue || !costExcludedIndicatorIds.Contains(indicatorDto.Id.Value))
                    {
                        sampleIndicatorCost += indicatorDto.UnitPrice;
                    }
                }
            }

            sample.TotalIndicatorCost = sampleIndicatorCost;
            await _sampleRepository.UpdateAsync(sample, autoSave: true);
            totalCost += sampleIndicatorCost;

            // Update attachments for sample
            if (sampleDto.Attachments != null)
            {
                // Get existing attachments
                var existingAttachments = await _attachmentRepository.GetListAsync(a => a.TestRequestSampleId == sample.Id);
                var existingFileIds = existingAttachments.Select(a => a.FileId).ToList();
                var inputFileIds = sampleDto.Attachments.Select(a => a.FileId).ToList();

                // Delete attachments not in input
                foreach (var existingAttachment in existingAttachments)
                {
                    if (!inputFileIds.Contains(existingAttachment.FileId))
                    {
                        await _attachmentRepository.DeleteAsync(existingAttachment);
                    }
                }

                // Add new attachments
                foreach (var attachmentInput in sampleDto.Attachments)
                {
                    if (!existingFileIds.Contains(attachmentInput.FileId))
                    {
                        var attachment = new TestRequestSampleAttachment(
                            GuidGenerator.Create(),
                            sample.Id,
                            attachmentInput.FileId,
                            attachmentInput.FileName,
                            $"/api/v1/files/{attachmentInput.FileId}",
                            attachmentInput.FileSize
                        );
                        await _attachmentRepository.InsertAsync(attachment);
                    }
                }
            }
        }

        // Create LaboratoryTasks for new indicators - grouped by laboratory
        if (newIndicatorsForTask.Any())
        {
            await CreateLaboratoryTasksForNewIndicatorsAsync(testRequestId, newIndicatorsForTask);
        }

        // Update entity total cost
        var testRequest = await Repository.GetAsync(testRequestId);
        testRequest.TotalCost = totalCost + testRequest.OtherServiceCost;
        testRequest.TotalSampleCount = newSamples.Count;
        await Repository.UpdateAsync(testRequest, autoSave: true);

        // Send notifications for sample/indicator changes (only when SampleSent or InProgress)
        if (previousStatus == TestRequestStatus.SampleSent || previousStatus == TestRequestStatus.InProgress)
        {
            await NotifyTechnicalManagersOnSampleChangesAsync(
                testRequest,
                newSampleCount,
                newIndicatorCount,
                cancelledSampleCodes,
                cancelledIndicatorCountBySample
            );
        }
    }

    /// <summary>
    /// Notify technical managers about sample/indicator changes (Case 8.1 and 8.2)
    /// </summary>
    private async Task NotifyTechnicalManagersOnSampleChangesAsync(
        TestRequest testRequest,
        int newSampleCount,
        int newIndicatorCount,
        List<string> cancelledSampleCodes,
        Dictionary<string, int> cancelledIndicatorCountBySample)
    {
        // Get all laboratory tasks for this test request
        var labTasks = await _laboratoryTaskRepository.GetListAsync(lt => lt.TestRequestId == testRequest.Id);

        // Notify each technical manager with their specific task ID
        foreach (var (labTask, managerId) in labTasks.SelectMany(lt => lt.TechnicalManagerIds.Select(m => (lt, m))))
        {

            // Case 8.1: Notify about new samples/indicators
            if (newSampleCount > 0 || newIndicatorCount > 0)
            {
                await _notificationCreator.NotifyNewSamplesAddedAsync(
                    managerId,
                    testRequest.ContractNumber ?? "",
                    labTask.Id,
                    newSampleCount,
                    newIndicatorCount
                );
            }

            // Case 8.2: Notify about cancelled samples/indicators
            foreach (var sampleCode in cancelledSampleCodes)
            {
                var indicatorCount = cancelledIndicatorCountBySample.GetValueOrDefault(sampleCode, 0);
                if (indicatorCount > 0)
                {
                    await _notificationCreator.NotifySamplesCancelledAsync(
                        managerId,
                        testRequest.ContractNumber ?? "",
                        labTask.Id,
                        sampleCode,
                        indicatorCount
                    );
                }
            }
        }
    }

    /// <summary>
    /// Create or update LaboratoryTasks for new indicators when TestRequest is SampleSent or InProgress
    /// Groups indicators by laboratory - adds to existing task if one exists, otherwise creates new task
    /// </summary>
    private async Task CreateLaboratoryTasksForNewIndicatorsAsync(
        Guid testRequestId,
        List<TestRequestSampleIndicator> newIndicators)
    {
        if (!newIndicators.Any()) return;

        var testRequest = await Repository.GetAsync(testRequestId);

        // Chỉ tiêu phụ mới → theo phòng của chỉ tiêu cha (cha có thể đã gửi từ trước)
        var subAlignSampleIds = newIndicators.Select(i => i.TestRequestSampleId).Distinct().ToList();
        var sampleIndicatorPool = await _sampleIndicatorRepository.GetListAsync(
            si => subAlignSampleIds.Contains(si.TestRequestSampleId));
        await AlignSubIndicatorLabsToParentAsync(newIndicators,
            sampleIndicatorPool.Where(p => newIndicators.All(n => n.Id != p.Id)).Concat(newIndicators).ToList());

        // Group indicators by LaboratoryId
        var indicatorsByLab = newIndicators
            .Where(i => i.LaboratoryId.HasValue)
            .GroupBy(i => i.LaboratoryId!.Value)
            .ToList();

        foreach (var labGroup in indicatorsByLab)
        {
            var laboratoryId = labGroup.Key;
            var indicators = labGroup.ToList();
            var laboratory = await _laboratoryRepository.GetAsync(laboratoryId);

            // Check if there's an existing LaboratoryTask for this TestRequest + Laboratory
            var existingTask = await _laboratoryTaskRepository.FirstOrDefaultAsync(
                t => t.TestRequestId == testRequestId && t.LaboratoryId == laboratoryId
            );

            LaboratoryTask task;
            if (existingTask != null)
            {
                // Use existing task - update sample count
                task = existingTask;

                // Recalculate total sample count for this task (existing + new)
                var existingIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                    lti => lti.LaboratoryTaskId == task.Id
                );
                var existingSampleIds = new HashSet<Guid>();
                foreach (var lti in existingIndicators)
                {
                    var sampleIndicator = await _sampleIndicatorRepository.FindAsync(lti.TestRequestSampleIndicatorId);
                    if (sampleIndicator != null)
                    {
                        existingSampleIds.Add(sampleIndicator.TestRequestSampleId);
                    }
                }

                // Add new sample IDs
                var newSampleIds = indicators.Select(i => i.TestRequestSampleId).Distinct();
                foreach (var sampleId in newSampleIds)
                {
                    existingSampleIds.Add(sampleId);
                }

                task.TotalSampleCount = existingSampleIds.Count;
                await _laboratoryTaskRepository.UpdateAsync(task, autoSave: true);
            }
            else
            {
                // Create new LaboratoryTask
                var sampleIds = indicators.Select(i => i.TestRequestSampleId).Distinct().ToList();
                var firstIndicator = indicators.First();

                task = new LaboratoryTask(
                    GuidGenerator.Create(),
                    testRequestId,
                    laboratoryId,
                    testRequest.ContractNumber,
                    sampleIds.Count,
                    laboratory.TechnicalManagerIds,
                    firstIndicator.TransferDate,
                    firstIndicator.RequestDate
                );

                // Task từ QLCL phê duyệt cũng cần QLKT gán KTV, nên status = NotAssignedTechnician (mặc định)
                // Set SampleSentDate from TestRequest so task page can display the send date
                task.SampleSentDate = testRequest.SampleSentDate;
                await Snapshot.SnapshotAsync(task);

                await _laboratoryTaskRepository.InsertAsync(task, autoSave: true);
            }

            // Create LaboratoryTaskIndicator for each new indicator
            foreach (var indicator in indicators)
            {
                var taskIndicator = new LaboratoryTaskIndicator(
                    GuidGenerator.Create(),
                    task.Id,
                    indicator.Id
                );

                // Copy TestMethodId and Unit if available
                if (indicator.TestMethodId.HasValue)
                {
                    taskIndicator.MethodId = indicator.TestMethodId;
                    var testMethod = await _testMethodRepository.FindAsync(indicator.TestMethodId.Value);
                    if (testMethod != null)
                    {
                        var tmi = await _testMethodIndicatorRepository.FirstOrDefaultAsync(x =>
                            x.TestMethodId == testMethod.Id && x.IndicatorId == indicator.IndicatorId);
                        taskIndicator.Unit = tmi?.FormattedUnit ?? tmi?.Unit
                            ?? testMethod.FormattedUnit ?? testMethod.Unit ?? "";
                    }
                }

                await Snapshot.SnapshotAsync(taskIndicator);
                await _laboratoryTaskIndicatorRepository.InsertAsync(taskIndicator, autoSave: true);
            }
        }

        await SyncRequestCompletionDateAsync(testRequestId);
    }

    /// <summary>
    /// QLCL từ chối thay đổi: No rollback needed (entity unchanged), just restore previous status
    /// </summary>
    public async Task RejectChangesAsync(Guid id, string reason)
    {
        var entity = await Repository.GetAsync(id);

        if (entity.Status != TestRequestStatus.PendingChangeApproval)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể từ chối thay đổi khi trạng thái là 'Chờ phê duyệt thay đổi'", "status");
        }

        // Get pending change history
        var pendingChanges = await _changeHistoryRepository.GetListAsync(
            c => c.TestRequestId == id && c.ApprovalStatus == ChangeApprovalStatus.Pending);

        if (!pendingChanges.Any())
        {
            throw new Common.Exceptions.EntityNotFoundException("ChangeHistory", id);
        }

        var currentUserId = _currentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");
        var previousStatus = pendingChanges.First().PreviousStatus ?? TestRequestStatus.InProgress;

        // No rollback needed - entity was never changed, only status was changed to PendingChangeApproval
        // The changes are stored in change history's newValue, not applied to entity

        // Update all pending changes to rejected
        foreach (var change in pendingChanges)
        {
            change.ApprovalStatus = ChangeApprovalStatus.Rejected;
            change.ApprovedById = currentUserId;
            change.ApprovalDate = DateTime.UtcNow;
            change.RejectionReason = reason;
        }
        await _changeHistoryRepository.UpdateManyAsync(pendingChanges);

        // Restore previous status (entity data is already unchanged)
        entity.Status = previousStatus;
        await Repository.UpdateAsync(entity);

        // TODO: QLCL notification will be added later
    }

    /// <summary>
    /// Save change history for approval flow
    /// Called when editing TestRequest in SampleSent or InProgress status
    ///
    /// NEW: Sử dụng ChangeHistory từ frontend thay vì tự tính toán
    /// Frontend so sánh originalData (từ API response khi load form) với newData (khi submit)
    /// và gửi danh sách các thay đổi lên backend
    /// Returns the first change history ID if there are changes, null otherwise
    /// </summary>
    private async Task<Guid?> SaveChangeHistoryAsync(TestRequest entity, UpdateTestRequestDto input, TestRequestStatus previousStatus)
    {
        var changes = new List<TestRequestChangeHistory>();

        // NEW: Sử dụng ChangeHistory từ frontend nếu có
        if (input.ChangeHistory != null && input.ChangeHistory.Any())
        {
            foreach (var change in input.ChangeHistory)
            {
                changes.Add(new TestRequestChangeHistory(
                    GuidGenerator.Create(),
                    entity.Id,
                    change.FieldName,
                    change.OldValue,
                    change.NewValue,
                    previousStatus
                ));
            }
        }

        // If there are no changes, return null
        if (!changes.Any())
        {
            return null;
        }

        // No need to save snapshot anymore since we don't apply changes immediately
        // The original data is preserved in the entity itself
        // When approved, we apply newValue from change history
        // When rejected, we just delete change history (entity unchanged)

        await _changeHistoryRepository.InsertManyAsync(changes);

        // TODO: Implement QLCL notification for ChangeApprovalRequest later

        // Return the first change history ID for linking to QualityManagementTask
        return changes.First().Id;
    }

    /// <summary>
    /// Tạo QualityManagementTask cho việc phê duyệt thay đổi phiếu yêu cầu
    /// </summary>
    private async Task CreateQualityManagementTaskForChangeApprovalAsync(TestRequest testRequest, Guid changeHistoryId)
    {
        // Get sample and indicator counts
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequest.Id);
        var sampleIds = samples.Select(s => s.Id).ToList();
        var indicators = await _sampleIndicatorRepository.GetListAsync(i => sampleIds.Contains(i.TestRequestSampleId));

        // Get transfer date and farthest RequestCompletionDate from LaboratoryTasks
        var labTasks = await _laboratoryTaskRepository.GetListAsync(lt => lt.TestRequestId == testRequest.Id);

        DateTime? transferDate = labTasks
            .Where(lt => lt.TransferDate.HasValue)
            .Select(lt => lt.TransferDate)
            .OrderBy(d => d)
            .FirstOrDefault();

        DateTime? requestCompletionDate = labTasks
            .Where(lt => lt.RequestCompletionDate.HasValue)
            .Select(lt => lt.RequestCompletionDate)
            .OrderByDescending(d => d)
            .FirstOrDefault();

        // Check if QualityManagementTask (ChangeApproval) already exists for this TestRequest
        var existingTask = await _qualityTaskRepository.FirstOrDefaultAsync(
            t => t.TestRequestId == testRequest.Id && t.TaskType == QualityTaskType.ChangeApproval);

        if (existingTask != null)
        {
            // Update existing task
            existingTask.TotalSampleCount = samples.Count;
            existingTask.TotalIndicatorCount = indicators.Count;
            existingTask.TransferDate = transferDate;
            existingTask.RequestCompletionDate = requestCompletionDate;
            existingTask.ChangeHistoryId = changeHistoryId;
            existingTask.Status = QualityManagementStatus.PendingApproval; // Reset to pending
            await _qualityTaskRepository.UpdateAsync(existingTask);
        }
        else
        {
            // Create new QualityManagementTask
            var task = new QualityManagementTask(
                GuidGenerator.Create(),
                testRequest.Id,
                testRequest.ContractNumber ?? "",
                QualityTaskType.ChangeApproval,
                samples.Count,
                indicators.Count,
                transferDate,
                requestCompletionDate
            )
            {
                ChangeHistoryId = changeHistoryId
            };

            await _qualityTaskRepository.InsertAsync(task);
        }

        // Send notifications to QLKT (CC) - notify all technical managers
        var technicalManagerIds = labTasks
            .SelectMany(lt => lt.TechnicalManagerIds)
            .Distinct()
            .ToList();

        foreach (var managerId in technicalManagerIds)
        {
            await _notificationCreator.NotifyTestRequestChangeRequestedAsync(
                managerId,
                testRequest.ContractNumber ?? "",
                testRequest.Id);
        }

        // Send notification to QLCL - get all quality managers who have tasks for this test request
        var qualityTasks = await _qualityTaskRepository.GetListAsync(
            t => t.TestRequestId == testRequest.Id && t.AssignedQualityManagerId.HasValue);

        var qualityManagerIds = qualityTasks
            .Select(t => t.AssignedQualityManagerId!.Value)
            .Distinct()
            .ToList();

        foreach (var qmId in qualityManagerIds)
        {
            await _notificationCreator.NotifyTestRequestChangePendingApprovalAsync(
                qmId,
                testRequest.ContractNumber ?? "",
                testRequest.Id);
        }

        // Send notification to BP Giao nhận (SampleReceiver) - test request creator
        // Chỉ gửi nếu creator khác với người đang chỉnh sửa (current user)
        if (testRequest.CreatorId.HasValue && testRequest.CreatorId.Value != CurrentUser.Id)
        {
            await _notificationCreator.NotifyTestRequestChangeRequestedAsync(
                testRequest.CreatorId.Value,
                testRequest.ContractNumber ?? "",
                testRequest.Id);
        }
    }

    /// <summary>
    /// Lấy lịch sử thay đổi của phiếu yêu cầu
    /// </summary>
    public async Task<List<TestRequestChangeHistoryDto>> GetChangeHistoryAsync(Guid id)
    {
        var allChanges = await _changeHistoryRepository.GetListAsync(c => c.TestRequestId == id);
        var changes = allChanges.OrderByDescending(c => c.CreationTime).ToList();

        // Batch fetch all user names
        var allUserIds = changes
            .SelectMany(c => new[] { c.CreatorId, c.ApprovedById })
            .ToList();
        var userNames = await _userNameProvider.GetUserNamesAsync(allUserIds);

        return changes.Select(change => new TestRequestChangeHistoryDto
        {
            Id = change.Id,
            TestRequestId = change.TestRequestId,
            FieldName = change.FieldName,
            OldValue = change.OldValue,
            NewValue = change.NewValue,
            ApprovalStatus = change.ApprovalStatus,
            PreviousStatus = change.PreviousStatus,
            ApprovedById = change.ApprovedById,
            ApprovalDate = change.ApprovalDate,
            RejectionReason = change.RejectionReason,
            CreationTime = change.CreationTime,
            CreatorId = change.CreatorId,
            CreatorName = change.CreatorId.HasValue && userNames.TryGetValue(change.CreatorId.Value, out var cn) ? cn : null,
            ApprovedByName = change.ApprovedById.HasValue && userNames.TryGetValue(change.ApprovedById.Value, out var an) ? an : null
        }).ToList();
    }

    /// <summary>
    /// Rollback entity từ snapshot
    /// </summary>
    private void RollbackFromSnapshot(TestRequest entity, TestRequestSnapshot snapshot)
    {
        // === Thông tin hợp đồng ===
        entity.ContractNumber = snapshot.ContractNumber;
        entity.ContractDate = snapshot.ContractDate;
        entity.SentToAccounting = snapshot.SentToAccounting;
        entity.PaymentReceived = snapshot.PaymentReceived;
        entity.SentToDepartment = snapshot.SentToDepartment;
        entity.ResultReturned = snapshot.ResultReturned;

        // === Thông tin khách hàng ===
        entity.CustomerName = snapshot.CustomerName;
        entity.Province = snapshot.Province;
        entity.District = snapshot.District;
        entity.Ward = snapshot.Ward;
        entity.Address = snapshot.Address;
        entity.TaxCode = snapshot.TaxCode;
        entity.ContactPerson = snapshot.ContactPerson;
        entity.Phone = snapshot.Phone;
        entity.Email = snapshot.Email;
        entity.Fax = snapshot.Fax;

        // === Loại hình mẫu ===
        entity.SampleTypeService = snapshot.SampleTypeService;
        entity.SampleTypeContract = snapshot.SampleTypeContract;
        entity.SampleTypeTask = snapshot.SampleTypeTask;
        entity.SampleTypeSubContract = snapshot.SampleTypeSubContract;
        entity.SampleTypeSurveillance = snapshot.SampleTypeSurveillance;

        // === Yêu cầu về phương pháp ===
        entity.MethodWestHighlandInstitute = snapshot.MethodWestHighlandInstitute;
        entity.MethodCustomer = snapshot.MethodCustomer;
        entity.MethodCustomerDetail = snapshot.MethodCustomerDetail;
        entity.ResultLanguage = snapshot.ResultLanguage;
        entity.ResultCopyCount = snapshot.ResultCopyCount;
        entity.SeparatePassedResults = snapshot.SeparatePassedResults;
        entity.ConformityDeclaration = snapshot.ConformityDeclaration;
        entity.OtherRequirements = snapshot.OtherRequirements;
        entity.SubContract = snapshot.SubContract;

        // === Thông tin chi phí ===
        entity.TotalCost = snapshot.TotalCost;
        entity.TotalCostInWords = snapshot.TotalCostInWords;
        entity.ReceiptNumber = snapshot.ReceiptNumber;

        // === Người phụ trách ===
        entity.SupervisorId = snapshot.SupervisorId;
        entity.DirectorId = snapshot.DirectorId;

        // === Yêu cầu về lấy mẫu & giao trả ===
        entity.SamplingRequirement = snapshot.SamplingRequirement;
        entity.SamplingMethod = snapshot.SamplingMethod;
        entity.DeliveryDirectPickup = snapshot.DeliveryDirectPickup;
        entity.DeliveryPostal = snapshot.DeliveryPostal;
        entity.ReturnStoredSample = snapshot.ReturnStoredSample;
        entity.SampleStorage = snapshot.SampleStorage;
        entity.ResultDeliveryDate = snapshot.ResultDeliveryDate;
        entity.DeliveryEmail = snapshot.DeliveryEmail;
        entity.DeliveryFax = snapshot.DeliveryFax;
        entity.PublicResultViaQr = snapshot.PublicResultViaQr;
        entity.SampleStorageDays = snapshot.SampleStorageDays;

        // === Đơn vị nhận báo cáo KQ / Thông tin xuất hóa đơn ===
        entity.ReportRecipientIsOther = snapshot.ReportRecipientIsOther;
        entity.ReportRecipientName = snapshot.ReportRecipientName;
        entity.ReportRecipientAddress = snapshot.ReportRecipientAddress;
        entity.ReportRecipientContactPerson = snapshot.ReportRecipientContactPerson;
        entity.ReportRecipientPhone = snapshot.ReportRecipientPhone;
        entity.ReportRecipientEmail = snapshot.ReportRecipientEmail;
        entity.InvoiceIsOther = snapshot.InvoiceIsOther;
        entity.InvoiceCompanyName = snapshot.InvoiceCompanyName;
        entity.InvoiceTaxCode = snapshot.InvoiceTaxCode;
        entity.InvoiceContactPerson = snapshot.InvoiceContactPerson;
        entity.InvoicePhone = snapshot.InvoicePhone;
        entity.InvoiceEmail = snapshot.InvoiceEmail;

        // === Thông tin khác ===
        entity.Notes = snapshot.Notes;
        entity.ExpectedCompletionDate = snapshot.ExpectedCompletionDate;
        entity.ChangeRequest = snapshot.ChangeRequest;
        entity.AgreeTerms = snapshot.AgreeTerms;
    }

    #endregion

    #region Override Delete with Validation

    public override async Task DeleteAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        if (!CanDelete(entity.Status))
        {
            throw new Common.Exceptions.InvalidOperationException(
                $"Không thể xóa phiếu yêu cầu khi trạng thái là '{GetStatusLabel(entity.Status)}'", "status"
            );
        }

        // Delete samples and indicators first
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == id);
        foreach (var sample in samples)
        {
            var indicators = await _sampleIndicatorRepository.GetListAsync(i => i.TestRequestSampleId == sample.Id);
            foreach (var indicator in indicators)
            {
                await _sampleIndicatorRepository.DeleteAsync(indicator);
            }
            await _sampleRepository.DeleteAsync(sample);
        }

        // Delete laboratory tasks
        var tasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == id);
        foreach (var task in tasks)
        {
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(ti => ti.LaboratoryTaskId == task.Id);
            foreach (var taskIndicator in taskIndicators)
            {
                await _laboratoryTaskIndicatorRepository.DeleteAsync(taskIndicator);
            }
            await _laboratoryTaskRepository.DeleteAsync(task);
        }

        await Repository.DeleteAsync(id);
    }

    #endregion

    #region Validation

    /// <summary>
    /// Kiểm tra số hợp đồng có tồn tại không
    /// </summary>
    public async Task<bool> CheckContractNumberExistsAsync(string contractNumber, Guid? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(contractNumber))
        {
            return false;
        }

            var query = await Repository.GetQueryableAsync();

            if (excludeId.HasValue)
            {
            // Exclude current record when updating    
                return query.Any(x => x.ContractNumber == contractNumber && x.Id != excludeId.Value);
            }

            return query.Any(x => x.ContractNumber == contractNumber);
    }

    /// <summary>
    /// Lấy thông tin tiến trình (timeline) của phiếu yêu cầu
    /// Timeline mới theo workflow:
    /// New → PendingPayment/NoPaymentRequired → Paid → UnderReview → RequestApproved
    /// → SampleSent → InProgress → ReportPublished → Completed
    /// </summary>
    public async Task<TestRequestTimelineDto> GetTimelineAsync(Guid id)
    {
        var testRequest = await Repository.GetAsync(id);

        if (testRequest == null)
        {
            throw new Common.Exceptions.EntityNotFoundException("TestRequest", id);
        }

        var result = new TestRequestTimelineDto
        {
            Id = testRequest.Id,
            Status = testRequest.Status,
            Steps = new List<TimelineStepDto>()
        };

        var currentStatus = testRequest.Status;

        // Get laboratories from sample indicators for SampleSent step (batch loading to avoid N+1)
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == id);
        var sampleIds = samples.Select(s => s.Id).ToList();
        var allIndicators = sampleIds.Count > 0
            ? await _sampleIndicatorRepository.GetListAsync(i => sampleIds.Contains(i.TestRequestSampleId))
            : new List<TestRequestSampleIndicator>();
        // Tên phòng: snapshot trên chỉ tiêu trước, thiếu mới tra master (kể cả đã xóa mềm)
        var masterLabNames = await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(allIndicators.Select(i => i.LaboratoryId));
        var snapshotLabNames = allIndicators
            .Where(i => i.LaboratoryId.HasValue && !string.IsNullOrWhiteSpace(i.LaboratoryName))
            .GroupBy(i => i.LaboratoryId!.Value)
            .ToDictionary(g => g.Key, g => g.First().LaboratoryName);
        // Giữ thứ tự phòng như cũ (thứ tự master), phòng không còn trong master xếp cuối
        var orderedLabIds = masterLabNames.Keys
            .Concat(snapshotLabNames.Keys.Where(labId => !masterLabNames.ContainsKey(labId)));
        var laboratories = new List<string>();
        foreach (var labId in orderedLabIds)
        {
            var labName = MasterDataSnapshotService.Pick(
                snapshotLabNames.GetValueOrDefault(labId), masterLabNames.GetValueOrDefault(labId)) ?? "";
            if (!string.IsNullOrEmpty(labName) && !laboratories.Contains(labName))
            {
                laboratories.Add(labName);
            }
        }

        // Get receipt for payment date info (PendingDate on TestRequest is never set, Receipt.PaidDate is the real payment date)
        var receipt = await _receiptRepository.FirstOrDefaultAsync(r => r.TestRequestId == id);

        // Build steps from newest to oldest (top to bottom in UI)
        // Sử dụng date fields để xác định step nào đã hoàn thành (vì status enum values không theo thứ tự timeline)
        var isCancelled = currentStatus == TestRequestStatus.Cancelled;

        // Get creator name for fallback (used in New step if no specific data)
        var creatorName = await _userNameProvider.GetUserNameAsync(testRequest.CreatorId);

        // === Step 0: Đã hủy (Cancelled) - chỉ hiện khi đã bị hủy ===
        if (isCancelled)
        {
            result.Steps.Add(new TimelineStepDto
            {
                Title = "Đã hủy",
                Status = "cancelled",
                Date = testRequest.CancelledDate,
                UserId = testRequest.CancelledByUserId,
                UserName = testRequest.CancelledByUserName,
                Note = testRequest.CancellationReason
            });
        }

        // === Step 1: Hoàn thành (Completed) ===
        var isCompleted = currentStatus == TestRequestStatus.Completed;
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Hoàn thành",
            Status = isCompleted ? "completed" : "pending",
            Date = testRequest.CompletedDate,
            UserId = testRequest.CompletedByUserId,
            UserName = testRequest.CompletedByUserName
        });

        // === Step 2: Đã phát hành BC (ReportPublished) - replaces old ResultSent ===
        // Check date field hoặc status
        var isReportPublished = isCancelled
            ? testRequest.ReportPublishedDate.HasValue
            : (currentStatus == TestRequestStatus.ReportPublished ||
               currentStatus == TestRequestStatus.Completed ||
               testRequest.ReportPublishedDate.HasValue);
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Đã phát hành BC",
            Status = isReportPublished ? "completed" : "pending",
            Date = testRequest.ReportPublishedDate,
            UserId = testRequest.ReportPublishedByUserId,
            UserName = testRequest.ReportPublishedByUserName
        });

        // === Step 2.5: Đã duyệt KQ (Approved) - QLCL đã duyệt toàn bộ chỉ tiêu ===
        // ApprovedDate được set khi QLCL duyệt tất cả chỉ tiêu (QualityManagementTask -> PendingPublish)
        var isApproved = isCancelled
            ? testRequest.ApprovedDate.HasValue
            : (testRequest.ApprovedDate.HasValue ||
               currentStatus == TestRequestStatus.Approved ||
               currentStatus == TestRequestStatus.PartialResultSent ||
               currentStatus == TestRequestStatus.ReportPublished ||
               currentStatus == TestRequestStatus.Completed);
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Đã duyệt KQ",
            Status = isApproved ? "completed" : "pending",
            Date = testRequest.ApprovedDate,
            UserId = testRequest.ApprovedByUserId,
            UserName = testRequest.ApprovedByUserName
        });

        // === Step 2.6: Chờ phê duyệt KQ (PendingApproval) - KTV gửi KQ chờ QLCL phê duyệt ===
        var isPendingApproval = isCancelled
            ? testRequest.PendingApprovalDate.HasValue
            : (testRequest.PendingApprovalDate.HasValue ||
               currentStatus == TestRequestStatus.PendingApproval ||
               currentStatus == TestRequestStatus.Approved ||
               currentStatus == TestRequestStatus.PartialResultSent ||
               currentStatus == TestRequestStatus.ReportPublished ||
               currentStatus == TestRequestStatus.Completed);
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Chờ phê duyệt KQ",
            Status = isPendingApproval ? "completed" : "pending",
            Date = testRequest.PendingApprovalDate,
            UserId = testRequest.PendingApprovalByUserId,
            UserName = testRequest.PendingApprovalByUserName
        });

        // === Step 3: Đang thử nghiệm (InProgress) ===
        var isInProgress = isCancelled
            ? testRequest.InProgressDate.HasValue
            : (testRequest.InProgressDate.HasValue ||
               currentStatus == TestRequestStatus.InProgress ||
               currentStatus == TestRequestStatus.PendingApproval ||
               currentStatus == TestRequestStatus.Approved ||
               currentStatus == TestRequestStatus.PendingChangeApproval ||
               currentStatus == TestRequestStatus.PartialResultSent ||
               currentStatus == TestRequestStatus.ReportPublished ||
               currentStatus == TestRequestStatus.Completed);
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Đang thử nghiệm",
            Status = isInProgress ? "completed" : "pending",
            Date = testRequest.InProgressDate,
            UserId = testRequest.InProgressByUserId,
            UserName = testRequest.InProgressByUserName
        });

        // === Step 4: Đã gửi mẫu (SampleSent) ===
        var isSampleSent = isCancelled
            ? testRequest.SampleSentDate.HasValue
            : (testRequest.SampleSentDate.HasValue ||
               currentStatus == TestRequestStatus.SampleSent ||
               currentStatus == TestRequestStatus.InProgress ||
               currentStatus == TestRequestStatus.PendingApproval ||
               currentStatus == TestRequestStatus.Approved ||
               currentStatus == TestRequestStatus.PendingChangeApproval ||
               currentStatus == TestRequestStatus.PartialResultSent ||
               currentStatus == TestRequestStatus.ReportPublished ||
               currentStatus == TestRequestStatus.Completed);
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Đã gửi mẫu",
            Status = isSampleSent ? "completed" : "pending",
            Date = testRequest.SampleSentDate,
            UserId = testRequest.SampleSentByUserId,
            UserName = testRequest.SampleSentByUserName,
            ExtraInfo = isSampleSent && laboratories.Count > 0 ? laboratories : null
        });

        // === Step 5: Đã duyệt yêu cầu (RequestApproved) ===
        // Khi tất cả phòng lab đã xét duyệt xong
        var isRequestApproved = isCancelled
            ? testRequest.RequestApprovedDate.HasValue
            : (currentStatus == TestRequestStatus.RequestApproved ||
               currentStatus == TestRequestStatus.SampleSent ||
               currentStatus == TestRequestStatus.InProgress ||
               currentStatus == TestRequestStatus.PendingApproval ||
               currentStatus == TestRequestStatus.Approved ||
               currentStatus == TestRequestStatus.PendingChangeApproval ||
               currentStatus == TestRequestStatus.PartialResultSent ||
               currentStatus == TestRequestStatus.ReportPublished ||
               currentStatus == TestRequestStatus.Completed);
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Đã duyệt yêu cầu",
            Status = isRequestApproved ? "completed" : "pending",
            Date = testRequest.RequestApprovedDate,
            UserId = null,
            UserName = null
        });

        // === Step 6: Đang xem xét YC (UnderReview) ===
        var isUnderReview = isCancelled
            ? testRequest.UnderReviewDate.HasValue
            : (testRequest.UnderReviewDate.HasValue ||
               currentStatus == TestRequestStatus.UnderReview ||
               currentStatus == TestRequestStatus.WaitingCustomerConfirm ||
               currentStatus == TestRequestStatus.RequestApproved ||
               currentStatus == TestRequestStatus.SampleSent ||
               currentStatus == TestRequestStatus.InProgress ||
               currentStatus == TestRequestStatus.PendingApproval ||
               currentStatus == TestRequestStatus.Approved ||
               currentStatus == TestRequestStatus.PendingChangeApproval ||
               currentStatus == TestRequestStatus.PartialResultSent ||
               currentStatus == TestRequestStatus.ReportPublished ||
               currentStatus == TestRequestStatus.Completed);
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Đang xem xét YC",
            Status = isUnderReview ? "completed" : "pending",
            Date = testRequest.UnderReviewDate,
            UserId = testRequest.UnderReviewByUserId,
            UserName = testRequest.UnderReviewByUserName
        });

        // === Step 7: Đã thanh toán (Paid) - CHỈ hiển thị cho mẫu thường (không phải mẫu nhiệm vụ) ===
        // Mẫu nhiệm vụ không cần thanh toán nên bỏ qua step này
        if (!testRequest.SampleTypeTask)
        {
            var isPaid = testRequest.PaymentReceived;
            // Use Receipt.PaidDate as the real payment date (TestRequest.PendingDate is never set)
            var paidByUserName = receipt?.PaidDate.HasValue == true && receipt.LastModifierId.HasValue
                ? await _userNameProvider.GetUserNameAsync(receipt.LastModifierId)
                : null;
            result.Steps.Add(new TimelineStepDto
            {
                Title = "Đã thanh toán",
                Status = isPaid ? "completed" : "pending",
                Date = receipt?.PaidDate,
                UserId = receipt?.PaidDate.HasValue == true ? receipt.LastModifierId : null,
                UserName = paidByUserName
            });
        }

        // === Step 8: Chờ thanh toán / Không cần thanh toán (PendingPayment / NoPaymentRequired) ===
        // Mẫu nhiệm vụ (SampleTypeTask): hiển thị "Không cần thanh toán"
        // Mẫu thường: hiển thị "Chờ thanh toán"
        // Dựa vào flag SentToAccounting hoặc PaymentReceived (nếu đã thanh toán thì chờ thanh toán cũng xanh)
        var isSentToAccounting = testRequest.SentToAccounting ||
               testRequest.PaymentReceived ||
               currentStatus == TestRequestStatus.PendingPayment ||
               currentStatus == TestRequestStatus.NoPaymentRequired ||
               currentStatus == TestRequestStatus.Paid;
        var paymentStepTitle = testRequest.SampleTypeTask ? "Không cần thanh toán" : "Chờ thanh toán";
        // Use Receipt.CreationTime as the actual "sent to accounting" date (more accurate than TestRequest.CreationTime)
        var sentToAccountingDate = receipt?.CreationTime ?? testRequest.CreationTime;
        var sentToAccountingUserId = receipt?.CreatorId ?? testRequest.CreatorId;
        var sentToAccountingUserName = receipt?.CreatorId != null && receipt.CreatorId != testRequest.CreatorId
            ? await _userNameProvider.GetUserNameAsync(receipt.CreatorId)
            : creatorName;
        result.Steps.Add(new TimelineStepDto
        {
            Title = paymentStepTitle,
            Status = isSentToAccounting ? "completed" : "pending",
            Date = isSentToAccounting ? sentToAccountingDate : null,
            UserId = isSentToAccounting ? sentToAccountingUserId : null,
            UserName = isSentToAccounting ? sentToAccountingUserName : null
        });

        // === Step 9: Mới (New) - luôn completed vì đây là bước đầu ===
        result.Steps.Add(new TimelineStepDto
        {
            Title = "Mới",
            Status = "completed",
            Date = testRequest.CreationTime,
            UserId = testRequest.CreatorId,
            UserName = creatorName
        });

        // Post-processing: mark "current" step and clean up cancelled timeline
        if (isCancelled)
        {
            // When cancelled, remove pending steps - only show what actually happened
            result.Steps = result.Steps.Where(s => s.Status != "pending").ToList();
        }
        else if (currentStatus != TestRequestStatus.Completed)
        {
            // Mark the NEXT step to happen as "current" (yellow clock)
            // This is the last pending step in the list (closest to the completed boundary)
            // Steps already reached stay "completed" (blue check + date shown)
            var nextStep = result.Steps.LastOrDefault(s => s.Status == "pending");
            if (nextStep != null)
            {
                nextStep.Status = "current";
            }
        }

        return result;
    }

    /// <summary>
    /// Lấy danh sách công việc cần làm cho SampleReceiver (dùng cho popup reminder)
    /// SampleReceiver là người tạo TestRequest (CreatorId)
    /// </summary>
    public async Task<List<SampleReceiverPendingTaskDto>> GetSampleReceiverPendingTasksAsync()
    {
        var currentUserId = _currentUser.Id;
        if (!currentUserId.HasValue)
        {
            return new List<SampleReceiverPendingTaskDto>();
        }

        // Phiếu do người dùng hiện tại tạo (CreatorId), tại chi nhánh đang chọn (filter IMultiBranch):
        // - Cần chuyển mẫu: Đã thanh toán / Không cần thanh toán (mẫu nhiệm vụ)
        // - Cần trả kết quả: Đã phát hành BC / Đã trả 1 phần KQ (ResultSent = trạng thái cũ, giữ cho dữ liệu cũ)
        // Đồng bộ với mapSampleReceiverTasks (FE, khung Việc cần làm).
        var transferStatuses = new[] { TestRequestStatus.Paid, TestRequestStatus.NoPaymentRequired };
        var returnStatuses = new[]
        {
            TestRequestStatus.ReportPublished,
            TestRequestStatus.PartialResultSent,
            TestRequestStatus.ResultSent
        };

        var query = await Repository.GetQueryableAsync();
        var testRequests = await AsyncExecuter.ToListAsync(
            query.Where(x =>
                x.CreatorId == currentUserId.Value &&
                (transferStatuses.Contains(x.Status) || returnStatuses.Contains(x.Status)))
        );

        return testRequests.Select(tr => new SampleReceiverPendingTaskDto
        {
            Id = tr.Id,
            ContractNumber = tr.ContractNumber ?? tr.RequestNumber,
            TaskName = transferStatuses.Contains(tr.Status)
                ? "Cần chuyển mẫu thử nghiệm"
                : "Cần trả kết quả cho khách hàng",
            PendingDate = tr.PendingDate,
            ExpectedCompletionDate = tr.ExpectedCompletionDate,
            Status = tr.Status,
            CustomerName = tr.CustomerName,
            SampleCount = tr.TotalSampleCount
        }).OrderBy(x => x.PendingDate).ToList();
    }

    #endregion

    #region Print Result Methods

    /// <summary>
    /// Lấy danh sách chỉ tiêu đã duyệt của TestRequest (dùng cho In KQ).
    /// Chỉ trả chỉ tiêu của các mẫu đã được QLCL duyệt TẤT CẢ chỉ tiêu (<see cref="SampleResultPrintGuard"/>).
    /// </summary>
    public async Task<List<QualityManagementIndicatorDto>> GetApprovedIndicatorsAsync(Guid id)
    {
        var testRequest = await Repository.GetAsync(id);

        // Lấy tất cả QualityManagementTask của TestRequest này
        var qualityTasks = await _qualityTaskRepository.GetListAsync(t => t.TestRequestId == id);
        var qualityTaskIds = qualityTasks.Select(t => t.Id).ToList();

        // Lấy tất cả QualityManagementIndicator đã được duyệt
        var indicators = await _qualityIndicatorRepository.GetListAsync(i =>
            qualityTaskIds.Contains(i.QualityManagementTaskId) &&
            i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved);

        var notReadySampleIds = await PrintGuard.GetNotReadySampleIdsAsync(id);

        // Map to DTO
        var result = new List<QualityManagementIndicatorDto>();
        // Cache tên chỉ tiêu cha theo (mẫu, chỉ tiêu cha) - nhiều chỉ tiêu phụ cùng cha
        var parentNameCache = new Dictionary<(Guid SampleId, Guid ParentId), (string? Name, string? FormattedName)>();
        foreach (var indicator in indicators)
        {
            // Get LaboratoryTaskIndicator to access sample, indicator, method info
            var labIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicator.LaboratoryTaskIndicatorId);
            var sampleIndicator = await _sampleIndicatorRepository.GetAsync(labIndicator.TestRequestSampleIndicatorId);
            if (notReadySampleIds.Contains(sampleIndicator.TestRequestSampleId))
            {
                continue;
            }

            var sample = await _sampleRepository.GetAsync(sampleIndicator.TestRequestSampleId);
            // Snapshot trước, master (kể cả đã xóa mềm) làm fallback — không throw khi danh mục đã bị xóa
            var masterIndicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);

            // Get lab info through LaboratoryTask
            var labTask = await _laboratoryTaskRepository.GetAsync(labIndicator.LaboratoryTaskId);
            var laboratoryName = MasterDataSnapshotService.Pick(
                labTask.LaboratoryName,
                (await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(new[] { labTask.LaboratoryId })).GetValueOrDefault(labTask.LaboratoryId));

            // Get specimen type name if exists
            string? specimenTypeName = null;
            if (sample.SpecimenTypeId.HasValue)
            {
                var specimenType = string.IsNullOrWhiteSpace(sample.SpecimenTypeName)
                    ? await Snapshot.FindIncludingDeletedAsync<SpecimenType>(sample.SpecimenTypeId)
                    : null;
                specimenTypeName = MasterDataSnapshotService.Pick(sample.SpecimenTypeName, specimenType?.Name);
            }

            // Get method info
            string? methodName = null;
            string? methodFormattedName = null;
            if (labIndicator.MethodId.HasValue)
            {
                var method = await Snapshot.FindIncludingDeletedAsync<TestMethod>(labIndicator.MethodId);
                methodName = MasterDataSnapshotService.Pick(labIndicator.MethodName, method?.Name);
                methodFormattedName = MasterDataSnapshotService.Pick(labIndicator.MethodFormattedName, method?.FormattedName);
            }

            // Chỉ tiêu cha (để FE In KQ chỉ cho chọn ở cấp cha): snapshot dòng cha trong mẫu trước, master làm fallback
            var parentIndicatorId = masterIndicator?.ParentIndicatorId;
            (string? Name, string? FormattedName) parentName = (null, null);
            if (parentIndicatorId.HasValue)
            {
                var cacheKey = (sample.Id, parentIndicatorId.Value);
                if (!parentNameCache.TryGetValue(cacheKey, out parentName))
                {
                    var parentSampleIndicator = await _sampleIndicatorRepository.FirstOrDefaultAsync(x =>
                        x.TestRequestSampleId == sample.Id && x.IndicatorId == parentIndicatorId.Value);
                    var parentMaster = await Snapshot.FindIncludingDeletedAsync<Indicator>(parentIndicatorId);
                    parentName = (
                        MasterDataSnapshotService.Pick(parentSampleIndicator?.IndicatorName, parentMaster?.Name),
                        MasterDataSnapshotService.Pick(parentSampleIndicator?.IndicatorFormattedName, parentMaster?.FormattedName));
                    parentNameCache[cacheKey] = parentName;
                }
            }

            result.Add(new QualityManagementIndicatorDto
            {
                Id = indicator.Id,
                ParentIndicatorId = parentIndicatorId,
                ParentIndicatorName = parentName.Name,
                ParentIndicatorFormattedName = parentName.FormattedName,
                LaboratoryTaskIndicatorId = indicator.LaboratoryTaskIndicatorId,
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
                StandardId = indicator.StandardId,
                ReferenceLimit = indicator.ReferenceLimit,
                ApprovalStatus = indicator.ApprovalStatus,
                IsResultSent = indicator.IsResultSent
            });
        }

        return result;
    }

    /// <summary>
    /// Resolve ngày in theo Lab (duplicate logic từ QualityManagementAppService vì khác repo fields).
    /// </summary>
    private async Task<(DateTime PrintDate, Dictionary<Guid, DateTime> PerLabDates, Dictionary<Guid, Guid> IndicatorLabMap)> ResolvePrintDateByLabAsync(
        Guid qualityTaskId, List<Guid> indicatorIds)
    {
        var indicators = await _qualityIndicatorRepository.GetListAsync(
            x => indicatorIds.Contains(x.Id));

        var labTaskIndicatorIds = indicators.Select(i => i.LaboratoryTaskIndicatorId).Distinct().ToList();
        var labTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            x => labTaskIndicatorIds.Contains(x.Id));
        var labTaskIndicatorDict = labTaskIndicators.ToDictionary(lti => lti.Id);

        var labTaskIds = labTaskIndicators.Select(lti => lti.LaboratoryTaskId).Distinct().ToList();
        var labTasks = await _laboratoryTaskRepository.GetListAsync(x => labTaskIds.Contains(x.Id));
        var labTaskDict = labTasks.ToDictionary(lt => lt.Id);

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

        var allTaskIndicators = await _qualityIndicatorRepository.GetListAsync(
            x => x.QualityManagementTaskId == qualityTaskId);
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

        var now = DateTime.Now;
        var perLabDates = new Dictionary<Guid, DateTime>();
        foreach (var labId in involvedLabIds)
        {
            perLabDates[labId] = existingPrintDatePerLab.TryGetValue(labId, out var existing) ? existing : now;
        }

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

    /// <summary>
    /// In kết quả đơn (1 chỉ tiêu)
    /// </summary>
    public async Task<PrintResultOutputDto> PrintSingleResultAsync(Guid id, Guid indicatorId, string? note = null, string? templateName = null, Guid? vicePresidentId = null)
    {
        var testRequest = await Repository.GetAsync(id);

        // Validate indicator exists and is approved
        var indicator = await _qualityIndicatorRepository.GetAsync(indicatorId);
        if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(new[] { indicatorId });

        // Get quality task for this indicator
        var qualityTask = await _qualityTaskRepository.GetAsync(indicator.QualityManagementTaskId);
        await ReportVersions.EnsureLegacyVersionAsync(qualityTask.TestRequestId);

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, indicatorLabMap) = await ResolvePrintDateByLabAsync(qualityTask.Id, new List<Guid> { indicatorId });

        // Generate PDF result form
        var result = await _resultFormAppService.GenerateSingleIndicatorResultFormAsync(new GenerateSingleIndicatorInput
        {
            TaskId = qualityTask.Id,
            IndicatorId = indicatorId,
            Note = note,
            TemplateName = templateName,
            VicePresidentId = vicePresidentId,
            PrintDate = printDate
        });

        // Chỉ set PrintedDate lần đầu, per-lab; LastPrintedDate cập nhật mỗi lần in
        if (!indicator.PrintedDate.HasValue)
        {
            indicator.PrintedDate = indicatorLabMap.TryGetValue(indicatorId, out var labId)
                && perLabDates.TryGetValue(labId, out var labDate) ? labDate : printDate;
        }
        indicator.IsPrinted = true;
        indicator.LastPrintedDate = DateTime.Now;
        await _qualityIndicatorRepository.UpdateAsync(indicator);

        // #19: giống in ở QLCL — tính lại trạng thái HĐ (1 phần / Đã phát hành) + phiếu → Đã phát hành BC
        await TaskStatusUpdater.UpdateTaskStatusAfterPrintAsync(qualityTask);

        var version = await ReportVersions.CreateVersionAsync(qualityTask, ReportVersionSource.TestRequest,
            new[] { new GeneratedReportFile { FileName = result.FileName, TemplateName = templateName } },
            new[] { indicatorId }, note, vicePresidentId);

        return new PrintResultOutputDto
        {
            FileName = result.FileName,
            VersionCode = version.Code
        };
    }

    /// <summary>
    /// In kết quả hỗn hợp (nhiều chỉ tiêu)
    /// </summary>
    public async Task<PrintResultOutputDto> PrintMixedResultAsync(Guid id, List<Guid> indicatorIds, string? note = null, string? templateName = null, Guid? vicePresidentId = null)
    {
        var testRequest = await Repository.GetAsync(id);

        // Validate all indicators are approved
        var indicatorsToPrint = new List<QualityManagementIndicator>();
        foreach (var indicatorId in indicatorIds)
        {
            var indicator = await _qualityIndicatorRepository.GetAsync(indicatorId);
            if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
            {
                throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
            }
            indicatorsToPrint.Add(indicator);
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(indicatorIds);

        // Get first indicator to find quality task
        var firstIndicator = indicatorsToPrint.First();
        var qualityTask = await _qualityTaskRepository.GetAsync(firstIndicator.QualityManagementTaskId);
        await ReportVersions.EnsureLegacyVersionAsync(qualityTask.TestRequestId);

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, indicatorLabMap) = await ResolvePrintDateByLabAsync(qualityTask.Id, indicatorIds);

        // Generate PDF result form
        var result = await _resultFormAppService.GenerateMixedIndicatorResultFormAsync(new GenerateMixedIndicatorInput
        {
            TaskId = qualityTask.Id,
            IndicatorIds = indicatorIds,
            Note = note,
            TemplateName = templateName,
            VicePresidentId = vicePresidentId,
            PrintDate = printDate
        });

        // Chỉ set PrintedDate lần đầu, per-lab

        foreach (var indicator in indicatorsToPrint)
        {
            if (!indicator.PrintedDate.HasValue)
            {
                indicator.PrintedDate = indicatorLabMap.TryGetValue(indicator.Id, out var labId)
                    && perLabDates.TryGetValue(labId, out var labDate) ? labDate : printDate;
            }
            indicator.IsPrinted = true;
            indicator.LastPrintedDate = DateTime.Now;
            await _qualityIndicatorRepository.UpdateAsync(indicator);
        }

        // #19: giống in ở QLCL — tính lại trạng thái HĐ (1 phần / Đã phát hành) + phiếu → Đã phát hành BC
        await TaskStatusUpdater.UpdateTaskStatusAfterPrintAsync(qualityTask);

        var version = await ReportVersions.CreateVersionAsync(qualityTask, ReportVersionSource.TestRequest,
            new[] { new GeneratedReportFile { FileName = result.FileName, TemplateName = templateName } },
            indicatorIds, note, vicePresidentId);

        return new PrintResultOutputDto
        {
            FileName = result.FileName,
            VersionCode = version.Code
        };
    }

    /// <summary>
    /// In kết quả hỗn hợp theo từng mẫu (mỗi mẫu = 1 file riêng)
    /// </summary>
    public async Task<PrintMultiResultOutputDto> PrintMixedPerSampleResultAsync(Guid id, PrintMixedDto input)
    {
        var testRequest = await Repository.GetAsync(id);

        var indicatorsToPrint = new List<QualityManagementIndicator>();
        foreach (var indicatorId in input.IndicatorIds)
        {
            var indicator = await _qualityIndicatorRepository.GetAsync(indicatorId);
            if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
                throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
            indicatorsToPrint.Add(indicator);
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(input.IndicatorIds);

        var firstIndicator = indicatorsToPrint.First();
        var qualityTask = await _qualityTaskRepository.GetAsync(firstIndicator.QualityManagementTaskId);
        await ReportVersions.EnsureLegacyVersionAsync(qualityTask.TestRequestId);

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, indicatorLabMap) = await ResolvePrintDateByLabAsync(qualityTask.Id, input.IndicatorIds);

        var results = await _resultFormAppService.GenerateMixedPerSampleResultFormAsync(new GenerateMixedIndicatorInput
        {
            TaskId = qualityTask.Id,
            IndicatorIds = input.IndicatorIds,
            Note = input.Note,
            TemplateName = input.TemplateName,
            VicePresidentId = input.VicePresidentId,
            PrintDate = printDate
        });

        // Chỉ set PrintedDate lần đầu, per-lab
        foreach (var indicator in indicatorsToPrint)
        {
            if (!indicator.PrintedDate.HasValue)
            {
                indicator.PrintedDate = indicatorLabMap.TryGetValue(indicator.Id, out var labId)
                    && perLabDates.TryGetValue(labId, out var labDate) ? labDate : printDate;
            }
            indicator.IsPrinted = true;
            indicator.LastPrintedDate = DateTime.Now;
            await _qualityIndicatorRepository.UpdateAsync(indicator);
        }

        // #19: giống in ở QLCL — tính lại trạng thái HĐ (1 phần / Đã phát hành) + phiếu → Đã phát hành BC
        await TaskStatusUpdater.UpdateTaskStatusAfterPrintAsync(qualityTask);

        var version = await ReportVersions.CreateVersionAsync(qualityTask, ReportVersionSource.TestRequest,
            results.Select(r => new GeneratedReportFile
            {
                FileName = r.FileName,
                TemplateName = input.TemplateName ?? "QLNN",
                SampleCodeHint = r.SampleCode
            }).ToList(),
            input.IndicatorIds, input.Note, input.VicePresidentId);

        return new PrintMultiResultOutputDto
        {
            Results = results.Select(r => new PrintResultItemDto
            {
                FileName = r.FileName,
                SampleCode = r.SampleCode ?? "",
                TemplateName = input.TemplateName ?? "QLNN"
            }).ToList(),
            VersionCode = version.Code
        };
    }

    /// <summary>
    /// In kết quả đơn với nhiều chỉ tiêu và nhiều templates (batch processing)
    /// Generates (labs × templates) PDFs - mỗi lab với mỗi template = 1 PDF
    /// Indicators của cùng 1 lab sẽ được gộp vào 1 PDF (dùng mixed-style)
    /// </summary>
    public async Task<PrintMultiResultOutputDto> PrintMultiSingleResultAsync(Guid id, PrintMultiSingleDto input)
    {
        if (input.IndicatorIds == null || input.IndicatorIds.Count == 0)
        {
            throw new Common.Exceptions.ValidationException("indicatorIds", "Vui lòng chọn ít nhất một chỉ tiêu");
        }

        if (input.TemplateNames == null || input.TemplateNames.Count == 0)
        {
            throw new Common.Exceptions.ValidationException("templateNames", "Vui lòng chọn ít nhất một biểu mẫu");
        }

        var testRequest = await Repository.GetAsync(id);

        // Load all selected indicators
        var qualityIndicators = await _qualityIndicatorRepository.GetListAsync(
            x => input.IndicatorIds.Contains(x.Id));

        // Validate all indicators are approved
        foreach (var indicator in qualityIndicators)
        {
            if (indicator.ApprovalStatus != QualityIndicatorApprovalStatus.Approved)
            {
                throw new Common.Exceptions.InvalidOperationException("Chỉ có thể in kết quả đã được duyệt.", "indicator");
            }
        }

        await PrintGuard.EnsureSamplesReadyToPrintAsync(input.IndicatorIds);

        // Get first indicator to find quality task
        var firstIndicator = qualityIndicators.First();
        var qualityTask = await _qualityTaskRepository.GetAsync(firstIndicator.QualityManagementTaskId);
        await ReportVersions.EnsureLegacyVersionAsync(qualityTask.TestRequestId);

        // Xác định ngày in theo Lab
        var (printDate, perLabDates, _) = await ResolvePrintDateByLabAsync(qualityTask.Id, input.IndicatorIds);

        // Get LaboratoryTaskIndicators to find LaboratoryId
        var labTaskIndicatorIds = qualityIndicators.Select(qi => qi.LaboratoryTaskIndicatorId).ToList();
        var labTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            x => labTaskIndicatorIds.Contains(x.Id));
        var labTaskIndicatorDict = labTaskIndicators.ToDictionary(lti => lti.Id);

        // Get LaboratoryTasks to find LaboratoryId
        var labTaskIds = labTaskIndicators.Select(lti => lti.LaboratoryTaskId).Distinct().ToList();
        var labTasks = await _laboratoryTaskRepository.GetListAsync(x => labTaskIds.Contains(x.Id));
        var labTaskDict = labTasks.ToDictionary(lt => lt.Id);

        // Get TestRequestSampleIndicators to find SampleId
        var sampleIndicatorIds = labTaskIndicators.Select(lti => lti.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(
            x => sampleIndicatorIds.Contains(x.Id));
        var sampleIndicatorDict = sampleIndicators.ToDictionary(si => si.Id);

        // Get TestRequestSamples to get SampleCode, SampleName
        var sampleIds = sampleIndicators.Select(si => si.TestRequestSampleId).Distinct().ToList();
        var samples = await _sampleRepository.GetListAsync(x => sampleIds.Contains(x.Id));
        var sampleDict = samples.ToDictionary(s => s.Id);

        // Build mapping: QualityManagementIndicator.Id -> (LaboratoryId, SampleId, SampleCode, SampleName)
        var indicatorToLabSample = new Dictionary<Guid, (Guid LabId, Guid SampleId, string SampleCode, string SampleName)>();
        foreach (var qi in qualityIndicators)
        {
            if (labTaskIndicatorDict.TryGetValue(qi.LaboratoryTaskIndicatorId, out var lti))
            {
                if (labTaskDict.TryGetValue(lti.LaboratoryTaskId, out var lt))
                {
                    if (sampleIndicatorDict.TryGetValue(lti.TestRequestSampleIndicatorId, out var si))
                    {
                        if (sampleDict.TryGetValue(si.TestRequestSampleId, out var sample))
                        {
                            indicatorToLabSample[qi.Id] = (lt.LaboratoryId, sample.Id, sample.SampleCode, sample.SampleName);
                        }
                    }
                }
            }
        }

        // Group indicators by (LaboratoryId, SampleId) instead of just LaboratoryId
        var indicatorsByLabSample = qualityIndicators
            .Where(qi => indicatorToLabSample.ContainsKey(qi.Id))
            .GroupBy(qi => (indicatorToLabSample[qi.Id].LabId, indicatorToLabSample[qi.Id].SampleId))
            .ToDictionary(g => g.Key, g => g.ToList());

        // Get laboratory names
        // Snapshot tên phòng trên LaboratoryTask trước, thiếu mới tra master (kể cả đã xóa mềm)
        var labIds = indicatorsByLabSample.Keys.Select(k => k.LabId).Distinct().ToList();
        var masterLabNames = await Snapshot.GetLaboratoryNamesIncludingDeletedAsync(labIds);
        var labDict = labIds.ToDictionary(
            labId => labId,
            labId => MasterDataSnapshotService.Pick(
                labTasks.FirstOrDefault(lt => lt.LaboratoryId == labId && !string.IsNullOrWhiteSpace(lt.LaboratoryName))?.LaboratoryName,
                masterLabNames.GetValueOrDefault(labId)) ?? "");

        var results = new List<PrintResultItemDto>();
        var versionFiles = new List<GeneratedReportFile>();

        // Generate ((lab-sample combinations) × templates) PDFs
        foreach (var templateName in input.TemplateNames)
        {
            // QT.10-BM02: 1 file cho tất cả mẫu đã chọn (bảng kết quả lặp lại theo từng mẫu)
            if (TemplateConstants.IsQT10CombinedTemplate(templateName))
            {
                var combinedIndicators = qualityIndicators.Where(qi => indicatorToLabSample.ContainsKey(qi.Id)).ToList();
                var combinedResult = await _resultFormAppService.GenerateQT10ResultFormAsync(new GenerateMixedIndicatorInput
                {
                    TaskId = qualityTask.Id,
                    IndicatorIds = combinedIndicators.Select(qi => qi.Id).ToList(),
                    Note = input.Note,
                    TemplateName = templateName,
                    VicePresidentId = input.VicePresidentId,
                    PrintDate = printDate
                });

                results.Add(QT10PrintHelper.BuildCombinedPrintResultItem(combinedResult, templateName, combinedIndicators
                    .Select(qi => indicatorToLabSample[qi.Id])
                    .Select(m => (m.LabId, labDict.GetValueOrDefault(m.LabId, ""), m.SampleId, m.SampleName))));
                versionFiles.Add(new GeneratedReportFile { FileName = combinedResult.FileName, TemplateName = templateName, IndicatorIds = combinedIndicators.Select(qi => qi.Id).ToList() });
                continue;
            }

            foreach (var labSampleGroup in indicatorsByLabSample)
            {
                var (labId, sampleId) = labSampleGroup.Key;
                var labSampleIndicators = labSampleGroup.Value;
                var labName = labDict.GetValueOrDefault(labId, "Unknown Lab");

                // Get sample info from first indicator in this group
                var firstGroupIndicator = labSampleIndicators.First();
                var (_, _, sampleCode, sampleName) = indicatorToLabSample[firstGroupIndicator.Id];

                // Mỗi file PDF chỉ chứa 1 lab → dùng ngày in của lab đó
                var labPrintDate = perLabDates.TryGetValue(labId, out var ld) ? ld : printDate;
                GenerateResultFormOutput result;

                if (TemplateConstants.IsQT10Template(templateName))
                {
                    // QT.10-BM01: 1 file / mẫu
                    result = await _resultFormAppService.GenerateQT10ResultFormAsync(new GenerateMixedIndicatorInput
                    {
                        TaskId = qualityTask.Id,
                        IndicatorIds = labSampleIndicators.Select(qi => qi.Id).ToList(),
                        Note = input.Note,
                        TemplateName = templateName,
                        VicePresidentId = input.VicePresidentId,
                        PrintDate = labPrintDate
                    });
                }
                else if (labSampleIndicators.Count == 1)
                {
                    // Single indicator - use single form
                    result = await _resultFormAppService.GenerateSingleIndicatorResultFormAsync(new GenerateSingleIndicatorInput
                    {
                        TaskId = qualityTask.Id,
                        IndicatorId = labSampleIndicators[0].Id,
                        Note = input.Note,
                        TemplateName = templateName,
                        VicePresidentId = input.VicePresidentId,
                        PrintDate = labPrintDate
                    });
                }
                else
                {
                    // Multiple indicators - use mixed form
                    result = await _resultFormAppService.GenerateMixedIndicatorResultFormAsync(new GenerateMixedIndicatorInput
                    {
                        TaskId = qualityTask.Id,
                        IndicatorIds = labSampleIndicators.Select(qi => qi.Id).ToList(),
                        Note = input.Note,
                        TemplateName = templateName,
                        VicePresidentId = input.VicePresidentId,
                        PrintDate = labPrintDate
                    });
                }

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
                versionFiles.Add(new GeneratedReportFile { FileName = result.FileName, TemplateName = templateName, IndicatorIds = labSampleIndicators.Select(qi => qi.Id).ToList() });
            }
        }

        // Chỉ set PrintedDate lần đầu, per-lab
        foreach (var indicator in qualityIndicators)
        {
            if (!indicator.PrintedDate.HasValue)
            {
                var indLabId = indicatorToLabSample.TryGetValue(indicator.Id, out var mapping) ? mapping.LabId : Guid.Empty;
                indicator.PrintedDate = perLabDates.TryGetValue(indLabId, out var labDate) ? labDate : printDate;
            }
            indicator.IsPrinted = true;
            indicator.LastPrintedDate = DateTime.Now;
            await _qualityIndicatorRepository.UpdateAsync(indicator);
        }

        // #19: giống in ở QLCL — tính lại trạng thái HĐ (1 phần / Đã phát hành) + phiếu → Đã phát hành BC
        await TaskStatusUpdater.UpdateTaskStatusAfterPrintAsync(qualityTask);

        // Chỉ tiêu không map được lab/mẫu thì không có trong file nào → không tính vào phiên bản
        var version = await ReportVersions.CreateVersionAsync(qualityTask, ReportVersionSource.TestRequest,
            versionFiles, versionFiles.SelectMany(f => f.IndicatorIds ?? Array.Empty<Guid>()).Distinct().ToList(),
            input.Note, input.VicePresidentId);

        return new PrintMultiResultOutputDto
        {
            Results = results,
            VersionCode = version.Code
        };
    }

    #endregion

    #region Payment Flow Methods

    /// <summary>
    /// Gửi kế toán - Tạo Receipt và xử lý theo loại mẫu
    /// - Mẫu nhiệm vụ (SampleTypeTask): Receipt = NoPaymentRequired, TestRequest -> Paid (auto, không chờ thanh toán)
    /// - Mẫu thường: Receipt = PendingPayment, chờ kế toán xác nhận thanh toán
    /// User click "Gửi QLKT" để chuyển sang UnderReview
    /// </summary>
    public async Task<Guid> SendToAccountingAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        // Cho phép gửi kế toán khi status là PendingPayment (sau khi In phiếu XN)
        if (entity.Status != TestRequestStatus.PendingPayment)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ có thể gửi kế toán khi trạng thái là 'Chờ thanh toán'", "status");
        }

        // Check if Receipt already exists (shouldn't happen, but safety check)
        var existingReceipt = await _receiptRepository.FirstOrDefaultAsync(r => r.TestRequestId == id);
        if (existingReceipt != null)
        {
            throw new Common.Exceptions.InvalidOperationException("Phiếu thu đã tồn tại cho phiếu yêu cầu này", "receipt");
        }

        // Xử lý theo loại mẫu
        if (entity.SampleTypeTask)
        {
            // Mẫu nhiệm vụ: Không cần thanh toán -> chuyển sang NoPaymentRequired
            // User sẽ click "Gửi QLKT" để chuyển sang UnderReview
            var receipt = new Receipt(GuidGenerator.Create(), id, ReceiptStatus.NoPaymentRequired);
            await _receiptRepository.InsertAsync(receipt);

            entity.Status = TestRequestStatus.NoPaymentRequired;
            entity.SentToAccounting = true;
            await Repository.UpdateAsync(entity);

            return receipt.Id;
        }
        else
        {
            // Mẫu thường: Chờ kế toán xác nhận thanh toán
            var receipt = new Receipt(GuidGenerator.Create(), id, ReceiptStatus.PendingPayment);
            await _receiptRepository.InsertAsync(receipt);

            // Giữ nguyên status PendingPayment, chờ kế toán xác nhận
            entity.SentToAccounting = true;
            await Repository.UpdateAsync(entity);

            // TODO: Send notification to Accounting department

            return receipt.Id;
        }
    }

    /// <summary>
    /// Gửi QLKT - Chuyển từ PendingPayment/Paid/NoPaymentRequired sang UnderReview (Đang xem xét YC)
    /// Áp dụng cho cả mẫu thường (PendingPayment/Paid) và mẫu nhiệm vụ (NoPaymentRequired)
    /// Tạo LaboratoryTasks để QLKT có thể đánh giá các chỉ tiêu
    ///
    /// Hỗ trợ gửi partial (một phần):
    /// - Nếu chưa gửi hết tất cả chỉ tiêu → giữ nguyên status (PendingPayment/Paid/NoPaymentRequired)
    /// - Khi TẤT CẢ chỉ tiêu đã gửi → cập nhật status = UnderReview
    /// </summary>
    public async Task SendToQLKTAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        // Không cho gửi khi đã hoàn thành hoặc hủy
        if (entity.Status == TestRequestStatus.Completed || entity.Status == TestRequestStatus.Cancelled)
        {
            throw new Common.Exceptions.InvalidOperationException("Không thể gửi QLKT khi phiếu đã hoàn thành hoặc đã hủy", "status");
        }

        // Đếm tổng số indicators và số đã có LaboratoryId
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == id && !s.IsCancelled && !s.IsCustomerCancelled);
        var totalIndicatorCount = 0;
        var indicatorsWithLabCount = 0;

        foreach (var sample in samples)
        {
            var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(
                i => i.TestRequestSampleId == sample.Id);
            totalIndicatorCount += sampleIndicators.Count;
            indicatorsWithLabCount += sampleIndicators.Count(i => i.LaboratoryId.HasValue);
        }

        // Phải có ít nhất 1 indicator có LaboratoryId để gửi
        if (indicatorsWithLabCount == 0)
        {
            throw new Common.Exceptions.InvalidOperationException("Chưa có chỉ tiêu nào được chọn phòng", "laboratoryId");
        }

        // Chỉ tiêu đã ở phòng nào trước lần gửi này → để đếm chỉ tiêu/mẫu mới theo phòng (#15)
        var labIdBySentIndicatorBefore = await GetSentIndicatorLabIdsAsync(entity.Id);

        // Tạo LaboratoryTasks grouped by Laboratory để QLKT đánh giá
        // Method này sẽ tự skip các indicators đã được gửi trước đó
        await CreateLaboratoryTasksAsync(entity);

        // Lưu thời gian gửi QLKT ngay từ lần đầu tiên (không ghi đè nếu đã có)
        var isInitialSend = entity.Status == TestRequestStatus.New
            || entity.Status == TestRequestStatus.PendingPayment
            || entity.Status == TestRequestStatus.Paid
            || entity.Status == TestRequestStatus.NoPaymentRequired;

        if (isInitialSend)
        {
            if (!entity.UnderReviewDate.HasValue)
            {
                entity.UnderReviewDate = Clock.Now;
                entity.UnderReviewByUserId = _currentUser.Id;
                entity.UnderReviewByUserName = _currentUser.Name ?? _currentUser.UserName;
            }

            if (indicatorsWithLabCount == totalIndicatorCount)
            {
                entity.Status = TestRequestStatus.UnderReview;
            }

            await Repository.UpdateAsync(entity);
        }

        // #14: phiếu chưa gửi mẫu → không thông báo (QLKT nhận "Mẫu mới cần thử nghiệm" khi Gửi mẫu).
        // #15: phiếu đã gửi mẫu → "Mẫu/chỉ tiêu mới" cho phòng có chỉ tiêu mới, đếm theo phòng.
        if (entity.SampleSentDate.HasValue)
        {
            await NotifyTechnicalManagersOnIndicatorsAddedAsync(entity, labIdBySentIndicatorBefore);
        }
    }

    /// <summary>
    /// Cập nhật LaboratoryId và RequestDate cho các chỉ tiêu trước khi gửi QLKT
    /// Sử dụng trong modal "Gửi QLKT" để người dùng chọn phòng cho từng chỉ tiêu
    /// </summary>
    public async Task UpdateIndicatorsLaboratoryAsync(Guid id, UpdateIndicatorsLaboratoryInput input)
    {
        var entity = await Repository.GetAsync(id);

        // Không cho cập nhật khi đã hoàn thành hoặc hủy
        if (entity.Status == TestRequestStatus.Completed || entity.Status == TestRequestStatus.Cancelled)
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Không thể cập nhật phòng khi phiếu đã hoàn thành hoặc đã hủy",
                "status");
        }

        // Validate tất cả indicators phải có LaboratoryId
        if (input.Indicators.Any(i => i.LaboratoryId == Guid.Empty))
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Tất cả chỉ tiêu phải được chọn phòng",
                "laboratoryId");
        }

        // Get all sample indicators for validation
        var sampleIndicatorIds = input.Indicators.Select(i => i.SampleIndicatorId).ToList();
        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(
            si => sampleIndicatorIds.Contains(si.Id));

        // Validate all sample indicators belong to this test request
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == id);
        var sampleIds = samples.Select(s => s.Id).ToHashSet();

        foreach (var si in sampleIndicators)
        {
            if (!sampleIds.Contains(si.TestRequestSampleId))
            {
                throw new Common.Exceptions.InvalidOperationException(
                    "Một số chỉ tiêu không thuộc phiếu yêu cầu này",
                    "sampleIndicatorId");
            }
        }

        // Update each sample indicator
        foreach (var indicatorInput in input.Indicators)
        {
            var sampleIndicator = sampleIndicators.FirstOrDefault(si => si.Id == indicatorInput.SampleIndicatorId);
            if (sampleIndicator == null)
            {
                throw new Common.Exceptions.InvalidOperationException(
                    $"Không tìm thấy chỉ tiêu với ID: {indicatorInput.SampleIndicatorId}",
                    "sampleIndicatorId");
            }

            // Update LaboratoryId
            var oldLaboratoryId = sampleIndicator.LaboratoryId;
            sampleIndicator.LaboratoryId = indicatorInput.LaboratoryId;

            // Update RequestDate nếu có
            if (indicatorInput.RequestDate.HasValue)
            {
                sampleIndicator.RequestDate = indicatorInput.RequestDate.Value;
            }

            await SnapshotSampleIndicatorAsync(sampleIndicator, oldLaboratoryId, sampleIndicator.TestMethodId, sampleIndicator.SpecimenTypeId);
            await _sampleIndicatorRepository.UpdateAsync(sampleIndicator, autoSave: true);
        }

        await SyncRequestCompletionDateAsync(id);
    }

    /// <summary>
    /// Hủy yêu cầu thử nghiệm
    /// Cho phép hủy ở tất cả status ngoại trừ Completed, ResultSent và Cancelled
    /// </summary>
    public async Task CancelRequestAsync(Guid id, CancelTestRequestDto input)
    {
        var entity = await Repository.GetAsync(id);

        // Không cho phép hủy khi đã Completed, ResultSent hoặc đã Cancelled
        if (entity.Status == TestRequestStatus.Completed ||
            entity.Status == TestRequestStatus.ResultSent ||
            entity.Status == TestRequestStatus.Cancelled)
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Không thể hủy yêu cầu khi trạng thái là 'Hoàn thành', 'Đã gửi kết quả' hoặc 'Đã hủy'",
                "status");
        }

        // Phiếu thu luôn chuyển "Hủy yêu cầu" theo phiếu yêu cầu, kể cả khi đã thanh toán đủ
        // (bug #18: trước đây bỏ qua Paid → lọc "Hủy yêu cầu" không ra).
        // PaymentHistory + PaidDate giữ nguyên để còn biết đã thu tiền.
        var receipt = await _receiptRepository.FirstOrDefaultAsync(r => r.TestRequestId == id);
        if (receipt != null && receipt.Status != ReceiptStatus.Cancelled)
        {
            receipt.Cancel(input.Reason);
            await _receiptRepository.UpdateAsync(receipt);
        }

        // Get current user info
        var currentUserName = await _userNameProvider.GetUserNameAsync(_currentUser.Id);

        // Update TestRequest status to Cancelled and save cancellation info
        entity.Status = TestRequestStatus.Cancelled;
        entity.CancelledDate = Clock.Now;
        entity.CancelledByUserId = _currentUser.Id;
        entity.CancelledByUserName = currentUserName;
        entity.CancellationReason = input.Reason;

        await Repository.UpdateAsync(entity);
    }

    #endregion

    #region BPGN - Confirm Delivery to Customer

    /// <summary>
    /// BPGN xác nhận đã bàn giao kết quả cho khách hàng
    /// Status tự động tính dựa trên chỉ tiêu đã xuất bên QLCL
    /// </summary>
    public async Task ConfirmDeliveryToCustomerAsync(Guid id, ConfirmDeliveryInput? input = null)
    {
        var testRequest = await Repository.GetAsync(id);

        // Validate status - chỉ cho phép khi đang ở ReportPublished hoặc PartialResultSent
        if (testRequest.Status != TestRequestStatus.ReportPublished &&
            testRequest.Status != TestRequestStatus.PartialResultSent)
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Không thể xác nhận bàn giao ở trạng thái này. Yêu cầu phải ở trạng thái 'Đã phát hành báo cáo'.",
                "status");
        }

        await ApplyDeliveryToCustomerAsync(testRequest, input?.Note);
        await Repository.UpdateAsync(testRequest);
    }

    /// <summary>
    /// In phiếu bàn giao (BM03 - Sổ quản lý mẫu):
    /// Chỉ in phiếu, KHÔNG cập nhật trạng thái phiếu yêu cầu (BA chốt 2026-09-30).
    /// Mỗi lần in đều ghi lịch sử (ngày in + người in)
    /// </summary>
    public async Task<PrintHandoverOutput> PrintHandoverAsync(Guid id)
    {
        var testRequest = await Repository.GetAsync(id);

        if (testRequest.Status != TestRequestStatus.ReportPublished &&
            testRequest.Status != TestRequestStatus.PartialResultSent &&
            testRequest.Status != TestRequestStatus.Completed)
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Không thể in phiếu bàn giao ở trạng thái này. Yêu cầu phải ở trạng thái 'Đã phát hành BC', 'Đã trả 1 phần KQ' hoặc 'Hoàn thành'.",
                "status");
        }

        var document = await _resultFormAppService.GenerateSampleManagementBookAsync(id);

        var printedByUserName = await _userNameProvider.GetUserNameAsync(_currentUser.Id);
        await _deliveryHistoryRepository.InsertAsync(new TestRequestDeliveryHistory(
            GuidGenerator.Create(),
            testRequest.Id,
            printedByUserName,
            testRequest.Status));

        return new PrintHandoverOutput
        {
            FileName = document.FileName,
            Status = testRequest.Status
        };
    }

    public async Task<List<TestRequestDeliveryHistoryDto>> GetDeliveryHistoriesAsync(Guid id)
    {
        var histories = await _deliveryHistoryRepository.GetListAsync(h => h.TestRequestId == id);

        return histories
            .OrderByDescending(h => h.CreationTime)
            .Select(h => new TestRequestDeliveryHistoryDto
            {
                Id = h.Id,
                TestRequestId = h.TestRequestId,
                PrintedDate = h.CreationTime,
                PrintedByUserName = h.PrintedByUserName,
                StatusAfter = h.StatusAfter
            })
            .ToList();
    }

    /// <summary>
    /// Tính trạng thái bàn giao dựa trên chỉ tiêu đã xuất bên QLCL và ghi nhận ngày/người bàn giao.
    /// Không lưu DB - caller tự UpdateAsync.
    /// </summary>
    private async Task ApplyDeliveryToCustomerAsync(TestRequest testRequest, string? note)
    {
        var id = testRequest.Id;

        // Lấy tất cả quality tasks của test request
        var qualityTasks = await _qualityTaskRepository.GetListAsync(t => t.TestRequestId == id);

        // Lấy tất cả chỉ tiêu đã duyệt từ QualityManagementIndicator
        var allApprovedIndicators = new List<QualityManagementIndicator>();
        foreach (var task in qualityTasks)
        {
            var indicators = await _qualityIndicatorRepository.GetListAsync(i =>
                i.QualityManagementTaskId == task.Id &&
                i.ApprovalStatus == QualityIndicatorApprovalStatus.Approved);
            allApprovedIndicators.AddRange(indicators);
        }

        var totalApproved = allApprovedIndicators.Count;
        var printedCount = allApprovedIndicators.Count(i => i.IsPrinted);

        // Validate: phải có ít nhất 1 chỉ tiêu đã xuất
        if (printedCount == 0)
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Chưa có chỉ tiêu nào được xuất báo cáo.",
                "indicators");
        }

        // Tính status dựa trên chỉ tiêu đã xuất
        if (printedCount < totalApproved)
        {
            // Còn chỉ tiêu chưa xuất → PartialResultSent
            testRequest.Status = TestRequestStatus.PartialResultSent;
        }
        else
        {
            // Xuất hết → Completed
            testRequest.Status = TestRequestStatus.Completed;
            testRequest.CompletedDate = Clock.Now;
        }

        // Ghi chú nếu có
        if (!string.IsNullOrWhiteSpace(note))
        {
            testRequest.DeliveryNote = note;
        }

        testRequest.DeliveredToCustomerDate = Clock.Now;
        testRequest.DeliveredToCustomerByUserId = _currentUser.Id;
        testRequest.DeliveredToCustomerByUserName = await _userNameProvider.GetUserNameAsync(_currentUser.Id);
    }

    /// <summary>
    /// Lấy danh sách báo cáo đã xuất của TestRequest (để xem lịch sử)
    /// </summary>
    public async Task<List<PublishedReportDto>> GetPublishedReportsAsync(Guid id)
    {
        var reports = await _publishedReportRepository.GetByTestRequestIdAsync(id);
        var result = new List<PublishedReportDto>();

        foreach (var report in reports)
        {
            var creatorName = await _userNameProvider.GetUserNameAsync(report.CreatorId);

            // Parse indicator IDs from JSON
            var indicatorIds = new List<Guid>();
            try
            {
                indicatorIds = JsonSerializer.Deserialize<List<Guid>>(report.IndicatorIds) ?? new List<Guid>();
            }
            catch
            {
                // Ignore parse errors
            }

            // Get indicator names
            var indicatorNames = new List<string>();
            foreach (var indicatorId in indicatorIds)
            {
                var qualityIndicator = await _qualityIndicatorRepository.FindAsync(indicatorId);
                if (qualityIndicator != null)
                {
                    var labIndicator = await _laboratoryTaskIndicatorRepository.FindAsync(qualityIndicator.LaboratoryTaskIndicatorId);
                    if (labIndicator != null)
                    {
                        var sampleIndicator = await _sampleIndicatorRepository.FindAsync(labIndicator.TestRequestSampleIndicatorId);
                        if (sampleIndicator != null)
                        {
                            // Snapshot trước, thiếu mới tra master (kể cả đã xóa mềm)
                            var indicatorName = sampleIndicator.IndicatorName;
                            if (string.IsNullOrWhiteSpace(indicatorName))
                            {
                                indicatorName = (await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId))?.Name;
                            }
                            if (!string.IsNullOrWhiteSpace(indicatorName))
                            {
                                indicatorNames.Add(indicatorName);
                            }
                        }
                    }
                }
            }

            result.Add(new PublishedReportDto
            {
                Id = report.Id,
                TestRequestId = report.TestRequestId,
                QualityManagementTaskId = report.QualityManagementTaskId,
                FileName = report.FileName,
                ReportType = report.ReportType,
                PrintNote = report.PrintNote,
                IndicatorIds = indicatorIds,
                IndicatorNames = indicatorNames,
                CreationTime = report.CreationTime,
                CreatorName = creatorName
            });
        }

        return result;
    }

    #endregion

    #region Sync Denormalized Fields

    /// <summary>
    /// Đồng bộ ContractNumber từ TestRequest sang LaboratoryTask và QualityManagementTask
    /// </summary>
    private async Task SyncContractNumberToRelatedTasksAsync(Guid testRequestId, string? contractNumber)
    {
        var labTasks = await _laboratoryTaskRepository.GetListAsync(t => t.TestRequestId == testRequestId);
        foreach (var labTask in labTasks)
        {
            if (labTask.ContractNumber != contractNumber)
            {
                labTask.ContractNumber = contractNumber;
                await _laboratoryTaskRepository.UpdateAsync(labTask, autoSave: true);
            }
        }

        var qualityTasks = await _qualityTaskRepository.GetListAsync(t => t.TestRequestId == testRequestId);
        foreach (var qualityTask in qualityTasks)
        {
            if (qualityTask.ContractNumber != contractNumber)
            {
                qualityTask.ContractNumber = contractNumber ?? "";
                await _qualityTaskRepository.UpdateAsync(qualityTask, autoSave: true);
            }
        }
    }

    #endregion

    #region Cost Change History

    /// <summary>
    /// Lấy lịch sử thay đổi tiền của phiếu yêu cầu
    /// </summary>
    public async Task<List<CostChangeHistoryDto>> GetCostChangeHistoryAsync(Guid id)
    {
        var histories = await _costChangeHistoryRepository.GetListAsync(h => h.TestRequestId == id);
        var result = new List<CostChangeHistoryDto>();

        foreach (var history in histories.OrderByDescending(h => h.CreationTime))
        {
            var creatorName = await _userNameProvider.GetUserNameAsync(history.CreatorId);

            result.Add(new CostChangeHistoryDto
            {
                Id = history.Id,
                TestRequestId = history.TestRequestId,
                ChangeType = (int)history.ChangeType,
                ChangeTypeLabel = GetCostChangeTypeLabel(history.ChangeType),
                OldTotalCost = history.OldTotalCost,
                NewTotalCost = history.NewTotalCost,
                DifferenceAmount = history.DifferenceAmount,
                AffectedIndicatorId = history.AffectedIndicatorId,
                AffectedIndicatorName = history.AffectedIndicatorName,
                IndicatorUnitPrice = history.IndicatorUnitPrice,
                Reason = history.Reason,
                CreationTime = history.CreationTime,
                CreatorName = creatorName
            });
        }

        return result;
    }

    /// <summary>
    /// Get label for CostChangeType enum
    /// </summary>
    private static string GetCostChangeTypeLabel(CostChangeType changeType)
    {
        return changeType switch
        {
            CostChangeType.IndicatorCancelled => "KH hủy chỉ tiêu",
            CostChangeType.MethodChanged => "Thay đổi phương pháp",
            CostChangeType.SampleCancelled => "KH hủy mẫu",
            CostChangeType.ManualAdjustment => "Điều chỉnh thủ công",
            _ => "Không xác định"
        };
    }

    #endregion

    #region Sync RequestCompletionDate

    private async Task SyncRequestCompletionDateAsync(Guid testRequestId)
    {
        var labTasks = await _laboratoryTaskRepository.GetListAsync(
            t => t.TestRequestId == testRequestId);

        foreach (var labTask in labTasks)
        {
            var taskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
                lti => lti.LaboratoryTaskId == labTask.Id);

            if (taskIndicators.Count == 0) continue;

            var sampleIndicatorIds = taskIndicators
                .Select(lti => lti.TestRequestSampleIndicatorId)
                .ToList();

            var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(
                si => sampleIndicatorIds.Contains(si.Id));

            var maxRequestDate = sampleIndicators
                .Where(si => si.RequestDate.HasValue)
                .Select(si => si.RequestDate)
                .DefaultIfEmpty()
                .Max();

            if (maxRequestDate != null && labTask.RequestCompletionDate != maxRequestDate)
            {
                labTask.RequestCompletionDate = maxRequestDate;
                await _laboratoryTaskRepository.UpdateAsync(labTask, autoSave: true);
            }
        }

        var qualityTasks = await _qualityTaskRepository.GetListAsync(
            t => t.TestRequestId == testRequestId);

        if (qualityTasks.Count == 0) return;

        var overallMaxDate = labTasks
            .Where(t => t.RequestCompletionDate.HasValue)
            .Select(t => t.RequestCompletionDate)
            .DefaultIfEmpty()
            .Max();

        foreach (var qualityTask in qualityTasks)
        {
            if (overallMaxDate != null && qualityTask.RequestCompletionDate != overallMaxDate)
            {
                qualityTask.RequestCompletionDate = overallMaxDate;
                await _qualityTaskRepository.UpdateAsync(qualityTask, autoSave: true);
            }
        }
    }

    /// <summary>
    /// Lấy ID các chỉ tiêu mẫu không tính tiền (KH hủy / từ chối TN đã được KH xác nhận)
    /// </summary>
    private async Task<HashSet<Guid>> GetCostExcludedSampleIndicatorIdsAsync(List<Guid> sampleIndicatorIds)
    {
        if (sampleIndicatorIds.Count == 0) return new HashSet<Guid>();

        var labTaskIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            lti => sampleIndicatorIds.Contains(lti.TestRequestSampleIndicatorId));
        return labTaskIndicators
            .Where(lti => lti.IsExcludedFromCost())
            .Select(lti => lti.TestRequestSampleIndicatorId)
            .ToHashSet();
    }

    #endregion
}
