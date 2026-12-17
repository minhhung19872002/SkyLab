using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.TestRequests;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace LabSpecimenManagement.SpecimenHistories;

[RemoteService(IsEnabled = false)]
public class SpecimenHistoryAppService : CrudAppService<
    SpecimenHistory,
    SpecimenHistoryDto,
    Guid,
    PagedAndSortedResultRequestDto,
    CreateSpecimenHistoryDto,
    UpdateSpecimenHistoryDto>, ISpecimenHistoryAppService
{
    private const int MaxLookupResultCount = 200;

    private readonly IGuidGenerator _guidGenerator;
    private readonly IUserNameProvider _userNameProvider;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;

    public SpecimenHistoryAppService(
        IRepository<SpecimenHistory, Guid> repository,
        IGuidGenerator guidGenerator,
        IUserNameProvider userNameProvider,
        IRepository<TestRequestSample, Guid> sampleRepository)
        : base(repository)
    {
        _guidGenerator = guidGenerator;
        _userNameProvider = userNameProvider;
        _sampleRepository = sampleRepository;
    }

    /// <summary>
    /// Mẫu đang lưu = cùng điều kiện màn "Quản lý mẫu" (HĐ có lưu mẫu, đã gửi mẫu trở đi)
    /// và mẫu chưa hủy → gồm trạng thái "Đã nhận" + "Cần hủy mẫu".
    /// SkyLab: also respects branch filtering via IMultiBranch on TestRequestSample (ABP handles that).
    /// </summary>
    private async Task<IQueryable<TestRequestSample>> GetStoredSamplesQueryAsync()
    {
        var query = await _sampleRepository.WithDetailsAsync(x => x.TestRequest);
        return query.Where(s =>
            !s.IsCancelled &&
            s.TestRequest.Status >= TestRequestStatus.SampleSent &&
            s.TestRequest.SampleStorage == SampleStorageOption.Yes);
    }

    public async Task<ListResultDto<StoredSampleLookupDto>> GetStoredSampleLookupAsync(GetStoredSampleLookupDto input)
    {
        var query = await GetStoredSamplesQueryAsync();

        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.Trim().ToLower();
            query = query.Where(s =>
                s.SampleCode.ToLower().Contains(search) ||
                (s.SampleName != null && s.SampleName.ToLower().Contains(search)) ||
                (s.TestRequest.ContractNumber != null && s.TestRequest.ContractNumber.ToLower().Contains(search)));
        }

        var take = Math.Clamp(input.MaxResultCount, 1, MaxLookupResultCount);
        var items = await AsyncExecuter.ToListAsync(
            query
                .OrderByDescending(s => s.TestRequest.SampleSentDate ?? s.TestRequest.CreationTime)
                .ThenBy(s => s.SampleCode)
                .Take(take)
                .Select(s => new StoredSampleLookupDto
                {
                    Id = s.Id,
                    SampleCode = s.SampleCode,
                    SampleName = s.SampleName,
                    ContractNumber = s.TestRequest.ContractNumber,
                }));

        return new ListResultDto<StoredSampleLookupDto>(items);
    }

    public override async Task<SpecimenHistoryDto> CreateAsync(CreateSpecimenHistoryDto input)
    {
        var storedSamples = await GetStoredSamplesQueryAsync();
        if (!await AsyncExecuter.AnyAsync(storedSamples.Where(s => s.Id == input.SpecimenId)))
        {
            throw new ValidationException("specimenId", "Mẫu không tồn tại hoặc không còn đang lưu");
        }

        return await base.CreateAsync(input);
    }

    protected override Task<SpecimenHistory> MapToEntityAsync(CreateSpecimenHistoryDto createInput)
    {
        var entity = new SpecimenHistory(
            _guidGenerator.Create(),
            createInput.SpecimenId,
            createInput.Action,
            createInput.Location,
            createInput.Status
        );

        entity.Notes = createInput.Notes;
        entity.Temperature = createInput.Temperature;
        entity.Humidity = createInput.Humidity;
        entity.Timestamp = createInput.Timestamp;
        entity.PerformedById = createInput.PerformedById;

        return Task.FromResult(entity);
    }

    protected override async Task MapToEntityAsync(UpdateSpecimenHistoryDto updateInput, SpecimenHistory entity)
    {
        entity.Action = updateInput.Action;
        entity.Location = updateInput.Location;
        entity.Status = updateInput.Status;
        entity.Notes = updateInput.Notes;
        entity.Temperature = updateInput.Temperature;
        entity.Humidity = updateInput.Humidity;
        entity.Timestamp = updateInput.Timestamp;
        entity.PerformedById = updateInput.PerformedById;

        await Task.CompletedTask;
    }

    public async Task<PagedResultDto<SpecimenHistoryDto>> GetFilteredListAsync(GetSpecimenHistoryListDto input)
    {
        // Không Include Sample: mẫu bị xóa mềm sẽ làm INNER JOIN mất dòng lịch sử (lệch totalCount/items)
        var query = await Repository.GetQueryableAsync();

        // Apply search filter
        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.Trim().ToLower();
            var matchedSampleIds = (await _sampleRepository.GetQueryableAsync())
                .Where(s => s.SampleCode.ToLower().Contains(search))
                .Select(s => s.Id);
            query = query.Where(x =>
                matchedSampleIds.Contains(x.SpecimenId) ||
                x.Action.ToLower().Contains(search) ||
                x.Location.ToLower().Contains(search) ||
                (x.Notes != null && x.Notes.ToLower().Contains(search)));
        }

        // Apply status filter
        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status.Value);
        }

        // Apply specimen filter
        if (input.SpecimenId.HasValue)
        {
            query = query.Where(x => x.SpecimenId == input.SpecimenId.Value);
        }

        // Apply action filter
        if (!string.IsNullOrWhiteSpace(input.Action))
        {
            query = query.Where(x => x.Action == input.Action);
        }

        // Get total count
        var totalCount = await AsyncExecuter.CountAsync(query);

        // Apply sorting
        if (!string.IsNullOrWhiteSpace(input.Sorting))
        {
            query = query.OrderBy(input.Sorting);
        }
        else
        {
            query = query.OrderByDescending(x => x.CreationTime);
        }

        // Apply paging
        query = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount);

        var entities = await AsyncExecuter.ToListAsync(query);

        return new PagedResultDto<SpecimenHistoryDto>(totalCount, await MapToDtosAsync(entities));
    }

    public async Task<ListResultDto<SpecimenHistoryDto>> GetBySpecimenAsync(Guid specimenId)
    {
        var query = await Repository.GetQueryableAsync();

        var items = await AsyncExecuter.ToListAsync(query
            .Where(x => x.SpecimenId == specimenId)
            .OrderByDescending(x => x.CreationTime));

        return new ListResultDto<SpecimenHistoryDto>(await MapToDtosAsync(items));
    }

    public override async Task<PagedResultDto<SpecimenHistoryDto>> GetListAsync(PagedAndSortedResultRequestDto input)
    {
        var queryable = await Repository.GetQueryableAsync();

        var totalCount = await AsyncExecuter.CountAsync(queryable);

        queryable = ApplySorting(queryable, input);
        queryable = ApplyPaging(queryable, input);

        var entities = await AsyncExecuter.ToListAsync(queryable);

        return new PagedResultDto<SpecimenHistoryDto>(totalCount, await MapToDtosAsync(entities));
    }

    /// <summary>Get / Create / Update đều đi qua đây → luôn có SpecimenCode + PerformedByName.</summary>
    protected override async Task<SpecimenHistoryDto> MapToGetOutputDtoAsync(SpecimenHistory entity)
    {
        return (await MapToDtosAsync(new List<SpecimenHistory> { entity }))[0];
    }

    private async Task<List<SpecimenHistoryDto>> MapToDtosAsync(List<SpecimenHistory> entities)
    {
        var userNames = await _userNameProvider.GetUserNamesAsync(entities.Select(e => e.PerformedById));

        // Lấy cả mẫu đã xóa mềm để lịch sử cũ vẫn hiện đúng mã mẫu
        var sampleIds = entities.Select(e => e.SpecimenId).Distinct().ToList();
        Dictionary<Guid, string> sampleCodes;
        using (DataFilter.Disable<ISoftDelete>())
        {
            var samples = await _sampleRepository.GetQueryableAsync();
            sampleCodes = (await AsyncExecuter.ToListAsync(samples
                    .Where(s => sampleIds.Contains(s.Id))
                    .Select(s => new { s.Id, s.SampleCode })))
                .ToDictionary(s => s.Id, s => s.SampleCode);
        }

        return entities.Select(entity =>
        {
            var dto = ObjectMapper.Map<SpecimenHistory, SpecimenHistoryDto>(entity);
            if (sampleCodes.TryGetValue(entity.SpecimenId, out var sampleCode))
            {
                dto.SpecimenCode = sampleCode;
            }
            if (entity.PerformedById.HasValue && userNames.TryGetValue(entity.PerformedById.Value, out var userName))
            {
                dto.PerformedByName = userName;
            }
            return dto;
        }).ToList();
    }
}
