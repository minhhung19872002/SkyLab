using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.Receipts;

/// <summary>
/// Lịch sử thanh toán - PaymentHistory
/// Lưu thông tin từng lần thanh toán cho phiếu thu
/// </summary>
public class PaymentHistory : FullAuditedEntity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>
    /// ID của phiếu thu liên quan
    /// </summary>
    public Guid ReceiptId { get; set; }

    /// <summary>
    /// Số thứ tự lần thanh toán (1, 2, 3...)
    /// </summary>
    public int PaymentNumber { get; set; }

    /// <summary>
    /// Số tiền thanh toán
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Số tiền còn lại cần thanh toán tại thời điểm thanh toán
    /// </summary>
    public decimal RemainingAmountBeforePayment { get; set; }

    /// <summary>
    /// Phương thức thanh toán (Tiền mặt / Chuyển khoản)
    /// </summary>
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>
    /// Ngày thanh toán
    /// </summary>
    public DateTime PaymentDate { get; set; }

    /// <summary>
    /// Ghi chú
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Số phiếu thu tự sinh khi thanh toán: YYMMDD{Số HĐ}XX (XX = lần thanh toán, từ 01).
    /// Lưu riêng, không ghi vào Receipt.ReceiptNumber (số kế toán nhập tay); hiển thị ở cột "Số phiếu thu (hệ thống)".
    /// Phiếu thanh toán trước khi có tính năng này để null.
    /// </summary>
    public string? ReceiptNumber { get; set; }

    /// <summary>
    /// Navigation property - Phiếu thu
    /// </summary>
    public virtual Receipt Receipt { get; set; } = null!;

    protected PaymentHistory()
    {
    }

    public PaymentHistory(
        Guid id,
        Guid receiptId,
        int paymentNumber,
        decimal amount,
        decimal remainingAmountBeforePayment,
        PaymentMethod paymentMethod,
        DateTime paymentDate,
        string? notes = null) : base(id)
    {
        ReceiptId = receiptId;
        PaymentNumber = paymentNumber;
        Amount = amount;
        RemainingAmountBeforePayment = remainingAmountBeforePayment;
        PaymentMethod = paymentMethod;
        PaymentDate = paymentDate;
        Notes = notes;
    }
}
