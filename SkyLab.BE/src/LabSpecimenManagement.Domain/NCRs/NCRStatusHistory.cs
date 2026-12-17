using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.NCRs;

/// <summary>
/// Lịch sử thay đổi trạng thái NCR (bug #67).
/// Mỗi lần đổi trạng thái ghi 1 dòng: thời gian, người đổi, trạng thái cũ => mới, lý do (nếu có).
/// </summary>
public class NCRStatusHistory : CreationAuditedEntity<Guid>
{
    public Guid NCRId { get; set; }

    public NCRStatus? FromStatus { get; set; }

    public NCRStatus ToStatus { get; set; }

    /// <summary>
    /// Lý do thay đổi (bắt buộc khi lùi trạng thái, bug #66).
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Tên/mô tả hành động (vd: "Tạo NCR", "Phân công", "Giải quyết", "Mở lại", "Đóng NCR").
    /// </summary>
    public string? Action { get; set; }

    protected NCRStatusHistory()
    {
    }

    public NCRStatusHistory(
        Guid id,
        Guid ncrId,
        NCRStatus? fromStatus,
        NCRStatus toStatus,
        string? reason = null,
        string? action = null) : base(id)
    {
        NCRId = ncrId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Reason = reason;
        Action = action;
    }
}
