using LabSpecimenManagement.Branches;
using System;
using LabSpecimenManagement.Common;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Tình trạng mẫu - Sample Condition
/// </summary>
public class SampleCondition : FullAuditedAggregateRoot<Guid>, IHasActive, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>
    /// Tên tình trạng mẫu
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Mô tả
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Trạng thái hoạt động
    /// </summary>
    public bool IsActive { get; set; }

    protected SampleCondition()
    {
    }

    public SampleCondition(Guid id, string name, string? description = null) : base(id)
    {
        Name = name;
        Description = description;
        IsActive = true;
    }
}
