using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.MasterData.MeasureUnits;

/// <summary>
/// DTO tạo / sửa Đơn vị tính (Mã tự sinh khi tạo, không sửa được)
/// </summary>
public class CreateUpdateMeasureUnitDto
{
    /// <summary>Tên ĐVT (bắt buộc, không trùng trong chi nhánh - không phân biệt hoa thường)</summary>
    [Required(ErrorMessage = "Vui lòng nhập tên đơn vị tính")]
    [StringLength(MeasureUnitText.MaxNameLength, ErrorMessage = "Tên đơn vị tính tối đa 50 ký tự")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Trạng thái hoạt động</summary>
    public bool IsActive { get; set; } = true;
}
