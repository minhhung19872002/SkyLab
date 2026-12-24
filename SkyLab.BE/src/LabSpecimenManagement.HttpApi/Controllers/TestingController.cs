using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.Testing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Controllers;

[RemoteService(Name = "Default")]
[Route("api/v1/testing")]
[Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Default)]
public class TestingController : LabSpecimenManagementController
{
    private readonly ITestingAppService _testingAppService;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public TestingController(
        ITestingAppService testingAppService,
        IWebHostEnvironment webHostEnvironment)
    {
        _testingAppService = testingAppService;
        _webHostEnvironment = webHostEnvironment;
    }

    /// <summary>
    /// Get filtered and paged list of testing tasks
    /// </summary>
    [HttpGet]
    public virtual async Task<PagedResultDto<TestingListDto>> GetListAsync([FromQuery] GetTestingListInput input)
    {
        return await _testingAppService.GetListAsync(input);
    }

    /// <summary>
    /// Get status statistics for testing tasks
    /// </summary>
    [HttpGet("statistics")]
    public virtual async Task<TestingStatusStatisticsDto> GetStatusStatisticsAsync([FromQuery] TestingTabType tab)
    {
        return await _testingAppService.GetStatusStatisticsAsync(tab);
    }

    /// <summary>
    /// Get sample assignment log for testing page (query from LaboratoryTaskIndicator)
    /// </summary>
    [HttpGet("sample-assignment-log")]
    public virtual async Task<PagedResultDto<SampleAssignmentLogDto>> GetSampleAssignmentLogAsync([FromQuery] GetSampleAssignmentLogInput input)
    {
        return await _testingAppService.GetSampleAssignmentLogAsync(input);
    }

    /// <summary>
    /// Get distinct result values for dropdown filter
    /// </summary>
    [HttpGet("sample-assignment-log/distinct-results")]
    public virtual async Task<ListResultDto<string>> GetDistinctResultsAsync([FromQuery] GetSampleAssignmentLogInput input)
    {
        return await _testingAppService.GetDistinctResultsAsync(input);
    }

    /// <summary>
    /// Get statistics for sample assignment log (by QLKTDisplayStatus)
    /// </summary>
    [HttpGet("sample-assignment-log/statistics")]
    public virtual async Task<SampleAssignmentLogStatisticsDto> GetSampleAssignmentLogStatisticsAsync()
    {
        return await _testingAppService.GetSampleAssignmentLogStatisticsAsync();
    }

    /// <summary>
    /// Get testing task detail by LaboratoryTask ID
    /// </summary>
    /// <param name="id">The LaboratoryTask ID</param>
    /// <param name="viewMode">Optional view mode - 'my' (only user's data), 'all' (full data)</param>
    [HttpGet("{id}")]
    public virtual async Task<TestingDetailDto> GetAsync(Guid id, [FromQuery] string? viewMode = null)
    {
        // Convert string viewMode to enum
        TestingTabType? tabType = viewMode?.ToLower() switch
        {
            "my" => TestingTabType.MyAssignments,
            "all" => TestingTabType.All,
            _ => null
        };
        return await _testingAppService.GetAsync(id, tabType);
    }

    /// <summary>
    /// Save results (draft) for indicators
    /// </summary>
    [HttpPost("{id}/save-results")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task SaveResultsAsync(Guid id, [FromBody] SaveResultsInput input)
    {
        await _testingAppService.SaveResultsAsync(id, input);
    }

    /// <summary>
    /// KTV cập nhật phương pháp cho 1 chỉ tiêu
    /// </summary>
    [HttpPut("indicators/{indicatorId}/method")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<TestingIndicatorDto> UpdateIndicatorMethodAsync(Guid indicatorId, [FromBody] Guid? methodId)
    {
        return await _testingAppService.UpdateIndicatorMethodAsync(indicatorId, methodId);
    }

    /// <summary>
    /// KTV bulk cập nhật phương pháp cho nhiều chỉ tiêu (skip chỉ tiêu không hợp lệ, không throw)
    /// </summary>
    [HttpPut("{taskId}/indicators/bulk-method")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<List<TestingIndicatorDto>> BulkUpdateIndicatorMethodAsync(Guid taskId, [FromBody] BulkUpdateIndicatorMethodInput input)
    {
        return await _testingAppService.BulkUpdateIndicatorMethodAsync(taskId, input);
    }

    /// <summary>
    /// KTV cập nhật đơn vị tính cho 1 chỉ tiêu
    /// </summary>
    [HttpPut("indicators/{indicatorId}/unit")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<TestingIndicatorDto> UpdateIndicatorUnitAsync(Guid indicatorId, [FromBody] string? unit)
    {
        return await _testingAppService.UpdateIndicatorUnitAsync(indicatorId, unit);
    }

    /// <summary>
    /// Submit indicators for approval
    /// </summary>
    [HttpPost("{id}/submit-approval")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task SubmitForApprovalAsync(Guid id, [FromBody] SubmitForApprovalInput input)
    {
        await _testingAppService.SubmitForApprovalAsync(id, input);
    }

    /// <summary>
    /// Get rejection history for an indicator
    /// </summary>
    [HttpGet("indicators/{indicatorId}/rejection-history")]
    public virtual async Task<List<RejectionHistoryDto>> GetRejectionHistoryAsync(Guid indicatorId)
    {
        return await _testingAppService.GetRejectionHistoryAsync(indicatorId);
    }

    /// <summary>
    /// Check-in indicators (bắt đầu thử nghiệm - ấn "Thực hiện")
    /// </summary>
    [HttpPost("{id}/check-in")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task CheckInIndicatorsAsync(Guid id, [FromBody] CheckInIndicatorsInput input)
    {
        await _testingAppService.CheckInIndicatorsAsync(id, input);
    }

    /// <summary>
    /// Submit results for approval (gửi kết quả cho QLKT)
    /// </summary>
    [HttpPost("{id}/submit-results")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task SubmitResultsAsync(Guid id, [FromBody] SubmitResultsInput input)
    {
        await _testingAppService.SubmitResultsAsync(id, input);
    }

    /// <summary>
    /// Lưu KQ / ngày TN / ghi chú theo mẫu thử
    /// </summary>
    [HttpPost("{id}/trials/save-results")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual Task<List<TestingIndicatorDto>> SaveTrialResultsAsync(Guid id, [FromBody] SaveSampleTrialResultsDto input)
    {
        return _testingAppService.SaveTrialResultsAsync(id, input);
    }

    /// <summary>
    /// Gửi KQ mẫu thử cho QLKT duyệt
    /// </summary>
    [HttpPost("{id}/trials/submit")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual Task<List<TestingIndicatorDto>> SubmitTrialResultsAsync(Guid id, [FromBody] SubmitSampleTrialsDto input)
    {
        return _testingAppService.SubmitTrialResultsAsync(id, input);
    }

    /// <summary>
    /// Upload hình trước / sau thử nghiệm của 1 mẫu (API cũ — chuyển sang luật drawer "Tài liệu thử nghiệm": theo mẫu, không chia mẫu thử)
    /// </summary>
    [HttpPost("{id}/samples/{sampleId}/images/batch")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<List<TestingFileImageDto>> UploadSampleTestingImagesAsync(
        Guid id,
        Guid sampleId,
        [FromQuery] SampleTestingImageType imageType,
        List<IFormFile> files)
    {
        return await _testingAppService.UploadTestingImagesAsync(id, sampleId, imageType, await ReadFormFilesAsync(files));
    }

    /// <summary>
    /// Delete sample testing image
    /// </summary>
    [HttpDelete("samples/images/{imageId}")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task DeleteSampleTestingImageAsync(Guid imageId)
    {
        await _testingAppService.DeleteSampleTestingImageAsync(imageId);
    }

    /// <summary>
    /// Get sample testing images
    /// </summary>
    [HttpGet("{id}/samples/{sampleId}/images")]
    public virtual async Task<List<SampleTestingImageDto>> GetSampleTestingImagesAsync(
        Guid id,
        Guid sampleId,
        [FromQuery] SampleTestingImageType? imageType = null)
    {
        return await _testingAppService.GetSampleTestingImagesAsync(id, sampleId, imageType);
    }

    #region Tài liệu thử nghiệm (drawer)

    /// <summary>Tài liệu dùng chung + hình chung / theo mẫu của công việc.</summary>
    [HttpGet("{id}/files")]
    public virtual Task<TestingFilesDto> GetTestingFilesAsync(Guid id)
        => _testingAppService.GetTestingFilesAsync(id);

    /// <summary>Tải lên tài liệu (PDF / Word / Excel, tối đa 20 MB / file).</summary>
    [HttpPost("{id}/files/documents")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    [RequestSizeLimit(10 * TestingFileConsts.MaxDocumentFileSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = 10 * TestingFileConsts.MaxDocumentFileSize)]
    public virtual async Task<List<TestingDocumentDto>> UploadTestingDocumentsAsync(Guid id, List<IFormFile> files)
    {
        if (files != null && files.Any(f => f.Length > TestingFileConsts.MaxDocumentFileSize))
        {
            throw new ValidationException("files", $"Mỗi tài liệu tối đa {TestingFileConsts.MaxDocumentFileSize / 1024 / 1024} MB");
        }
        return await _testingAppService.UploadTestingDocumentsAsync(id, await ReadFormFilesAsync(files));
    }

    [HttpDelete("files/documents/{documentId}")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual Task DeleteTestingDocumentAsync(Guid documentId)
        => _testingAppService.DeleteTestingDocumentAsync(documentId);

    [HttpGet("files/documents/{documentId}/download")]
    public virtual async Task<IActionResult> DownloadTestingDocumentAsync(Guid documentId)
    {
        var (stream, fileName, contentType) = await _testingAppService.GetTestingDocumentAsync(documentId);
        if (stream == null)
        {
            return NotFound();
        }

        return File(stream, contentType, fileName);
    }

    /// <summary>Tải lên hình trước / sau thử nghiệm. sampleId bỏ trống = Hình ảnh chung.</summary>
    [HttpPost("{id}/files/images")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<List<TestingFileImageDto>> UploadTestingImagesAsync(
        Guid id,
        [FromQuery] SampleTestingImageType imageType,
        List<IFormFile> files,
        [FromQuery] Guid? sampleId = null)
    {
        return await _testingAppService.UploadTestingImagesAsync(id, sampleId, imageType, await ReadFormFilesAsync(files));
    }

    /// <summary>Xóa nhiều hình cùng lúc.</summary>
    [HttpPost("{id}/files/images/delete")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual Task DeleteTestingImagesAsync(Guid id, [FromBody] DeleteTestingImagesInput input)
        => _testingAppService.DeleteTestingImagesAsync(id, input);

    /// <summary>Lịch sử thay đổi. scope = Task (màn QLCV) / Testing (màn TNV) quyết định quyền cần có.</summary>
    [HttpGet("{id}/files/history")]
    public virtual Task<List<TestingFileLogDto>> GetTestingFileHistoryAsync(
        Guid id,
        [FromQuery] TestingFileHistoryScope scope = TestingFileHistoryScope.Task)
        => _testingAppService.GetTestingFileHistoryAsync(id, scope);

    private static async Task<List<TestingFileContentInput>> ReadFormFilesAsync(List<IFormFile>? files)
    {
        var result = new List<TestingFileContentInput>();
        foreach (var file in files ?? new List<IFormFile>())
        {
            if (file == null || file.Length == 0) continue;
            await using var stream = file.OpenReadStream();
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream);
            result.Add(new TestingFileContentInput { FileName = file.FileName, Content = memoryStream.ToArray() });
        }
        return result;
    }

    #endregion

    #region Indicator Image Endpoints

    /// <summary>
    /// Upload indicator image - single file
    /// </summary>
    [HttpPost("{id}/indicators/{indicatorId}/images")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<IndicatorImageDto> UploadIndicatorImageAsync(
        Guid id,
        Guid indicatorId,
        IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new ValidationException("file", "Vui lòng chọn file để upload");
        }

        // Validate file type (only images)
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(fileExtension))
        {
            throw new ValidationException("file", "Chỉ chấp nhận file hình ảnh (jpg, jpeg, png, gif, bmp, webp)");
        }

        // Generate unique file ID and path
        var fileId = Guid.NewGuid().ToString("N");
        var webRootPath = _webHostEnvironment.WebRootPath ?? _webHostEnvironment.ContentRootPath;
        var uploadsFolder = Path.Combine(webRootPath, "uploads", "indicator-images", id.ToString());

        // Ensure directory exists
        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{fileId}{fileExtension}";
        var filePath = Path.Combine(uploadsFolder, fileName);
        var relativePath = $"uploads/indicator-images/{id}/{fileName}";

        // Save file to disk
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        // Save to database
        return await _testingAppService.UploadIndicatorImageAsync(
            id,
            indicatorId,
            fileId,
            file.FileName,
            relativePath,
            file.Length);
    }

    /// <summary>
    /// Upload multiple indicator images - batch upload
    /// </summary>
    [HttpPost("{id}/indicators/{indicatorId}/images/batch")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<List<IndicatorImageDto>> UploadIndicatorImagesAsync(
        Guid id,
        Guid indicatorId,
        List<IFormFile> files)
    {
        if (files == null || !files.Any())
        {
            throw new ValidationException("files", "Vui lòng chọn ít nhất 1 file để upload");
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var results = new List<IndicatorImageDto>();
        var webRootPath = _webHostEnvironment.WebRootPath ?? _webHostEnvironment.ContentRootPath;
        var uploadsFolder = Path.Combine(webRootPath, "uploads", "indicator-images", id.ToString());

        // Ensure directory exists
        Directory.CreateDirectory(uploadsFolder);

        foreach (var file in files)
        {
            if (file == null || file.Length == 0)
            {
                continue;
            }

            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(fileExtension))
            {
                continue; // Skip invalid files
            }

            // Generate unique file ID and path
            var fileId = Guid.NewGuid().ToString("N");
            var fileName = $"{fileId}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);
            var relativePath = $"uploads/indicator-images/{id}/{fileName}";

            // Save file to disk
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Save to database
            var result = await _testingAppService.UploadIndicatorImageAsync(
                id,
                indicatorId,
                fileId,
                file.FileName,
                relativePath,
                file.Length);

            results.Add(result);
        }

        return results;
    }

    /// <summary>
    /// Delete indicator image
    /// </summary>
    [HttpDelete("indicators/images/{imageId}")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task DeleteIndicatorImageAsync(Guid imageId)
    {
        await _testingAppService.DeleteIndicatorImageAsync(imageId);
    }

    /// <summary>
    /// Get indicator images
    /// </summary>
    [HttpGet("indicators/{indicatorId}/images")]
    public virtual async Task<List<IndicatorImageDto>> GetIndicatorImagesAsync(Guid indicatorId)
    {
        return await _testingAppService.GetIndicatorImagesAsync(indicatorId);
    }

    #endregion

    #region Sample Received

    /// <summary>
    /// KTV nhận mẫu - đánh dấu mẫu đã nhận trước khi thực hiện thí nghiệm
    /// </summary>
    [HttpPost("{id}/samples/{sampleId}/receive")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task ReceiveSampleAsync(Guid id, Guid sampleId)
    {
        await _testingAppService.ReceiveSampleAsync(id, sampleId);
    }

    /// <summary>
    /// Kiểm tra mẫu đã được nhận chưa
    /// </summary>
    [HttpGet("{id}/samples/{sampleId}/is-received")]
    public virtual async Task<bool> IsSampleReceivedAsync(Guid id, Guid sampleId)
    {
        return await _testingAppService.IsSampleReceivedAsync(id, sampleId);
    }

    #endregion

    #region Cannot Test (KTV báo không TN được)

    /// <summary>
    /// KTV báo không thể thử nghiệm chỉ tiêu
    /// </summary>
    [HttpPost("{id}/indicators/{indicatorId}/cannot-test")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<TestingIndicatorDto> MarkCannotTestAsync(
        Guid id,
        Guid indicatorId,
        [FromBody] CannotTestDto input)
    {
        return await _testingAppService.MarkCannotTestAsync(id, indicatorId, input);
    }

    /// <summary>
    /// Upload hình ảnh cho rejection history - single file
    /// </summary>
    [HttpPost("rejection-histories/{rejectionHistoryId}/images")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<RejectionHistoryImageDto> UploadRejectionHistoryImageAsync(
        Guid rejectionHistoryId,
        IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new ValidationException("file", "Vui lòng chọn file để upload");
        }

        // Validate file type (only images)
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(fileExtension))
        {
            throw new ValidationException("file", "Chỉ chấp nhận file hình ảnh (jpg, jpeg, png, gif, bmp, webp)");
        }

        // Generate unique file ID and path
        var fileId = Guid.NewGuid().ToString("N");
        var webRootPath = _webHostEnvironment.WebRootPath ?? _webHostEnvironment.ContentRootPath;
        var uploadsFolder = Path.Combine(webRootPath, "uploads", "rejection-history-images");

        // Ensure directory exists
        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{fileId}{fileExtension}";
        var filePath = Path.Combine(uploadsFolder, fileName);
        var relativePath = $"uploads/rejection-history-images/{fileName}";

        // Save file to disk
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        // Save to database
        return await _testingAppService.UploadRejectionHistoryImageAsync(
            rejectionHistoryId,
            fileId,
            file.FileName,
            relativePath,
            file.Length);
    }

    /// <summary>
    /// Upload multiple rejection history images - batch upload
    /// </summary>
    [HttpPost("rejection-histories/{rejectionHistoryId}/images/batch")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task<List<RejectionHistoryImageDto>> UploadRejectionHistoryImagesAsync(
        Guid rejectionHistoryId,
        List<IFormFile> files)
    {
        if (files == null || !files.Any())
        {
            throw new ValidationException("files", "Vui lòng chọn ít nhất 1 file để upload");
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var results = new List<RejectionHistoryImageDto>();
        var webRootPath = _webHostEnvironment.WebRootPath ?? _webHostEnvironment.ContentRootPath;
        var uploadsFolder = Path.Combine(webRootPath, "uploads", "rejection-history-images");

        // Ensure directory exists
        Directory.CreateDirectory(uploadsFolder);

        foreach (var file in files)
        {
            if (file == null || file.Length == 0)
            {
                continue;
            }

            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(fileExtension))
            {
                continue; // Skip invalid files
            }

            // Generate unique file ID and path
            var fileId = Guid.NewGuid().ToString("N");
            var fileName = $"{fileId}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);
            var relativePath = $"uploads/rejection-history-images/{fileName}";

            // Save file to disk
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            try
            {
                // Save to database
                var result = await _testingAppService.UploadRejectionHistoryImageAsync(
                    rejectionHistoryId,
                    fileId,
                    file.FileName,
                    relativePath,
                    file.Length);

                results.Add(result);
            }
            catch (ValidationException)
            {
                // Max images reached
                break;
            }
        }

        return results;
    }

    /// <summary>
    /// Xóa hình ảnh rejection history
    /// </summary>
    [HttpDelete("rejection-histories/images/{imageId}")]
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public virtual async Task DeleteRejectionHistoryImageAsync(Guid imageId)
    {
        await _testingAppService.DeleteRejectionHistoryImageAsync(imageId);
    }

    #endregion
}
