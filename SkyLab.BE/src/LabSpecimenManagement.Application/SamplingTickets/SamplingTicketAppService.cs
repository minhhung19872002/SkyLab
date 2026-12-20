using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.SamplingTickets.Dtos;
using LabSpecimenManagement.TestRequests;
using LabSpecimenManagement.Users;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace LabSpecimenManagement.SamplingTickets;

/// <summary>
/// Quản lý phiếu lấy mẫu hiện trường.
/// Luồng: Tạo phiếu → Chưa lấy mẫu → Đã lấy mẫu (không còn bước phê duyệt).
/// Số phiếu lấy mẫu = số phiếu thử nghiệm (đọc từ PTN khi hiển thị nên đổi số hợp đồng là đổi theo).
/// "Trễ hẹn" = Chưa lấy mẫu và ngày hẹn &lt; hôm nay (tính khi đọc).
/// </summary>
[RemoteService(IsEnabled = false)]
[Authorize(LabSpecimenManagementPermissions.SamplingTickets.Default)]
public class SamplingTicketAppService : LabSpecimenManagementAppService, ISamplingTicketAppService
{
    private readonly IRepository<SamplingTicket, Guid> _ticketRepository;
    private readonly IRepository<SamplingTicketItem, Guid> _itemRepository;
    private readonly IRepository<SamplingTicketItemImage, Guid> _imageRepository;
    private readonly IRepository<SamplingTicketLog, Guid> _logRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IIdentityUserRepository _userRepository;

    private UserBranchProfileProvider BranchProfiles => LazyServiceProvider.LazyGetRequiredService<UserBranchProfileProvider>();

    public SamplingTicketAppService(
        IRepository<SamplingTicket, Guid> ticketRepository,
        IRepository<SamplingTicketItem, Guid> itemRepository,
        IRepository<SamplingTicketItemImage, Guid> imageRepository,
        IRepository<SamplingTicketLog, Guid> logRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<SpecimenType, Guid> specimenTypeRepository,
        IRepository<Department, Guid> departmentRepository,
        IIdentityUserRepository userRepository)
    {
        _ticketRepository = ticketRepository;
        _itemRepository = itemRepository;
        _imageRepository = imageRepository;
        _logRepository = logRepository;
        _testRequestRepository = testRequestRepository;
        _sampleRepository = sampleRepository;
        _specimenTypeRepository = specimenTypeRepository;
        _departmentRepository = departmentRepository;
        _userRepository = userRepository;
    }

    // ==================== ĐỌC ====================

    public async Task<PagedResultDto<SamplingTicketListItemDto>> GetListAsync(GetSamplingTicketListInput input)
    {
        var query = await BuildRowQueryAsync(input.Search, input.Status, input.FromDate, input.ToDate);
        var total = await AsyncExecuter.CountAsync(query);

        var rows = await AsyncExecuter.ToListAsync(
            ApplySorting(query, input.Sorting).Skip(input.SkipCount).Take(input.MaxResultCount));

        return new PagedResultDto<SamplingTicketListItemDto>(total, rows.Select(MapRow).ToList());
    }

    public async Task<SamplingTicketStatsDto> GetStatsAsync()
    {
        var today = VietnamTime.Today;
        var query = await _ticketRepository.GetQueryableAsync();
        var grouped = await AsyncExecuter.ToListAsync(query
            .GroupBy(t => new { t.Status, Overdue = t.Status == SamplingTicketStatus.NotSampled && t.AppointmentDate < today })
            .Select(g => new { g.Key.Status, g.Key.Overdue, Count = g.Count() }));

        var stats = new SamplingTicketStatsDto();
        foreach (var g in grouped)
        {
            stats.Total += g.Count;
            switch (g.Status)
            {
                case SamplingTicketStatus.Sampled: stats.Sampled += g.Count; break;
                case SamplingTicketStatus.NotSampled:
                    if (g.Overdue) stats.Overdue += g.Count; else stats.NotSampled += g.Count;
                    break;
            }
        }
        return stats;
    }

    public async Task<List<SamplingTicketListItemDto>> GetCalendarAsync(GetSamplingTicketCalendarInput input)
    {
        if ((input.ToDate.Date - input.FromDate.Date).TotalDays > 62)
            throw new UserFriendlyException("Khoảng thời gian xem lịch tối đa 62 ngày.");

        var query = await BuildRowQueryAsync(input.Search, input.Status, input.FromDate, input.ToDate);
        var rows = await AsyncExecuter.ToListAsync(query
            .OrderBy(r => r.Ticket.AppointmentDate)
            .ThenBy(r => r.ContractNumber ?? r.RequestNumber)
            .Take(2000));
        return rows.Select(MapRow).ToList();
    }

    public async Task<SamplingTicketDto> GetAsync(Guid id)
    {
        var rowQuery = await BuildRowQueryAsync(null, null, null, null);
        var row = await AsyncExecuter.FirstOrDefaultAsync(rowQuery.Where(r => r.Ticket.Id == id))
            ?? throw new EntityNotFoundException(typeof(SamplingTicket), id);

        var dto = ObjectMapperFree.Copy(MapRow(row), new SamplingTicketDto());

        var items = await AsyncExecuter.ToListAsync(
            (await _itemRepository.GetQueryableAsync()).Where(i => i.SamplingTicketId == id).OrderBy(i => i.SortOrder));
        var itemIds = items.Select(i => i.Id).ToList();
        var images = await AsyncExecuter.ToListAsync(
            (await _imageRepository.GetQueryableAsync())
                .Where(x => itemIds.Contains(x.SamplingTicketItemId))
                .OrderBy(x => x.SortOrder).ThenBy(x => x.CreationTime));
        var imagesByItem = images.ToLookup(x => x.SamplingTicketItemId);

        // Số mẫu lấy + các mã chỉ lưu ở mẫu của phiếu thử nghiệm → đọc thẳng từ đó
        var sampleIds = items.Select(i => i.TestRequestSampleId).Distinct().ToList();
        var samples = (await AsyncExecuter.ToListAsync(
                (await _sampleRepository.GetQueryableAsync()).Where(s => sampleIds.Contains(s.Id))))
            .ToDictionary(s => s.Id);

        dto.Items = items.Select(i => new SamplingTicketItemDto
        {
            Id = i.Id,
            TestRequestSampleId = i.TestRequestSampleId,
            SortOrder = i.SortOrder,
            SampleCode = i.SampleCode,
            SampleName = i.SampleName,
            SpecimenTypeId = i.SpecimenTypeId,
            SpecimenTypeName = i.SpecimenTypeName,
            Quantity = i.Quantity,
            Condition = i.Condition,
            IsTaken = i.IsTaken,
            TakenAt = i.TakenAt,
            TakenByName = i.TakenByName,
            Images = imagesByItem[i.Id].Select(MapImage).ToList(),
        }).ToList();
        foreach (var itemDto in dto.Items)
        {
            if (!samples.TryGetValue(itemDto.TestRequestSampleId, out var sample)) continue;
            itemDto.TakenSampleCount = sample.TakenSampleCount;
            itemDto.OrchardCode = sample.OrchardCode;
            itemDto.PackingHouseCode = sample.PackingHouseCode;
            itemDto.TruckPlateNumber = sample.TruckPlateNumber;
            itemDto.TrailerNumber = sample.TrailerNumber;
            itemDto.ContainerNumber = sample.ContainerNumber;
        }

        var logs = await AsyncExecuter.ToListAsync(
            (await _logRepository.GetQueryableAsync())
                .Where(l => l.SamplingTicketId == id)
                .OrderBy(l => l.ChangedAt));
        dto.Logs = logs.Select(l => new SamplingTicketLogDto
        {
            Id = l.Id,
            Action = l.Action,
            OldStatus = l.OldStatus,
            NewStatus = l.NewStatus,
            Note = l.Note,
            ChangedAt = l.ChangedAt,
            ChangedByName = l.ChangedByName,
        }).ToList();
        dto.CreatorName = logs.FirstOrDefault(l => l.Action == SamplingTicketLogAction.Created)?.ChangedByName;

        return dto;
    }

    public async Task<List<SamplingTestRequestLookupDto>> GetTestRequestLookupAsync(GetSamplingTestRequestLookupInput input)
    {
        var trQuery = await _testRequestRepository.GetQueryableAsync();
        var ticketQuery = await _ticketRepository.GetQueryableAsync();
        var sampleQuery = await _sampleRepository.GetQueryableAsync();

        var query = trQuery.Where(tr =>
            (tr.SamplingMethod == SamplingMethod.OnSite
             && tr.Status != TestRequestStatus.Cancelled
             && !ticketQuery.Any(t => t.TestRequestId == tr.Id))
            || (input.IncludeTestRequestId.HasValue && tr.Id == input.IncludeTestRequestId.Value));

        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var s = input.Search.Trim().ToLower();
            query = query.Where(tr =>
                (tr.ContractNumber != null && tr.ContractNumber.ToLower().Contains(s)) ||
                tr.RequestNumber.ToLower().Contains(s) ||
                tr.CustomerName.ToLower().Contains(s));
        }

        var take = Math.Clamp(input.MaxResultCount, 1, 100);
        var rows = await AsyncExecuter.ToListAsync(query
            .OrderByDescending(tr => tr.CreationTime)
            .Take(take)
            .Select(tr => new
            {
                tr.Id,
                tr.ContractNumber,
                tr.RequestNumber,
                tr.CustomerName,
                SampleCount = sampleQuery.Count(s => s.TestRequestId == tr.Id && !s.IsCancelled),
            }));

        return rows.Select(r => new SamplingTestRequestLookupDto
        {
            Id = r.Id,
            TestRequestCode = DisplayCode(r.ContractNumber, r.RequestNumber),
            RequestNumber = r.RequestNumber,
            CustomerName = r.CustomerName,
            SampleCount = r.SampleCount,
        }).ToList();
    }

    public async Task<SamplingTestRequestPreviewDto> GetTestRequestPreviewAsync(Guid testRequestId)
    {
        var tr = await _testRequestRepository.GetAsync(testRequestId, includeDetails: false);
        var samples = await LoadActiveSamplesAsync(testRequestId);

        return new SamplingTestRequestPreviewDto
        {
            Id = tr.Id,
            TestRequestCode = DisplayCode(tr.ContractNumber, tr.RequestNumber),
            RequestNumber = tr.RequestNumber,
            CustomerName = tr.CustomerName,
            ContactPerson = tr.ContactPerson,
            Phone = tr.Phone,
            Address = JoinAddress(tr.Address, tr.Ward, tr.Province),
            Samples = samples.Select(s => new SamplingTestRequestSampleDto
            {
                Id = s.Id,
                SortOrder = s.SortOrder,
                SampleCode = s.SampleCode,
                SampleName = s.SampleName,
                SpecimenTypeId = s.SpecimenTypeId,
                SpecimenTypeName = s.SpecimenTypeName,
                Quantity = s.SampleQuantity,
                Condition = s.StatusText,
            }).ToList(),
        };
    }

    // ==================== NGƯỜI LẤY MẪU ====================

    public async Task<ListResultDto<UserLookupDto>> GetSamplerLookupAsync()
    {
        var samplers = await LoadSamplersAsync(BranchProfiles.CurrentBranchId);
        return new ListResultDto<UserLookupDto>(samplers);
    }

    // ==================== TẠO / SỬA ====================

    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Create)]
    public async Task<SamplingTicketDto> CreateAsync(CreateUpdateSamplingTicketDto input)
    {
        var tr = await GetEligibleTestRequestAsync(input.TestRequestId, currentTicketId: null);
        var (samplerId, samplerName) = await ResolveSamplerAsync(input.SamplerId, tr.BranchId, null, null);

        var samples = await LoadActiveSamplesAsync(tr.Id);
        if (samples.Count == 0)
            throw new UserFriendlyException("Phiếu thử nghiệm chưa có mẫu nào để lấy.");

        var ticket = new SamplingTicket(GuidGenerator.Create(), TicketNumberOf(tr), tr.Id, input.AppointmentDate)
        {
            BranchId = tr.BranchId,
            Status = SamplingTicketStatus.NotSampled,
            SamplerId = samplerId,
            SamplerName = samplerName,
        };

        try
        {
            await _ticketRepository.InsertAsync(ticket, autoSave: true);
            await InsertItemsAsync(ticket, samples);
            await AddLogAsync(ticket, SamplingTicketLogAction.Created, null, ticket.Status,
                $"Tạo phiếu ({samples.Count} mẫu), người lấy mẫu: {samplerName}");
            await CurrentUnitOfWork!.SaveChangesAsync();
        }
        catch (Exception ex) when (IsDuplicateKeyException(ex))
        {
            throw new UserFriendlyException("Phiếu thử nghiệm này đã có phiếu lấy mẫu.");
        }

        return await GetAsync(ticket.Id);
    }

    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Edit)]
    public async Task<SamplingTicketDto> UpdateAsync(Guid id, CreateUpdateSamplingTicketDto input)
    {
        var ticket = await _ticketRepository.GetAsync(id, includeDetails: false);
        var anyTaken = await _itemRepository.AnyAsync(i => i.SamplingTicketId == id && i.IsTaken);
        if (ticket.Status == SamplingTicketStatus.Sampled || anyTaken)
            throw new UserFriendlyException("Phiếu đã có mẫu được xác nhận lấy, không thể sửa.");

        var tr = await GetEligibleTestRequestAsync(input.TestRequestId, currentTicketId: ticket.Id);
        if (tr.BranchId != ticket.BranchId)
            throw new UserFriendlyException("Phiếu thử nghiệm thuộc chi nhánh khác.");

        var (samplerId, samplerName) = await ResolveSamplerAsync(input.SamplerId, ticket.BranchId, ticket.SamplerId, ticket.SamplerName);

        var samples = await LoadActiveSamplesAsync(tr.Id);
        if (samples.Count == 0)
            throw new UserFriendlyException("Phiếu thử nghiệm chưa có mẫu nào để lấy.");

        var oldStatus = ticket.Status;
        var testRequestChanged = ticket.TestRequestId != tr.Id;
        ticket.TicketNumber = TicketNumberOf(tr);
        ticket.TestRequestId = tr.Id;
        ticket.AppointmentDate = input.AppointmentDate.Date;
        ticket.SamplerId = samplerId;
        ticket.SamplerName = samplerName;
        ticket.Status = SamplingTicketStatus.NotSampled;
        ticket.CompletedAt = null;

        // Chưa có mẫu nào được lấy → đồng bộ lại danh sách mẫu theo PTN
        // (cùng PTN thì giữ dòng cũ để không mất ảnh / thông tin đã nhập của mẫu bị "sửa lại").
        await SyncItemsAsync(ticket, samples, testRequestChanged);

        try
        {
            await _ticketRepository.UpdateAsync(ticket, autoSave: true);
            await AddLogAsync(ticket, SamplingTicketLogAction.Updated,
                oldStatus == ticket.Status ? null : oldStatus,
                oldStatus == ticket.Status ? null : ticket.Status,
                "Cập nhật thông tin phiếu");
            await CurrentUnitOfWork!.SaveChangesAsync();
        }
        catch (Exception ex) when (IsDuplicateKeyException(ex))
        {
            throw new UserFriendlyException("Phiếu thử nghiệm này đã có phiếu lấy mẫu.");
        }

        return await GetAsync(ticket.Id);
    }

    // ==================== LẤY MẪU ====================

    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Sample)]
    public async Task<SamplingTicketDto> ConfirmItemsAsync(Guid id, ConfirmSamplingItemsDto input)
    {
        var ticket = await _ticketRepository.GetAsync(id, includeDetails: false);
        if (ticket.Status != SamplingTicketStatus.NotSampled && ticket.Status != SamplingTicketStatus.Sampled)
            throw new UserFriendlyException("Trạng thái phiếu không hợp lệ để lấy mẫu.");

        if (input.Items == null || input.Items.Count == 0)
            throw new UserFriendlyException("Chưa chọn mẫu nào.");
        if (input.Items.Select(x => x.ItemId).Distinct().Count() != input.Items.Count)
            throw new UserFriendlyException("Danh sách mẫu bị trùng.");

        // Thời gian lấy mẫu: tương lai không giới hạn, quá khứ lùi tối đa đến 00:00 hôm qua (theo lịch Việt Nam).
        // FE gửi ISO có múi giờ (…Z) nên ABP quy đúng về giờ server, so sánh được với mốc dưới đây.
        var takenAt = input.TakenAt ?? Clock.Now;
        var yesterdayVn = VietnamTime.Today.AddDays(-1);
        if (takenAt < VietnamTime.StartOfDayToServerTime(yesterdayVn))
            throw new UserFriendlyException($"Thời gian lấy mẫu chỉ được lùi tối đa đến 00:00 ngày {yesterdayVn:dd/MM/yyyy}.");
        var itemIds = input.Items.Select(x => x.ItemId).ToList();
        var items = await AsyncExecuter.ToListAsync(
            (await _itemRepository.GetQueryableAsync()).Where(i => i.SamplingTicketId == id && itemIds.Contains(i.Id)));
        if (items.Count != itemIds.Count)
            throw new UserFriendlyException("Có mẫu không thuộc phiếu lấy mẫu này.");

        var specimenTypeIds = input.Items.Where(x => x.SpecimenTypeId.HasValue).Select(x => x.SpecimenTypeId!.Value).Distinct().ToList();
        var specimenTypes = (await AsyncExecuter.ToListAsync(
                (await _specimenTypeRepository.GetQueryableAsync()).Where(st => specimenTypeIds.Contains(st.Id))))
            .ToDictionary(st => st.Id);

        var existingImages = await AsyncExecuter.ToListAsync(
            (await _imageRepository.GetQueryableAsync()).Where(x => itemIds.Contains(x.SamplingTicketItemId)));
        var imagesByItem = existingImages.ToLookup(x => x.SamplingTicketItemId);

        var sampleIds = items.Select(i => i.TestRequestSampleId).ToList();
        var samples = (await AsyncExecuter.ToListAsync(
                (await _sampleRepository.GetQueryableAsync()).Where(s => sampleIds.Contains(s.Id))))
            .ToDictionary(s => s.Id);

        var userId = CurrentUser.Id!.Value;
        var userName = CurrentUserName;
        var newlyTaken = new List<string>();
        var updated = new List<string>();
        var totalImages = 0;

        foreach (var entry in input.Items)
        {
            var item = items.First(i => i.Id == entry.ItemId);

            if (!entry.SpecimenTypeId.HasValue || !specimenTypes.TryGetValue(entry.SpecimenTypeId.Value, out var specimenType))
                throw new UserFriendlyException($"Mẫu {item.SampleCode}: vui lòng chọn Nền mẫu.");
            var quantity = entry.Quantity?.Trim();
            var condition = entry.Condition?.Trim();
            if (string.IsNullOrEmpty(quantity))
                throw new UserFriendlyException($"Mẫu {item.SampleCode}: vui lòng nhập Lượng mẫu.");
            if (string.IsNullOrEmpty(condition))
                throw new UserFriendlyException($"Mẫu {item.SampleCode}: vui lòng nhập Tình trạng mẫu.");
            if (entry.TakenSampleCount is not >= 1)
                throw new UserFriendlyException($"Mẫu {item.SampleCode}: vui lòng nhập Số mẫu lấy (số nguyên lớn hơn 0).");

            var inputImages = (entry.Images ?? new List<SamplingImageInput>())
                .Where(x => !string.IsNullOrWhiteSpace(x.FileId))
                .GroupBy(x => x.FileId).Select(g => g.First())
                .ToList();
            if (inputImages.Count == 0)
                throw new UserFriendlyException($"Mẫu {item.SampleCode}: cần tối thiểu 1 hình ảnh.");

            // Ảnh của mẫu = đúng danh sách gửi lên (thêm mới / bỏ ảnh đã xoá)
            var current = imagesByItem[item.Id].ToList();
            var keepIds = inputImages.Select(x => x.FileId).ToHashSet();
            foreach (var old in current.Where(x => !keepIds.Contains(x.FileId)))
                await _imageRepository.DeleteAsync(old);
            var currentIds = current.Select(x => x.FileId).ToHashSet();
            var order = 0;
            foreach (var img in inputImages)
            {
                order++;
                var existing = current.FirstOrDefault(x => x.FileId == img.FileId);
                if (existing != null)
                {
                    existing.SortOrder = order;
                    continue;
                }
                await _imageRepository.InsertAsync(new SamplingTicketItemImage(
                    GuidGenerator.Create(), item.Id, img.FileId,
                    string.IsNullOrWhiteSpace(img.FileName) ? img.FileId : img.FileName,
                    img.FileSize, order)
                {
                    BranchId = ticket.BranchId,
                });
            }
            totalImages += inputImages.Count;

            if (item.IsTaken) updated.Add(item.SampleCode); else newlyTaken.Add(item.SampleCode);

            item.SpecimenTypeId = specimenType.Id;
            item.SpecimenTypeName = specimenType.Name;
            item.Quantity = quantity;
            item.Condition = condition;
            item.IsTaken = true;
            item.TakenAt = takenAt;
            item.TakenById = userId;
            item.TakenByName = userName;
            await _itemRepository.UpdateAsync(item);

            // Ghi ngược thông tin lấy mẫu vào mẫu của phiếu thử nghiệm
            if (samples.TryGetValue(item.TestRequestSampleId, out var sample))
            {
                sample.SpecimenTypeId = specimenType.Id;
                sample.SpecimenTypeName = specimenType.Name;
                sample.SampleQuantity = quantity;
                sample.StatusText = condition;
                // Số mẫu lấy + các mã: ghi đè theo đúng giá trị gửi lên (ô trống = xoá)
                sample.ApplyExtraInfo(entry, isNew: false);
                await _sampleRepository.UpdateAsync(sample);
            }
        }

        var note = BuildTakenNote(newlyTaken, updated, totalImages);
        await AddLogAsync(ticket, SamplingTicketLogAction.SampleTaken, null, null, note);
        await CurrentUnitOfWork!.SaveChangesAsync();

        await TryAutoCompleteAsync(ticket);
        await _ticketRepository.UpdateAsync(ticket);
        await CurrentUnitOfWork.SaveChangesAsync();

        return await GetAsync(id);
    }

    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Sample)]
    public async Task<SamplingTicketDto> RevertItemAsync(Guid id, Guid itemId)
    {
        var ticket = await _ticketRepository.GetAsync(id, includeDetails: false);
        if (ticket.Status != SamplingTicketStatus.NotSampled && ticket.Status != SamplingTicketStatus.Sampled)
            throw new UserFriendlyException("Trạng thái phiếu không hợp lệ.");

        var item = await _itemRepository.FirstOrDefaultAsync(i => i.Id == itemId && i.SamplingTicketId == id)
            ?? throw new EntityNotFoundException(typeof(SamplingTicketItem), itemId);
        if (!item.IsTaken)
            return await GetAsync(id);

        // Giữ lại thông tin đã nhập + ảnh để sửa tiếp, chỉ bỏ trạng thái "đã lấy".
        item.IsTaken = false;
        item.TakenAt = null;
        item.TakenById = null;
        item.TakenByName = null;
        await _itemRepository.UpdateAsync(item);

        var oldStatus = ticket.Status;
        if (ticket.Status == SamplingTicketStatus.Sampled)
        {
            ticket.Status = SamplingTicketStatus.NotSampled;
            ticket.CompletedAt = null;
            await _ticketRepository.UpdateAsync(ticket);
        }

        await AddLogAsync(ticket, SamplingTicketLogAction.SampleReverted,
            oldStatus == ticket.Status ? null : oldStatus,
            oldStatus == ticket.Status ? null : ticket.Status,
            $"Sửa lại mẫu {item.SampleCode} (chuyển về chưa lấy)");
        await CurrentUnitOfWork!.SaveChangesAsync();

        return await GetAsync(id);
    }

    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Sample)]
    public async Task<SamplingTicketDto> CompleteAsync(Guid id)
    {
        var ticket = await _ticketRepository.GetAsync(id, includeDetails: false);
        if (ticket.Status == SamplingTicketStatus.Sampled)
            return await GetAsync(id);
        if (ticket.Status != SamplingTicketStatus.NotSampled)
            throw new UserFriendlyException("Trạng thái phiếu không hợp lệ.");

        var itemQuery = (await _itemRepository.GetQueryableAsync()).Where(i => i.SamplingTicketId == id);
        var remaining = await AsyncExecuter.CountAsync(itemQuery.Where(i => !i.IsTaken));
        if (remaining > 0)
            throw new UserFriendlyException($"Còn {remaining} mẫu chưa lấy.");

        await TryAutoCompleteAsync(ticket);
        await _ticketRepository.UpdateAsync(ticket);
        await CurrentUnitOfWork!.SaveChangesAsync();

        return await GetAsync(id);
    }

    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Delete)]
    public async Task DeleteAsync(Guid id)
    {
        var ticket = await _ticketRepository.GetAsync(id, includeDetails: false);
        var anyTaken = await _itemRepository.AnyAsync(i => i.SamplingTicketId == id && i.IsTaken);
        if (ticket.Status == SamplingTicketStatus.Sampled || anyTaken)
            throw new UserFriendlyException("Phiếu đã có mẫu được lấy, không thể xóa.");

        await _ticketRepository.DeleteAsync(ticket);
    }

    // ==================== XUẤT EXCEL ====================

    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Export)]
    public async Task<byte[]> ExportExcelAsync(GetSamplingTicketListInput input)
    {
        var query = await BuildRowQueryAsync(input.Search, input.Status, input.FromDate, input.ToDate);
        var rows = (await AsyncExecuter.ToListAsync(ApplySorting(query, input.Sorting).Take(20000)))
            .Select(MapRow).ToList();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Phiếu lấy mẫu");

        // Số phiếu lấy mẫu = số phiếu thử nghiệm → chỉ còn 1 cột
        var headers = new[]
        {
            "STT", "Số phiếu lấy mẫu / thử nghiệm", "Khách hàng", "Người liên hệ", "Số điện thoại",
            "Địa chỉ", "Ngày hẹn lấy mẫu", "Trạng thái", "Quá hẹn (ngày)", "Người lấy mẫu",
            "Tổng số mẫu", "Đã lấy", "Số hình ảnh", "Ngày lấy mẫu", "Thời gian hoàn tất",
        };
        for (var c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];

        var header = ws.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E6F4FF");
        header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        header.Style.Alignment.WrapText = true;

        var r = 2;
        foreach (var x in rows)
        {
            ws.Cell(r, 1).Value = r - 1;
            ws.Cell(r, 2).Value = x.TestRequestCode;
            ws.Cell(r, 3).Value = x.CustomerName;
            ws.Cell(r, 4).Value = x.ContactPerson ?? "";
            ws.Cell(r, 5).Value = x.Phone ?? "";
            ws.Cell(r, 6).Value = x.Address ?? "";
            ws.Cell(r, 7).Value = x.AppointmentDate;
            ws.Cell(r, 7).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(r, 8).Value = DisplayStatusText(x.DisplayStatus);
            if (x.OverdueDays > 0) ws.Cell(r, 9).Value = x.OverdueDays;
            ws.Cell(r, 10).Value = x.SamplerName ?? "";
            ws.Cell(r, 11).Value = x.TotalSamples;
            ws.Cell(r, 12).Value = x.TakenSamples;
            ws.Cell(r, 13).Value = x.ImageCount;
            if (x.FirstTakenAt.HasValue)
            {
                ws.Cell(r, 14).Value = VietnamTime.FromServerTime(x.FirstTakenAt.Value);
                ws.Cell(r, 14).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            }
            if (x.CompletedAt.HasValue)
            {
                ws.Cell(r, 15).Value = VietnamTime.FromServerTime(x.CompletedAt.Value);
                ws.Cell(r, 15).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            }

            if (x.DisplayStatus == SamplingTicketDisplayStatus.Overdue)
                ws.Range(r, 1, r, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF7E6");
            r++;
        }

        var used = ws.Range(1, 1, Math.Max(1, r - 1), headers.Length);
        used.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        used.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents(1, Math.Min(r, 500), 8, 60);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    // ==================== HELPERS ====================

    private sealed class TicketRow
    {
        public SamplingTicket Ticket { get; set; } = null!;
        public string? ContractNumber { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Ward { get; set; }
        public string? Province { get; set; }
        public int TotalSamples { get; set; }
        public int TakenSamples { get; set; }
        public int ImageCount { get; set; }
        public DateTime? FirstTakenAt { get; set; }
    }

    private async Task<IQueryable<TicketRow>> BuildRowQueryAsync(
        string? search, SamplingTicketDisplayStatus? status, DateTime? fromDate, DateTime? toDate)
    {
        var tickets = await _ticketRepository.GetQueryableAsync();
        var trs = await _testRequestRepository.GetQueryableAsync();
        var items = await _itemRepository.GetQueryableAsync();
        var images = await _imageRepository.GetQueryableAsync();
        var today = VietnamTime.Today;

        if (status.HasValue)
        {
            tickets = status.Value switch
            {
                SamplingTicketDisplayStatus.Sampled => tickets.Where(t => t.Status == SamplingTicketStatus.Sampled),
                SamplingTicketDisplayStatus.Overdue => tickets.Where(t => t.Status == SamplingTicketStatus.NotSampled && t.AppointmentDate < today),
                SamplingTicketDisplayStatus.NotSampled => tickets.Where(t => t.Status == SamplingTicketStatus.NotSampled && t.AppointmentDate >= today),
                _ => tickets,
            };
        }
        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            tickets = tickets.Where(t => t.AppointmentDate >= from);
        }
        if (toDate.HasValue)
        {
            var to = toDate.Value.Date.AddDays(1);
            tickets = tickets.Where(t => t.AppointmentDate < to);
        }

        var query = from t in tickets
                    join tr in trs on t.TestRequestId equals tr.Id
                    select new TicketRow
                    {
                        Ticket = t,
                        ContractNumber = tr.ContractNumber,
                        RequestNumber = tr.RequestNumber,
                        CustomerName = tr.CustomerName,
                        ContactPerson = tr.ContactPerson,
                        Phone = tr.Phone,
                        Address = tr.Address,
                        Ward = tr.Ward,
                        Province = tr.Province,
                        TotalSamples = items.Count(i => i.SamplingTicketId == t.Id),
                        TakenSamples = items.Count(i => i.SamplingTicketId == t.Id && i.IsTaken),
                        ImageCount = (from i in items
                                      join img in images on i.Id equals img.SamplingTicketItemId
                                      where i.SamplingTicketId == t.Id
                                      select img.Id).Count(),
                        FirstTakenAt = items.Where(i => i.SamplingTicketId == t.Id && i.IsTaken).Min(i => i.TakenAt),
                    };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(r =>
                r.Ticket.TicketNumber.ToLower().Contains(s) ||
                (r.ContractNumber != null && r.ContractNumber.ToLower().Contains(s)) ||
                r.RequestNumber.ToLower().Contains(s) ||
                r.CustomerName.ToLower().Contains(s));
        }

        return query;
    }

    private static IQueryable<TicketRow> ApplySorting(IQueryable<TicketRow> query, string? sorting)
    {
        var key = (sorting ?? string.Empty).Trim().ToLowerInvariant();
        return key switch
        {
            "appointmentdate desc" => query.OrderByDescending(r => r.Ticket.AppointmentDate).ThenByDescending(r => r.Ticket.CreationTime),
            "appointmentdate asc" or "appointmentdate" => query.OrderBy(r => r.Ticket.AppointmentDate).ThenByDescending(r => r.Ticket.CreationTime),
            "creationtime asc" => query.OrderBy(r => r.Ticket.CreationTime),
            "creationtime desc" => query.OrderByDescending(r => r.Ticket.CreationTime),
            "ticketnumber asc" or "ticketnumber" => query.OrderBy(r => r.ContractNumber ?? r.RequestNumber),
            "ticketnumber desc" => query.OrderByDescending(r => r.ContractNumber ?? r.RequestNumber),
            // Mặc định "Ngày hẹn gần nhất": phiếu chưa xong lên trước, trong nhóm xếp theo ngày hẹn tăng dần
            _ => query
                .OrderBy(r => r.Ticket.Status == SamplingTicketStatus.Sampled ? 1 : 0)
                .ThenBy(r => r.Ticket.AppointmentDate)
                .ThenByDescending(r => r.Ticket.CreationTime),
        };
    }

    private static SamplingTicketListItemDto MapRow(TicketRow r)
    {
        var t = r.Ticket;
        var today = VietnamTime.Today;
        var overdue = t.Status == SamplingTicketStatus.NotSampled && t.AppointmentDate.Date < today;

        return new SamplingTicketListItemDto
        {
            Id = t.Id,
            // Số phiếu lấy mẫu luôn = số phiếu thử nghiệm hiện tại (đổi số hợp đồng → đổi theo)
            TicketNumber = DisplayCode(r.ContractNumber, r.RequestNumber),
            TestRequestId = t.TestRequestId,
            TestRequestCode = DisplayCode(r.ContractNumber, r.RequestNumber),
            RequestNumber = r.RequestNumber,
            CustomerName = r.CustomerName,
            ContactPerson = r.ContactPerson,
            Phone = r.Phone,
            Address = JoinAddress(r.Address, r.Ward, r.Province),
            AppointmentDate = t.AppointmentDate,
            Status = t.Status,
            DisplayStatus = overdue ? SamplingTicketDisplayStatus.Overdue : (SamplingTicketDisplayStatus)(int)t.Status,
            OverdueDays = overdue ? (int)(today - t.AppointmentDate.Date).TotalDays : 0,
            SamplerId = t.SamplerId,
            SamplerName = t.SamplerName,
            TotalSamples = r.TotalSamples,
            TakenSamples = r.TakenSamples,
            ImageCount = r.ImageCount,
            CompletedAt = t.CompletedAt,
            FirstTakenAt = r.FirstTakenAt,
            CreationTime = t.CreationTime,
        };
    }

    private static SamplingTicketImageDto MapImage(SamplingTicketItemImage x) => new()
    {
        Id = x.Id,
        FileId = x.FileId,
        FileName = x.FileName,
        FileSize = x.FileSize,
        Url = $"/api/v1/files/{x.FileId}",
    };

    private async Task<TestRequest> GetEligibleTestRequestAsync(Guid testRequestId, Guid? currentTicketId)
    {
        var tr = await _testRequestRepository.FindAsync(testRequestId, includeDetails: false)
            ?? throw new UserFriendlyException("Không tìm thấy phiếu thử nghiệm.");

        if (tr.SamplingMethod != SamplingMethod.OnSite)
            throw new UserFriendlyException("Phiếu thử nghiệm không có hình thức \"Lấy mẫu tại nhà\".");
        if (tr.Status == TestRequestStatus.Cancelled)
            throw new UserFriendlyException("Phiếu thử nghiệm đã bị hủy.");

        var exists = await _ticketRepository.AnyAsync(t => t.TestRequestId == testRequestId
            && (!currentTicketId.HasValue || t.Id != currentTicketId.Value));
        if (exists)
            throw new UserFriendlyException("Phiếu thử nghiệm này đã có phiếu lấy mẫu.");

        return tr;
    }

    /// <summary>Số phiếu lấy mẫu = số phiếu thử nghiệm (ContractNumber, rỗng thì RequestNumber).</summary>
    private static string TicketNumberOf(TestRequest tr)
        => Truncate(DisplayCode(tr.ContractNumber, tr.RequestNumber), SamplingTicketConsts.MaxTicketNumberLength)!;

    /// <summary>
    /// Nhân viên đang hoạt động của chi nhánh có phòng ban (tại chi nhánh đó) tên "Phòng nhận mẫu".
    /// Chi nhánh không có phòng này / phòng không có ai → danh sách rỗng (không fallback toàn bộ NV).
    /// </summary>
    private async Task<List<UserLookupDto>> LoadSamplersAsync(Guid? branchId)
    {
        Dictionary<Guid, string> departmentNames;
        using (DataFilter.Disable<IMultiBranch>())
        {
            var deptQuery = (await _departmentRepository.GetQueryableAsync())
                .Where(d => !branchId.HasValue || d.BranchId == branchId);
            departmentNames = (await AsyncExecuter.ToListAsync(deptQuery)).ToDictionary(d => d.Id, d => d.Name);
        }

        var samplerDepartmentName = NormalizeDepartmentName(SamplingTicketConsts.SamplerDepartmentName);
        var samplerDepartmentIds = departmentNames
            .Where(d => NormalizeDepartmentName(d.Value) == samplerDepartmentName)
            .Select(d => d.Key)
            .ToHashSet();
        if (samplerDepartmentIds.Count == 0)
            return new List<UserLookupDto>();

        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        var profiles = await BranchProfiles.GetManyAsync(users, branchId);

        var result = new List<UserLookupDto>();
        foreach (var user in users)
        {
            var profile = profiles[user.Id];
            if (!profile.IsMember) continue;
            if (!profile.DepartmentId.HasValue || !samplerDepartmentIds.Contains(profile.DepartmentId.Value)) continue;

            result.Add(new UserLookupDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Name = user.Name,
                Surname = user.Surname,
                DisplayName = UserDisplayName(user),
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Position = profile.Position,
                DepartmentName = profile.DepartmentId.HasValue && departmentNames.TryGetValue(profile.DepartmentId.Value, out var name)
                    ? name
                    : null,
                IsActive = user.IsActive,
            });
        }

        return result.OrderBy(u => u.DisplayName).ToList();
    }

    /// <summary>
    /// Kiểm tra người lấy mẫu được chọn. Khi sửa phiếu mà giữ nguyên người cũ thì cho qua
    /// (kể cả khi người đó đã chuyển khỏi Phòng nhận mẫu / nghỉ / rời chi nhánh).
    /// </summary>
    private async Task<(Guid Id, string Name)> ResolveSamplerAsync(
        Guid? samplerId, Guid? branchId, Guid? currentSamplerId, string? currentSamplerName)
    {
        if (!samplerId.HasValue || samplerId.Value == Guid.Empty)
            throw new UserFriendlyException("Vui lòng chọn người lấy mẫu.");

        if (currentSamplerId == samplerId && !string.IsNullOrWhiteSpace(currentSamplerName))
            return (samplerId.Value, currentSamplerName!);

        var sampler = (await LoadSamplersAsync(branchId)).FirstOrDefault(u => u.Id == samplerId.Value)
            ?? throw new UserFriendlyException(
                $"Người lấy mẫu phải là nhân viên đang hoạt động thuộc \"{SamplingTicketConsts.SamplerDepartmentName}\" của chi nhánh.");
        return (sampler.Id, Truncate(sampler.DisplayName, SamplingTicketConsts.MaxNameLength)!);
    }

    /// <summary>Chuẩn hoá tên phòng để so: Unicode NFC (bộ gõ dựng sẵn / tổ hợp), gộp khoảng trắng, không phân biệt hoa thường.</summary>
    private static string NormalizeDepartmentName(string? name)
        => string.Join(' ', (name ?? string.Empty).Normalize(System.Text.NormalizationForm.FormC)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToLowerInvariant();

    private static string UserDisplayName(IdentityUser user)
        => !string.IsNullOrWhiteSpace(user.Name) ? $"{user.Surname} {user.Name}".Trim() : user.UserName;

    private async Task<List<TestRequestSample>> LoadActiveSamplesAsync(Guid testRequestId)
    {
        return await AsyncExecuter.ToListAsync(
            (await _sampleRepository.GetQueryableAsync())
                .Where(s => s.TestRequestId == testRequestId && !s.IsCancelled)
                .OrderBy(s => s.SortOrder).ThenBy(s => s.SampleCode));
    }

    private async Task InsertItemsAsync(SamplingTicket ticket, List<TestRequestSample> samples)
    {
        var order = 0;
        var items = samples.Select(s => new SamplingTicketItem(
            GuidGenerator.Create(), ticket.Id, s.Id, ++order, s.SampleCode, s.SampleName)
        {
            BranchId = ticket.BranchId,
            SpecimenTypeId = s.SpecimenTypeId,
            SpecimenTypeName = s.SpecimenTypeName,
            Quantity = s.SampleQuantity,
            Condition = s.StatusText,
        }).ToList();
        await _itemRepository.InsertManyAsync(items);
    }

    private async Task DeleteItemsAsync(Guid ticketId)
    {
        var items = await _itemRepository.GetListAsync(i => i.SamplingTicketId == ticketId);
        if (items.Count == 0) return;
        var ids = items.Select(i => i.Id).ToList();
        var images = await _imageRepository.GetListAsync(x => ids.Contains(x.SamplingTicketItemId));
        await _imageRepository.DeleteManyAsync(images);
        await _itemRepository.DeleteManyAsync(items);
    }

    /// <summary>
    /// Đồng bộ danh sách mẫu của phiếu theo PTN (chỉ gọi khi chưa có mẫu nào được lấy).
    /// Đổi PTN → làm lại toàn bộ; cùng PTN → giữ dòng mẫu cũ (kèm ảnh), bỏ mẫu đã huỷ, thêm mẫu mới.
    /// </summary>
    private async Task SyncItemsAsync(SamplingTicket ticket, List<TestRequestSample> samples, bool testRequestChanged)
    {
        if (testRequestChanged)
        {
            await DeleteItemsAsync(ticket.Id);
            await InsertItemsAsync(ticket, samples);
            return;
        }

        var existing = await _itemRepository.GetListAsync(i => i.SamplingTicketId == ticket.Id);
        var activeSampleIds = samples.Select(s => s.Id).ToHashSet();

        var removed = existing.Where(i => !activeSampleIds.Contains(i.TestRequestSampleId)).ToList();
        if (removed.Count > 0)
        {
            var removedIds = removed.Select(i => i.Id).ToList();
            await _imageRepository.DeleteManyAsync(
                await _imageRepository.GetListAsync(x => removedIds.Contains(x.SamplingTicketItemId)));
            await _itemRepository.DeleteManyAsync(removed);
        }

        var bySample = existing.Where(i => activeSampleIds.Contains(i.TestRequestSampleId))
            .GroupBy(i => i.TestRequestSampleId)
            .ToDictionary(g => g.Key, g => g.First());
        var order = 0;
        var toInsert = new List<SamplingTicketItem>();
        foreach (var s in samples)
        {
            order++;
            if (bySample.TryGetValue(s.Id, out var item))
            {
                item.SortOrder = order;
                item.SampleCode = s.SampleCode;
                item.SampleName = s.SampleName;
                await _itemRepository.UpdateAsync(item);
                continue;
            }
            toInsert.Add(new SamplingTicketItem(GuidGenerator.Create(), ticket.Id, s.Id, order, s.SampleCode, s.SampleName)
            {
                BranchId = ticket.BranchId,
                SpecimenTypeId = s.SpecimenTypeId,
                SpecimenTypeName = s.SpecimenTypeName,
                Quantity = s.SampleQuantity,
                Condition = s.StatusText,
            });
        }
        if (toInsert.Count > 0)
            await _itemRepository.InsertManyAsync(toInsert);
    }

    /// <summary>Lấy đủ mẫu → phiếu chuyển "Đã lấy mẫu".</summary>
    private async Task TryAutoCompleteAsync(SamplingTicket ticket)
    {
        if (ticket.Status != SamplingTicketStatus.NotSampled) return;

        var itemQuery = (await _itemRepository.GetQueryableAsync()).Where(i => i.SamplingTicketId == ticket.Id);
        var total = await AsyncExecuter.CountAsync(itemQuery);
        var taken = await AsyncExecuter.CountAsync(itemQuery.Where(i => i.IsTaken));
        if (total == 0 || taken < total) return;

        var oldStatus = ticket.Status;
        ticket.Status = SamplingTicketStatus.Sampled;
        ticket.CompletedAt = Clock.Now;
        await AddLogAsync(ticket, SamplingTicketLogAction.Completed, oldStatus, ticket.Status,
            $"Hoàn tất lấy mẫu ({taken}/{total} mẫu)");
    }

    private async Task AddLogAsync(SamplingTicket ticket, SamplingTicketLogAction action,
        SamplingTicketStatus? oldStatus, SamplingTicketStatus? newStatus, string? note)
    {
        var log = new SamplingTicketLog(GuidGenerator.Create(), ticket.Id, action, oldStatus, newStatus,
            CurrentUser.Id!.Value, CurrentUserName, Truncate(note, SamplingTicketConsts.MaxNoteLength))
        {
            BranchId = ticket.BranchId,
        };
        log.ChangedAt = Clock.Now;
        await _logRepository.InsertAsync(log);
    }

    private static string BuildTakenNote(List<string> newlyTaken, List<string> updated, int imageCount)
    {
        static string Codes(List<string> codes) => codes.Count <= 5
            ? string.Join(", ", codes)
            : string.Join(", ", codes.Take(5)) + $" và {codes.Count - 5} mẫu khác";

        var parts = new List<string>();
        if (newlyTaken.Count == 1) parts.Add($"Lấy mẫu {newlyTaken[0]}");
        else if (newlyTaken.Count > 1) parts.Add($"Lấy {newlyTaken.Count} mẫu: {Codes(newlyTaken)}");
        if (updated.Count == 1) parts.Add($"Cập nhật mẫu {updated[0]}");
        else if (updated.Count > 1) parts.Add($"Cập nhật {updated.Count} mẫu: {Codes(updated)}");
        parts.Add($"tải {imageCount} hình ảnh");
        return string.Join(", ", parts);
    }

    private string CurrentUserName => CurrentUser.Name ?? CurrentUser.UserName ?? "Không rõ";

    private static string DisplayCode(string? contractNumber, string requestNumber)
        => string.IsNullOrWhiteSpace(contractNumber) ? requestNumber : contractNumber;

    private static string? JoinAddress(params string?[] parts)
    {
        var joined = string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));
        return joined.Length == 0 ? null : joined;
    }

    private static string? Truncate(string? value, int max)
        => value == null || value.Length <= max ? value : value[..max];

    private static string DisplayStatusText(SamplingTicketDisplayStatus s) => s switch
    {
        SamplingTicketDisplayStatus.NotSampled => "Chưa lấy mẫu",
        SamplingTicketDisplayStatus.Overdue => "Trễ hẹn",
        SamplingTicketDisplayStatus.Sampled => "Đã lấy mẫu",
        _ => s.ToString(),
    };

    private static bool IsDuplicateKeyException(Exception ex)
    {
        var message = ex.InnerException?.Message ?? string.Empty;
        if (ex.GetType().Name == "DbUpdateException" &&
            (message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
             message.Contains("23505", StringComparison.OrdinalIgnoreCase) ||
             message.Contains("unique constraint", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }
        return ex.InnerException != null && IsDuplicateKeyException(ex.InnerException);
    }

    /// <summary>Copy thuộc tính lớp cha sang lớp con (tránh khai báo AutoMapper cho DTO kế thừa).</summary>
    private static class ObjectMapperFree
    {
        public static TTarget Copy<TTarget>(SamplingTicketListItemDto source, TTarget target)
            where TTarget : SamplingTicketListItemDto
        {
            foreach (var p in typeof(SamplingTicketListItemDto).GetProperties())
            {
                if (p.CanRead && p.CanWrite)
                    p.SetValue(target, p.GetValue(source));
            }
            return target;
        }
    }
}
