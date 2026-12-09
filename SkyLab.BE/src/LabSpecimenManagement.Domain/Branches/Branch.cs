using System;
using LabSpecimenManagement.Common;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Chi nhánh. Dữ liệu nghiệp vụ và master data được tách biệt hoàn toàn theo chi nhánh;
/// bản thân bảng chi nhánh là dữ liệu toàn hệ thống (không lọc theo chi nhánh).
/// </summary>
public class Branch : FullAuditedAggregateRoot<Guid>, IHasActive
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }

    protected Branch()
    {
    }

    public Branch(Guid id, string code, string name) : base(id)
    {
        Code = code;
        Name = name;
        IsActive = true;
    }
}
