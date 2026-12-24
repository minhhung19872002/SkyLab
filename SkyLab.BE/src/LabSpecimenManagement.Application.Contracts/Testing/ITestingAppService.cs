using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.QualityManagement;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace LabSpecimenManagement.Testing;

/// <summary>
/// Interface for Testing Application Service
/// </summary>
public interface ITestingAppService : IApplicationService
{
    /// <summary>
    /// Get list of testing tasks with filters
    /// </summary>
    Task<PagedResultDto<TestingListDto>> GetListAsync(GetTestingListInput input);

    /// <summary>
    /// Get testing task detail by LaboratoryTask ID
    /// </summary>
    /// <param name="laboratoryTaskId">The LaboratoryTask ID</param>
    /// <param name="viewMode">Optional view mode - MyAssignments shows only current user's data, All shows full data</param>
    Task<TestingDetailDto> GetAsync(Guid laboratoryTaskId, TestingTabType? viewMode = null);

    /// <summary>
    /// Save results (draft) for indicators
    /// </summary>
    Task SaveResultsAsync(Guid laboratoryTaskId, SaveResultsInput input);

    /// <summary>
    /// KTV cập nhật phương pháp cho 1 chỉ tiêu (chặn chỉ tiêu đã duyệt/đã hủy)
    /// </summary>
    Task<TestingIndicatorDto> UpdateIndicatorMethodAsync(Guid indicatorId, Guid? methodId);

    /// <summary>
    /// KTV bulk cập nhật phương pháp cho nhiều chỉ tiêu.
    /// Skip (không throw) chỉ tiêu đã duyệt/đã hủy/không thuộc task/không có quyền chỉnh sửa.
    /// </summary>
    Task<List<TestingIndicatorDto>> BulkUpdateIndicatorMethodAsync(Guid laboratoryTaskId, BulkUpdateIndicatorMethodInput input);

    /// <summary>
    /// KTV cập nhật đơn vị tính cho 1 chỉ tiêu (chặn chỉ tiêu đã duyệt/đã hủy)
    /// </summary>
    Task<TestingIndicatorDto> UpdateIndicatorUnitAsync(Guid indicatorId, string? unit);

    /// <summary>
    /// Submit indicators for approval
    /// </summary>
    Task SubmitForApprovalAsync(Guid laboratoryTaskId, SubmitForApprovalInput input);

    /// <summary>
    /// Get rejection history for an indicator
    /// </summary>
    Task<List<RejectionHistoryDto>> GetRejectionHistoryAsync(Guid indicatorId);

    /// <summary>
    /// Check-in indicators (bắt đầu thử nghiệm - ấn "Thực hiện")
    /// </summary>
    Task CheckInIndicatorsAsync(Guid laboratoryTaskId, CheckInIndicatorsInput input);

    /// <summary>
    /// Submit results for approval (gửi kết quả cho QLKT)
    /// </summary>
    Task SubmitResultsAsync(Guid laboratoryTaskId, SubmitResultsInput input);

    /// <summary>
    /// Lưu KQ / ngày TN / ghi chú theo mẫu thử. Trả về các chỉ tiêu bị ảnh hưởng (đã tính lại KQ).
    /// </summary>
    Task<List<TestingIndicatorDto>> SaveTrialResultsAsync(Guid laboratoryTaskId, SaveSampleTrialResultsDto input);

    /// <summary>
    /// Gửi KQ các mẫu thử cho QLKT duyệt. Trả về các chỉ tiêu bị ảnh hưởng.
    /// </summary>
    Task<List<TestingIndicatorDto>> SubmitTrialResultsAsync(Guid laboratoryTaskId, SubmitSampleTrialsDto input);

    /// <summary>
    /// Delete sample testing image
    /// </summary>
    Task DeleteSampleTestingImageAsync(Guid imageId);

    /// <summary>
    /// Get sample testing images
    /// </summary>
    Task<List<SampleTestingImageDto>> GetSampleTestingImagesAsync(Guid laboratoryTaskId, Guid sampleId, SampleTestingImageType? imageType = null);

    // ── Tài liệu thử nghiệm (drawer): tài liệu dùng chung + hình chung / theo mẫu + lịch sử ──

    Task<TestingFilesDto> GetTestingFilesAsync(Guid laboratoryTaskId);

    Task<List<TestingDocumentDto>> UploadTestingDocumentsAsync(Guid laboratoryTaskId, List<TestingFileContentInput> files);

    Task DeleteTestingDocumentAsync(Guid documentId);

    Task<(Stream? Stream, string FileName, string ContentType)> GetTestingDocumentAsync(Guid documentId);

    /// <param name="sampleId">null = Hình ảnh chung.</param>
    Task<List<TestingFileImageDto>> UploadTestingImagesAsync(Guid laboratoryTaskId, Guid? sampleId, SampleTestingImageType imageType, List<TestingFileContentInput> files);

    Task DeleteTestingImagesAsync(Guid laboratoryTaskId, DeleteTestingImagesInput input);

    Task<List<TestingFileLogDto>> GetTestingFileHistoryAsync(Guid laboratoryTaskId, TestingFileHistoryScope scope);

    /// <summary>
    /// Upload indicator image
    /// </summary>
    Task<IndicatorImageDto> UploadIndicatorImageAsync(Guid laboratoryTaskId, Guid indicatorId, string fileId, string fileName, string filePath, long fileSize);

    /// <summary>
    /// Delete indicator image
    /// </summary>
    Task DeleteIndicatorImageAsync(Guid imageId);

    /// <summary>
    /// Get indicator images
    /// </summary>
    Task<List<IndicatorImageDto>> GetIndicatorImagesAsync(Guid indicatorId);

    /// <summary>
    /// KTV nhận mẫu - đánh dấu mẫu đã nhận trước khi thực hiện thí nghiệm
    /// </summary>
    Task ReceiveSampleAsync(Guid laboratoryTaskId, Guid sampleId);

    /// <summary>
    /// Kiểm tra mẫu đã được nhận chưa
    /// </summary>
    Task<bool> IsSampleReceivedAsync(Guid laboratoryTaskId, Guid sampleId);

    /// <summary>
    /// KTV báo không thể thử nghiệm chỉ tiêu
    /// </summary>
    /// <param name="laboratoryTaskId">Laboratory Task ID</param>
    /// <param name="indicatorId">Indicator ID</param>
    /// <param name="input">Thông tin báo không TN được</param>
    /// <returns>Indicator sau khi cập nhật</returns>
    Task<TestingIndicatorDto> MarkCannotTestAsync(Guid laboratoryTaskId, Guid indicatorId, CannotTestDto input);

    /// <summary>
    /// Upload hình ảnh cho rejection history
    /// </summary>
    /// <param name="rejectionHistoryId">Rejection History ID</param>
    /// <param name="fileId">File ID từ file storage</param>
    /// <param name="fileName">Tên file</param>
    /// <param name="filePath">Đường dẫn file</param>
    /// <param name="fileSize">Kích thước file</param>
    /// <returns>Image DTO đã upload</returns>
    Task<RejectionHistoryImageDto> UploadRejectionHistoryImageAsync(Guid rejectionHistoryId, string fileId, string fileName, string filePath, long fileSize);

    /// <summary>
    /// Xóa hình ảnh rejection history
    /// </summary>
    Task DeleteRejectionHistoryImageAsync(Guid imageId);

    /// <summary>
    /// Lấy danh sách Sổ nhận mẫu giao việc - query từ LaboratoryTaskIndicator
    /// (Không yêu cầu QualityManagementTask đã tạo)
    /// </summary>
    Task<PagedResultDto<SampleAssignmentLogDto>> GetSampleAssignmentLogAsync(GetSampleAssignmentLogInput input);

    /// <summary>
    /// Lấy danh sách kết quả distinct cho dropdown filter
    /// </summary>
    Task<ListResultDto<string>> GetDistinctResultsAsync(GetSampleAssignmentLogInput input);

    /// <summary>
    /// Lấy thống kê Sổ nhận mẫu giao việc theo QLKTDisplayStatus
    /// </summary>
    Task<SampleAssignmentLogStatisticsDto> GetSampleAssignmentLogStatisticsAsync();

    /// <summary>
    /// Lấy thống kê số lượng công việc xét nghiệm theo trạng thái
    /// </summary>
    Task<TestingStatusStatisticsDto> GetStatusStatisticsAsync(TestingTabType tab);
}
