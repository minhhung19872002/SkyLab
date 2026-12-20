using System;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>
/// Một ủy quyền thực hiện: thử nghiệm viên được làm Nền mẫu – Chỉ tiêu – Phương pháp này tại chi nhánh.
/// Thu hồi không xoá dòng (giữ cho hồ sơ / lịch sử); ủy quyền lại sau khi thu hồi tạo dòng mới.
/// </summary>
public class TechnicianCompetency : FullAuditedAggregateRoot<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    public Guid UserId { get; private set; }

    /// <summary>Nền mẫu; null = dịch vụ không gắn nền mẫu.</summary>
    public Guid? SpecimenTypeId { get; private set; }

    public Guid IndicatorId { get; private set; }

    public Guid TestMethodId { get; private set; }

    public DateTime EvaluatedDate { get; private set; }

    /// <summary>Ngày hết hạn; "Không thời hạn" = <see cref="TechnicianCompetencyConsts.NoExpiryDate"/>.</summary>
    public DateTime ExpiryDate { get; private set; }

    public string? EvidenceFileId { get; private set; }
    public string? EvidenceFileName { get; private set; }

    public bool IsRevoked { get; private set; }
    public string? RevokeReason { get; private set; }
    public DateTime? RevokedTime { get; private set; }
    public Guid? RevokerId { get; private set; }

    protected TechnicianCompetency()
    {
    }

    public TechnicianCompetency(
        Guid id,
        Guid userId,
        Guid? specimenTypeId,
        Guid indicatorId,
        Guid testMethodId) : base(id)
    {
        UserId = userId;
        SpecimenTypeId = specimenTypeId;
        IndicatorId = indicatorId;
        TestMethodId = testMethodId;
    }

    public bool HasNoExpiry => ExpiryDate.Year >= TechnicianCompetencyConsts.NoExpiryDate.Year;

    public void SetEvaluation(DateTime evaluatedDate, DateTime expiryDate)
    {
        EvaluatedDate = evaluatedDate.Date;
        ExpiryDate = expiryDate.Date;
    }

    public void SetEvidence(string? fileId, string? fileName)
    {
        EvidenceFileId = string.IsNullOrWhiteSpace(fileId) ? null : fileId;
        EvidenceFileName = EvidenceFileId == null ? null : fileName;
    }

    public void Revoke(string reason, DateTime time, Guid? revokerId)
    {
        IsRevoked = true;
        RevokeReason = reason;
        RevokedTime = time;
        RevokerId = revokerId;
    }
}
