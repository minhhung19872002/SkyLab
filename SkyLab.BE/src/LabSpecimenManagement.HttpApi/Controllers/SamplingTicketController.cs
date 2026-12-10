using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.SamplingTickets;
using LabSpecimenManagement.SamplingTickets.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Controllers;

/// <summary>Quản lý lấy mẫu hiện trường (phiếu lấy mẫu).</summary>
[RemoteService(Name = "Default")]
[Route("api/v1/sampling-tickets")]
[Authorize(LabSpecimenManagementPermissions.SamplingTickets.Default)]
public class SamplingTicketController : LabSpecimenManagementController
{
    private readonly ISamplingTicketAppService _appService;

    public SamplingTicketController(ISamplingTicketAppService appService)
    {
        _appService = appService;
    }

    [HttpGet]
    public virtual Task<PagedResultDto<SamplingTicketListItemDto>> GetListAsync([FromQuery] GetSamplingTicketListInput input)
        => _appService.GetListAsync(input);

    [HttpGet("stats")]
    public virtual Task<SamplingTicketStatsDto> GetStatsAsync()
        => _appService.GetStatsAsync();

    [HttpGet("calendar")]
    public virtual Task<List<SamplingTicketListItemDto>> GetCalendarAsync([FromQuery] GetSamplingTicketCalendarInput input)
        => _appService.GetCalendarAsync(input);

    [HttpGet("test-requests")]
    public virtual Task<List<SamplingTestRequestLookupDto>> GetTestRequestLookupAsync([FromQuery] GetSamplingTestRequestLookupInput input)
        => _appService.GetTestRequestLookupAsync(input);

    [HttpGet("test-requests/{testRequestId:guid}")]
    public virtual Task<SamplingTestRequestPreviewDto> GetTestRequestPreviewAsync(Guid testRequestId)
        => _appService.GetTestRequestPreviewAsync(testRequestId);

    [HttpGet("export")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Export)]
    public virtual async Task<IActionResult> ExportAsync([FromQuery] GetSamplingTicketListInput input)
    {
        var bytes = await _appService.ExportExcelAsync(input);
        var fileName = $"phieu-lay-mau_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("{id:guid}")]
    public virtual Task<SamplingTicketDto> GetAsync(Guid id)
        => _appService.GetAsync(id);

    [HttpPost]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Create)]
    public virtual Task<SamplingTicketDto> CreateAsync([FromBody] CreateUpdateSamplingTicketDto input)
        => _appService.CreateAsync(input);

    [HttpPut("{id:guid}")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Edit)]
    public virtual Task<SamplingTicketDto> UpdateAsync(Guid id, [FromBody] CreateUpdateSamplingTicketDto input)
        => _appService.UpdateAsync(id, input);

    [HttpPost("{id:guid}/approve")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Approve)]
    public virtual Task<SamplingTicketDto> ApproveAsync(Guid id)
        => _appService.ApproveAsync(id);

    [HttpPost("{id:guid}/reject")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Approve)]
    public virtual Task<SamplingTicketDto> RejectAsync(Guid id, [FromBody] RejectSamplingTicketDto input)
        => _appService.RejectAsync(id, input);

    [HttpPost("{id:guid}/items/confirm")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Sample)]
    public virtual Task<SamplingTicketDto> ConfirmItemsAsync(Guid id, [FromBody] ConfirmSamplingItemsDto input)
        => _appService.ConfirmItemsAsync(id, input);

    [HttpPost("{id:guid}/items/{itemId:guid}/revert")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Sample)]
    public virtual Task<SamplingTicketDto> RevertItemAsync(Guid id, Guid itemId)
        => _appService.RevertItemAsync(id, itemId);

    [HttpPost("{id:guid}/complete")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Sample)]
    public virtual Task<SamplingTicketDto> CompleteAsync(Guid id)
        => _appService.CompleteAsync(id);

    [HttpDelete("{id:guid}")]
    [Authorize(LabSpecimenManagementPermissions.SamplingTickets.Delete)]
    public virtual Task DeleteAsync(Guid id)
        => _appService.DeleteAsync(id);
}
