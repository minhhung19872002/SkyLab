using System;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Dữ liệu thuộc về 1 chi nhánh. Áp dụng tự động:
/// <list type="bullet">
/// <item>Lọc: chỉ thấy dữ liệu của chi nhánh đang chọn (chế độ "Tất cả chi nhánh" thấy hết).</item>
/// <item>Thêm mới: tự gán <see cref="BranchId"/> = chi nhánh đang chọn (chặn khi đang ở "Tất cả chi nhánh").</item>
/// </list>
/// </summary>
public interface IMultiBranch
{
    Guid? BranchId { get; set; }
}

/// <summary>
/// Chứng từ lưu snapshot mã/tên chi nhánh tại thời điểm tạo (in ấn, tra cứu không phụ thuộc master chi nhánh bị đổi tên).
/// </summary>
public interface IHasBranchSnapshot : IMultiBranch
{
    string? BranchCode { get; set; }

    string? BranchName { get; set; }
}
