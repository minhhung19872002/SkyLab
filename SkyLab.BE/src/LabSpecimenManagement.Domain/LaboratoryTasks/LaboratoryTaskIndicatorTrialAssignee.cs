using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Người thực hiện (TNV) của 1 mẫu thử. 1 mẫu thử có thể nhiều người.
/// LaboratoryTaskId / LaboratoryTaskIndicatorId lưu kèm để lọc nhanh "công việc của tôi" mà không cần join.
/// </summary>
public class LaboratoryTaskIndicatorTrialAssignee : CreationAuditedEntity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    public Guid LaboratoryTaskId { get; set; }

    public Guid LaboratoryTaskIndicatorId { get; set; }

    public Guid TrialId { get; set; }

    public Guid UserId { get; set; }

    public Guid? AssignedById { get; set; }

    public DateTime AssignedDate { get; set; }

    protected LaboratoryTaskIndicatorTrialAssignee()
    {
    }

    public LaboratoryTaskIndicatorTrialAssignee(
        Guid id,
        Guid laboratoryTaskId,
        Guid laboratoryTaskIndicatorId,
        Guid trialId,
        Guid userId,
        Guid? assignedById,
        DateTime assignedDate) : base(id)
    {
        LaboratoryTaskId = laboratoryTaskId;
        LaboratoryTaskIndicatorId = laboratoryTaskIndicatorId;
        TrialId = trialId;
        UserId = userId;
        AssignedById = assignedById;
        AssignedDate = assignedDate;
    }
}
