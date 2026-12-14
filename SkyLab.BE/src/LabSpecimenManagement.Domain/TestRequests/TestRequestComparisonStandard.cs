using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Tiêu chuẩn so sánh khách hàng yêu cầu trên phiếu.
/// Chọn từ danh mục Tiêu chuẩn (<see cref="StandardId"/> có giá trị) hoặc gõ thêm tự do (<see cref="StandardId"/> = null).
/// <see cref="Name"/> luôn lưu snapshot tên tại thời điểm chọn để phiếu cũ không đổi khi danh mục bị sửa/xóa.
/// </summary>
public class TestRequestComparisonStandard : Entity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (theo phiếu).</summary>
    public Guid? BranchId { get; set; }

    public Guid TestRequestId { get; set; }

    public int SortOrder { get; set; }

    /// <summary>Tiêu chuẩn trong danh mục (null nếu gõ tự do)</summary>
    public Guid? StandardId { get; set; }

    public string Name { get; set; } = string.Empty;

    protected TestRequestComparisonStandard()
    {
    }

    public TestRequestComparisonStandard(Guid id, Guid testRequestId, int sortOrder, Guid? standardId, string name) : base(id)
    {
        TestRequestId = testRequestId;
        SortOrder = sortOrder;
        StandardId = standardId;
        Name = name;
    }
}
