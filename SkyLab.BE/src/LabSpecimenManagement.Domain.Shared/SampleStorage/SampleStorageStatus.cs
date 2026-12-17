namespace LabSpecimenManagement.SampleStorage;

/// <summary>
/// Trạng thái quản lý mẫu lưu kho
/// </summary>
public enum SampleStorageStatus
{
    /// <summary>
    /// Đã nhận mẫu (Phiếu YC đã gửi mẫu)
    /// </summary>
    Received = 0,

    /// <summary>
    /// Cần hủy mẫu (Phiếu YC hoàn thành + 5 ngày)
    /// </summary>
    PendingDisposal = 1,

    /// <summary>
    /// Đã hủy: tất cả mẫu trong HĐ đã hủy, hoặc Lịch sử lưu mẫu mới nhất là "Đã hủy"
    /// </summary>
    Disposed = 2,

    // Bug #62: các trạng thái dưới đây lấy theo dòng Lịch sử lưu mẫu mới nhất của các mẫu trong HĐ

    /// <summary>
    /// Lưu kho
    /// </summary>
    Storage = 3,

    /// <summary>
    /// Đang thử nghiệm
    /// </summary>
    Testing = 4,

    /// <summary>
    /// Chờ hủy (lịch sử "Chuẩn bị hủy mẫu") — vẫn cho "Xác nhận hủy mẫu" như Cần hủy mẫu
    /// </summary>
    AwaitingDisposal = 5,

    /// <summary>
    /// Đã trả khách
    /// </summary>
    ReturnedToCustomer = 6
}
