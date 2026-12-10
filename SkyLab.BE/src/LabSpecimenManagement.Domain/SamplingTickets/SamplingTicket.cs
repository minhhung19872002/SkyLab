using System;
using System.Collections.Generic;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.SamplingTickets;

/// <summary>
/// Phiếu lấy mẫu hiện trường — gắn 1-1 với 1 phiếu thử nghiệm có hình thức "Lấy mẫu tại nhà".
/// Thông tin khách hàng đọc trực tiếp từ phiếu thử nghiệm (không snapshot).
/// </summary>
public class SamplingTicket : FullAuditedAggregateRoot<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (suy ra từ phiếu thử nghiệm khi tạo).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>Số phiếu lấy mẫu (nhập tự do, duy nhất trong chi nhánh).</summary>
    public string TicketNumber { get; set; } = string.Empty;

    public Guid TestRequestId { get; set; }
    public virtual TestRequest TestRequest { get; set; } = null!;

    /// <summary>Ngày hẹn lấy mẫu (chỉ phần ngày).</summary>
    public DateTime AppointmentDate { get; set; }

    public SamplingTicketStatus Status { get; set; } = SamplingTicketStatus.PendingApproval;

    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedById { get; set; }
    public string? ApprovedByName { get; set; }

    public DateTime? RejectedAt { get; set; }
    public Guid? RejectedById { get; set; }
    public string? RejectedByName { get; set; }
    public string? RejectionReason { get; set; }

    /// <summary>Người lấy mẫu = người xác nhận lấy mẫu đầu tiên / gần nhất.</summary>
    public Guid? SamplerId { get; set; }
    public string? SamplerName { get; set; }

    /// <summary>Thời điểm lấy xong toàn bộ mẫu.</summary>
    public DateTime? CompletedAt { get; set; }

    public virtual ICollection<SamplingTicketItem> Items { get; set; } = new List<SamplingTicketItem>();

    protected SamplingTicket() { }

    public SamplingTicket(Guid id, string ticketNumber, Guid testRequestId, DateTime appointmentDate) : base(id)
    {
        TicketNumber = ticketNumber;
        TestRequestId = testRequestId;
        AppointmentDate = appointmentDate.Date;
        Status = SamplingTicketStatus.PendingApproval;
    }
}
