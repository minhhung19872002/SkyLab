using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.Import;

#region Excel Row DTO

/// <summary>
/// Row data từ Excel import cho TestMethod
/// Template BA 02/12 (Template_PhuongPhapThu.xlsx): 1 cột "Tên phương pháp".
/// Cột "Mô tả" vẫn đọc nếu file cũ còn cột này.
/// </summary>
public class TestMethodWithIndicatorImportRow
{
    /// <summary>
    /// Số dòng trong file Excel (dòng 1 = header)
    /// </summary>
    public int RowNumber { get; set; }

    /// <summary>
    /// Tên phương pháp - import chỉ thêm mới, trùng tên với PP đã có → lỗi
    /// </summary>
    [Required(ErrorMessage = "Tên phương pháp là bắt buộc")]
    [MaxLength(256)]
    public string TestMethodName { get; set; } = string.Empty;

    /// <summary>
    /// Tên phương pháp có định dạng HTML (bold, italic, underline từ Excel)
    /// </summary>
    [MaxLength(2000)]
    public string? FormattedName { get; set; }

    /// <summary>
    /// Mô tả - có thể bỏ trống
    /// </summary>
    [MaxLength(2000)]
    public string? Description { get; set; }
}

#endregion

#region Preview DTOs

/// <summary>
/// Preview result for TestMethod import
/// </summary>
public class TestMethodImportPreviewGroup
{
    /// <summary>
    /// Số dòng trong file Excel
    /// </summary>
    public int RowNumber { get; set; }

    /// <summary>
    /// Tên phương pháp (plain text)
    /// </summary>
    public string TestMethodName { get; set; } = string.Empty;

    /// <summary>
    /// Tên phương pháp có định dạng HTML (bold, italic, underline từ Excel)
    /// </summary>
    public string? FormattedName { get; set; }

    /// <summary>
    /// Mô tả
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Import chỉ thêm mới → luôn true với dòng hợp lệ
    /// </summary>
    public bool IsNew { get; set; }

    /// <summary>
    /// Dòng hợp lệ (không trùng tên)
    /// </summary>
    public bool IsValid { get; set; } = true;

    /// <summary>
    /// Lỗi của dòng (trùng tên với PP đã có / trùng trong file)
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// ID phương pháp nếu đã tồn tại (IsNew = false)
    /// </summary>
    public Guid? ExistingId { get; set; }
}

/// <summary>
/// Kết quả preview import TestMethod
/// </summary>
public class TestMethodImportPreviewDto
{
    /// <summary>
    /// Kết quả validation
    /// </summary>
    public ImportValidationResult ValidationResult { get; set; } = new();

    /// <summary>
    /// Danh sách phương pháp
    /// </summary>
    public List<TestMethodImportPreviewGroup> Groups { get; set; } = new();

    /// <summary>
    /// Tổng số phương pháp
    /// </summary>
    public int TotalTestMethods { get; set; }

    /// <summary>
    /// Số phương pháp mới
    /// </summary>
    public int NewTestMethods { get; set; }

    /// <summary>
    /// Số phương pháp cập nhật
    /// </summary>
    public int UpdateTestMethods { get; set; }

    /// <summary>
    /// File lỗi dạng base64 (chỉ có khi có lỗi)
    /// </summary>
    public string? ErrorFileBase64 { get; set; }

    /// <summary>
    /// Tên file lỗi
    /// </summary>
    public string? ErrorFileName { get; set; }
}

#endregion

#region Admin TestMethod Import (A/U/D)

/// <summary>
/// Một dòng template Admin phương pháp: ID | Tên phương pháp | Action (A/U/D).
/// Status dùng chung enum AdminIndicatorRowStatus (Add/Update/Delete/Unchanged/Skip/Error).
/// </summary>
public class AdminTestMethodPreviewItem
{
    public int RowNumber { get; set; }
    /// <summary>A / U / D (giá trị cột Action)</summary>
    public string Action { get; set; } = string.Empty;
    /// <summary>Xem <see cref="AdminIndicatorRowStatus"/> (Add/Update/Delete/Unchanged/Skip/Error)</summary>
    public string Status { get; set; } = string.Empty;
    public Guid? TestMethodId { get; set; }
    public string? Code { get; set; }
    /// <summary>Tên hiện tại trong hệ thống (U/D)</summary>
    public string CurrentFormattedName { get; set; } = string.Empty;
    /// <summary>Tên trong file (A/U)</summary>
    public string NewFormattedName { get; set; } = string.Empty;
    /// <summary>Phương pháp đang ngừng sử dụng</summary>
    public bool IsInactive { get; set; }
    public string? Note { get; set; }
    public bool IsChanged { get; set; }
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class AdminTestMethodPreviewDto
{
    /// <summary>Tổng số dòng có dữ liệu (kể cả dòng không có Action)</summary>
    public int TotalRows { get; set; }
    public int AddRows { get; set; }
    public int UpdateRows { get; set; }
    public int DeleteRows { get; set; }
    /// <summary>= Add + Update + Delete</summary>
    public int ChangedRows { get; set; }
    public int UnchangedRows { get; set; }
    /// <summary>Dòng không có Action</summary>
    public int SkippedRows { get; set; }
    public int ErrorRows { get; set; }
    /// <summary>Chỉ gồm các dòng có Action</summary>
    public List<AdminTestMethodPreviewItem> Items { get; set; } = new();
}

#endregion
