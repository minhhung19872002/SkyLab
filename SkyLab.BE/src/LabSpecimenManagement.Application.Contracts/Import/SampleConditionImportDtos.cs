using System.Collections.Generic;

namespace LabSpecimenManagement.Import;

/// <summary>
/// 1 dòng đọc từ file Excel import Tình trạng mẫu (cột A = Tình trạng mẫu, B = Mô tả).
/// </summary>
public class SampleConditionImportRow
{
    /// <summary>Số dòng trong file Excel (dòng 1 = tiêu đề).</summary>
    public int RowNumber { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}

/// <summary>
/// Kết quả kiểm tra 1 dòng: hợp lệ = sẽ thêm mới.
/// </summary>
public class SampleConditionImportPreviewItem
{
    public int RowNumber { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsValid { get; set; }

    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Kết quả xem trước import Tình trạng mẫu. Chỉ thêm mới: có dòng lỗi thì không nhập dòng nào.
/// </summary>
public class SampleConditionImportPreviewDto
{
    public ImportValidationResult ValidationResult { get; set; } = new();

    public List<SampleConditionImportPreviewItem> Items { get; set; } = new();

    /// <summary>Số tình trạng mẫu sẽ thêm mới (= số dòng hợp lệ).</summary>
    public int NewConditions { get; set; }

    /// <summary>File lỗi dạng base64 (chỉ có khi có lỗi).</summary>
    public string? ErrorFileBase64 { get; set; }

    public string? ErrorFileName { get; set; }
}
