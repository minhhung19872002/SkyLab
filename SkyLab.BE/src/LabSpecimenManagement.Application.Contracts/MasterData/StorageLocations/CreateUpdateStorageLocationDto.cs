using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.MasterData;

public class CreateUpdateStorageLocationDto
{
    [Required]
    [StringLength(20)]
    public string Code { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(50)]
    public string? Temperature { get; set; }

    [StringLength(50)]
    public string? Humidity { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Sức chứa phải là số nguyên không âm")]
    public int? Capacity { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, int.MaxValue, ErrorMessage = "Thứ tự sắp xếp phải là số nguyên không âm")]
    public int SortOrder { get; set; } = 0;
}
