using System;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// DTO cho dropdown chọn phòng lab (vd. bộ lọc Sổ nhận mẫu giao việc QLKT)
/// </summary>
public class LaboratoryLookupDto
{
    public Guid Id { get; set; }

    /// <summary>
    /// Mã phòng lab
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// Tên phòng lab (tên phòng ban của Lab)
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Thứ tự hiển thị
    /// </summary>
    public int SortOrder { get; set; }
}
