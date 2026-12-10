using System;
using System.Collections.Generic;

namespace LabSpecimenManagement.Import;

#region Excel Row DTO

/// <summary>
/// Row data từ Excel import cho SpecimenType
/// Mapping columns: Tên Danh mục loại, Nền mẫu (danh sách phẳng, không kèm chỉ tiêu)
/// </summary>
public class SpecimenTypeImportRow
{
    /// <summary>
    /// Số dòng trong file Excel (dòng 1 = header)
    /// </summary>
    public int RowNumber { get; set; }

    /// <summary>
    /// Tên danh mục nền mẫu - để lookup SampleTypeCategoryId
    /// </summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>
    /// Nền mẫu (Tên loại mẫu) - SpecimenType Name
    /// </summary>
    public string SpecimenTypeName { get; set; } = string.Empty;
}

#endregion

#region Preview DTOs

/// <summary>
/// Group preview cho mỗi SpecimenType (gộp nhiều dòng có cùng Category + SpecimenType)
/// </summary>
public class SpecimenTypeImportPreviewGroup
{
    /// <summary>
    /// Số dòng Excel đầu tiên của nền mẫu này
    /// </summary>
    public int RowNumber { get; set; }

    /// <summary>
    /// Tên danh mục loại mẫu
    /// </summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>
    /// ID danh mục loại mẫu (nếu tìm thấy)
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// Nền mẫu (Tên loại mẫu)
    /// </summary>
    public string SpecimenTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Mã loại mẫu sẽ được tự động sinh
    /// </summary>
    public string? GeneratedCode { get; set; }

    /// <summary>
    /// True = Tạo mới, False = Update
    /// </summary>
    public bool IsNew { get; set; }

    /// <summary>
    /// ID nếu đã tồn tại (IsNew = false)
    /// </summary>
    public Guid? ExistingId { get; set; }

    /// <summary>
    /// Hợp lệ hay không (danh mục tồn tại, tên nền mẫu không trống)
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Danh sách lỗi của group
    /// </summary>
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Kết quả preview import SpecimenType
/// </summary>
public class SpecimenTypeImportPreviewDto
{
    /// <summary>
    /// Kết quả validation tổng quan
    /// </summary>
    public ImportValidationResult ValidationResult { get; set; } = new();

    /// <summary>
    /// Danh sách groups preview (mỗi group = 1 SpecimenType)
    /// </summary>
    public List<SpecimenTypeImportPreviewGroup> Groups { get; set; } = new();

    #region Summary

    /// <summary>
    /// Tổng số loại mẫu
    /// </summary>
    public int TotalSpecimenTypes { get; set; }

    /// <summary>
    /// Số loại mẫu mới sẽ được tạo
    /// </summary>
    public int NewSpecimenTypes { get; set; }

    /// <summary>
    /// Số loại mẫu sẽ được cập nhật
    /// </summary>
    public int UpdateSpecimenTypes { get; set; }

    #endregion

    #region Error file

    /// <summary>
    /// File lỗi dạng base64 (chỉ có khi có lỗi)
    /// </summary>
    public string? ErrorFileBase64 { get; set; }

    /// <summary>
    /// Tên file lỗi
    /// </summary>
    public string? ErrorFileName { get; set; }

    #endregion
}

#endregion
