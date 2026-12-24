using LabSpecimenManagement.Branches;
using System;
using LabSpecimenManagement.Testing;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Hình ảnh thử nghiệm của mẫu (trước/sau TN)
/// </summary>
public class SampleTestingImage : CreationAuditedEntity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>
    /// LaboratoryTask ID (Foreign Key)
    /// </summary>
    public Guid LaboratoryTaskId { get; set; }

    /// <summary>
    /// TestRequestSample ID - Mẫu liên quan. null = "Hình ảnh chung" của công việc.
    /// </summary>
    public Guid? SampleId { get; set; }

    /// <summary>
    /// File ID từ hệ thống lưu trữ
    /// </summary>
    public string FileId { get; set; } = null!;

    /// <summary>
    /// Tên file gốc
    /// </summary>
    public string FileName { get; set; } = null!;

    /// <summary>
    /// Đường dẫn file
    /// </summary>
    public string FilePath { get; set; } = null!;

    /// <summary>
    /// Kích thước file (bytes)
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// Loại hình ảnh (Trước TN / Sau TN)
    /// </summary>
    public SampleTestingImageType ImageType { get; set; }

    /// <summary>
    /// Số thứ tự mẫu thử trong mẫu (1..Số mẫu lấy). Không còn dùng: hình lưu theo mẫu, không chia mẫu thử.
    /// </summary>
    public int TrialNo { get; set; } = 1;

    /// <summary>
    /// Số "Hình n" hiển thị, cố định trong nhóm (công việc × mẫu/chung × loại) để lịch sử khớp với màn hình.
    /// </summary>
    public int DisplayNo { get; set; }

    /// <summary>
    /// Navigation property to LaboratoryTask
    /// </summary>
    public virtual LaboratoryTask LaboratoryTask { get; set; } = null!;

    protected SampleTestingImage()
    {
    }

    public SampleTestingImage(
        Guid id,
        Guid laboratoryTaskId,
        Guid? sampleId,
        string fileId,
        string fileName,
        string filePath,
        long fileSize,
        SampleTestingImageType imageType) : base(id)
    {
        LaboratoryTaskId = laboratoryTaskId;
        SampleId = sampleId;
        FileId = fileId;
        FileName = fileName;
        FilePath = filePath;
        FileSize = fileSize;
        ImageType = imageType;
    }
}
