namespace LabSpecimenManagement.Branches;

public static class BranchConsts
{
    /// <summary>
    /// Header FE gửi kèm mọi request để chọn chi nhánh đang làm việc.
    /// Giá trị: Guid của chi nhánh, hoặc <see cref="AllBranchesValue"/>.
    /// </summary>
    public const string HeaderName = "X-Branch-Id";

    /// <summary>Giá trị header khi chọn "Tất cả chi nhánh".</summary>
    public const string AllBranchesValue = "all";

    /// <summary>Mã lỗi trả về khi user chọn chi nhánh không được phân công.</summary>
    public const string ForbiddenErrorCode = "BranchForbidden";

    /// <summary>Field lỗi (400) khi tạo mới dữ liệu lúc đang xem "Tất cả chi nhánh".</summary>
    public const string SelectBranchErrorField = "branch";

    public const string SelectBranchToCreateMessage = "Vui lòng chọn 1 chi nhánh cụ thể để tạo mới dữ liệu.";

    /// <summary>
    /// Cột chi nhánh thêm vào bảng audit log của ABP (AbpAuditLogs): chi nhánh đang làm việc của request đã ghi log.
    /// Trống = request ở "Tất cả chi nhánh", chưa đăng nhập, job nền, hoặc log ghi trước khi có cột này.
    /// </summary>
    public const string AuditLogBranchIdPropertyName = "BranchId";

    /// <summary>
    /// Chi nhánh khởi tạo do migration tạo ra để chứa toàn bộ dữ liệu có sẵn trước khi có tính năng chi nhánh.
    /// Có thể đổi tên/mã trên giao diện.
    /// </summary>
    public static readonly System.Guid InitialBranchId = new("3a1b0000-0000-4000-8000-000000000001");
    public const string InitialBranchCode = "CN01";
    public const string InitialBranchName = "Chi nhánh chính";

    public const string AllBranchesDisplayName = "Tất cả chi nhánh";
    public const string SystemWideGroupName = "Toàn hệ thống (quản trị viên)";
    public const string UnassignedGroupName = "Chưa phân công chi nhánh";

    public const int MaxCodeLength = 50;
    public const int MaxNameLength = 256;
    public const int MaxAddressLength = 500;
    public const int MaxPhoneLength = 50;
    public const int MaxEmailLength = 256;
    public const int MaxDescriptionLength = 1000;
    public const int MaxPositionLength = 100;
    public const int MaxProvinceLength = 100;
    public const int MaxTaxCodeLength = 20;

    /// <summary>
    /// Chức vụ của giám đốc chi nhánh (người đại diện pháp luật). Chỉ gán qua màn Quản lý chi nhánh,
    /// mỗi chi nhánh có đúng 1 người.
    /// </summary>
    public const string DirectorPosition = "Giám đốc chi nhánh";

    /// <summary>Phòng ban của giám đốc, tự tạo trong chi nhánh khi gán giám đốc mà chi nhánh chưa có.</summary>
    public const string DirectorDepartmentName = "Ban Giám đốc";
    public const string DirectorDepartmentCode = "BGD";

    public const string DirectorField = "directorUserId";

    /// <summary>
    /// Chức vụ (dòng phân công chi nhánh) được coi là thử nghiệm viên: dropdown QLKT giao việc + đếm thử nghiệm viên ở Thống kê.
    /// </summary>
    public static readonly string[] TechnicianPositions = { "Nhân viên", "Thử nghiệm viên" };
}
