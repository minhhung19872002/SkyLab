using System;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>
/// Lịch sử thay đổi năng lực thử nghiệm (thêm / đánh giá lại / thu hồi). Chỉ ghi thêm, không sửa / xoá.
/// Lưu kèm tên mục dạng chữ tại thời điểm thay đổi → master data đổi tên sau này lịch sử vẫn đúng.
/// </summary>
public class TechnicianCompetencyHistory : CreationAuditedEntity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid UserId { get; private set; }

    public Guid TechnicianCompetencyId { get; private set; }

    /// <summary>Bộ ba Nền mẫu – Chỉ tiêu – PP: lọc lịch sử của 1 dòng gồm cả các lần ủy quyền trước khi bị thu hồi.</summary>
    public Guid? SpecimenTypeId { get; private set; }
    public Guid IndicatorId { get; private set; }
    public Guid TestMethodId { get; private set; }

    public TechnicianCompetencyAction Action { get; private set; }

    /// <summary>"Nền mẫu · Chỉ tiêu · Phương pháp" tại thời điểm thay đổi.</summary>
    public string ItemName { get; private set; } = string.Empty;

    public string Detail { get; private set; } = string.Empty;

    public string? Reason { get; private set; }

    public string? EvidenceFileId { get; private set; }
    public string? EvidenceFileName { get; private set; }

    protected TechnicianCompetencyHistory()
    {
    }

    public TechnicianCompetencyHistory(
        Guid id,
        TechnicianCompetency competency,
        TechnicianCompetencyAction action,
        string itemName,
        string detail,
        string? reason = null) : base(id)
    {
        UserId = competency.UserId;
        TechnicianCompetencyId = competency.Id;
        SpecimenTypeId = competency.SpecimenTypeId;
        IndicatorId = competency.IndicatorId;
        TestMethodId = competency.TestMethodId;
        Action = action;
        ItemName = itemName;
        Detail = detail;
        Reason = reason;
        EvidenceFileId = competency.EvidenceFileId;
        EvidenceFileName = competency.EvidenceFileName;
    }
}
