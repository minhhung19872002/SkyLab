namespace LabSpecimenManagement.ReportVersions;

/// <summary>
/// Phiên bản báo cáo kết quả (tab "Quản lý phiên bản báo cáo" ở chi tiết Quản lý báo cáo kết quả).
/// Mỗi lần bấm "In kết quả" (QLCL hoặc Phiếu yêu cầu) = 1 phiên bản mới của phiếu; bản cũ chuyển Chờ tiêu hủy.
/// </summary>
public static class ReportVersionConsts
{
    /// <summary>Thư mục (dưới wwwroot) lưu vĩnh viễn file của từng phiên bản — KHÔNG nằm trong temp để job dọn rác không xóa.</summary>
    public const string StorageFolder = "report-versions";

    public const int MaxCodeLength = 128;
    public const int MaxNameLength = 256;
    public const int MaxTemplateNamesLength = 512;
    public const int MaxFileNameLength = 500;
    public const int MaxSampleCodesLength = 4000;
}

/// <summary>Trạng thái phiên bản.</summary>
public enum ReportVersionStatus
{
    /// <summary>Đang hiệu lực — luôn là phiên bản mới nhất.</summary>
    Active = 0,

    /// <summary>Chờ tiêu hủy — bản cũ khi có phiên bản mới được in.</summary>
    PendingDestruction = 1,

    /// <summary>Đã tiêu hủy — người dùng xác nhận đã tiêu hủy bản giấy.</summary>
    Destroyed = 2,
}

/// <summary>Nơi phát sinh phiên bản.</summary>
public enum ReportVersionSource
{
    /// <summary>Nút "In kết quả" ở màn Quản lý báo cáo kết quả.</summary>
    QualityManagement = 1,

    /// <summary>Nút "In kết quả" ở màn chi tiết Phiếu yêu cầu.</summary>
    TestRequest = 2,

    /// <summary>Bản in trước khi có tính năng quản lý phiên bản (tự ghi nhận, không có file).</summary>
    Legacy = 3,
}

/// <summary>Hành động ghi vào nhật ký phiên bản.</summary>
public enum ReportVersionLogAction
{
    Created = 1,
    LegacyCreated = 2,
    Reprinted = 3,
    MarkedPendingDestruction = 4,
    Destroyed = 5,

    /// <summary>Sửa file trong trình soạn thảo rồi Save → ghi đè file đã lưu của phiên bản.</summary>
    Edited = 6,
}
