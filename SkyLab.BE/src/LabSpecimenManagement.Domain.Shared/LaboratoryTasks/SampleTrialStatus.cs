namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Trạng thái duyệt của 1 mẫu thử (chỉ tiêu × mẫu được tách theo Số mẫu lấy).
/// </summary>
public enum SampleTrialStatus
{
    /// <summary>Chưa gửi KQ (chưa phân công / chưa TN / đang TN)</summary>
    Pending = 0,

    /// <summary>TNV đã gửi KQ, chờ QLKT duyệt</summary>
    Entered = 1,

    /// <summary>QLKT đã duyệt</summary>
    Approved = 2,

    /// <summary>Bị từ chối (QLKT trả về TNV, hoặc QLCL trả lại — xem IsRejectedByQuality)</summary>
    Rejected = 3
}

/// <summary>
/// Trạng thái thực hiện của mẫu thử hiển thị ở QLCV (cột "Thực hiện").
/// </summary>
public enum SampleTrialProgress
{
    /// <summary>Chưa có người thực hiện</summary>
    NotAssigned = 0,

    /// <summary>Có người, chưa có KQ và chưa có ngày TN</summary>
    NotStarted = 1,

    /// <summary>Có ngày TN hoặc đã lưu KQ nhưng chưa gửi (kể cả bị QLKT từ chối, đang làm lại)</summary>
    InProgress = 2,

    /// <summary>TNV đã gửi KQ (chờ duyệt / đã duyệt / QLCL trả lại chờ QLKT xử lý)</summary>
    Submitted = 3
}

/// <summary>
/// Loại sự kiện trong lịch sử mẫu thử.
/// </summary>
public enum SampleTrialEventType
{
    /// <summary>Thêm người thực hiện</summary>
    Assigned = 0,

    /// <summary>Gỡ người thực hiện</summary>
    Unassigned = 1,

    /// <summary>TNV gửi KQ</summary>
    Submitted = 2,

    /// <summary>QLKT duyệt KQ</summary>
    Approved = 3,

    /// <summary>QLKT từ chối KQ (trả về TNV)</summary>
    Rejected = 4,

    /// <summary>QLCL từ chối chỉ tiêu → mọi mẫu thử bị trả lại</summary>
    QualityRejected = 5
}
