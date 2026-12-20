using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.SamplingTickets.Dtos;
using LabSpecimenManagement.Users;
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

    /// <summary>
    /// Danh sách "Người lấy mẫu": nhân viên (đang hoạt động) của chi nhánh đang chọn thuộc các phòng ban tick "Phòng lấy mẫu".
    /// Chi nhánh chưa tick phòng nào → trả về toàn bộ nhân viên của chi nhánh.
    /// </summary>
    Task<ListResultDto<UserLookupDto>> GetSamplerLookupAsync();

    /// <summary>Tạo phiếu → trạng thái Chưa lấy mẫu (không qua phê duyệt). Số phiếu = số phiếu thử nghiệm.</summary>
    Task<SamplingTicketDto> CreateAsync(CreateUpdateSamplingTicketDto input);

    /// <summary>Sửa phiếu khi chưa có mẫu nào được xác nhận lấy.</summary>
    Task<SamplingTicketDto> UpdateAsync(Guid id, CreateUpdateSamplingTicketDto input);

    Task<SamplingTicketDto> ConfirmItemsAsync(Guid id, ConfirmSamplingItemsDto input);
    Task<SamplingTicketDto> RevertItemAsync(Guid id, Guid itemId);

    /// <summary>Xác nhận hoàn tất phiếu (khi đã lấy đủ mẫu). Gọi lại khi đã hoàn tất không lỗi.</summary>
    Task<SamplingTicketDto> CompleteAsync(Guid id);

    Task DeleteAsync(Guid id);

    Task<byte[]> ExportExcelAsync(GetSamplingTicketListInput input);
}
