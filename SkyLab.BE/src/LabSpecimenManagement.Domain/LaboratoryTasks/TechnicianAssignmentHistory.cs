using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Log phân công Thử nghiệm viên cho chỉ tiêu: mỗi lần giao lần đầu hoặc đổi KTV ghi 1 dòng.
/// </summary>
public class TechnicianAssignmentHistory : CreationAuditedEntity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>LaboratoryTaskIndicator ID</summary>
    public Guid LaboratoryTaskIndicatorId { get; set; }

    /// <summary>KTV trước khi đổi (null = giao lần đầu)</summary>
    public Guid? OldTechnicianId { get; set; }

    /// <summary>KTV sau khi đổi</summary>
    public Guid? NewTechnicianId { get; set; }

    /// <summary>QLKT thực hiện giao / đổi</summary>
    public Guid? AssignedById { get; set; }

    /// <summary>Thời điểm giao / đổi</summary>
    public DateTime AssignedDate { get; set; }

    protected TechnicianAssignmentHistory()
    {
    }

    public TechnicianAssignmentHistory(
        Guid id,
        Guid laboratoryTaskIndicatorId,
        Guid? oldTechnicianId,
        Guid? newTechnicianId,
        Guid? assignedById,
        DateTime assignedDate) : base(id)
    {
        LaboratoryTaskIndicatorId = laboratoryTaskIndicatorId;
        OldTechnicianId = oldTechnicianId;
        NewTechnicianId = newTechnicianId;
        AssignedById = assignedById;
        AssignedDate = assignedDate;
    }
}
