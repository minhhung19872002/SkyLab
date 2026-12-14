using System.Collections.Generic;
using System;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.MasterData;

public class LaboratoryDto : FullAuditedEntityDto<Guid>
{
    public string Code { get; set; }

    /// <summary>
    /// Name được compute từ Department.Name khi query
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Phòng ban liên kết - Department ID
    /// </summary>
    public Guid DepartmentId { get; set; }

    public List<Guid> TechnicalManagerIds { get; set; } = new();
    public string? TechnicalManagerName { get; set; }

    /// <summary>
    /// Tên từng QLKT (id → tên), kể cả tài khoản đã khóa — để form sửa vẫn hiện đúng tên
    /// </summary>
    public Dictionary<Guid, string> TechnicalManagerNames { get; set; } = new();
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
}
