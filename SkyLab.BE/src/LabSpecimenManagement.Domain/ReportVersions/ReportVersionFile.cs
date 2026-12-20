using System;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>
/// 1 file kết quả của phiên bản (lab × mẫu × biểu mẫu, hoặc file gộp nhiều mẫu như QT.10-BM02).
/// File được lưu vĩnh viễn tại wwwroot/report-versions/{TestRequestId}/{ReportVersionId}/{StoredFileName}.
/// </summary>
public class ReportVersionFile : Entity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid ReportVersionId { get; set; }

    /// <summary>Tên file trong thư mục lưu vĩnh viễn (giữ nguyên tên file lúc in).</summary>
    public string StoredFileName { get; set; } = string.Empty;

    public string? TemplateName { get; set; }

    public string? LaboratoryName { get; set; }

    /// <summary>Id các mẫu trong file (JSON array).</summary>
    public string SampleIds { get; set; } = "[]";

    /// <summary>Mã các mẫu trong file, cách nhau dấu phẩy (hiển thị).</summary>
    public string? SampleCodes { get; set; }

    /// <summary>Id QualityManagementIndicator trong file (JSON array).</summary>
    public string IndicatorIds { get; set; } = "[]";

    public int SortOrder { get; set; }

    protected ReportVersionFile()
    {
    }

    public ReportVersionFile(Guid id, Guid reportVersionId) : base(id)
    {
        ReportVersionId = reportVersionId;
    }
}
