using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Tên dịch vụ PHỤ của 1 bộ PP + Nền mẫu + Chỉ tiêu (BA 07/12: 1 bộ được nằm trong nhiều tên dịch vụ, giống nhóm chỉ tiêu P1).
/// Tên dịch vụ CHÍNH vẫn là <see cref="TestMethodIndicator.ServiceGroupId"/> (code cũ đọc cột này vẫn chạy);
/// bảng này chỉ giữ các tên thêm. Bộ vẫn chỉ có 1 ĐVT / 1 đơn giá / 1 HĐ phụ — không lưu gì theo tên dịch vụ.
/// Xóa cứng (gỡ khỏi tên dịch vụ = xóa dòng).
/// </summary>
public class ServiceGroupLink : CreationAuditedEntity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    public Guid TestMethodIndicatorId { get; private set; }

    public Guid ServiceGroupId { get; private set; }

    protected ServiceGroupLink()
    {
    }

    public ServiceGroupLink(Guid id, Guid testMethodIndicatorId, Guid serviceGroupId) : base(id)
    {
        TestMethodIndicatorId = testMethodIndicatorId;
        ServiceGroupId = serviceGroupId;
    }
}
