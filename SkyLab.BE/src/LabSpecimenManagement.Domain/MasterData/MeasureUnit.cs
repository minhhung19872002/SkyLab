using System;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using Volo.Abp.Domain.Entities.Auditing;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Đơn vị tính (ĐVT) - danh mục theo chi nhánh.
/// Nơi dùng ĐVT (dịch vụ, chỉ tiêu của công việc...) lưu bản chụp chữ tại thời điểm chọn
/// → sửa / ngừng / xoá ĐVT trong danh mục không làm đổi dữ liệu đã lưu.
/// </summary>
public class MeasureUnit : FullAuditedAggregateRoot<Guid>, IHasActive, IMultiBranch
{
    /// <summary>Chi nhánh sở hữu dữ liệu (tự gán khi tạo mới).</summary>
    public Guid? BranchId { get; set; }

    /// <summary>Mã ĐVT (tự sinh theo chi nhánh: DVT-0001, DVT-0002...)</summary>
    public string Code { get; private set; }

    /// <summary>Tên ĐVT (chữ thường, không định dạng)</summary>
    public string Name { get; private set; }

    /// <summary>Khoá chống trùng tên trong chi nhánh (<see cref="MeasureUnitText.Key"/> của <see cref="Name"/>).</summary>
    public string NormalizedName { get; private set; }

    /// <summary>Trạng thái hoạt động: ngừng thì không chọn được ở các ô ĐVT nữa.</summary>
    public bool IsActive { get; set; }

    protected MeasureUnit()
    {
    }

    public MeasureUnit(Guid id, string code, string name) : base(id)
    {
        Code = code;
        SetName(name);
        IsActive = true;
    }

    public void SetName(string name)
    {
        Name = MeasureUnitText.Clean(name);
        NormalizedName = MeasureUnitText.Key(Name);
    }
}
