using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Mẫu thử: 1 chỉ tiêu × mẫu (LaboratoryTaskIndicator) được tách thành N mẫu thử theo Số mẫu lấy của mẫu.
/// Mã mẫu thử = {Mã mẫu}-{TrialNo:D2} (tính động, vì mã mẫu có thể đổi).
/// Kết quả / ngày TN / duyệt nằm ở mẫu thử; các trường tương ứng trên LaboratoryTaskIndicator được suy ra từ mẫu thử.
/// </summary>
public class LaboratoryTaskIndicatorTrial : AuditedEntity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    public Guid LaboratoryTaskId { get; set; }

    public Guid LaboratoryTaskIndicatorId { get; set; }

    /// <summary>Số thứ tự mẫu thử trong mẫu (1..N)</summary>
    public int TrialNo { get; set; }

    public string? Result { get; set; }

    /// <summary>Ghi chú của TNV cho mẫu thử</summary>
    public string? Note { get; set; }

    public DateTime? TestDate { get; set; }

    /// <summary>Lần lưu KQ gần nhất</summary>
    public DateTime? EntryDate { get; set; }

    public Guid? EnteredById { get; set; }

    /// <summary>Lần gửi KQ gần nhất</summary>
    public DateTime? SubmitDate { get; set; }

    public Guid? SubmittedById { get; set; }

    public SampleTrialStatus Status { get; set; }

    public DateTime? ApprovalDate { get; set; }

    public Guid? ApprovedById { get; set; }

    /// <summary>Lý do từ chối gần nhất</summary>
    public string? RejectionReason { get; set; }

    public Guid? RejectedById { get; set; }

    public DateTime? RejectedDate { get; set; }

    /// <summary>Bị QLCL trả lại (chờ QLKT sửa / gửi lại QLCL), chưa trả về TNV</summary>
    public bool IsRejectedByQuality { get; set; }

    protected LaboratoryTaskIndicatorTrial()
    {
    }

    public LaboratoryTaskIndicatorTrial(Guid id, Guid laboratoryTaskId, Guid laboratoryTaskIndicatorId, int trialNo) : base(id)
    {
        LaboratoryTaskId = laboratoryTaskId;
        LaboratoryTaskIndicatorId = laboratoryTaskIndicatorId;
        TrialNo = trialNo;
        Status = SampleTrialStatus.Pending;
    }

    /// <summary>Mẫu thử đã có dữ liệu thử nghiệm (không được xoá khi giảm Số mẫu lấy)</summary>
    public bool HasTestingData =>
        Status != SampleTrialStatus.Pending ||
        !string.IsNullOrWhiteSpace(Result) ||
        TestDate.HasValue ||
        SubmitDate.HasValue;

    public static string BuildCode(string? sampleCode, int trialNo) =>
        $"{sampleCode ?? string.Empty}-{trialNo:D2}";
}
