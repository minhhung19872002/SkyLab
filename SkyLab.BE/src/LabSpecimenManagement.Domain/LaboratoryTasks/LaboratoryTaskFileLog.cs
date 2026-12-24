using System;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Testing;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Lịch sử thay đổi "Tài liệu thử nghiệm" của 1 công việc: mỗi lần tải lên / xóa tài liệu hoặc hình là 1 dòng.
/// Chỉ ghi thêm, không sửa / xóa.
/// </summary>
public class LaboratoryTaskFileLog : CreationAuditedEntity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid LaboratoryTaskId { get; set; }

    public TestingFileKind Kind { get; set; }

    public TestingFileAction Action { get; set; }

    /// <summary>Id tài liệu / hình bị tác động.</summary>
    public Guid? TargetId { get; set; }

    /// <summary>Mẫu của hình (null = Hình ảnh chung, hoặc tài liệu).</summary>
    public Guid? SampleId { get; set; }

    public SampleTestingImageType? ImageType { get; set; }

    /// <summary>Số "Hình n" của hình (để số hình mới không trùng số đã từng dùng trong nhóm).</summary>
    public int? DisplayNo { get; set; }

    /// <summary>Dòng chính: tên tài liệu, hoặc "Hình n, trước thử nghiệm".</summary>
    public string Title { get; set; } = null!;

    /// <summary>Dòng phụ: dung lượng tài liệu, hoặc "Mẫu X" / "Hình ảnh chung" (+ "xóa cùng lúc N hình").</summary>
    public string? Detail { get; set; }

    /// <summary>Tên người thao tác tại thời điểm ghi.</summary>
    public string? UserName { get; set; }

    protected LaboratoryTaskFileLog()
    {
    }

    public LaboratoryTaskFileLog(Guid id, Guid laboratoryTaskId, TestingFileKind kind, TestingFileAction action, string title)
        : base(id)
    {
        LaboratoryTaskId = laboratoryTaskId;
        Kind = kind;
        Action = action;
        Title = title;
    }
}
