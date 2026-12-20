using System;
using System.Threading.Tasks;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.ReportVersions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace LabSpecimenManagement.Controllers;

/// <summary>Tab "Quản lý phiên bản báo cáo" ở chi tiết Quản lý báo cáo kết quả.</summary>
[RemoteService(Name = "Default")]
[Route("api/v1/report-versions")]
[Authorize]
public class ReportVersionController : LabSpecimenManagementController
{
    private readonly IReportVersionAppService _reportVersionAppService;

    public ReportVersionController(IReportVersionAppService reportVersionAppService)
    {
        _reportVersionAppService = reportVersionAppService;
    }

    [HttpGet("by-task/{qualityTaskId}")]
    public virtual Task<ReportVersionListDto> GetListByTaskAsync(Guid qualityTaskId)
        => _reportVersionAppService.GetListByTaskAsync(qualityTaskId);

    [HttpGet("{id}/history")]
    public virtual Task<ReportVersionHistoryDto> GetHistoryAsync(Guid id)
        => _reportVersionAppService.GetHistoryAsync(id);

    [HttpPost("{id}/destroy")]
    [Authorize(LabSpecimenManagementPermissions.TestResults.Print)]
    public virtual Task<ReportVersionDto> DestroyAsync(Guid id)
        => _reportVersionAppService.DestroyAsync(id);

    [HttpPost("{id}/reprint")]
    [Authorize(LabSpecimenManagementPermissions.TestResults.Print)]
    public virtual Task<PrintMultiResultOutputDto> ReprintAsync(Guid id, [FromBody] ReprintReportVersionInput input)
        => _reportVersionAppService.ReprintAsync(id, input);
}
