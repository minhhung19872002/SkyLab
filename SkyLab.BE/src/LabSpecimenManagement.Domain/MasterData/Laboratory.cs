using LabSpecimenManagement.Branches;
using System;
using LabSpecimenManagement.Common;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Khoa phòng - Laboratory
/// </summary>
public class Laboratory : FullAuditedAggregateRoot<Guid>, IHasActive, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>
    /// Mã khoa phòng - Laboratory Code (unique)
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Phòng ban liên kết - Department ID
    /// Name lấy từ Department.Name khi query
    /// </summary>
    public Guid DepartmentId { get; set; }

    /// <summary>
    /// ID Quản lý kỹ thuật - Technical Manager User ID
    /// </summary>
    public Guid? TechnicalManagerId { get; set; }

    /// <summary>
    /// Trạng thái hoạt động
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Thứ tự hiển thị
    /// </summary>
    public int SortOrder { get; set; }

    protected Laboratory()
    {
    }

    public Laboratory(Guid id, string code, Guid departmentId) : base(id)
    {
        Code = code;
        DepartmentId = departmentId;
        IsActive = true;
        SortOrder = 0;
    }
}
