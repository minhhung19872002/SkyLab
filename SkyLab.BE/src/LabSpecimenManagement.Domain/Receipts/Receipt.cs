using LabSpecimenManagement.Branches;
using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.Receipts;

/// <summary>
/// Phiếu thu - Receipt
/// Quản lý thanh toán cho phiếu yêu cầu thử nghiệm
/// </summary>
public class Receipt : FullAuditedAggregateRoot<Guid>, IHasBranchSnapshot
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>Snapshot mã chi nhánh tại thời điểm tạo.</summary>
    public string? BranchCode { get; set; }

    /// <summary>Snapshot tên chi nhánh tại thời điểm tạo.</summary>
    public string? BranchName { get; set; }

    /// <summary>
    /// ID của phiếu yêu cầu thử nghiệm liên quan
    /// </summary>
    public Guid TestRequestId { get; set; }

    /// <summary>
    /// Số phiếu thu (kế toán nhập thủ công)
    /// </summary>
    public string? ReceiptNumber { get; set; }

    /// <summary>
    /// Trạng thái phiếu thu
    /// </summary>
    public ReceiptStatus Status { get; set; }

    /// <summary>
    /// Ghi chú
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Ngày thanh toán
    /// </summary>
    public DateTime? PaidDate { get; set; }

    /// <summary>
    /// Navigation property - Phiếu yêu cầu thử nghiệm
    /// </summary>
    public virtual TestRequests.TestRequest TestRequest { get; set; } = null!;

    /// <summary>
    /// Navigation property - Lịch sử thanh toán
    /// </summary>
    public virtual ICollection<PaymentHistory> PaymentHistories { get; set; } = new List<PaymentHistory>();

    protected Receipt()
    {
    }

    public Receipt(Guid id, Guid testRequestId, ReceiptStatus status = ReceiptStatus.PendingPayment) : base(id)
    {
        TestRequestId = testRequestId;
        Status = status;
    }

    /// <summary>
    /// Cập nhật số phiếu thu
    /// </summary>
    public void SetReceiptNumber(string? receiptNumber)
    {
        ReceiptNumber = receiptNumber;
    }

    /// <summary>
    /// Đánh dấu đã thanh toán
    /// </summary>
    public void MarkAsPaid(string? notes = null)
    {
        Status = ReceiptStatus.Paid;
        PaidDate = DateTime.Now;
        if (notes != null)
        {
            Notes = notes;
        }
    }

    /// <summary>
    /// Đánh dấu chưa thanh toán
    /// </summary>
    public void MarkAsUnpaid(string? notes = null)
    {
        Status = ReceiptStatus.Unpaid;
        if (notes != null)
        {
            Notes = notes;
        }
    }

    /// <summary>
    /// Hủy phiếu thu
    /// </summary>
    public void Cancel(string? notes = null)
    {
        Status = ReceiptStatus.Cancelled;
        if (notes != null)
        {
            Notes = notes;
        }
    }

    /// <summary>
    /// Đánh dấu đã thanh toán 1 phần
    /// </summary>
    public void MarkAsPartiallyPaid(string? notes = null)
    {
        Status = ReceiptStatus.PartiallyPaid;
        if (notes != null)
        {
            Notes = notes;
        }
    }
}
