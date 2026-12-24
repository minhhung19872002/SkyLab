using System;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Tài liệu thử nghiệm (PDF / Word / Excel) dùng chung cho mọi mẫu của 1 công việc (hợp đồng × phòng lab).
/// </summary>
public class LaboratoryTaskDocument : CreationAuditedEntity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid LaboratoryTaskId { get; set; }

    public string FileId { get; set; } = null!;

    public string FileName { get; set; } = null!;

    /// <summary>Đường dẫn tương đối (uploads/testing-documents/{taskId}/{fileId}{ext}).</summary>
    public string FilePath { get; set; } = null!;

    public long FileSize { get; set; }

    public virtual LaboratoryTask LaboratoryTask { get; set; } = null!;

    protected LaboratoryTaskDocument()
    {
    }

    public LaboratoryTaskDocument(Guid id, Guid laboratoryTaskId, string fileId, string fileName, string filePath, long fileSize)
        : base(id)
    {
        LaboratoryTaskId = laboratoryTaskId;
        FileId = fileId;
        FileName = fileName;
        FilePath = filePath;
        FileSize = fileSize;
    }
}
