using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.SamplingTickets.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace LabSpecimenManagement.SamplingTickets;

public interface ISamplingTicketAppService : IApplicationService
{
    Task<PagedResultDto<SamplingTicketListItemDto>> GetListAsync(GetSamplingTicketListInput input);
    Task<SamplingTicketStatsDto> GetStatsAsync();
    Task<List<SamplingTicketListItemDto>> GetCalendarAsync(GetSamplingTicketCalendarInput input);
    Task<SamplingTicketDto> GetAsync(Guid id);

    Task<List<SamplingTestRequestLookupDto>> GetTestRequestLookupAsync(GetSamplingTestRequestLookupInput input);
    Task<SamplingTestRequestPreviewDto> GetTestRequestPreviewAsync(Guid testRequestId);

    /// <summary>Tạo phiếu = gửi duyệt (trạng thái Chờ duyệt).</summary>
    Task<SamplingTicketDto> CreateAsync(CreateUpdateSamplingTicketDto input);

    /// <summary>Sửa phiếu khi Chờ duyệt / Từ chối. Phiếu bị từ chối sửa xong = gửi lại → Chờ duyệt.</summary>
    Task<SamplingTicketDto> UpdateAsync(Guid id, CreateUpdateSamplingTicketDto input);

    Task<SamplingTicketDto> ApproveAsync(Guid id);
    Task<SamplingTicketDto> RejectAsync(Guid id, RejectSamplingTicketDto input);

    Task<SamplingTicketDto> ConfirmItemsAsync(Guid id, ConfirmSamplingItemsDto input);
    Task<SamplingTicketDto> RevertItemAsync(Guid id, Guid itemId);

    /// <summary>Xác nhận hoàn tất phiếu (khi đã lấy đủ mẫu). Gọi lại khi đã hoàn tất không lỗi.</summary>
    Task<SamplingTicketDto> CompleteAsync(Guid id);

    Task DeleteAsync(Guid id);

    Task<byte[]> ExportExcelAsync(GetSamplingTicketListInput input);
}
