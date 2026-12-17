using System;
using System.Collections.Generic;

namespace LabSpecimenManagement.LaboratoryTasks;

public class SampleTrialAssigneeDto
{
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
    public DateTime AssignedDate { get; set; }
}

/// <summary>
/// Mẫu thử của 1 chỉ tiêu × mẫu (mã {Mã mẫu}-yy).
/// </summary>
public class SampleTrialDto
{
    public Guid Id { get; set; }
    public Guid LaboratoryTaskIndicatorId { get; set; }
    public int TrialNo { get; set; }

    /// <summary>Mã mẫu thử: {Mã mẫu}-{TrialNo:D2}</summary>
    public string Code { get; set; } = string.Empty;

    public SampleTrialStatus Status { get; set; }

    /// <summary>Trạng thái thực hiện (QLCV): Chưa phân công / Chưa TN / Đang TN / Gửi KQ</summary>
    public SampleTrialProgress Progress { get; set; }

    public string? Result { get; set; }
    public string? Note { get; set; }
    public DateTime? TestDate { get; set; }
    public DateTime? EntryDate { get; set; }
    public DateTime? SubmitDate { get; set; }
    public Guid? SubmittedById { get; set; }
    public string? SubmittedByName { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public Guid? ApprovedById { get; set; }
    public string? ApprovedByName { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? RejectedDate { get; set; }
    public string? RejectedByName { get; set; }

    /// <summary>Bị QLCL trả lại, chờ QLKT sửa / gửi lại QLCL</summary>
    public bool IsRejectedByQuality { get; set; }

    /// <summary>Ô KQ MAX của chỉ tiêu (highlight xanh)</summary>
    public bool IsMaxResult { get; set; }

    public List<SampleTrialAssigneeDto> Assignees { get; set; } = new();

    /// <summary>Người đang đăng nhập được giao mẫu thử này</summary>
    public bool IsMine { get; set; }

    /// <summary>Người đang đăng nhập được nhập KQ / ngày TN / ghi chú (TNV của mẫu thử, QLKT, hỗ trợ)</summary>
    public bool CanEdit { get; set; }

    /// <summary>Đủ điều kiện gửi KQ (có KQ + ngày TN) và được sửa</summary>
    public bool CanSubmit { get; set; }

    /// <summary>QLKT được duyệt (đã gửi KQ, hoặc QLCL trả lại → Gửi QLCL)</summary>
    public bool CanApprove { get; set; }

    /// <summary>QLKT được từ chối về TNV</summary>
    public bool CanReject { get; set; }
}

public enum SampleTrialAssignMode
{
    /// <summary>Thêm người vào mẫu thử (giữ người cũ)</summary>
    Add = 0,

    /// <summary>Thay toàn bộ người của mẫu thử bằng danh sách mới</summary>
    Replace = 1,

    /// <summary>Gỡ người khỏi mẫu thử</summary>
    Remove = 2
}

/// <summary>
/// Phân công hàng loạt người thực hiện cho mẫu thử.
/// </summary>
public class AssignSampleTrialsDto
{
    public List<Guid> TrialIds { get; set; } = new();
    public List<Guid> UserIds { get; set; } = new();
    public SampleTrialAssignMode Mode { get; set; }

    /// <summary>Bắt buộc khi gỡ người khỏi mẫu thử đã có dữ liệu TN</summary>
    public string? Reason { get; set; }
}

/// <summary>
/// QLKT duyệt / từ chối các mẫu thử (theo dòng chỉ tiêu, theo mẫu, hàng loạt, hoặc từng mẫu thử).
/// Duyệt mẫu thử bị QLCL trả lại = Gửi QLCL lại.
/// </summary>
public class ApproveSampleTrialsDto
{
    public List<Guid> TrialIds { get; set; } = new();
    public bool Approve { get; set; }

    /// <summary>Lý do từ chối (bắt buộc khi từ chối) / ý kiến khi duyệt</summary>
    public string? Comment { get; set; }

    /// <summary>Tiêu chuẩn so sánh theo chỉ tiêu (LaboratoryTaskIndicatorId → StandardId), như duyệt hàng loạt cũ</summary>
    public Dictionary<Guid, Guid?>? StandardIds { get; set; }
}

public class SelectResultTrialDto
{
    /// <summary>null = lấy KQ MAX</summary>
    public Guid? TrialId { get; set; }
}

public class SaveSampleTrialResultItemDto
{
    public Guid TrialId { get; set; }
    public string? Result { get; set; }
    public DateTime? TestDate { get; set; }
    public string? Note { get; set; }
}

/// <summary>TNV lưu KQ / ngày TN / ghi chú của mẫu thử (gửi đủ giá trị từng dòng)</summary>
public class SaveSampleTrialResultsDto
{
    public List<SaveSampleTrialResultItemDto> Items { get; set; } = new();
}

/// <summary>TNV gửi KQ các mẫu thử (gửi lại KQ với mẫu thử bị từ chối)</summary>
public class SubmitSampleTrialsDto
{
    public List<Guid> TrialIds { get; set; } = new();
}

public class SampleTrialEventDto
{
    public Guid Id { get; set; }
    public SampleTrialEventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public Guid? ActorId { get; set; }
    public string? ActorName { get; set; }
    public string? Result { get; set; }
    public string? Comment { get; set; }
    public List<Guid> UserIds { get; set; } = new();
    public List<string> UserNames { get; set; } = new();
}

public class SampleTrialHistoryItemDto
{
    public Guid TrialId { get; set; }
    public int TrialNo { get; set; }
    public string Code { get; set; } = string.Empty;
    public SampleTrialStatus Status { get; set; }
    public bool IsRejectedByQuality { get; set; }
    public List<SampleTrialAssigneeDto> Assignees { get; set; } = new();

    /// <summary>Mới nhất trước</summary>
    public List<SampleTrialEventDto> Events { get; set; } = new();
}

/// <summary>Popup "Lịch sử thử nghiệm" của 1 chỉ tiêu × mẫu</summary>
public class SampleTrialHistoryDto
{
    public Guid LaboratoryTaskIndicatorId { get; set; }
    public string? IndicatorName { get; set; }
    public string? SampleCode { get; set; }
    public string? SampleName { get; set; }
    public List<SampleTrialHistoryItemDto> Trials { get; set; } = new();
}
