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

    /// <summary>Tên ĐVT có định dạng chỉ số trên / dưới (HTML chỉ gồm &lt;sup&gt; / &lt;sub&gt;) – dùng để hiển thị</summary>
    public string FormattedName { get; set; } = string.Empty;
}
