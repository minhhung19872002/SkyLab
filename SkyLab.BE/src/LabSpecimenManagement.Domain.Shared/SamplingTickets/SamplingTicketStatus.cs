namespace LabSpecimenManagement.SamplingTickets;

/// <summary>
/// Trạng thái phiếu lấy mẫu hiện trường.
/// "Trễ hẹn" không lưu DB: là <see cref="NotSampled"/> có ngày hẹn &lt; hôm nay (tính khi đọc).
/// </summary>
public enum SamplingTicketStatus
{
    /// <summary>Chờ duyệt (vừa gửi duyệt / gửi lại).</summary>
    PendingApproval = 0,

    /// <summary>Quản lý từ chối, chờ sửa và gửi lại.</summary>
    Rejected = 1,

    /// <summary>Đã duyệt, chưa lấy mẫu.</summary>
    NotSampled = 2,

    /// <summary>Đã lấy đủ mẫu.</summary>
    Sampled = 3
}

/// <summary>Bộ lọc trạng thái hiển thị (có thêm "Trễ hẹn").</summary>
public enum SamplingTicketDisplayStatus
{
    PendingApproval = 0,
    Rejected = 1,
    NotSampled = 2,
    Sampled = 3,
    Overdue = 4
}

/// <summary>Loại hoạt động ghi vào lịch sử xử lý phiếu.</summary>
public enum SamplingTicketLogAction
{
    Created = 0,
    Updated = 1,
    Resubmitted = 2,
    Approved = 3,
    Rejected = 4,
    SampleTaken = 5,
    SampleReverted = 6,
    Completed = 7
}

public static class SamplingTicketConsts
{
    public const int MaxTicketNumberLength = 64;
    public const int MaxNameLength = 256;
    public const int MaxCodeLength = 128;
    public const int MaxQuantityLength = 256;
    public const int MaxConditionLength = 1000;
    public const int MaxReasonLength = 2000;
    public const int MaxNoteLength = 2000;

    /// <summary>"Người lấy mẫu" chỉ lấy nhân viên thuộc phòng ban có tên này (so không phân biệt hoa thường / khoảng trắng thừa).</summary>
    public const string SamplerDepartmentName = "Phòng nhận mẫu";
}
