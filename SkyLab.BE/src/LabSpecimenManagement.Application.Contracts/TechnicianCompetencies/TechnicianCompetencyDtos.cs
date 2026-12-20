using System;
using System.Collections.Generic;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>Một dòng "Được ủy quyền thực hiện".</summary>
public class TechnicianCompetencyDto
{
    public Guid Id { get; set; }
    public Guid? SpecimenTypeId { get; set; }
    public string SpecimenTypeName { get; set; } = string.Empty;
    public Guid IndicatorId { get; set; }
    public string IndicatorName { get; set; } = string.Empty;
    public Guid TestMethodId { get; set; }
    public string TestMethodName { get; set; } = string.Empty;
    public DateTime EvaluatedDate { get; set; }
    /// <summary>null = Không thời hạn (DB lưu 31/12/9999).</summary>
    public DateTime? ExpiryDate { get; set; }
    public bool IsExpired { get; set; }
    public string? EvidenceFileId { get; set; }
    public string? EvidenceFileName { get; set; }
}

public class TechnicianCompetencyProfileDto
{
    public string? Qualification { get; set; }
    public string? Experience { get; set; }
    public string? Training { get; set; }
}

public class TechnicianCompetencyOverviewDto
{
    /// <summary>Chức vụ của nhân viên tại chi nhánh đang chọn là "Thử nghiệm viên".</summary>
    public bool IsTechnician { get; set; }
    public List<TechnicianCompetencyDto> Items { get; set; } = new();
    public TechnicianCompetencyProfileDto Profile { get; set; } = new();
}

/// <summary>Một mục có thể ủy quyền (= 1 dịch vụ đang hoạt động của chi nhánh).</summary>
public class CompetencyCatalogItemDto
{
    public Guid? SpecimenTypeId { get; set; }
    public string SpecimenTypeName { get; set; } = string.Empty;
    public Guid IndicatorId { get; set; }
    public string IndicatorName { get; set; } = string.Empty;
    public Guid TestMethodId { get; set; }
    public string TestMethodName { get; set; } = string.Empty;
    /// <summary>Thử nghiệm viên đang được ủy quyền mục này (checkbox khoá, ghi "đã ủy quyền").</summary>
    public bool IsAuthorized { get; set; }
}

public class CompetencyItemKeyDto
{
    public Guid? SpecimenTypeId { get; set; }
    public Guid IndicatorId { get; set; }
    public Guid TestMethodId { get; set; }
}

public class CreateTechnicianCompetenciesDto
{
    public List<CompetencyItemKeyDto> Items { get; set; } = new();
    public DateTime EvaluatedDate { get; set; }
    /// <summary>null = Không thời hạn.</summary>
    public DateTime? ExpiryDate { get; set; }
    public string? EvidenceFileId { get; set; }
    public string? EvidenceFileName { get; set; }
}

public class ReevaluateTechnicianCompetencyDto
{
    public DateTime EvaluatedDate { get; set; }
    /// <summary>null = Không thời hạn.</summary>
    public DateTime? ExpiryDate { get; set; }
    /// <summary>Tệp minh chứng sau khi đánh giá lại (null = không có tệp).</summary>
    public string? EvidenceFileId { get; set; }
    public string? EvidenceFileName { get; set; }
}

public class RevokeTechnicianCompetencyDto
{
    public string Reason { get; set; } = string.Empty;
}

public class UpdateTechnicianCompetencyProfileDto
{
    public string? Qualification { get; set; }
    public string? Experience { get; set; }
    public string? Training { get; set; }
}

public class TechnicianCompetencyHistoryDto
{
    public Guid Id { get; set; }
    public DateTime CreationTime { get; set; }
    public string? CreatorName { get; set; }
    public TechnicianCompetencyAction Action { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? EvidenceFileId { get; set; }
    public string? EvidenceFileName { get; set; }
}

public class CompetencyEvidenceUploadResultDto
{
    public string FileId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
}
