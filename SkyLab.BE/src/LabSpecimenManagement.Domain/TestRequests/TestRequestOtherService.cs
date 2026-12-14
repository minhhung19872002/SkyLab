using LabSpecimenManagement.Branches;
using System;
using Volo.Abp.Domain.Entities;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Dịch vụ khác của phiếu yêu cầu (phí lấy mẫu, phí vận chuyển...): tên + giá, cộng vào tổng tiền phiếu.
/// </summary>
public class TestRequestOtherService : Entity<Guid>, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (theo phiếu).</summary>
    public Guid? BranchId { get; set; }

    public Guid TestRequestId { get; set; }

    public int SortOrder { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    protected TestRequestOtherService()
    {
    }

    public TestRequestOtherService(Guid id, Guid testRequestId, int sortOrder, string name, decimal price) : base(id)
    {
        TestRequestId = testRequestId;
        SortOrder = sortOrder;
        Name = name;
        Price = price;
    }
}
