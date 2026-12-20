using System;
using System.Collections.Generic;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>
/// Phiên bản báo cáo kết quả của 1 phiếu yêu cầu (mã {Số phiếu}-V{n}).
/// Mỗi lần "In kết quả" tạo 1 phiên bản; file sinh ra được lưu vĩnh viễn để "In" lại y chang.
/// Chỉ phiên bản mới nhất ở trạng thái Đang hiệu lực, các bản trước chuyển Chờ tiêu hủy → Đã tiêu hủy.
/// </summary>
public class ReportVersion : CreationAuditedEntity<Guid>, IHasBranchSnapshot
{
    public Guid? BranchId { get; set; }
    public string? BranchCode { get; set; }
    public string? BranchName { get; set; }

    public Guid TestRequestId { get; set; }

    /// <summary>Task QLCL (Duyệt kết quả) chứa các chỉ tiêu được in.</summary>
    public Guid QualityManagementTaskId { get; set; }

    /// <summary>Số thứ tự phiên bản trong phiếu (1, 2, ...) — unique theo phiếu.</summary>
    public int VersionNumber { get; set; }

    /// <summary>Mã hiển thị: {Số phiếu}-V{n}.</summary>
    public string Code { get; set; } = string.Empty;

    public ReportVersionStatus Status { get; set; }

    public ReportVersionSource Source { get; set; }

    /// <summary>Bản in trước khi có quản lý phiên bản: không có file lưu → không In lại được.</summary>
    public bool IsLegacy { get; set; }

    /// <summary>Thời điểm in phiên bản.</summary>
    public DateTime PrintedAt { get; set; }

    public Guid? PrinterId { get; set; }

    /// <summary>Tên người in tại thời điểm in.</summary>
    public string? PrinterName { get; set; }

    public DateTime? PendingDestructionAt { get; set; }

    public DateTime? DestroyedAt { get; set; }
    public Guid? DestroyedById { get; set; }
    public string? DestroyedByName { get; set; }

    /// <summary>Các biểu mẫu đã in, cách nhau dấu phẩy.</summary>
    public string? TemplateNames { get; set; }

    /// <summary>Ghi chú in (HTML) đã gửi lên khi in.</summary>
    public string? PrintNote { get; set; }

    public Guid? VicePresidentId { get; set; }

    /// <summary>Tên người ký (PGĐ) tại thời điểm in.</summary>
    public string? VicePresidentName { get; set; }

    /// <summary>
    /// Snapshot dữ liệu từng chỉ tiêu được in (JSON) — dùng để so sánh thay đổi với phiên bản trước.
    /// </summary>
    public string SnapshotJson { get; set; } = "[]";

    public virtual ICollection<ReportVersionFile> Files { get; set; } = new List<ReportVersionFile>();

    protected ReportVersion()
    {
    }

    public ReportVersion(Guid id) : base(id)
    {
    }
}
