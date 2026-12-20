using System.Collections.Generic;

namespace LabSpecimenManagement.Import;

/// <summary>
/// 1 dòng đọc từ file Excel import Đơn vị tính (cột A = Tên đơn vị tính).
/// </summary>
public class MeasureUnitImportRow
{
    /// <summary>Số dòng trong file Excel (dòng 1 = tiêu đề).</summary>
    public int RowNumber { get; set; }

    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Kết quả kiểm tra 1 dòng: hợp lệ = sẽ thêm mới.
/// </summary>
public class MeasureUnitImportPreviewItem
{
    public int RowNumber { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsValid { get; set; }

    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Kết quả xem trước import Đơn vị tính. Chỉ thêm mới: có dòng lỗi thì không nhập dòng nào.
/// </summary>
public class MeasureUnitImportPreviewDto
{
    public ImportValidationResult ValidationResult { get; set; } = new();

    public List<MeasureUnitImportPreviewItem> Items { get; set; } = new();

    /// <summary>Số ĐVT sẽ thêm mới (= số dòng hợp lệ).</summary>
    public int NewUnits { get; set; }

    /// <summary>File lỗi dạng base64 (chỉ có khi có lỗi).</summary>
    public string? ErrorFileBase64 { get; set; }

    public string? ErrorFileName { get; set; }
}
