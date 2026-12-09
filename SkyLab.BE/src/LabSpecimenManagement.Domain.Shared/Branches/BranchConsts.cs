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
}
