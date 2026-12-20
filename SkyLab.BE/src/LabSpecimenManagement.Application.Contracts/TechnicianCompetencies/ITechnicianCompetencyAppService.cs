using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Validation;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>Năng lực thử nghiệm của thử nghiệm viên (theo chi nhánh đang chọn).</summary>
public interface ITechnicianCompetencyAppService : IApplicationService
{
    Task<TechnicianCompetencyOverviewDto> GetOverviewAsync(Guid userId);

    /// <summary>Các mục Nền mẫu – Chỉ tiêu – PP có thể ủy quyền (dịch vụ đang hoạt động của chi nhánh).</summary>
    Task<List<CompetencyCatalogItemDto>> GetCatalogAsync(Guid userId);

    Task<List<TechnicianCompetencyDto>> CreateManyAsync(Guid userId, CreateTechnicianCompetenciesDto input);

    Task<TechnicianCompetencyDto> ReevaluateAsync(Guid id, ReevaluateTechnicianCompetencyDto input);

    Task RevokeAsync(Guid id, RevokeTechnicianCompetencyDto input);

    /// <summary>Lịch sử thay đổi; có <paramref name="competencyId"/> thì chỉ lấy của bộ Nền mẫu – Chỉ tiêu – PP đó.</summary>
    Task<List<TechnicianCompetencyHistoryDto>> GetHistoryAsync(Guid userId, Guid? competencyId);

    Task<TechnicianCompetencyProfileDto> UpdateProfileAsync(Guid userId, UpdateTechnicianCompetencyProfileDto input);

    [DisableValidation]
    Task<CompetencyEvidenceUploadResultDto> UploadEvidenceAsync(string fileName, byte[] fileContent);

    /// <summary>Tệp minh chứng (chỉ tệp thuộc chi nhánh đang chọn).</summary>
    Task<(Stream? Stream, string FileName, string ContentType)> GetEvidenceAsync(string fileId);
}
