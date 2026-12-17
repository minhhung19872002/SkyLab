using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace LabSpecimenManagement.NCRs;

[RemoteService(IsEnabled = false)]
public class NCRAppService :
    CrudAppService<
        NCR,
        NCRDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateNCRDto,
        UpdateNCRDto>,
    INCRAppService
{
    private readonly ICurrentUser _currentUser;
    private readonly ICodeGeneratorService _codeGenerator;
    private readonly IDataFilter _dataFilter;
    private readonly IRepository<NCRStatusHistory, Guid> _statusHistoryRepository;
    private readonly IUserNameProvider _userNameProvider;

    public NCRAppService(
        IRepository<NCR, Guid> repository,
        ICurrentUser currentUser,
        ICodeGeneratorService codeGenerator,
        IDataFilter dataFilter,
        IRepository<NCRStatusHistory, Guid> statusHistoryRepository,
        IUserNameProvider userNameProvider)
        : base(repository)
    {
        _currentUser = currentUser;
        _codeGenerator = codeGenerator;
        _dataFilter = dataFilter;
        _statusHistoryRepository = statusHistoryRepository;
        _userNameProvider = userNameProvider;
    }

    public async Task<PagedResultDto<NCRDto>> GetFilteredListAsync(GetNCRListDto input)
    {
        var query = await Repository.GetQueryableAsync();

        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.Trim().ToLower();
            query = query.Where(x =>
                x.NCRNumber.ToLower().Contains(search) ||
                x.Title.ToLower().Contains(search) ||
                (x.Department != null && x.Department.ToLower().Contains(search)));
        }

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status.Value);
        }

        var totalCount = query.Count();

        if (!string.IsNullOrWhiteSpace(input.Sorting))
        {
            query = query.OrderBy(input.Sorting);
        }
        else
        {
            query = query.OrderByDescending(x => x.CreationTime);
        }

        query = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount);

        var entities = query.ToList();
        var dtos = ObjectMapper.Map<List<NCR>, List<NCRDto>>(entities);

        return new PagedResultDto<NCRDto>(totalCount, dtos);
    }

    protected override async Task<NCR> MapToEntityAsync(CreateNCRDto createInput)
    {
        // Bug #64: trim title/description before persisting
        var entity = new NCR(
            GuidGenerator.Create(),
            await GenerateNCRNumberAsync(),
            createInput.Title?.Trim() ?? string.Empty,
            createInput.Description?.Trim() ?? string.Empty,
            createInput.Type,
            createInput.Severity,
            _currentUser.Id ?? Guid.Empty,
            createInput.DueDate
        );

        entity.RelatedEntityType = createInput.RelatedEntityType;
        entity.RelatedEntityId = createInput.RelatedEntityId;
        entity.RelatedEntityCode = createInput.RelatedEntityCode;
        entity.Department = createInput.Department;
        entity.AssignedToId = createInput.AssignedToId;
        entity.Notes = createInput.Notes;

        return entity;
    }

    public override async Task<NCRDto> CreateAsync(CreateNCRDto input)
    {
        var result = await base.CreateAsync(input);

        // Bug #67: dòng đầu tiên của lịch sử = lúc tạo NCR
        await _statusHistoryRepository.InsertAsync(new NCRStatusHistory(
            GuidGenerator.Create(),
            result.Id,
            null,
            result.Status,
            null,
            "Tạo NCR"));

        return result;
    }

    public override async Task<NCRDto> UpdateAsync(Guid id, UpdateNCRDto input)
    {
        var entity = await Repository.GetAsync(id);

        // Bug #66: NCR Closed không thể sửa
        if (entity.Status == NCRStatus.Closed)
            throw new UserFriendlyException("NCR đã đóng không thể chỉnh sửa.");

        // Bug #64: trim title/description trước khi lưu
        var trimmedTitle = input.Title?.Trim() ?? string.Empty;
        var trimmedDescription = input.Description?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedTitle))
            throw new UserFriendlyException("Tiêu đề NCR không được để trống hoặc chỉ có khoảng trắng.");
        if (string.IsNullOrEmpty(trimmedDescription))
            throw new UserFriendlyException("Mô tả NCR không được để trống hoặc chỉ có khoảng trắng.");

        // Bug #66: Resolved và Closed bắt buộc có Hành động khắc phục
        if ((input.Status == NCRStatus.Resolved || input.Status == NCRStatus.Closed)
            && string.IsNullOrWhiteSpace(input.CorrectiveAction))
        {
            throw new UserFriendlyException("Trạng thái Đã giải quyết / Đã đóng bắt buộc phải có Hành động khắc phục.");
        }

        // Bug #66: Lùi trạng thái bắt buộc có lý do (new < old)
        var statusChangeReason = string.IsNullOrWhiteSpace(input.StatusChangeReason)
            ? null
            : input.StatusChangeReason.Trim();
        if ((int)input.Status < (int)entity.Status && statusChangeReason == null)
            throw new UserFriendlyException("Vui lòng nhập lý do khi thay đổi về trạng thái trước đó.");

        var oldStatus = entity.Status;

        entity.Title = trimmedTitle;
        entity.Description = trimmedDescription;
        entity.Type = input.Type;
        entity.Severity = input.Severity;
        entity.Status = input.Status;
        entity.RelatedEntityType = input.RelatedEntityType;
        entity.RelatedEntityId = input.RelatedEntityId;
        entity.RelatedEntityCode = input.RelatedEntityCode;
        entity.Department = input.Department;
        entity.AssignedToId = input.AssignedToId;
        entity.RootCause = input.RootCause;
        entity.CorrectiveAction = input.CorrectiveAction;
        entity.PreventiveAction = input.PreventiveAction;
        entity.DueDate = input.DueDate;
        entity.Notes = input.Notes;

        // Bug #67: ghi lịch sử khi trạng thái thay đổi
        if (input.Status != oldStatus)
        {
            var action = GetStatusChangeAction(oldStatus, input.Status);
            var history = new NCRStatusHistory(
                GuidGenerator.Create(),
                entity.Id,
                oldStatus,
                input.Status,
                statusChangeReason,
                action);
            await _statusHistoryRepository.InsertAsync(history);
        }

        await Repository.UpdateAsync(entity);
        return await MapToGetOutputDtoAsync(entity);
    }

    public async Task<NCRDto> CloseAsync(Guid id)
    {
        var entity = await Repository.GetAsync(id);

        var oldStatus = entity.Status;
        entity.Status = NCRStatus.Closed;
        entity.ClosedById = _currentUser.Id;
        entity.ClosedAt = DateTime.Now;

        // Bug #67: ghi lịch sử
        var history = new NCRStatusHistory(
            GuidGenerator.Create(),
            entity.Id,
            oldStatus,
            NCRStatus.Closed,
            null,
            "Đóng NCR");
        await _statusHistoryRepository.InsertAsync(history);

        await Repository.UpdateAsync(entity);
        return await MapToGetOutputDtoAsync(entity);
    }

    public async Task<ListResultDto<NCRDto>> GetOpenNCRsAsync()
    {
        var query = await Repository.GetQueryableAsync();
        var items = query
            .Where(x => x.Status == NCRStatus.Open || x.Status == NCRStatus.InProgress)
            .OrderByDescending(x => x.CreationTime)
            .ToList();

        return new ListResultDto<NCRDto>(
            ObjectMapper.Map<List<NCR>, List<NCRDto>>(items)
        );
    }

    public async Task<NCRDto> AssignAsync(Guid id, Guid assignedToId)
    {
        var entity = await Repository.GetAsync(id);

        var oldStatus = entity.Status;
        entity.AssignedToId = assignedToId;
        entity.Status = NCRStatus.InProgress;

        // Bug #67: ghi lịch sử nếu trạng thái thay đổi
        if (entity.Status != oldStatus)
        {
            var history = new NCRStatusHistory(
                GuidGenerator.Create(),
                entity.Id,
                oldStatus,
                NCRStatus.InProgress,
                null,
                "Phân công xử lý");
            await _statusHistoryRepository.InsertAsync(history);
        }

        await Repository.UpdateAsync(entity);
        return await MapToGetOutputDtoAsync(entity);
    }

    /// <summary>
    /// Lịch sử thay đổi trạng thái NCR (bug #67).
    /// NCR tạo trước khi có bảng NCRStatusHistory không có dòng "Tạo NCR" → dựng từ ReportedAt.
    /// </summary>
    public async Task<ListResultDto<NCRStatusHistoryDto>> GetStatusHistoryAsync(Guid id)
    {
        // Lấy NCR trước để áp bộ lọc chi nhánh (NCR khác chi nhánh → 404)
        var ncr = await Repository.GetAsync(id);

        var historyQuery = await _statusHistoryRepository.GetQueryableAsync();
        var items = await AsyncExecuter.ToListAsync(historyQuery
            .Where(x => x.NCRId == id)
            .OrderBy(x => x.CreationTime));

        var dtos = ObjectMapper.Map<List<NCRStatusHistory>, List<NCRStatusHistoryDto>>(items);

        if (!items.Any(x => x.FromStatus == null))
        {
            dtos.Insert(0, new NCRStatusHistoryDto
            {
                NCRId = id,
                FromStatus = null,
                ToStatus = NCRStatus.Open,
                Action = "Tạo NCR",
                CreationTime = ncr.ReportedAt,
                CreatorId = ncr.ReportedById == Guid.Empty ? ncr.CreatorId : ncr.ReportedById,
            });
        }

        var userNames = await _userNameProvider.GetUserNamesAsync(dtos.Select(x => x.CreatorId));
        foreach (var dto in dtos)
        {
            dto.ChangedByName = dto.CreatorId.HasValue && userNames.TryGetValue(dto.CreatorId.Value, out var name)
                ? name
                : null;
        }

        return new ListResultDto<NCRStatusHistoryDto>(dtos);
    }

    private static string GetStatusChangeAction(NCRStatus from, NCRStatus to)
    {
        if (to == NCRStatus.InProgress) return "Chuyển sang Đang xử lý";
        if (to == NCRStatus.Resolved) return "Đã giải quyết";
        if (to == NCRStatus.Closed) return "Đóng NCR";
        if ((int)to < (int)from) return "Mở lại";
        return $"{from} → {to}";
    }

    private async Task<string> GenerateNCRNumberAsync()
    {
        // Disable soft delete filter to include deleted records (avoid duplicate codes)
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var prefix = _codeGenerator.GetTodayPrefix("NCR");
            var count = await Repository.CountAsync(x => x.NCRNumber.StartsWith(prefix));
            return _codeGenerator.GenerateCodeWithDate("NCR", count);
        }
    }
}
