using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.MasterData.MeasureUnits;

/// <summary>
/// DTO tạo / sửa Đơn vị tính (Mã tự sinh khi tạo, không sửa được)
/// </summary>
public class CreateUpdateMeasureUnitDto
{
    /// <summary>
    /// Tên ĐVT chữ thường – chỉ dùng khi không gửi <see cref="FormattedName"/>.
    /// Bắt buộc 1 trong 2, tối đa 50 ký tự chữ, không trùng trong chi nhánh (không phân biệt hoa thường, bỏ qua định dạng).
    /// </summary>
    [StringLength(MeasureUnitText.MaxNameLength, ErrorMessage = "Tên đơn vị tính tối đa 50 ký tự")]
    public string? Name { get; set; }

    /// <summary>
    /// Tên ĐVT có định dạng chỉ số trên / dưới (HTML từ ô soạn thảo; chỉ giữ &lt;sup&gt; / &lt;sub&gt;).
    /// Có giá trị thì tên chữ thường lấy từ đây, bỏ qua <see cref="Name"/>.
    /// </summary>
    [StringLength(MeasureUnitText.MaxFormattedNameLength * 4, ErrorMessage = "Tên đơn vị tính quá dài")]
    public string? FormattedName { get; set; }

    /// <summary>Trạng thái hoạt động</summary>
    public bool IsActive { get; set; } = true;
}
