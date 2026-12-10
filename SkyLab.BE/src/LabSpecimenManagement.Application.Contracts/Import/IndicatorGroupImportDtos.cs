using System;
using System.Collections.Generic;

namespace LabSpecimenManagement.Import;

#region Excel Row DTO

/// <summary>
/// Row data từ Excel import cho IndicatorGroup + Indicator
/// Mapping columns: Tên nhóm chỉ tiêu, Khoa phòng thực hiện, Nền mẫu, Chỉ tiêu,
/// Chỉ tiêu phụ, Tên phương pháp, Đơn vị tính, Đơn giá
/// </summary>
public class IndicatorGroupImportRow
{
    /// <summary>
    /// Số dòng trong file Excel (dòng 1 = header)
    /// </summary>
    public int RowNumber { get; set; }

    /// <summary>
    /// Tên nhóm chỉ tiêu - dùng để match IndicatorGroup (upsert)
    /// </summary>
    public string IndicatorGroupName { get; set; } = string.Empty;

    /// <summary>
    /// Khoa phòng thực hiện - optional, phải tồn tại trong DB nếu có giá trị
    /// </summary>
    public string? DepartmentName { get; set; }

    /// <summary>
    /// Tên chỉ tiêu - dùng để match Indicator (upsert)
    /// </summary>
    public string IndicatorName { get; set; } = string.Empty;

    /// <summary>
    /// Tên chỉ tiêu có định dạng HTML (bold, italic, underline từ Excel)
    /// </summary>
    public string? FormattedIndicatorName { get; set; }

    /// <summary>
    /// Tên chỉ tiêu phụ (optional) - sẽ được tạo với ParentIndicatorId trỏ đến Indicator cha
    /// </summary>
    public string? SubIndicatorName { get; set; }

    /// <summary>
    /// Tên chỉ tiêu phụ có định dạng HTML (bold, italic, underline từ Excel)
    /// </summary>
    public string? FormattedSubIndicatorName { get; set; }

    /// <summary>
    /// Nền mẫu (không bắt buộc, nhưng nếu có thì phải đi kèm Tên phương pháp)
    /// </summary>
    public string SpecimenTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Tên phương pháp (không bắt buộc, nhưng nếu có thì phải đi kèm Nền mẫu)
    /// </summary>
    public string TestMethodName { get; set; } = string.Empty;

    /// <summary>
    /// Đơn vị tính (không bắt buộc)
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>
    /// Giá trị text thô của Đơn giá để validate
    /// </summary>
    public string? UnitPriceText { get; set; }

    /// <summary>
    /// Hợp đồng phụ (Y/N từ Excel → true/false)
    /// </summary>
    public bool IsSubcontract { get; set; }

    #region Admin Import (ID-based)

    /// <summary>
    /// ID nhóm chỉ tiêu từ Excel (admin template) — dùng để match by ID thay vì tên
    /// </summary>
    public Guid? IndicatorGroupId { get; set; }

    /// <summary>
    /// ID chỉ tiêu (cha) từ Excel (admin template) — dùng để match by ID thay vì tên
    /// </summary>
    public Guid? IndicatorId { get; set; }

    /// <summary>
    /// ID chỉ tiêu phụ từ Excel (admin template) — dùng để match by ID thay vì tên
    /// </summary>
    public Guid? SubIndicatorId { get; set; }

    #endregion

    /// <summary>
    /// Đơn vị tính có định dạng HTML (bold, italic, underline từ Excel rich text)
    /// </summary>
    public string? FormattedUnit { get; set; }
}

#endregion

#region Preview DTOs

/// <summary>
/// Item preview cho mỗi row import
/// </summary>
public class IndicatorGroupImportPreviewItem
{
    /// <summary>
    /// Số dòng trong Excel (1-based, header = 1)
    /// </summary>
    public int RowNumber { get; set; }

    #region IndicatorGroup info

    /// <summary>
    /// Tên nhóm chỉ tiêu
    /// </summary>
    public string IndicatorGroupName { get; set; } = string.Empty;

    /// <summary>
    /// True = Tạo mới IndicatorGroup, False = Update IndicatorGroup
    /// </summary>
    public bool IsNewIndicatorGroup { get; set; }

    /// <summary>
    /// ID IndicatorGroup nếu đã tồn tại (IsNewIndicatorGroup = false)
    /// </summary>
    public Guid? ExistingIndicatorGroupId { get; set; }

    #endregion

    #region Department info

    /// <summary>
    /// Tên khoa phòng (từ Excel)
    /// </summary>
    public string? DepartmentName { get; set; }

    /// <summary>
    /// ID khoa phòng (nếu tìm thấy trong DB)
    /// </summary>
    public Guid? DepartmentId { get; set; }

    /// <summary>
    /// True nếu khoa phòng được nhập nhưng không tìm thấy trong DB
    /// </summary>
    public bool IsDepartmentInvalid { get; set; }

    #endregion

    #region Indicator info

    /// <summary>
    /// Tên chỉ tiêu
    /// </summary>
    public string IndicatorName { get; set; } = string.Empty;

    /// <summary>
    /// Tên chỉ tiêu có định dạng HTML (bold, italic, underline từ Excel)
    /// </summary>
    public string? FormattedIndicatorName { get; set; }

    /// <summary>
    /// True = Tạo mới Indicator, False = Update Indicator
    /// </summary>
    public bool IsNewIndicator { get; set; }

    /// <summary>
    /// ID Indicator nếu đã tồn tại (IsNewIndicator = false)
    /// </summary>
    public Guid? ExistingIndicatorId { get; set; }

    #endregion

    #region Sub-Indicator info

    /// <summary>
    /// Tên chỉ tiêu phụ (từ Excel)
    /// </summary>
    public string? SubIndicatorName { get; set; }

    /// <summary>
    /// Tên chỉ tiêu phụ có định dạng HTML (bold, italic, underline từ Excel)
    /// </summary>
    public string? FormattedSubIndicatorName { get; set; }

    /// <summary>
    /// True = Tạo mới Sub-Indicator, False = Update Sub-Indicator
    /// </summary>
    public bool IsNewSubIndicator { get; set; }

    /// <summary>
    /// ID Sub-Indicator nếu đã tồn tại (IsNewSubIndicator = false)
    /// </summary>
    public Guid? ExistingSubIndicatorId { get; set; }

    /// <summary>
    /// True nếu có chỉ tiêu phụ
    /// </summary>
    public bool HasSubIndicator { get; set; }

    #endregion

    #region Specimen/TestMethod info

    /// <summary>
    /// Tên nền mẫu (từ Excel)
    /// </summary>
    public string SpecimenTypeName { get; set; } = string.Empty;

    /// <summary>
    /// ID nền mẫu (nếu tìm thấy trong DB)
    /// </summary>
    public Guid? SpecimenTypeId { get; set; }

    /// <summary>
    /// True nếu nền mẫu không tồn tại trong DB
    /// </summary>
    public bool IsSpecimenTypeInvalid { get; set; }

    /// <summary>
    /// Tên phương pháp (từ Excel)
    /// </summary>
    public string TestMethodName { get; set; } = string.Empty;

    /// <summary>
    /// ID phương pháp (nếu tìm thấy trong DB)
    /// </summary>
    public Guid? TestMethodId { get; set; }

    /// <summary>
    /// True nếu phương pháp không tồn tại trong DB
    /// </summary>
    public bool IsTestMethodInvalid { get; set; }

    /// <summary>
    /// Đơn vị tính theo dòng import (optional)
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>
    /// Đơn vị tính có định dạng HTML (bold, italic, underline từ Excel rich text)
    /// </summary>
    public string? FormattedUnit { get; set; }

    /// <summary>
    /// Đơn giá theo dòng import (default = 0)
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// True = tạo mới liên kết phương pháp + chỉ tiêu + nền mẫu
    /// False = cập nhật liên kết đã có
    /// </summary>
    public bool IsNewMethodLink { get; set; }

    /// <summary>
    /// Hợp đồng phụ (Y → true, N/trống → false)
    /// </summary>
    public bool IsSubcontract { get; set; }

    #endregion

    #region Change tracking (admin import)

    /// <summary>
    /// True nếu nhóm chỉ tiêu có thay đổi so với DB (default true cho backward compat)
    /// </summary>
    public bool IsGroupChanged { get; set; } = true;

    /// <summary>
    /// True nếu chỉ tiêu có thay đổi so với DB (default true cho backward compat)
    /// </summary>
    public bool IsIndicatorChanged { get; set; } = true;

    /// <summary>
    /// True nếu chỉ tiêu phụ có thay đổi so với DB (default true cho backward compat)
    /// </summary>
    public bool IsSubIndicatorChanged { get; set; } = true;

    /// <summary>
    /// True nếu liên kết phương pháp có thay đổi so với DB (default true cho backward compat)
    /// </summary>
    public bool IsMethodLinkChanged { get; set; } = true;

    #endregion

    #region Validation

    /// <summary>
    /// Hợp lệ hay không
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Danh sách lỗi
    /// </summary>
    public List<string> Errors { get; set; } = new();

    #endregion
}

/// <summary>
/// Kết quả preview import IndicatorGroup + Indicator
/// </summary>
public class IndicatorGroupImportPreviewDto
{
    /// <summary>
    /// Kết quả validation tổng quan
    /// </summary>
    public ImportValidationResult ValidationResult { get; set; } = new();

    /// <summary>
    /// Danh sách items preview
    /// </summary>
    public List<IndicatorGroupImportPreviewItem> Items { get; set; } = new();

    #region Summary

    /// <summary>
    /// Tổng số dòng
    /// </summary>
    public int TotalRows { get; set; }

    /// <summary>
    /// Số dòng hợp lệ
    /// </summary>
    public int ValidRows { get; set; }

    /// <summary>
    /// Số dòng không hợp lệ
    /// </summary>
    public int InvalidRows { get; set; }

    /// <summary>
    /// Số IndicatorGroup mới sẽ được tạo
    /// </summary>
    public int NewIndicatorGroups { get; set; }

    /// <summary>
    /// Số IndicatorGroup sẽ được cập nhật
    /// </summary>
    public int UpdateIndicatorGroups { get; set; }

    /// <summary>
    /// Số Indicator mới sẽ được tạo
    /// </summary>
    public int NewIndicators { get; set; }

    /// <summary>
    /// Số Indicator sẽ được cập nhật
    /// </summary>
    public int UpdateIndicators { get; set; }

    /// <summary>
    /// Số Sub-Indicator mới sẽ được tạo
    /// </summary>
    public int NewSubIndicators { get; set; }

    /// <summary>
    /// Số Sub-Indicator sẽ được cập nhật
    /// </summary>
    public int UpdateSubIndicators { get; set; }

    /// <summary>
    /// Số liên kết TestMethodIndicator mới sẽ được tạo
    /// </summary>
    public int NewMethodLinks { get; set; }

    /// <summary>
    /// Số liên kết TestMethodIndicator sẽ được cập nhật
    /// </summary>
    public int UpdateMethodLinks { get; set; }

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

#region Admin Indicator Import (cột Action A/U/D — khớp theo ID)

/// <summary>Trạng thái 1 dòng khi xem trước import admin chỉ tiêu.</summary>
public static class AdminIndicatorRowStatus
{
    public const string Add = "Add";
    public const string Update = "Update";
    public const string Delete = "Delete";
    public const string Unchanged = "Unchanged";
    /// <summary>A trùng chỉ tiêu đã có → bỏ qua</summary>
    public const string Skip = "Skip";
    public const string Error = "Error";
}

public class AdminIndicatorNamePreviewItem
{
    public int RowNumber { get; set; }
    /// <summary>A / U / D (giá trị cột Action)</summary>
    public string Action { get; set; } = string.Empty;
    /// <summary>Xem <see cref="AdminIndicatorRowStatus"/></summary>
    public string Status { get; set; } = string.Empty;
    public Guid? IndicatorId { get; set; }
    public string? Code { get; set; }
    public bool IsSubIndicator { get; set; }
    /// <summary>Nhóm hiện tại (U/D)</summary>
    public string GroupName { get; set; } = string.Empty;
    /// <summary>Nhóm trong file (A/U)</summary>
    public string NewGroupName { get; set; } = string.Empty;
    public Guid? NewGroupId { get; set; }
    public string CurrentFormattedName { get; set; } = string.Empty;
    public string NewFormattedName { get; set; } = string.Empty;
    public string CurrentLaboratoryName { get; set; } = string.Empty;
    /// <summary>Khoa phòng sau khi import</summary>
    public string LaboratoryName { get; set; } = string.Empty;
    public Guid? LaboratoryId { get; set; }
    /// <summary>Số chỉ tiêu phụ bị xóa kèm (D)</summary>
    public int SubIndicatorCount { get; set; }
    public string? Note { get; set; }
    public bool IsChanged { get; set; }
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class AdminIndicatorNamePreviewDto
{
    /// <summary>Tổng số dòng có dữ liệu (kể cả dòng không có Action)</summary>
    public int TotalRows { get; set; }
    public int AddRows { get; set; }
    public int UpdateRows { get; set; }
    public int DeleteRows { get; set; }
    /// <summary>Số chỉ tiêu phụ bị xóa kèm theo các dòng D</summary>
    public int DeleteSubIndicatorCount { get; set; }
    /// <summary>= Add + Update + Delete</summary>
    public int ChangedRows { get; set; }
    public int UnchangedRows { get; set; }
    /// <summary>Dòng không có Action + dòng A trùng chỉ tiêu đã có</summary>
    public int SkippedRows { get; set; }
    public int ErrorRows { get; set; }
    /// <summary>Chỉ gồm các dòng có Action</summary>
    public List<AdminIndicatorNamePreviewItem> Items { get; set; } = new();
    public string? ErrorFileBase64 { get; set; }
    public string? ErrorFileName { get; set; }
}

#endregion

