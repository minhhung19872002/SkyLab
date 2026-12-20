using System;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>Năng lực thử nghiệm của thử nghiệm viên (tab "Năng lực thử nghiệm" ở Chi tiết nhân viên).</summary>
public static class TechnicianCompetencyConsts
{
    /// <summary>Chức vụ (dòng phân công chi nhánh) mới có tab Năng lực thử nghiệm.</summary>
    public const string TechnicianPosition = "Thử nghiệm viên";

    /// <summary>Ngày hết hạn lưu cho ủy quyền "Không thời hạn" (BA chốt lưu 31/12/9999).</summary>
    public static readonly DateTime NoExpiryDate = new(9999, 12, 31);

    public const int MaxReasonLength = 500;
    public const int MaxFileNameLength = 256;
    public const int MaxFileIdLength = 64;
    public const int MaxItemNameLength = 1000;
    public const int MaxDetailLength = 500;
    public const int MaxProfileFieldLength = 500;

    /// <summary>Tệp minh chứng: biên bản đánh giá, kết quả thử mẫu QC/PT... (PDF / Word / Excel).</summary>
    public static readonly string[] AllowedEvidenceExtensions = { ".pdf", ".doc", ".docx", ".xls", ".xlsx" };

    public const long MaxEvidenceFileSize = 10 * 1024 * 1024; // 10 MB
}

/// <summary>Hành động ghi vào lịch sử thay đổi năng lực.</summary>
public enum TechnicianCompetencyAction
{
    Added = 1,
    Reevaluated = 2,
    Revoked = 3,
}
