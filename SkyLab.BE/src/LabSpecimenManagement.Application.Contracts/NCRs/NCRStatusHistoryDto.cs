using System;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.NCRs;

/// <summary>
/// Lịch sử thay đổi trạng thái NCR (bug #67).
/// </summary>
public class NCRStatusHistoryDto : CreationAuditedEntityDto<Guid>
{
    public Guid NCRId { get; set; }

    public NCRStatus? FromStatus { get; set; }

    public NCRStatus ToStatus { get; set; }

    public string? Reason { get; set; }

    public string? Action { get; set; }

    public string? ChangedByName { get; set; }
}
