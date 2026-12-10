using System;
using System.Collections.Generic;
using LabSpecimenManagement.Branches;
using Volo.Abp.Domain.Entities;

namespace LabSpecimenManagement.SamplingTickets;

/// <summary>
/// 1 mẫu trong phiếu lấy mẫu — tương ứng 1 mẫu (TestRequestSample) của phiếu thử nghiệm.
/// Khi xác nhận lấy mẫu, Nền mẫu / Lượng mẫu / Tình trạng mẫu được ghi ngược vào mẫu của PTN.
/// </summary>
public class SamplingTicketItem : Entity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid SamplingTicketId { get; set; }
    public virtual SamplingTicket SamplingTicket { get; set; } = null!;

    public Guid TestRequestSampleId { get; set; }

    public int SortOrder { get; set; }
    public string SampleCode { get; set; } = string.Empty;
    public string SampleName { get; set; } = string.Empty;

    /// <summary>Nền mẫu (SpecimenType).</summary>
    public Guid? SpecimenTypeId { get; set; }
    public string? SpecimenTypeName { get; set; }

    /// <summary>Lượng mẫu.</summary>
    public string? Quantity { get; set; }

    /// <summary>Tình trạng mẫu.</summary>
    public string? Condition { get; set; }

    public bool IsTaken { get; set; }
    public DateTime? TakenAt { get; set; }
    public Guid? TakenById { get; set; }
    public string? TakenByName { get; set; }

    public virtual ICollection<SamplingTicketItemImage> Images { get; set; } = new List<SamplingTicketItemImage>();

    protected SamplingTicketItem() { }

    public SamplingTicketItem(Guid id, Guid samplingTicketId, Guid testRequestSampleId,
        int sortOrder, string sampleCode, string sampleName) : base(id)
    {
        SamplingTicketId = samplingTicketId;
        TestRequestSampleId = testRequestSampleId;
        SortOrder = sortOrder;
        SampleCode = sampleCode;
        SampleName = sampleName;
    }
}

/// <summary>Hình ảnh chụp khi lấy mẫu (file lưu qua FileAppService).</summary>
public class SamplingTicketItemImage : Entity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid SamplingTicketItemId { get; set; }
    public virtual SamplingTicketItem Item { get; set; } = null!;

    public string FileId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreationTime { get; set; }

    protected SamplingTicketItemImage() { }

    public SamplingTicketItemImage(Guid id, Guid samplingTicketItemId, string fileId,
        string fileName, long fileSize, int sortOrder) : base(id)
    {
        SamplingTicketItemId = samplingTicketItemId;
        FileId = fileId;
        FileName = fileName;
        FileSize = fileSize;
        SortOrder = sortOrder;
        CreationTime = DateTime.Now;
    }
}

/// <summary>Lịch sử xử lý phiếu lấy mẫu (từ lúc tạo đến khi lấy xong).</summary>
public class SamplingTicketLog : Entity<Guid>, IMultiBranch
{
    public Guid? BranchId { get; set; }

    public Guid SamplingTicketId { get; set; }
    public SamplingTicketLogAction Action { get; set; }
    public SamplingTicketStatus? OldStatus { get; set; }
    public SamplingTicketStatus? NewStatus { get; set; }

    /// <summary>Mô tả ngắn (vd: "Lấy mẫu 261001/01, tải 2 hình ảnh") hoặc lý do từ chối.</summary>
    public string? Note { get; set; }

    public DateTime ChangedAt { get; set; }
    public Guid ChangedById { get; set; }
    public string ChangedByName { get; set; } = string.Empty;

    protected SamplingTicketLog() { }

    public SamplingTicketLog(Guid id, Guid samplingTicketId, SamplingTicketLogAction action,
        SamplingTicketStatus? oldStatus, SamplingTicketStatus? newStatus,
        Guid changedById, string changedByName, string? note = null) : base(id)
    {
        SamplingTicketId = samplingTicketId;
        Action = action;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        ChangedById = changedById;
        ChangedByName = changedByName;
        Note = note;
        ChangedAt = DateTime.Now;
    }
}
