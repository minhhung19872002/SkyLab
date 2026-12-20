using System;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.MasterData.MeasureUnits;

/// <summary>
/// DTO Đơn vị tính
/// </summary>
public class MeasureUnitDto : FullAuditedEntityDto<Guid>
{
    /// <summary>Mã ĐVT (DVT-0001...)</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên ĐVT</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tên ĐVT có định dạng chỉ số trên / dưới (HTML chỉ gồm &lt;sup&gt; / &lt;sub&gt;) – dùng để hiển thị</summary>
    public string FormattedName { get; set; } = string.Empty;

    /// <summary>Trạng thái hoạt động</summary>
    public bool IsActive { get; set; }
}
