using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Lịch sử mẫu thử: phân công, gửi KQ, duyệt, từ chối (popup "Lịch sử thử nghiệm").
/// </summary>
public class LaboratoryTaskIndicatorTrialEvent : CreationAuditedEntity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    public Guid LaboratoryTaskId { get; set; }

    public Guid LaboratoryTaskIndicatorId { get; set; }

    public Guid TrialId { get; set; }

    public SampleTrialEventType EventType { get; set; }

    /// <summary>Người thực hiện thao tác (QLKT / TNV / QLCL)</summary>
    public Guid? ActorId { get; set; }

    public DateTime EventDate { get; set; }

    /// <summary>KQ của mẫu thử tại thời điểm sự kiện</summary>
    public string? Result { get; set; }

    /// <summary>Lý do từ chối / gỡ người / ý kiến khi duyệt</summary>
    public string? Comment { get; set; }

    /// <summary>Người được thêm / gỡ (Assigned / Unassigned), các Id nối bằng dấu phẩy</summary>
    public string? UserIds { get; set; }

    protected LaboratoryTaskIndicatorTrialEvent()
    {
    }

    public LaboratoryTaskIndicatorTrialEvent(
        Guid id,
        LaboratoryTaskIndicatorTrial trial,
        SampleTrialEventType eventType,
        Guid? actorId,
        DateTime eventDate,
        string? comment = null,
        string? userIds = null) : base(id)
    {
        LaboratoryTaskId = trial.LaboratoryTaskId;
        LaboratoryTaskIndicatorId = trial.LaboratoryTaskIndicatorId;
        TrialId = trial.Id;
        EventType = eventType;
        ActorId = actorId;
        EventDate = eventDate;
        Result = trial.Result;
        Comment = comment;
        UserIds = userIds;
    }
}
