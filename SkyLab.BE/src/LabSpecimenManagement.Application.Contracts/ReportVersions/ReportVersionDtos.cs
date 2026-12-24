using System;
using System.Collections.Generic;

namespace LabSpecimenManagement.ReportVersions;

public class ReportVersionSampleDto
{
    public Guid SampleId { get; set; }
    public string SampleCode { get; set; } = string.Empty;
    public string? SampleName { get; set; }
}

public class ReportVersionFileDto
{
    public Guid Id { get; set; }
    public string? TemplateName { get; set; }
    public string? LaboratoryName { get; set; }
    public List<Guid> SampleIds { get; set; } = new();
    public string? SampleCodes { get; set; }
}

public class ReportVersionDto
{
    public Guid Id { get; set; }
    public Guid TestRequestId { get; set; }
    public Guid QualityManagementTaskId { get; set; }
    public int VersionNumber { get; set; }
    public string Code { get; set; } = string.Empty;
    public ReportVersionStatus Status { get; set; }
    public ReportVersionSource Source { get; set; }
    public bool IsLegacy { get; set; }
    public DateTime PrintedAt { get; set; }
    public string? PrinterName { get; set; }
    public DateTime? PendingDestructionAt { get; set; }
    public DateTime? DestroyedAt { get; set; }
    public string? DestroyedByName { get; set; }
    public string? TemplateNames { get; set; }
    public string? VicePresidentName { get; set; }

    /// <summary>Chỉ phiên bản Đang hiệu lực, không phải bản cũ trước khi có quản lý phiên bản, và còn file mới In lại được.</summary>
    public bool CanReprint { get; set; }

    public List<ReportVersionSampleDto> Samples { get; set; } = new();
    public List<ReportVersionFileDto> Files { get; set; } = new();
}

public class ReportVersionListDto
{
    public List<ReportVersionDto> Items { get; set; } = new();
    public int ActiveCount { get; set; }
    public int PendingDestructionCount { get; set; }
    public int DestroyedCount { get; set; }
}

/// <summary>1 thay đổi so với phiên bản trước.</summary>
public class ReportVersionChangeDto
{
    /// <summary>SampleAdded | SampleRemoved | IndicatorAdded | IndicatorRemoved | FieldChanged | SettingChanged</summary>
    public string ChangeType { get; set; } = string.Empty;
    public string? SampleCode { get; set; }
    public string? SampleName { get; set; }
    public string? IndicatorName { get; set; }
    public string? FieldName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}

public class ReportVersionLogDto
{
    public Guid Id { get; set; }

    /// <summary>Phiên bản mà thao tác thuộc về (nhật ký gộp mọi phiên bản của phiếu).</summary>
    public Guid ReportVersionId { get; set; }
    public int VersionNumber { get; set; }
    public string VersionCode { get; set; } = string.Empty;

    public ReportVersionLogAction Action { get; set; }
    public string? Detail { get; set; }
    public string? CreatorName { get; set; }
    public DateTime CreationTime { get; set; }
}

public class ReportVersionHistoryDto
{
    public ReportVersionDto Version { get; set; } = new();

    /// <summary>Mã phiên bản liền trước (null = phiên bản đầu tiên).</summary>
    public string? PreviousVersionCode { get; set; }

    /// <summary>Bản liền trước là bản in trước khi có quản lý phiên bản (dữ liệu so sánh ghi nhận lúc bật tính năng).</summary>
    public bool PreviousIsLegacy { get; set; }

    public List<ReportVersionChangeDto> Changes { get; set; } = new();
    public List<ReportVersionLogDto> Logs { get; set; } = new();
}

public class ReprintReportVersionInput
{
    /// <summary>Các mẫu muốn in lại — chỉ trong phạm vi mẫu của phiên bản. Rỗng = in lại toàn bộ.</summary>
    public List<Guid> SampleIds { get; set; } = new();
}

/// <summary>
/// Khung "Việc cần làm": 1 phiếu còn phiên bản báo cáo Chờ tiêu hủy (bản giấy cũ cần tiêu hủy).
/// </summary>
public class PendingDestructionSummaryDto
{
    public Guid TestRequestId { get; set; }

    /// <summary>Task QLCL để mở tab "Quản lý phiên bản báo cáo".</summary>
    public Guid QualityManagementTaskId { get; set; }

    public string ContractNumber { get; set; } = string.Empty;
    public string? CustomerName { get; set; }

    /// <summary>Số phiên bản Chờ tiêu hủy của phiếu.</summary>
    public int PendingCount { get; set; }

    /// <summary>Lúc phiên bản cũ nhất chuyển Chờ tiêu hủy.</summary>
    public DateTime? OldestPendingAt { get; set; }
}
