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

    /// <summary>Tỉnh/Thành phố (tên hiển thị).</summary>
    public string? Province { get; set; }

    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Mã số thuế.</summary>
    public string? TaxCode { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// Giám đốc chi nhánh = người đại diện pháp luật (đúng 1 người). null = chi nhánh có từ trước, chưa chọn giám đốc.
    /// Người này có dòng phân công tại chi nhánh với chức vụ <c>BranchConsts.DirectorPosition</c>
    /// (trừ khi đã có phân công "Tất cả chi nhánh").
    /// </summary>
    public Guid? DirectorUserId { get; set; }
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
