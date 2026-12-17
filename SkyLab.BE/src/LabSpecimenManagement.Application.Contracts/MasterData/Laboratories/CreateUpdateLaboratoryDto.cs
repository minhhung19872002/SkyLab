using System.Collections.Generic;
using System;
using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.MasterData;

public class CreateUpdateLaboratoryDto
{
    [Required]
    [StringLength(20)]
    public string Code { get; set; }

    /// <summary>
    /// Phòng ban liên kết - Department ID
    /// </summary>
    [Required]
    public Guid DepartmentId { get; set; }

    public List<Guid> TechnicalManagerIds { get; set; } = new();

    public bool IsActive { get; set; } = true;

    [Range(0, int.MaxValue, ErrorMessage = "Thứ tự sắp xếp phải là số nguyên không âm")]
    public int SortOrder { get; set; } = 0;
}
