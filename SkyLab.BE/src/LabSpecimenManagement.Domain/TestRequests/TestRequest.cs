using LabSpecimenManagement.Branches;
using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Phiếu yêu cầu thử nghiệm - Test Request
/// ISO/IEC 17025:2017 compliant
/// </summary>
public class TestRequest : FullAuditedAggregateRoot<Guid>, IHasBranchSnapshot
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>Snapshot mã chi nhánh tại thời điểm tạo.</summary>
    public string? BranchCode { get; set; }

    /// <summary>Snapshot tên chi nhánh tại thời điểm tạo.</summary>
    public string? BranchName { get; set; }

    #region Liên kết báo giá

    /// <summary>
    /// Mã báo giá (nếu tạo từ báo giá)
    /// </summary>
    public Guid? QuotationId { get; set; }

    #endregion

    #region Thông tin hợp đồng

    /// <summary>
    /// Số hợp đồng
    /// </summary>
    public string? ContractNumber { get; set; }

    /// <summary>
    /// Ngày hợp đồng
    /// </summary>
    public DateTime? ContractDate { get; set; }

    /// <summary>
    /// Gửi kế toán
    /// </summary>
    public bool SentToAccounting { get; set; }

    /// <summary>
    /// Đã thu tiền
    /// </summary>
    public bool PaymentReceived { get; set; }

    /// <summary>
    /// Gửi khoa phòng
    /// </summary>
    public bool SentToDepartment { get; set; }

    /// <summary>
    /// Trả kết quả
    /// </summary>
    public bool ResultReturned { get; set; }

    /// <summary>
    /// Tên cơ sở / Doanh nghiệp
    /// </summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// Mã tỉnh thành
    /// </summary>
    public string? ProvinceCode { get; set; }

    /// <summary>
    /// Tỉnh thành
    /// </summary>
    public string? Province { get; set; }

    /// <summary>
    /// Mã quận huyện
    /// </summary>
    public string? DistrictCode { get; set; }

    /// <summary>
    /// Quận huyện
    /// </summary>
    public string? District { get; set; }

    /// <summary>
    /// Mã phường xã
    /// </summary>
    public string? WardCode { get; set; }

    /// <summary>
    /// Phường xã
    /// </summary>
    public string? Ward { get; set; }

    /// <summary>
    /// Địa chỉ chi tiết
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// Mã số thuế
    /// </summary>
    public string? TaxCode { get; set; }

    /// <summary>
    /// Người liên hệ
    /// </summary>
    public string? ContactPerson { get; set; }

    /// <summary>
    /// Số điện thoại
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Email khách hàng (không bắt buộc)
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Số fax khách hàng (không bắt buộc, nhập tự do)
    /// </summary>
    public string? Fax { get; set; }

    #endregion

    #region Thông tin còn lại

    /// <summary>
    /// Tổng số mẫu gửi
    /// </summary>
    public int TotalSampleCount { get; set; }

    #endregion

    #region Phương pháp thử nghiệm

    /// <summary>
    /// Viện VS DT Tây Nguyên
    /// </summary>
    public bool MethodWestHighlandInstitute { get; set; }

    /// <summary>
    /// Khách hàng (checkbox)
    /// </summary>
    public bool MethodCustomer { get; set; }

    /// <summary>
    /// Khách hàng - chi tiết
    /// </summary>
    public string? MethodCustomerDetail { get; set; }

    /// <summary>
    /// Phiếu kết quả thử nghiệm - Ngôn ngữ
    /// </summary>
    public ResultLanguage ResultLanguage { get; set; } = ResultLanguage.Vietnamese;

    /// <summary>
    /// Số bản KQTN yêu cầu
    /// </summary>
    public string? ResultCopyCount { get; set; }

    /// <summary>
    /// Yêu cầu tách KQ đạt
    /// </summary>
    public bool SeparatePassedResults { get; set; }

    /// <summary>
    /// Công bố về sự phù hợp với
    /// </summary>
    public string? ConformityDeclaration { get; set; }

    /// <summary>
    /// Yêu cầu khác
    /// </summary>
    public string? OtherRequirements { get; set; }

    /// <summary>
    /// Hợp đồng phụ
    /// </summary>
    public string? SubContract { get; set; }

    /// <summary>
    /// Yêu cầu về lấy mẫu
    /// </summary>
    public SamplingRequirement SamplingRequirement { get; set; } = SamplingRequirement.CustomerSampling;

    /// <summary>
    /// Hình thức lấy mẫu (Nhận mẫu trực tiếp / Lấy mẫu tại nhà)
    /// </summary>
    public SamplingMethod SamplingMethod { get; set; } = SamplingMethod.DirectReceipt;

    /// <summary>
    /// Hình thức trả kết quả - Khách hàng nhận trực tiếp
    /// </summary>
    public bool DeliveryDirectPickup { get; set; }

    /// <summary>
    /// Hình thức trả kết quả - Gửi bưu điện
    /// </summary>
    public bool DeliveryPostal { get; set; }

    /// <summary>
    /// Trả lại mẫu lưu
    /// </summary>
    public bool ReturnStoredSample { get; set; }

    /// <summary>
    /// Hình thức mẫu gửi - Dịch vụ
    /// </summary>
    public bool SampleTypeService { get; set; }

    /// <summary>
    /// Hình thức mẫu gửi - Hợp đồng
    /// </summary>
    public bool SampleTypeContract { get; set; }

    /// <summary>
    /// Hình thức mẫu gửi - Mẫu nhiệm vụ
    /// </summary>
    public bool SampleTypeTask { get; set; }

    /// <summary>
    /// Hình thức mẫu gửi - Hợp đồng phụ
    /// </summary>
    public bool SampleTypeSubContract { get; set; }

    /// <summary>
    /// Hình thức mẫu gửi - Mẫu giám sát/ nghiên cứu
    /// </summary>
    public bool SampleTypeSurveillance { get; set; }

    /// <summary>
    /// Ngày trả kết quả
    /// </summary>
    public DateTime? ResultDeliveryDate { get; set; }

    /// <summary>
    /// Lưu mẫu
    /// </summary>
    public SampleStorageOption SampleStorage { get; set; } = SampleStorageOption.No;

    /// <summary>
    /// Tổng chi phí
    /// </summary>
    public decimal TotalCost { get; set; }

    /// <summary>
    /// Bằng chữ
    /// </summary>
    public string? TotalCostInWords { get; set; }

    /// <summary>
    /// Số phiếu thu (TTDV)
    /// </summary>
    public string? ReceiptNumber { get; set; }

    /// <summary>
    /// Phụ trách (UserId)
    /// </summary>
    public Guid? SupervisorId { get; set; }

    /// <summary>
    /// GĐ Trung tâm (UserId)
    /// </summary>
    public Guid? DirectorId { get; set; }

    /// <summary>
    /// Thay đổi yêu cầu
    /// </summary>
    public string? ChangeRequest { get; set; }

    /// <summary>
    /// Đã đọc và đồng ý với quy định chung
    /// </summary>
    public bool AgreeTerms { get; set; }

    #endregion

    #region Đơn vị nhận báo cáo kết quả / Thông tin xuất hóa đơn / Yêu cầu KH (form 2026)

    /// <summary>
    /// Đơn vị nhận báo cáo KQ: false = "Như trên" (dùng thông tin khách hàng), true = "Khác" (nhập riêng bên dưới)
    /// </summary>
    public bool ReportRecipientIsOther { get; set; }

    /// <summary>Tên đơn vị nhận báo cáo (khi chọn "Khác")</summary>
    public string? ReportRecipientName { get; set; }

    /// <summary>Địa chỉ đơn vị nhận báo cáo (khi chọn "Khác")</summary>
    public string? ReportRecipientAddress { get; set; }

    /// <summary>Người liên hệ của đơn vị nhận báo cáo</summary>
    public string? ReportRecipientContactPerson { get; set; }

    /// <summary>Số di động của đơn vị nhận báo cáo</summary>
    public string? ReportRecipientPhone { get; set; }

    /// <summary>E-mail của đơn vị nhận báo cáo</summary>
    public string? ReportRecipientEmail { get; set; }

    /// <summary>
    /// Thông tin xuất hóa đơn: false = "Như trên" (dùng thông tin khách hàng), true = "Khác" (nhập riêng bên dưới)
    /// </summary>
    public bool InvoiceIsOther { get; set; }

    /// <summary>Đơn vị thanh toán (khi chọn "Khác")</summary>
    public string? InvoiceCompanyName { get; set; }

    /// <summary>Mã số thuế xuất hóa đơn (khi chọn "Khác")</summary>
    public string? InvoiceTaxCode { get; set; }

    /// <summary>Người liên hệ xuất hóa đơn</summary>
    public string? InvoiceContactPerson { get; set; }

    /// <summary>Số di động liên hệ xuất hóa đơn</summary>
    public string? InvoicePhone { get; set; }

    /// <summary>E-mail nhận hóa đơn</summary>
    public string? InvoiceEmail { get; set; }

    /// <summary>
    /// Hình thức trả kết quả - Email
    /// </summary>
    public bool DeliveryEmail { get; set; }

    /// <summary>
    /// Hình thức trả kết quả - Fax
    /// </summary>
    public bool DeliveryFax { get; set; }

    /// <summary>
    /// Đồng ý công khai phiếu kết quả thông qua mã QR code trên phiếu kết quả
    /// </summary>
    public bool PublicResultViaQr { get; set; }

    /// <summary>
    /// Thời gian lưu mẫu (số ngày) - chỉ có ý nghĩa khi <see cref="SampleStorage"/> = Có
    /// </summary>
    public int? SampleStorageDays { get; set; }

    /// <summary>
    /// Tổng tiền dịch vụ khác (= tổng giá <see cref="TestRequestOtherService"/>), đã cộng vào <see cref="TotalCost"/>
    /// </summary>
    public decimal OtherServiceCost { get; set; }

    #endregion

    #region Các fields cũ giữ lại để tương thích

    /// <summary>
    /// Số phiếu yêu cầu - Request Number (auto-generated)
    /// </summary>
    public string RequestNumber { get; set; } = string.Empty;

    /// <summary>
    /// Ngày yêu cầu - Request Date
    /// </summary>
    public DateTime RequestDate { get; set; }

    /// <summary>
    /// Ghi chú - Notes
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Trạng thái - Status
    /// </summary>
    public TestRequestStatus Status { get; set; }

    /// <summary>
    /// Lý do từ chối kết quả (khi QLCL từ chối)
    /// </summary>
    public string? ResultRejectionReason { get; set; }

    /// <summary>
    /// Thời gian hoàn thành dự kiến
    /// </summary>
    public DateTime? ExpectedCompletionDate { get; set; }

    /// <summary>
    /// Nhà thầu phụ (nếu có)
    /// </summary>
    public string? Subcontractor { get; set; }

    /// <summary>
    /// Ngày gửi mẫu (ngày lưu kho) - được set khi status chuyển sang SampleSent
    /// </summary>
    public DateTime? SampleSentDate { get; set; }

    #endregion

    #region Status Timeline Tracking

    /// <summary>
    /// Ngày chuyển sang trạng thái Pending (Chờ xử lý)
    /// </summary>
    public DateTime? PendingDate { get; set; }

    /// <summary>
    /// User ID chuyển sang trạng thái Pending
    /// </summary>
    public Guid? PendingByUserId { get; set; }

    /// <summary>
    /// User name chuyển sang trạng thái Pending
    /// </summary>
    public string? PendingByUserName { get; set; }

    /// <summary>
    /// User ID gửi mẫu (SampleSent)
    /// </summary>
    public Guid? SampleSentByUserId { get; set; }

    /// <summary>
    /// User name gửi mẫu (SampleSent)
    /// </summary>
    public string? SampleSentByUserName { get; set; }

    /// <summary>
    /// Ngày duyệt yêu cầu (RequestApproved) - tự động khi tất cả phòng lab đã xử lý xong
    /// </summary>
    public DateTime? RequestApprovedDate { get; set; }

    /// <summary>
    /// Ngày chuyển sang trạng thái InProgress (Đang thử nghiệm)
    /// </summary>
    public DateTime? InProgressDate { get; set; }

    /// <summary>
    /// User ID chuyển sang trạng thái InProgress
    /// </summary>
    public Guid? InProgressByUserId { get; set; }

    /// <summary>
    /// User name chuyển sang trạng thái InProgress
    /// </summary>
    public string? InProgressByUserName { get; set; }

    /// <summary>
    /// Ngày chuyển sang trạng thái PendingApproval (Chờ phê duyệt KQ)
    /// </summary>
    public DateTime? PendingApprovalDate { get; set; }

    /// <summary>
    /// User ID chuyển sang trạng thái PendingApproval
    /// </summary>
    public Guid? PendingApprovalByUserId { get; set; }

    /// <summary>
    /// User name chuyển sang trạng thái PendingApproval
    /// </summary>
    public string? PendingApprovalByUserName { get; set; }

    /// <summary>
    /// Ngày phê duyệt (Approved)
    /// </summary>
    public DateTime? ApprovedDate { get; set; }

    /// <summary>
    /// User ID phê duyệt
    /// </summary>
    public Guid? ApprovedByUserId { get; set; }

    /// <summary>
    /// User name phê duyệt
    /// </summary>
    public string? ApprovedByUserName { get; set; }

    /// <summary>
    /// Ngày gửi kết quả (ResultSent)
    /// </summary>
    public DateTime? ResultSentDate { get; set; }

    /// <summary>
    /// User ID gửi kết quả
    /// </summary>
    public Guid? ResultSentByUserId { get; set; }

    /// <summary>
    /// User name gửi kết quả
    /// </summary>
    public string? ResultSentByUserName { get; set; }

    /// <summary>
    /// Ngày phát hành BC (ReportPublished) - QLCL giao BPGN
    /// </summary>
    public DateTime? ReportPublishedDate { get; set; }

    /// <summary>
    /// User ID phát hành BC
    /// </summary>
    public Guid? ReportPublishedByUserId { get; set; }

    /// <summary>
    /// User name phát hành BC
    /// </summary>
    public string? ReportPublishedByUserName { get; set; }

    /// <summary>
    /// Ngày hoàn thành (Completed)
    /// </summary>
    public DateTime? CompletedDate { get; set; }

    /// <summary>
    /// User ID hoàn thành
    /// </summary>
    public Guid? CompletedByUserId { get; set; }

    /// <summary>
    /// User name hoàn thành
    /// </summary>
    public string? CompletedByUserName { get; set; }

    /// <summary>
    /// Hình ảnh minh chứng gửi bưu điện (JSON array của FileIds, tối đa 5 hình)
    /// </summary>
    public string? PostalDeliveryImageFileIds { get; set; }

    /// <summary>
    /// Ngày hủy yêu cầu (Cancelled)
    /// </summary>
    public DateTime? CancelledDate { get; set; }

    /// <summary>
    /// User ID hủy yêu cầu
    /// </summary>
    public Guid? CancelledByUserId { get; set; }

    /// <summary>
    /// User name hủy yêu cầu
    /// </summary>
    public string? CancelledByUserName { get; set; }

    /// <summary>
    /// Lý do hủy yêu cầu
    /// </summary>
    public string? CancellationReason { get; set; }

    /// <summary>
    /// Ngày chuyển sang trạng thái UnderReview (Đang xem xét YC)
    /// </summary>
    public DateTime? UnderReviewDate { get; set; }

    /// <summary>
    /// User ID chuyển sang trạng thái UnderReview
    /// </summary>
    public Guid? UnderReviewByUserId { get; set; }

    /// <summary>
    /// User name chuyển sang trạng thái UnderReview
    /// </summary>
    public string? UnderReviewByUserName { get; set; }

    /// <summary>
    /// Ngày BPGN xác nhận bàn giao cho khách hàng
    /// </summary>
    public DateTime? DeliveredToCustomerDate { get; set; }

    /// <summary>
    /// User ID xác nhận bàn giao cho khách hàng
    /// </summary>
    public Guid? DeliveredToCustomerByUserId { get; set; }

    /// <summary>
    /// User name xác nhận bàn giao cho khách hàng
    /// </summary>
    public string? DeliveredToCustomerByUserName { get; set; }

    /// <summary>
    /// Ghi chú khi bàn giao cho khách hàng
    /// </summary>
    public string? DeliveryNote { get; set; }

    /// <summary>
    /// Ngày hợp đồng trên form in BM05 (tự động set khi in)
    /// </summary>
    public DateTime? FormPrintedDate { get; set; }

    /// <summary>
    /// Hash của danh sách chỉ tiêu tại lần in gần nhất (SHA256, dùng để phát hiện thay đổi)
    /// </summary>
    public string? LastPrintedIndicatorHash { get; set; }

    #endregion

    #region Collections

    /// <summary>
    /// Collection of samples in this request
    /// </summary>
    public virtual ICollection<TestRequestSample> Samples { get; set; }

    /// <summary>
    /// Collection of specimens in this request (legacy)
    /// </summary>
    public virtual ICollection<Specimen> Specimens { get; set; }

    /// <summary>
    /// Collection of attachments
    /// </summary>
    public virtual ICollection<TestRequestAttachment> Attachments { get; set; }

    #endregion

    protected TestRequest()
    {
        Samples = new List<TestRequestSample>();
        Specimens = new List<Specimen>();
        Attachments = new List<TestRequestAttachment>();
    }

    public TestRequest(Guid id, string requestNumber, DateTime requestDate, string customerName) : base(id)
    {
        RequestNumber = requestNumber;
        RequestDate = requestDate;
        CustomerName = customerName;
        Status = TestRequestStatus.New;
        Samples = new List<TestRequestSample>();
        Specimens = new List<Specimen>();
        Attachments = new List<TestRequestAttachment>();
    }
}
