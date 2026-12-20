using System;
using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.MasterData;

public class UpdateTestMethodIndicatorDto
{
    /// <summary>
    /// Đơn giá
    /// </summary>
    [Range(0, double.MaxValue, ErrorMessage = "Đơn giá phải >= 0")]
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Đơn vị tính riêng cho chỉ tiêu: chữ thường hoặc HTML có chỉ số trên / dưới (ô chọn ĐVT gửi bản định dạng của danh mục).
    /// Bản có định dạng lưu theo danh mục ĐVT, không lấy từ <see cref="FormattedUnit"/>.
    /// </summary>
    [StringLength(MeasureUnitText.MaxFormattedNameLength)]
    public string? Unit { get; set; }

    /// <summary>
    /// Đơn vị tính có định dạng HTML
    /// </summary>
    [StringLength(500)]
    public string? FormattedUnit { get; set; }

    /// <summary>
    /// Phương pháp thử mới (nếu muốn đổi)
    /// </summary>
    public Guid? NewTestMethodId { get; set; }

    /// <summary>
    /// Nền mẫu mới (nếu muốn đổi). Dùng Guid.Empty để set null.
    /// </summary>
    public Guid? NewSpecimenTypeId { get; set; }

    /// <summary>
    /// Cờ HĐ phụ (hợp đồng phụ)
    /// </summary>
    public bool IsSubcontract { get; set; }
}
