using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.QualityManagement;
using Volo.Abp.Application.Services;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>Tab "Quản lý phiên bản báo cáo" ở chi tiết Quản lý báo cáo kết quả.</summary>
public interface IReportVersionAppService : IApplicationService
{
    /// <summary>Danh sách phiên bản của phiếu chứa task QLCL (mới nhất trước).</summary>
    Task<ReportVersionListDto> GetListByTaskAsync(Guid qualityTaskId);

    /// <summary>Lịch sử: thay đổi so với phiên bản trước + nhật ký thao tác.</summary>
    Task<ReportVersionHistoryDto> GetHistoryAsync(Guid id);

    /// <summary>Xác nhận đã tiêu hủy (chỉ phiên bản Chờ tiêu hủy).</summary>
    Task<ReportVersionDto> DestroyAsync(Guid id);

    /// <summary>In lại file đã lưu của phiên bản Đang hiệu lực (gồm cả chỉnh sửa đã Save trong trình soạn thảo) — không tạo phiên bản mới.</summary>
    Task<PrintMultiResultOutputDto> ReprintAsync(Guid id, ReprintReportVersionInput input);

    /// <summary>Khung "Việc cần làm": các phiếu (chi nhánh hiện tại) còn phiên bản Chờ tiêu hủy, gộp theo phiếu.</summary>
    Task<List<PendingDestructionSummaryDto>> GetPendingDestructionSummaryAsync();
}
