using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.SamplingTickets.Dtos;

/// <summary>Dòng danh sách phiếu lấy mẫu.</summary>
public class SamplingTicketListItemDto : EntityDto<Guid>
{
    public string TicketNumber { get; set; } = string.Empty;
    public Guid TestRequestId { get; set; }

    /// <summary>Số phiếu thử nghiệm hiển thị (ContractNumber, rỗng thì RequestNumber).</summary>
    public string TestRequestCode { get; set; } = string.Empty;
    public string RequestNumber { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }

    public DateTime AppointmentDate { get; set; }
    public SamplingTicketStatus Status { get; set; }

    /// <summary>Trạng thái hiển thị (có Trễ hẹn).</summary>
    public SamplingTicketDisplayStatus DisplayStatus { get; set; }

    /// <summary>Số ngày quá hẹn (0 nếu không trễ).</summary>
    public int OverdueDays { get; set; }

    public string? SamplerName { get; set; }
    public int TotalSamples { get; set; }
    public int TakenSamples { get; set; }
    public int ImageCount { get; set; }

    public DateTime? ApprovedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Thời điểm lấy mẫu sớm nhất (hiển thị cột "Ngày lấy mẫu").</summary>
    public DateTime? FirstTakenAt { get; set; }

    public string? RejectionReason { get; set; }
    public DateTime CreationTime { get; set; }
}

/// <summary>Chi tiết phiếu lấy mẫu (kèm mẫu, ảnh, lịch sử).</summary>
public class SamplingTicketDto : SamplingTicketListItemDto
{
    public string? ApprovedByName { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? RejectedByName { get; set; }
    public string? CreatorName { get; set; }

    public List<SamplingTicketItemDto> Items { get; set; } = new();
    public List<SamplingTicketLogDto> Logs { get; set; } = new();
}

public class SamplingTicketItemDto : EntityDto<Guid>
{
    public Guid TestRequestSampleId { get; set; }
    public int SortOrder { get; set; }
    public string SampleCode { get; set; } = string.Empty;
    public string SampleName { get; set; } = string.Empty;
    public Guid? SpecimenTypeId { get; set; }
    public string? SpecimenTypeName { get; set; }
    public string? Quantity { get; set; }
    public string? Condition { get; set; }

    // Thông tin thêm: đọc thẳng từ mẫu của phiếu thử nghiệm (1 nguồn dữ liệu, 2 bên luôn khớp)
    public int? TakenSampleCount { get; set; }
    public string? OrchardCode { get; set; }
    public string? PackingHouseCode { get; set; }
    public string? TruckPlateNumber { get; set; }
    public string? TrailerNumber { get; set; }
    public string? ContainerNumber { get; set; }

    public bool IsTaken { get; set; }
    public DateTime? TakenAt { get; set; }
    public string? TakenByName { get; set; }
    public List<SamplingTicketImageDto> Images { get; set; } = new();
}

public class SamplingTicketImageDto : EntityDto<Guid>
{
    public string FileId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Url { get; set; } = string.Empty;
}

public class SamplingTicketLogDto : EntityDto<Guid>
{
    public SamplingTicketLogAction Action { get; set; }
    public SamplingTicketStatus? OldStatus { get; set; }
    public SamplingTicketStatus? NewStatus { get; set; }
    public string? Note { get; set; }
    public DateTime ChangedAt { get; set; }
    public string ChangedByName { get; set; } = string.Empty;
}

public class GetSamplingTicketListInput : PagedAndSortedResultRequestDto
{
    /// <summary>Tìm theo số phiếu lấy mẫu, số phiếu thử nghiệm, tên khách hàng.</summary>
    public string? Search { get; set; }

    public SamplingTicketDisplayStatus? Status { get; set; }

    /// <summary>Lọc theo ngày hẹn lấy mẫu (từ ngày).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Lọc theo ngày hẹn lấy mẫu (đến ngày, tính cả ngày).</summary>
    public DateTime? ToDate { get; set; }
}

public class GetSamplingTicketCalendarInput
{
    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public string? Search { get; set; }
    public SamplingTicketDisplayStatus? Status { get; set; }
}

public class SamplingTicketStatsDto
{
    public int Total { get; set; }
    public int PendingApproval { get; set; }
    public int Rejected { get; set; }
    public int NotSampled { get; set; }
    public int Overdue { get; set; }
    public int Sampled { get; set; }
}

public class CreateUpdateSamplingTicketDto
{
    [Required]
    public Guid TestRequestId { get; set; }

    [Required]
    [StringLength(SamplingTicketConsts.MaxTicketNumberLength)]
    public string TicketNumber { get; set; } = string.Empty;

    [Required]
    public DateTime AppointmentDate { get; set; }
}

public class RejectSamplingTicketDto
{
    [Required]
    [StringLength(SamplingTicketConsts.MaxReasonLength)]
    public string Reason { get; set; } = string.Empty;
}

public class SamplingImageInput
{
    [Required]
    [StringLength(100)]
    public string FileId { get; set; } = string.Empty;

    [StringLength(255)]
    public string FileName { get; set; } = string.Empty;

    public long FileSize { get; set; }
}

public class ConfirmSamplingItemInput : ISampleExtraInfo
{
    [Required]
    public Guid ItemId { get; set; }

    [Required]
    public Guid? SpecimenTypeId { get; set; }

    [Required]
    [StringLength(SamplingTicketConsts.MaxQuantityLength)]
    public string Quantity { get; set; } = string.Empty;

    [Required]
    [StringLength(SamplingTicketConsts.MaxConditionLength)]
    public string Condition { get; set; } = string.Empty;

    /// <summary>Số mẫu lấy (bắt buộc, ≥ 1). Ghi ngược vào mẫu của phiếu thử nghiệm.</summary>
    [Range(1, int.MaxValue)]
    public int? TakenSampleCount { get; set; }

    // Các mã: ghi đè vào mẫu của phiếu thử nghiệm, để trống = xoá
    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? OrchardCode { get; set; }

    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? PackingHouseCode { get; set; }

    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? TruckPlateNumber { get; set; }

    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? TrailerNumber { get; set; }

    [StringLength(TestRequestSampleConsts.ExtraCodeMaxLength)]
    public string? ContainerNumber { get; set; }

    public List<SamplingImageInput> Images { get; set; } = new();
}

/// <summary>Xác nhận đã lấy 1 hoặc nhiều mẫu (nhập từng mẫu / nhập nhiều mẫu cùng lúc).</summary>
public class ConfirmSamplingItemsDto
{
    /// <summary>Thời gian lấy mẫu (áp dụng cho tất cả mẫu). Bỏ trống = thời điểm hiện tại.</summary>
    public DateTime? TakenAt { get; set; }

    [Required]
    [MinLength(1)]
    public List<ConfirmSamplingItemInput> Items { get; set; } = new();
}

/// <summary>Phiếu thử nghiệm được phép tạo phiếu lấy mẫu (hình thức "Lấy mẫu tại nhà").</summary>
public class SamplingTestRequestLookupDto : EntityDto<Guid>
{
    public string TestRequestCode { get; set; } = string.Empty;
    public string RequestNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int SampleCount { get; set; }
}

public class GetSamplingTestRequestLookupInput
{
    public string? Search { get; set; }

    /// <summary>Phiếu thử nghiệm đang gắn với phiếu lấy mẫu đang sửa (vẫn cho hiện trong danh sách).</summary>
    public Guid? IncludeTestRequestId { get; set; }

    public int MaxResultCount { get; set; } = 30;
}

/// <summary>Thông tin tự điền khi chọn phiếu thử nghiệm.</summary>
public class SamplingTestRequestPreviewDto : EntityDto<Guid>
{
    public string TestRequestCode { get; set; } = string.Empty;
    public string RequestNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public List<SamplingTestRequestSampleDto> Samples { get; set; } = new();
}

public class SamplingTestRequestSampleDto : EntityDto<Guid>
{
    public int SortOrder { get; set; }
    public string SampleCode { get; set; } = string.Empty;
    public string SampleName { get; set; } = string.Empty;
    public Guid? SpecimenTypeId { get; set; }
    public string? SpecimenTypeName { get; set; }
    public string? Quantity { get; set; }
    public string? Condition { get; set; }
}
