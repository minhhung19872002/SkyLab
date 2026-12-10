using System.Collections.Generic;

namespace LabSpecimenManagement.MasterData.ServiceCatalog;

/// <summary>
/// 1 dòng sheet "Data" của Template_BangGiaDichVu (FE đọc file, gửi nguyên văn ô). Cột Thao tác: A = thêm, U = cập nhật, D = xóa, trống = bỏ qua.
/// </summary>
public class ServiceImportRowInput
{
    /// <summary>Số dòng Excel (bắt đầu từ 2)</summary>
    public int Line { get; set; }
    public string? Action { get; set; }
    public string? ServiceGroupName { get; set; }
    public string? TestMethodName { get; set; }
    public string? SpecimenTypeName { get; set; }
    public string? IndicatorName { get; set; }
    /// <summary>Chỉ tiêu phụ (con của Chỉ tiêu) — trống = dịch vụ của chính Chỉ tiêu</summary>
    public string? SubIndicatorName { get; set; }
    public string? Unit { get; set; }
    public string? UnitPrice { get; set; }
    /// <summary>Hợp đồng phụ: Y / N (Có / Không)</summary>
    public string? Subcontract { get; set; }
}

public class ImportServicesInput
{
    public List<ServiceImportRowInput> Rows { get; set; } = new();
}

/// <summary>Xuất Excel theo Template_BangGiaDichVu: dịch vụ đang hiển thị (null = tất cả)</summary>
public class ExportServicesInput
{
    public List<System.Guid>? ServiceIds { get; set; }
}

public enum ServiceImportRowResult
{
    Create = 0,
    Update = 1,
    /// <summary>U nhưng ĐVT / đơn giá / HĐ phụ không đổi</summary>
    Same = 2,
    Delete = 3,
    /// <summary>Không làm gì: thao tác trống, A đã có, U / D chưa có (tên dịch vụ trên dòng không chứa bộ)</summary>
    Skip = 4,
    Error = 5,
    /// <summary>
    /// A: bộ PP + Nền + CT đã có (ở tên dịch vụ khác, hoặc tạo ở dòng khác trong file) → thêm tên dịch vụ trên dòng cho bộ đó.
    /// BA 07/12: 1 bộ nằm được trong nhiều tên dịch vụ, dùng chung 1 ĐVT / 1 đơn giá / 1 HĐ phụ.
    /// </summary>
    AddGroup = 6,
    /// <summary>D: bộ còn thuộc tên dịch vụ khác → chỉ gỡ tên trên dòng, không xóa bộ</summary>
    RemoveGroup = 7,
}

public class ServiceImportRowDto
{
    public int Line { get; set; }
    /// <summary>A / U / D (đã chuẩn hóa) hoặc nguyên văn khi sai</summary>
    public string? Action { get; set; }
    public string? ServiceGroupName { get; set; }
    public string? TestMethodName { get; set; }
    public string? SpecimenTypeName { get; set; }
    public string? IndicatorName { get; set; }
    public string? SubIndicatorName { get; set; }
    public string? Unit { get; set; }
    public string? OldUnit { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal? OldPrice { get; set; }
    public bool? IsSubcontract { get; set; }
    public bool? OldIsSubcontract { get; set; }
    /// <summary>Mã DV của dịch vụ đang có (U / D / A trùng)</summary>
    public string? ServiceCode { get; set; }
    /// <summary>Tên dịch vụ chưa có → sẽ tạo mới</summary>
    public bool NewServiceGroup { get; set; }
    /// <summary>Các tên dịch vụ bộ đang thuộc (nối bằng ", ") — bộ đã có</summary>
    public string? CurrentServiceGroupNames { get; set; }
    public ServiceImportRowResult Result { get; set; }
    /// <summary>Giải thích kết quả (bỏ qua / cảnh báo đã có / thay đổi gì)</summary>
    public string? Message { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class ServiceImportPreviewDto
{
    /// <summary>Lỗi cả file (không có dòng, sai sheet...) → không xem từng dòng</summary>
    public string? FileError { get; set; }
    public List<ServiceImportRowDto> Rows { get; set; } = new();
    public int CreateCount { get; set; }
    public int UpdateCount { get; set; }
    /// <summary>Số dòng thêm tên dịch vụ cho bộ đã có</summary>
    public int AddGroupCount { get; set; }
    /// <summary>Số dòng gỡ tên dịch vụ khỏi bộ (bộ vẫn còn ở tên khác)</summary>
    public int RemoveGroupCount { get; set; }
    public int SameCount { get; set; }
    public int DeleteCount { get; set; }
    public int SkipCount { get; set; }
    public int ErrorCount { get; set; }
    /// <summary>Tên dịch vụ chưa có sẽ được tạo (mã NDV tự sinh)</summary>
    public List<string> NewServiceGroupNames { get; set; } = new();
    /// <summary>Tên dịch vụ sẽ không còn bộ nào (gỡ / xóa hết) — tên vẫn giữ</summary>
    public List<string> EmptiedServiceGroupNames { get; set; } = new();
}

public class ServiceImportResultDto
{
    public int CreatedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int AddedGroupCount { get; set; }
    public int RemovedGroupCount { get; set; }
    public int DeletedCount { get; set; }
    public int SkippedCount { get; set; }
    public int SameCount { get; set; }
    public int NewServiceGroupCount { get; set; }
}
