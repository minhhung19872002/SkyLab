using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.MasterData;

public class CreateUpdateDepartmentDto
{
    [Required]
    [StringLength(20)]
    public string Code { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, int.MaxValue, ErrorMessage = "Thứ tự sắp xếp phải là số nguyên không âm")]
    public int SortOrder { get; set; } = 0;

    /// <summary>Phòng lấy mẫu (nguồn danh sách "Người lấy mẫu").</summary>
    public bool IsSamplingDepartment { get; set; }
}
