using System;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>Nhật ký thao tác trên phiên bản (tạo, in lại, chuyển chờ tiêu hủy, tiêu hủy). Chỉ ghi thêm.</summary>
public class ReportVersionLog : CreationAuditedEntity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid ReportVersionId { get; set; }

    public ReportVersionLogAction Action { get; set; }

    /// <summary>Mô tả chi tiết (chữ thuần).</summary>
    public string? Detail { get; set; }

    /// <summary>Tên người thao tác tại thời điểm ghi.</summary>
    public string? CreatorName { get; set; }

    protected ReportVersionLog()
    {
    }

    public ReportVersionLog(Guid id, Guid reportVersionId, ReportVersionLogAction action, string? detail, string? creatorName) : base(id)
    {
        ReportVersionId = reportVersionId;
        Action = action;
        Detail = detail;
        CreatorName = creatorName;
    }
}
