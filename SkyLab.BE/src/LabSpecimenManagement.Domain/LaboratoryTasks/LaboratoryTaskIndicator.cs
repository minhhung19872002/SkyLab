using LabSpecimenManagement.Branches;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Domain.Entities;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Bảng trung gian liên kết LaboratoryTask với TestRequestSampleIndicator
/// Bao gồm thông tin gán phương pháp, Thử nghiệm viên, kết quả và duyệt
/// </summary>
public class LaboratoryTaskIndicator : Entity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>
    /// LaboratoryTask ID (Foreign Key)
    /// </summary>
    public Guid LaboratoryTaskId { get; set; }

    /// <summary>
    /// TestRequestSampleIndicator ID (Foreign Key)
    /// </summary>
    public Guid TestRequestSampleIndicatorId { get; set; }

    /// <summary>
    /// Phương pháp thử nghiệm - Method ID
    /// </summary>
    public Guid? MethodId { get; set; }

    /// <summary>
    /// Tên phương pháp phụ (áp dụng cho chỉ tiêu có phương pháp gốc là "-")
    /// </summary>
    [MaxLength(500)]
    public string? SubContractMethodName { get; set; }

    /// <summary>
    /// Số hợp đồng phụ
    /// </summary>
    [MaxLength(200)]
    public string? SubContractNumber { get; set; }

    /// <summary>
    /// Chi phí phương pháp phụ
    /// </summary>
    public decimal? SubContractCost { get; set; }

    /// <summary>
    /// Thử nghiệm viên thực hiện - Technician ID
    /// </summary>
    public Guid? TechnicianId { get; set; }

    /// <summary>
    /// Ngày giao việc cho Thử nghiệm viên - Assigned Date
    /// </summary>
    public DateTime? AssignedDate { get; set; }

    /// <summary>
    /// QLKT giao việc gần nhất (lần đầu giao hoặc lần đổi KTV gần nhất).
    /// Null với dữ liệu cũ (trước khi có trường này) → màn hình hiện danh sách QLKT của phiếu giao Lab.
    /// </summary>
    public Guid? AssignedById { get; set; }

    /// <summary>
    /// Ngày thử nghiệm - Test Date (ngày KTV bắt đầu thử nghiệm/check-in)
    /// </summary>
    public DateTime? TestDate { get; set; }

    /// <summary>
    /// Kết quả thí nghiệm - Result
    /// </summary>
    public string? Result { get; set; }

    /// <summary>
    /// Đơn vị tính - Unit
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>
    /// Ngày nhập kết quả - Entry Date
    /// </summary>
    public DateTime? EntryDate { get; set; }

    /// <summary>
    /// Ngày gửi kết quả cho QLKT - Submit Date
    /// </summary>
    public DateTime? SubmitDate { get; set; }

    /// <summary>
    /// Người nhập kết quả - Entered By User ID
    /// </summary>
    public Guid? EnteredById { get; set; }

    /// <summary>
    /// Trạng thái duyệt - Approval Status
    /// </summary>
    public IndicatorApprovalStatus ApprovalStatus { get; set; }

    /// <summary>
    /// Ngày duyệt - Approval Date
    /// </summary>
    public DateTime? ApprovalDate { get; set; }

    /// <summary>
    /// Người duyệt - Approved By User ID
    /// </summary>
    public Guid? ApprovedById { get; set; }

    /// <summary>
    /// Lý do từ chối (kết quả không đạt) - Rejection Reason
    /// </summary>
    public string? RejectionReason { get; set; }

    /// <summary>
    /// Lý do từ chối thử nghiệm (QLKT từ chối trong giai đoạn đánh giá) - Testing Rejection Reason
    /// </summary>
    [MaxLength(1000)]
    public string? TestingRejectionReason { get; set; }

    /// <summary>
    /// Ngày QLKT từ chối thử nghiệm
    /// </summary>
    public DateTime? TestingRejectionDate { get; set; }

    /// <summary>
    /// Người từ chối thử nghiệm - QLKT User ID
    /// </summary>
    public Guid? TestingRejectedById { get; set; }

    /// <summary>
    /// Tên người từ chối thử nghiệm
    /// </summary>
    [MaxLength(256)]
    public string? TestingRejectedByName { get; set; }

    /// <summary>
    /// Ngày KH xác nhận (đổi PP hoặc từ chối TN)
    /// </summary>
    public DateTime? CustomerConfirmationDate { get; set; }

    /// <summary>
    /// Người xác nhận KH - BPGN User ID
    /// </summary>
    public Guid? CustomerConfirmedById { get; set; }

    /// <summary>
    /// Tên người xác nhận KH
    /// </summary>
    [MaxLength(256)]
    public string? CustomerConfirmedByName { get; set; }

    /// <summary>
    /// Nội dung yêu cầu bổ sung (QLKT yêu cầu KH cung cấp)
    /// </summary>
    [MaxLength(2000)]
    public string? SupplementaryRequestReason { get; set; }

    /// <summary>
    /// Ngày QLKT yêu cầu bổ sung
    /// </summary>
    public DateTime? SupplementaryRequestDate { get; set; }

    /// <summary>
    /// Người yêu cầu bổ sung - QLKT User ID
    /// </summary>
    public Guid? SupplementaryRequestedById { get; set; }

    /// <summary>
    /// Tên người yêu cầu bổ sung
    /// </summary>
    [MaxLength(256)]
    public string? SupplementaryRequestedByName { get; set; }

    /// <summary>
    /// Đã gửi cho QLCL chưa - Is Sent To Quality
    /// </summary>
    public bool IsSentToQuality { get; set; }

    /// <summary>
    /// Chỉ tiêu bị QLCL từ chối (phân biệt với QLKT từ chối)
    /// </summary>
    public bool IsRejectedByQuality { get; set; }

    /// <summary>
    /// Chỉ tiêu này đang chờ mẫu chung từ lab khác (Vi Sinh)
    /// Chỉ áp dụng cho các chỉ tiêu thuộc mẫu chung (IsSharedSample = true)
    /// Khi Lab Vi Sinh hoàn thành, flag này sẽ được set = false
    /// </summary>
    public bool IsWaitingForSharedSample { get; set; }

    /// <summary>
    /// Tiêu chuẩn so sánh - Standard ID (để so sánh kết quả với giới hạn cho phép)
    /// </summary>
    public Guid? StandardId { get; set; }

    #region Snapshot master data (giữ nguyên khi danh mục bị sửa/xóa)

    /// <summary>
    /// Snapshot mã phương pháp được gán (MethodId)
    /// </summary>
    public string? MethodCode { get; set; }

    /// <summary>
    /// Snapshot tên phương pháp được gán
    /// </summary>
    public string? MethodName { get; set; }

    /// <summary>
    /// Snapshot tên phương pháp được gán có định dạng (HTML)
    /// </summary>
    public string? MethodFormattedName { get; set; }

    /// <summary>
    /// Snapshot tên tiêu chuẩn so sánh
    /// </summary>
    public string? StandardName { get; set; }

    #endregion

    /// <summary>
    /// Ghi chú tự do (free text, HTML) - áp dụng cho tất cả chỉ tiêu trong sample
    /// </summary>
    public string? FreeTextNote { get; set; }

    /// <summary>
    /// Danh sách ID của Master Data Notes (lưu dạng JSON array hoặc comma-separated)
    /// Ví dụ: "guid1,guid2,guid3"
    /// </summary>
    [MaxLength(2000)]
    public string? MasterDataNoteIds { get; set; }

    /// <summary>
    /// Mẫu thử QLKT chọn làm kết quả của chỉ tiêu (dropdown ở QLCV). null = lấy MAX các mẫu thử.
    /// </summary>
    public Guid? SelectedResultTrialId { get; set; }

    /// <summary>
    /// Navigation property to LaboratoryTask
    /// </summary>
    public virtual LaboratoryTask LaboratoryTask { get; set; } = null!;

    /// <summary>
    /// Navigation property to TestRequestSampleIndicator
    /// </summary>
    public virtual TestRequestSampleIndicator TestRequestSampleIndicator { get; set; } = null!;

    /// <summary>
    /// Lịch sử từ chối - Rejection Histories
    /// </summary>
    public virtual ICollection<IndicatorRejectionHistory> RejectionHistories { get; set; } = new List<IndicatorRejectionHistory>();

    /// <summary>
    /// Lịch sử yêu cầu đổi phương pháp - Method Change Histories
    /// </summary>
    public virtual ICollection<MethodChangeHistory> MethodChangeHistories { get; set; } = new List<MethodChangeHistory>();

    /// <summary>
    /// Hình ảnh của chỉ tiêu - Indicator Images
    /// </summary>
    public virtual ICollection<IndicatorImage> Images { get; set; } = new List<IndicatorImage>();

    protected LaboratoryTaskIndicator()
    {
    }

    public LaboratoryTaskIndicator(
        Guid id,
        Guid laboratoryTaskId,
        Guid testRequestSampleIndicatorId) : base(id)
    {
        LaboratoryTaskId = laboratoryTaskId;
        TestRequestSampleIndicatorId = testRequestSampleIndicatorId;
        ApprovalStatus = IndicatorApprovalStatus.Pending;
    }

    /// <summary>
    /// Chỉ tiêu đã chốt không thử nghiệm → không tính tiền:
    /// - CustomerCancelled: KH hủy chỉ tiêu
    /// - TestingRejected + CustomerConfirmationDate: QLKT từ chối TN và KH đã xác nhận đồng ý
    /// (TestingRejected chưa xác nhận vẫn tính tiền vì KH có thể không đồng ý → quay lại Pending)
    /// </summary>
    public bool IsExcludedFromCost()
    {
        return IsExcludedFromCost(ApprovalStatus, CustomerConfirmationDate);
    }

    /// <summary>
    /// QLKT từ chối TN và KH đã xác nhận → được xoá hẳn khỏi phiếu (không in, không tính tiền)
    /// </summary>
    public bool IsTestingRejectionConfirmed()
    {
        return ApprovalStatus == IndicatorApprovalStatus.TestingRejected && CustomerConfirmationDate.HasValue;
    }

    /// <summary>
    /// Bản static của <see cref="IsExcludedFromCost()"/> cho query chỉ select vài cột (vd báo cáo lab)
    /// </summary>
    public static bool IsExcludedFromCost(IndicatorApprovalStatus approvalStatus, DateTime? customerConfirmationDate)
    {
        return approvalStatus == IndicatorApprovalStatus.CustomerCancelled ||
               (approvalStatus == IndicatorApprovalStatus.TestingRejected && customerConfirmationDate.HasValue);
    }
}
