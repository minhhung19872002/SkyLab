using System;

namespace LabSpecimenManagement.MasterData.MeasureUnits;

/// <summary>
/// ĐVT đang hoạt động cho các ô chọn ĐVT (dropdown)
/// </summary>
public class MeasureUnitLookupDto
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}
