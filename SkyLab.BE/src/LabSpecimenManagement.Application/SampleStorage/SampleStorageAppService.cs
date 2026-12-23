using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.SampleStorage;

/// <summary>
/// Service quản lý mẫu lưu kho.
/// Trạng thái / vị trí / ngày lưu tính từ Lịch sử lưu mẫu khi đọc (bug #62), không ghi ngược vào mẫu.
/// </summary>
[Authorize]
public class SampleStorageAppService : ApplicationService, ISampleStorageAppService
{
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly IRepository<SpecimenHistory, Guid> _specimenHistoryRepository;
    private readonly IUserNameProvider _userNameProvider;

    public SampleStorageAppService(
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<SpecimenType, Guid> specimenTypeRepository,
        IRepository<SpecimenHistory, Guid> specimenHistoryRepository,
        IUserNameProvider userNameProvider)
    {
        _testRequestRepository = testRequestRepository;
        _sampleRepository = sampleRepository;
        _specimenTypeRepository = specimenTypeRepository;
        _specimenHistoryRepository = specimenHistoryRepository;
        _userNameProvider = userNameProvider;
    }

    /// <summary>
    /// Lấy danh sách HĐ có mẫu (status >= SampleSent và SampleStorage = Yes)
    /// </summary>
    public async Task<PagedResultDto<SampleStorageDto>> GetListAsync(GetSampleStorageListDto input)
    {
        var query = await _testRequestRepository.WithDetailsAsync(x => x.Samples);

        // Chỉ lấy TestRequest có SampleStorage = Yes (Có lưu mẫu) và status >= SampleSent
        query = query.Where(x => x.Status >= TestRequestStatus.SampleSent && x.SampleStorage == SampleStorageOption.Yes);

        // Tìm kiếm
        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.Trim().ToLower();
            query = query.Where(x =>
                (x.ContractNumber != null && x.ContractNumber.ToLower().Contains(search)) ||
                x.CustomerName.ToLower().Contains(search));
        }

        var ordered = query.OrderByDescending(x => x.SampleSentDate ?? x.CreationTime);

        if (!input.Status.HasValue)
        {
            var totalCount = await AsyncExecuter.CountAsync(query);
            var pageItems = await AsyncExecuter.ToListAsync(
                ordered.Skip(input.SkipCount).Take(input.MaxResultCount));
            var pageStates = await GetHistoryStatesAsync(pageItems.SelectMany(x => x.Samples));

            return new PagedResultDto<SampleStorageDto>(
                totalCount,
                pageItems.Select(tr => MapToDto(tr, pageStates)).ToList());
        }

        // Trạng thái tính từ lịch sử nên phải lọc trước rồi mới phân trang,
        // trước đây lọc sau khi phân trang → tổng số và số trang sai.
        var allItems = await AsyncExecuter.ToListAsync(ordered);
        var allStates = await GetHistoryStatesAsync(allItems.SelectMany(x => x.Samples));
        var filtered = allItems
            .Select(tr => MapToDto(tr, allStates))
            .Where(x => x.Status == input.Status.Value)
            .ToList();

        return new PagedResultDto<SampleStorageDto>(
            filtered.Count,
            filtered.Skip(input.SkipCount).Take(input.MaxResultCount).ToList());
    }

    /// <summary>
    /// Lấy chi tiết HĐ + danh sách mẫu
    /// </summary>
    public async Task<SampleStorageDetailDto> GetAsync(Guid id)
    {
        var query = await _testRequestRepository.WithDetailsAsync(x => x.Samples);
        var testRequest = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id));

        if (testRequest == null)
        {
            throw new EntityNotFoundException("TestRequest", id);
        }

        return await MapToDetailDtoAsync(testRequest);
    }

    /// <summary>
    /// Cập nhật thông tin mẫu
    /// </summary>
    public async Task UpdateSampleAsync(Guid sampleId, UpdateSampleDto input)
    {
        var sample = await _sampleRepository.GetAsync(sampleId);

        if (sample.IsCancelled)
        {
            throw new Common.Exceptions.InvalidOperationException("Không thể cập nhật mẫu đã hủy", "sample");
        }

        if (!string.IsNullOrWhiteSpace(input.SampleName))
        {
            sample.SampleName = input.SampleName;
        }

        if (!string.IsNullOrWhiteSpace(input.SampleQuantity))
        {
            sample.SampleQuantity = input.SampleQuantity;
        }

        if (!string.IsNullOrWhiteSpace(input.StatusText))
        {
            sample.StatusText = input.StatusText;
        }

        // Ngày lưu mẫu tính từ Lịch sử lưu mẫu (bug #62), không sửa ở đây

        await _sampleRepository.UpdateAsync(sample);
    }

    /// <summary>
    /// Hủy 1 mẫu
    /// </summary>
    public async Task CancelSampleAsync(Guid sampleId)
    {
        var sample = await _sampleRepository.GetAsync(sampleId);

        if (sample.IsCancelled)
        {
            throw new Common.Exceptions.InvalidOperationException("Mẫu này đã được hủy", "sample");
        }

        sample.IsCancelled = true;
        sample.CancelledDate = Clock.Now;

        await _sampleRepository.UpdateAsync(sample);
    }

    /// <summary>
    /// Hủy tất cả mẫu trong HĐ
    /// </summary>
    public async Task CancelAllSamplesAsync(Guid testRequestId)
    {
        var query = await _testRequestRepository.WithDetailsAsync(x => x.Samples);
        var testRequest = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == testRequestId));

        if (testRequest == null)
        {
            throw new EntityNotFoundException("TestRequest", testRequestId);
        }

        var now = Clock.Now;
        foreach (var sample in testRequest.Samples.Where(s => !s.IsCancelled))
        {
            sample.IsCancelled = true;
            sample.CancelledDate = now;
        }

        await _testRequestRepository.UpdateAsync(testRequest);
    }

    #region Private Methods

    /// <summary>
    /// Lịch sử lưu mẫu theo từng mẫu, mới nhất trước. 1 query cho cả lô mẫu.
    /// </summary>
    private async Task<Dictionary<Guid, List<SpecimenHistory>>> LoadHistoriesBySampleAsync(IEnumerable<TestRequestSample> samples)
    {
        var sampleIds = samples.Select(s => s.Id).Distinct().ToList();
        if (sampleIds.Count == 0)
        {
            return new Dictionary<Guid, List<SpecimenHistory>>();
        }

        var query = await _specimenHistoryRepository.GetQueryableAsync();
        var histories = await AsyncExecuter.ToListAsync(query.Where(h => sampleIds.Contains(h.SpecimenId)));

        return histories
            .GroupBy(h => h.SpecimenId)
            .ToDictionary(g => g.Key, g => SampleStorageHistoryEvaluator.OrderNewestFirst(g));
    }

    private async Task<Dictionary<Guid, SampleHistoryState>> GetHistoryStatesAsync(IEnumerable<TestRequestSample> samples)
    {
        var historiesBySample = await LoadHistoriesBySampleAsync(samples);
        return historiesBySample.ToDictionary(
            x => x.Key,
            x => SampleStorageHistoryEvaluator.Evaluate(x.Value));
    }

    private static SampleHistoryState StateOf(IReadOnlyDictionary<Guid, SampleHistoryState> states, Guid sampleId) =>
        states.TryGetValue(sampleId, out var state) ? state : SampleHistoryState.Empty;

    /// <summary>
    /// Trạng thái quản lý mẫu: xem <see cref="SampleStorageHistoryEvaluator.ResolveRequestStatus"/>.
    /// Cờ NeedDisposal do cronjob set; chưa chạy thì tính động: mẫu quá hạn lưu kho (bug #18),
    /// hoặc phiếu không nhập thời gian lưu đã hoàn thành + 5 ngày.
    /// </summary>
    private SampleStorageStatus CalculateStatus(TestRequest testRequest, IReadOnlyDictionary<Guid, SampleHistoryState> states)
    {
        var now = Clock.Now;
        var completedOverdue = SampleStorageHistoryEvaluator.IsCompletedOverdue(
            testRequest.Status, testRequest.CompletedDate, testRequest.SampleStorageDays, now);

        return SampleStorageHistoryEvaluator.ResolveRequestStatus(
            testRequest.Samples
                .Select(s =>
                {
                    var state = StateOf(states, s.Id);
                    var due = s.NeedDisposal
                        || SampleStorageHistoryEvaluator.IsStorageExpired(state, testRequest.SampleStorageDays, now);
                    return (s.IsCancelled, due, state.HistoryStatus);
                })
                .ToList(),
            completedOverdue);
    }

    private static DateTime? RequestStorageDate(TestRequest testRequest, IReadOnlyDictionary<Guid, SampleHistoryState> states) =>
        SampleStorageHistoryEvaluator.RequestStorageDate(testRequest.Samples
            .Select(s => (s.IsCancelled, SampleStorageHistoryEvaluator.SampleStorageDate(StateOf(states, s.Id), testRequest.SampleSentDate)))
            .ToList());

    private SampleStorageDto MapToDto(TestRequest testRequest, IReadOnlyDictionary<Guid, SampleHistoryState> states)
    {
        return new SampleStorageDto
        {
            Id = testRequest.Id,
            ContractNumber = SampleStorageHistoryEvaluator.DisplayContractNumber(testRequest.ContractNumber, testRequest.RequestNumber),
            CustomerName = testRequest.CustomerName,
            TotalSampleCount = testRequest.Samples.Count,
            StorageDate = RequestStorageDate(testRequest, states),
            Status = CalculateStatus(testRequest, states),
            CancelledCount = testRequest.Samples.Count(s => s.IsCancelled)
        };
    }

    private async Task<SampleStorageDetailDto> MapToDetailDtoAsync(TestRequest testRequest)
    {
        // Get all specimen type IDs from samples
        var specimenTypeIds = testRequest.Samples
            .Where(s => s.SpecimenTypeId.HasValue)
            .Select(s => s.SpecimenTypeId!.Value)
            .Distinct()
            .ToList();

        // Load all specimen types in one query (bao gồm đã xóa mềm — chứng từ cũ không mất tên)
        var specimenTypeDict = (await LazyServiceProvider.LazyGetRequiredService<MasterDataSnapshotService>()
                .GetDictionaryIncludingDeletedAsync<SpecimenType>(specimenTypeIds))
            .ToDictionary(x => x.Key, x => x.Value.Name);

        var historiesBySample = await LoadHistoriesBySampleAsync(testRequest.Samples);
        var states = historiesBySample.ToDictionary(
            x => x.Key,
            x => SampleStorageHistoryEvaluator.Evaluate(x.Value));
        var userNames = await _userNameProvider.GetUserNamesAsync(
            historiesBySample.Values.SelectMany(x => x).Select(h => h.PerformedById));

        return new SampleStorageDetailDto
        {
            Id = testRequest.Id,
            ContractNumber = SampleStorageHistoryEvaluator.DisplayContractNumber(testRequest.ContractNumber, testRequest.RequestNumber),
            CustomerName = testRequest.CustomerName,
            TotalSampleCount = testRequest.Samples.Count,
            StorageDate = RequestStorageDate(testRequest, states),
            Status = CalculateStatus(testRequest, states),
            Samples = testRequest.Samples
                .OrderBy(s => s.SortOrder)
                .Select(s =>
                {
                    var state = StateOf(states, s.Id);
                    var histories = historiesBySample.TryGetValue(s.Id, out var list)
                        ? list
                        : new List<SpecimenHistory>();

                    return new SampleStorageItemDto
                    {
                        Id = s.Id,
                        SampleCode = s.SampleCode,
                        SampleName = s.SampleName,
                        SpecimenTypeName = MasterDataSnapshotService.Pick(
                            s.SpecimenTypeName,
                            s.SpecimenTypeId.HasValue && specimenTypeDict.ContainsKey(s.SpecimenTypeId.Value)
                                ? specimenTypeDict[s.SpecimenTypeId.Value]
                                : null),
                        StorageDate = SampleStorageHistoryEvaluator.SampleStorageDate(state, testRequest.SampleSentDate),
                        SampleQuantity = s.SampleQuantity,
                        StatusText = s.StatusText,
                        IsCancelled = s.IsCancelled,
                        CancelledDate = s.CancelledDate,
                        NeedDisposal = s.NeedDisposal,
                        NeedDisposalDate = s.NeedDisposalDate,
                        IsStored = state.IsStored,
                        CurrentLocation = state.CurrentLocation,
                        HistoryStatus = state.HistoryStatus,
                        Histories = histories.Select(h => new SampleStorageHistoryItemDto
                        {
                            Id = h.Id,
                            Time = SampleStorageHistoryEvaluator.EffectiveTime(h),
                            Action = h.Action,
                            Location = h.Location,
                            Status = h.Status,
                            Temperature = h.Temperature,
                            Humidity = h.Humidity,
                            Notes = h.Notes,
                            PerformedByName = h.PerformedById.HasValue && userNames.TryGetValue(h.PerformedById.Value, out var name)
                                ? name
                                : null
                        }).ToList()
                    };
                })
                .ToList()
        };
    }

    #endregion
}
