using System;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>
/// Hồ sơ năng lực chung của nhân sự (ISO/IEC 17025 mục 6.2.2): trình độ, kinh nghiệm, đào tạo.
/// Riêng theo nhân viên × chi nhánh (1 người làm nhiều chi nhánh có hồ sơ riêng); các ô không bắt buộc.
/// </summary>
public class TechnicianCompetencyProfile : AuditedAggregateRoot<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid UserId { get; private set; }

    /// <summary>Trình độ chuyên môn</summary>
    public string? Qualification { get; set; }

    /// <summary>Kinh nghiệm phòng thử nghiệm</summary>
    public string? Experience { get; set; }

    /// <summary>Đào tạo và chứng chỉ chính</summary>
    public string? Training { get; set; }

    protected TechnicianCompetencyProfile()
    {
    }

    public TechnicianCompetencyProfile(Guid id, Guid userId) : base(id)
    {
        UserId = userId;
    }
}
