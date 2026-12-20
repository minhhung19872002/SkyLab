using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.TechnicianCompetencies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace LabSpecimenManagement.Controllers;

/// <summary>Năng lực thử nghiệm của thử nghiệm viên (tab ở Chi tiết nhân viên), theo chi nhánh đang chọn.</summary>
[RemoteService(Name = "Default")]
[Route("api/v1/technician-competencies")]
[Authorize]
public class TechnicianCompetencyController : LabSpecimenManagementController
{
    private readonly ITechnicianCompetencyAppService _appService;

    public TechnicianCompetencyController(ITechnicianCompetencyAppService appService)
    {
        _appService = appService;
    }

    [HttpGet("users/{userId:guid}")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Default)]
    public Task<TechnicianCompetencyOverviewDto> GetOverviewAsync(Guid userId)
        => _appService.GetOverviewAsync(userId);

    [HttpGet("users/{userId:guid}/catalog")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Manage)]
    public Task<List<CompetencyCatalogItemDto>> GetCatalogAsync(Guid userId)
        => _appService.GetCatalogAsync(userId);

    [HttpPost("users/{userId:guid}")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Manage)]
    public Task<List<TechnicianCompetencyDto>> CreateManyAsync(Guid userId, [FromBody] CreateTechnicianCompetenciesDto input)
        => _appService.CreateManyAsync(userId, input);

    [HttpPut("{id:guid}/reevaluate")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Manage)]
    public Task<TechnicianCompetencyDto> ReevaluateAsync(Guid id, [FromBody] ReevaluateTechnicianCompetencyDto input)
        => _appService.ReevaluateAsync(id, input);

    [HttpPost("{id:guid}/revoke")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Manage)]
    public Task RevokeAsync(Guid id, [FromBody] RevokeTechnicianCompetencyDto input)
        => _appService.RevokeAsync(id, input);

    [HttpGet("users/{userId:guid}/history")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Default)]
    public Task<List<TechnicianCompetencyHistoryDto>> GetHistoryAsync(Guid userId, [FromQuery] Guid? competencyId)
        => _appService.GetHistoryAsync(userId, competencyId);

    [HttpPut("users/{userId:guid}/profile")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Manage)]
    public Task<TechnicianCompetencyProfileDto> UpdateProfileAsync(Guid userId, [FromBody] UpdateTechnicianCompetencyProfileDto input)
        => _appService.UpdateProfileAsync(userId, input);

    /// <summary>Tải lên tệp minh chứng (PDF / Word / Excel, tối đa 10 MB); trả FileId để gửi kèm khi lưu.</summary>
    [HttpPost("evidence")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Manage)]
    [RequestSizeLimit(TechnicianCompetencyConsts.MaxEvidenceFileSize + 1024 * 1024)]
    public async Task<CompetencyEvidenceUploadResultDto> UploadEvidenceAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new UserFriendlyException("Vui lòng chọn tệp minh chứng.");
        }
        if (file.Length > TechnicianCompetencyConsts.MaxEvidenceFileSize)
        {
            throw new UserFriendlyException("Tệp minh chứng tối đa 10 MB.");
        }

        await using var stream = file.OpenReadStream();
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);

        return await _appService.UploadEvidenceAsync(file.FileName, memoryStream.ToArray());
    }

    [HttpGet("evidence/{fileId}")]
    [Authorize(LabSpecimenManagementPermissions.TechnicianCompetencies.Default)]
    public async Task<IActionResult> DownloadEvidenceAsync(string fileId)
    {
        var (stream, fileName, contentType) = await _appService.GetEvidenceAsync(fileId);
        if (stream == null)
        {
            return NotFound();
        }

        return File(stream, contentType, fileName);
    }
}
