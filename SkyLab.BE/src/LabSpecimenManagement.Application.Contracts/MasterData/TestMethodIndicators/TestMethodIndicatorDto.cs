using System;
using System.Collections.Generic;

namespace LabSpecimenManagement.MasterData;

public class TestMethodIndicatorDto
{
    public Guid Id { get; set; }
    public Guid TestMethodId { get; set; }
    public Guid IndicatorId { get; set; }
    public string IndicatorCode { get; set; }
    public string IndicatorName { get; set; }
    public string? IndicatorFormattedName { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }

    /// <summary>
    /// ID chỉ tiêu cha (null nếu là chỉ tiêu gốc)
    /// </summary>
    public Guid? ParentIndicatorId { get; set; }

    /// <summary>
    /// Nền mẫu (Loại mẫu) - ID
    /// </summary>
    public Guid? SpecimenTypeId { get; set; }

    /// <summary>
    /// Mã nền mẫu
    /// </summary>
    public string? SpecimenTypeCode { get; set; }

    /// <summary>
    /// Tên nền mẫu
    /// </summary>
    public string? SpecimenTypeName { get; set; }

    /// <summary>
    /// Đơn vị tính (riêng cho chỉ tiêu này trong phương pháp, fallback từ TestMethod.Unit)
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>
    /// Đơn vị tính có định dạng HTML
    /// </summary>
    public string? FormattedUnit { get; set; }

    /// <summary>
    /// Cờ HĐ phụ (hợp đồng phụ)
    /// </summary>
    public bool IsSubcontract { get; set; }

    /// <summary>
    /// Dịch vụ cấp 1 (ServiceGroup) chính chứa dòng này. null = chưa thuộc dịch vụ nào.
    /// BA 07/12: 1 bộ thuộc được nhiều tên dịch vụ — danh sách đầy đủ ở <see cref="ServiceGroups"/>.
    /// </summary>
    public Guid? ServiceGroupId { get; set; }

    /// <summary>
    /// Mã dịch vụ (NDV...)
    /// </summary>
    public string? ServiceGroupCode { get; set; }

    /// <summary>
    /// Tên dịch vụ
    /// </summary>
    public string? ServiceGroupName { get; set; }

    /// <summary>
    /// false = mọi tên dịch vụ của bộ đã ngừng hoạt động: modal chọn chỉ tiêu ẩn dòng này,
    /// trừ khi phiếu/báo giá đang sửa đã chọn sẵn (hiện kèm nhãn "Ngừng").
    /// </summary>
    public bool ServiceGroupIsActive { get; set; } = true;

    /// <summary>Mọi tên dịch vụ của bộ (tên chính trước). Rỗng = chưa thuộc dịch vụ nào.</summary>
    public List<TestMethodIndicatorServiceGroupDto> ServiceGroups { get; set; } = new();
}

/// <summary>1 tên dịch vụ của bộ PP + Nền mẫu + Chỉ tiêu</summary>
public class TestMethodIndicatorServiceGroupDto
{
    public Guid Id { get; set; }
    public string? Code { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
