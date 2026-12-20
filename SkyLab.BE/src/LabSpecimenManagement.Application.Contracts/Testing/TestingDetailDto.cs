using System;
using System.Collections.Generic;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Testing;

/// <summary>
/// DTO for Testing detail view
/// </summary>
public class TestingDetailDto : EntityDto<Guid>
{
    /// <summary>
    /// LaboratoryTask ID
    /// </summary>
    public Guid LaboratoryTaskId { get; set; }

    /// <summary>
    /// Số hợp đồng - Contract Number
    /// </summary>
    public string? ContractNumber { get; set; }

    /// <summary>
    /// Trạng thái công việc xét nghiệm
    /// </summary>
    public TestingStatus TestingStatus { get; set; }

    /// <summary>
    /// Danh sách tên Thử nghiệm viên (comma separated)
    /// </summary>
    public string? TechnicianNames { get; set; }

    /// <summary>
    /// Tên phòng
    /// </summary>
    public string? LaboratoryName { get; set; }

    /// <summary>
    /// Laboratory ID
    /// </summary>
    public Guid LaboratoryId { get; set; }

    /// <summary>
    /// Ngày yêu cầu hoàn thành
    /// </summary>
    public DateTime? RequestCompletionDate { get; set; }

    /// <summary>
    /// Ngày nhận mẫu = Ngày tạo phiếu thử nghiệm (TestRequest.CreationTime)
    /// </summary>
    public DateTime? SampleReceivedDate { get; set; }

    /// <summary>
    /// Ngày gửi KP - Ngày BPGN xác nhận gửi mẫu
    /// </summary>
    public DateTime? SampleSentDate { get; set; }

    /// <summary>
    /// Ngày gửi QLKT (từ TestRequest.UnderReviewDate)
    /// </summary>
    public DateTime? UnderReviewDate { get; set; }

    /// <summary>
    /// Tên khách hàng
    /// </summary>
    public string? CustomerName { get; set; }

    /// <summary>
    /// ID các Quản lý kỹ thuật (quyền ngang nhau)
    /// </summary>
    public List<Guid> TechnicalManagerIds { get; set; } = new();

    /// <summary>
    /// Tên các Quản lý kỹ thuật, nối bằng ", "
    /// </summary>
    public string? TechnicalManagerName { get; set; }

    /// <summary>
    /// Số chỉ tiêu đã hoàn thành (Approved)
    /// </summary>
    public int CompletedIndicatorCount { get; set; }

    /// <summary>
    /// Tổng số chỉ tiêu
    /// </summary>
    public int TotalIndicatorCount { get; set; }

    /// <summary>
    /// Danh sách mẫu và chỉ tiêu (grouped by sample)
    /// </summary>
    public List<TestingSampleDto> Samples { get; set; } = new();

    /// <summary>
    /// Có phải công việc của user hiện tại hay không
    /// True nếu user hiện tại là 1 trong các KTV được gán vào task này
    /// </summary>
    public bool IsMy { get; set; }

    /// <summary>
    /// TNV được giao nhưng không có ủy quyền năng lực thử nghiệm cho chỉ tiêu nào của mình → cả màn chỉ xem
    /// (QLKT / người hỗ trợ luôn false)
    /// </summary>
    public bool LacksCompetency { get; set; }

    /// <summary>
    /// Trạng thái phiếu yêu cầu - Test Request Status
    /// </summary>
    public TestRequestStatus? TestRequestStatus { get; set; }
}

/// <summary>
/// DTO for sample in Testing detail
/// </summary>
public class TestingSampleDto
{
    /// <summary>
    /// Sample ID (TestRequestSample ID)
    /// </summary>
    public Guid SampleId { get; set; }

    /// <summary>
    /// Mã mẫu - Sample Code
    /// </summary>
    public string? SampleCode { get; set; }

    /// <summary>
    /// Tên mẫu - Sample Name
    /// </summary>
    public string? SampleName { get; set; }

    /// <summary>
    /// Lượng mẫu gửi - Sample Quantity
    /// </summary>
    public string? SampleQuantity { get; set; }

    /// <summary>
    /// Tình trạng mẫu - Status Text
    /// </summary>
    public string? StatusText { get; set; }

    /// <summary>Số mẫu lấy (null = 1) = số mẫu thử của mỗi chỉ tiêu</summary>
    public int? TakenSampleCount { get; set; }

    /// <summary>
    /// Hình ảnh mẫu từ TestRequest (readonly)
    /// </summary>
    public List<SampleAttachmentDto> SampleImages { get; set; } = new();

    /// <summary>
    /// Hình trước thử nghiệm (max 5)
    /// </summary>
    public List<SampleTestingImageDto> BeforeTestingImages { get; set; } = new();

    /// <summary>
    /// Hình sau thử nghiệm (max 5)
    /// </summary>
    public List<SampleTestingImageDto> AfterTestingImages { get; set; } = new();

    /// <summary>
    /// Danh sách chỉ tiêu của mẫu
    /// </summary>
    public List<TestingIndicatorDto> Indicators { get; set; } = new();

    /// <summary>
    /// KTV đã nhận mẫu chưa
    /// </summary>
    public bool IsReceived { get; set; }

    /// <summary>
    /// Được tải / xoá hình trước – sau thử nghiệm của mẫu: QLKT / người hỗ trợ, hoặc TNV có ≥1 chỉ tiêu
    /// của mẫu được giao + có ủy quyền năng lực
    /// </summary>
    public bool CanUploadImages { get; set; }

    /// <summary>
    /// Ngày nhận mẫu
    /// </summary>
    public DateTime? ReceivedDate { get; set; }

    /// <summary>
    /// Tên KTV nhận mẫu
    /// </summary>
    public string? ReceivedByUserName { get; set; }
}

/// <summary>
/// DTO for sample attachment (from TestRequest)
/// </summary>
public class SampleAttachmentDto
{
    public Guid Id { get; set; }
    public string FileId { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public string FilePath { get; set; } = null!;
    public long FileSize { get; set; }
}

/// <summary>
/// DTO for sample testing image (before/after testing)
/// </summary>
public class SampleTestingImageDto
{
    public Guid Id { get; set; }
    public Guid SampleId { get; set; }
    public string FileId { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public string FilePath { get; set; } = null!;
    public long FileSize { get; set; }
    public SampleTestingImageType ImageType { get; set; }

    /// <summary>Số thứ tự mẫu thử trong mẫu (1..Số mẫu lấy)</summary>
    public int TrialNo { get; set; } = 1;
    public DateTime CreationTime { get; set; }
    public Guid? CreatorId { get; set; }
}

/// <summary>
/// DTO for indicator in Testing detail
/// </summary>
public class TestingIndicatorDto
{
    /// <summary>
    /// LaboratoryTaskIndicator ID
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// TestRequestSampleIndicator ID
    /// </summary>
    public Guid TestRequestSampleIndicatorId { get; set; }

    /// <summary>
    /// Indicator ID
    /// </summary>
    public Guid IndicatorId { get; set; }

    /// <summary>
    /// Specimen Type ID - Nền mẫu (để filter kết quả recommend theo indicator+specimenType)
    /// </summary>
    public Guid? SpecimenTypeId { get; set; }

    /// <summary>
    /// Tên chỉ tiêu - Indicator Name
    /// </summary>
    public string? IndicatorName { get; set; }

    /// <summary>
    /// Tên chỉ tiêu có định dạng (HTML) - Indicator Formatted Name
    /// </summary>
    public string? IndicatorFormattedName { get; set; }

    /// <summary>
    /// ID phương pháp - Method ID
    /// </summary>
    public Guid? MethodId { get; set; }

    /// <summary>
    /// Tên phương pháp - Method Name
    /// </summary>
    public string? MethodName { get; set; }

    /// <summary>
    /// Tên phương pháp có định dạng (HTML) - Method Formatted Name
    /// </summary>
    public string? MethodFormattedName { get; set; }

    /// <summary>
    /// Đơn vị tính - Unit
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>
    /// Kết quả - Result
    /// </summary>
    public string? Result { get; set; }

    /// <summary>
    /// Ghi chú - Note
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Ngày nhập kết quả - Entry Date
    /// </summary>
    public DateTime? EntryDate { get; set; }

    /// <summary>
    /// Ngày giao việc - Assigned Date
    /// </summary>
    public DateTime? AssignedDate { get; set; }

    /// <summary>
    /// Ngày bắt đầu thử nghiệm (khi ấn "Thực hiện") - Start Date/Test Date
    /// [Deprecated] Sử dụng TestDate thay thế
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Ngày thử nghiệm (do KTV chọn) - Test Date
    /// </summary>
    public DateTime? TestDate { get; set; }

    /// <summary>
    /// Ngày gửi kết quả cho QLKT - Submit Date
    /// </summary>
    public DateTime? SubmitDate { get; set; }

    /// <summary>
    /// Ngày hoàn thành (ngày QL duyệt) - Approval Date
    /// </summary>
    public DateTime? CompletionDate { get; set; }

    /// <summary>
    /// Trạng thái duyệt - Approval Status
    /// </summary>
    public IndicatorApprovalStatus ApprovalStatus { get; set; }

    /// <summary>
    /// Trạng thái thử nghiệm của chỉ tiêu (tính từ ApprovalStatus)
    /// </summary>
    public IndicatorTestingStatus TestingStatus { get; set; }

    /// <summary>
    /// Lý do từ chối mới nhất - Latest Rejection Reason
    /// </summary>
    public string? LatestRejectionReason { get; set; }

    /// <summary>
    /// Số lượng lịch sử từ chối
    /// </summary>
    public int RejectionHistoryCount { get; set; }

    /// <summary>
    /// ID Thử nghiệm viên
    /// </summary>
    public Guid? TechnicianId { get; set; }

    /// <summary>
    /// Tên Thử nghiệm viên
    /// </summary>
    public string? TechnicianName { get; set; }

    /// <summary>
    /// Có thể chỉnh sửa hay không (dựa vào ApprovalStatus và quyền)
    /// </summary>
    public bool CanEdit { get; set; }

    /// <summary>
    /// Có thể check-in (Thực hiện) hay không
    /// </summary>
    public bool CanCheckIn { get; set; }

    /// <summary>
    /// Có thể gửi kết quả hay không
    /// </summary>
    public bool CanSubmit { get; set; }

    /// <summary>
    /// TNV được giao chỉ tiêu nhưng không có ủy quyền năng lực còn hiệu lực (Nền mẫu – Chỉ tiêu – PP) → chỉ xem
    /// </summary>
    public bool LacksCompetency { get; set; }

    /// <summary>
    /// Danh sách hình ảnh của chỉ tiêu (max 5)
    /// </summary>
    public List<IndicatorImageDto> Images { get; set; } = new();

    /// <summary>Các mẫu thử của chỉ tiêu (đủ mọi mẫu thử; TNV chỉ sửa / gửi mẫu thử có CanEdit)</summary>
    public List<LabSpecimenManagement.LaboratoryTasks.SampleTrialDto> Trials { get; set; } = new();

    /// <summary>Mẫu thử QLKT chọn làm KQ (null = MAX)</summary>
    public Guid? SelectedResultTrialId { get; set; }

    /// <summary>Mẫu thử có KQ MAX (null khi chưa đủ KQ)</summary>
    public Guid? MaxResultTrialId { get; set; }

    /// <summary>
    /// ID tiêu chuẩn so sánh - Standard ID (set by QLKT)
    /// </summary>
    public Guid? StandardId { get; set; }

    /// <summary>
    /// Tên tiêu chuẩn - Standard Name
    /// </summary>
    public string? StandardName { get; set; }

    /// <summary>
    /// Mô tả quy chuẩn - Limit Description
    /// </summary>
    public string? LimitDescription { get; set; }

    /// <summary>
    /// Ký hiệu so sánh (<=, >=, <, >, =) - Comparison Operator
    /// </summary>
    public string? ComparisonOperator { get; set; }

    /// <summary>
    /// Giới hạn cho phép (giá trị cụ thể) - Allowed Limit
    /// </summary>
    public string? AllowedLimit { get; set; }

    /// <summary>
    /// Ký hiệu cận dưới (>, >=) - cho khoảng - Lower Operator
    /// </summary>
    public string? LowerOperator { get; set; }

    /// <summary>
    /// Giá trị cận dưới - cho khoảng - Lower Limit
    /// </summary>
    public string? LowerLimit { get; set; }

    /// <summary>
    /// Ký hiệu cận trên (<, <=) - cho khoảng - Upper Operator
    /// </summary>
    public string? UpperOperator { get; set; }

    /// <summary>
    /// Giá trị cận trên - cho khoảng - Upper Limit
    /// </summary>
    public string? UpperLimit { get; set; }

    /// <summary>
    /// ID chỉ tiêu cha (null nếu là chỉ tiêu gốc) - Parent Indicator ID
    /// </summary>
    public Guid? ParentIndicatorId { get; set; }
}
