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

    /// <summary>
    /// Tên ĐVT có định dạng chỉ số trên / dưới (HTML chỉ gồm &lt;sup&gt; / &lt;sub&gt;, vd. "m&lt;sup&gt;3&lt;/sup&gt;").
    /// Không có định dạng thì là <see cref="Name"/> đã thoát HTML. Xem <see cref="MeasureUnitText.Format"/>.
    /// </summary>
    public string FormattedName { get; private set; }

    /// <summary>Khoá chống trùng tên trong chi nhánh (<see cref="MeasureUnitText.Key"/> của <see cref="Name"/>).</summary>
    public string NormalizedName { get; private set; }

    /// <summary>Trạng thái hoạt động: ngừng thì không chọn được ở các ô ĐVT nữa.</summary>
    public bool IsActive { get; set; }

    protected MeasureUnit()
    {
    }

    /// <param name="name">
    /// Tên ĐVT dạng HTML (chỉ &lt;sup&gt; / &lt;sub&gt; được giữ). Chữ thường có ký tự &amp; &lt; &gt;
    /// phải thoát trước bằng <see cref="MeasureUnitText.ToHtml"/>.
    /// </param>
    public MeasureUnit(Guid id, string code, string name) : base(id)
    {
        Code = code;
        SetName(name);
        IsActive = true;
    }

    /// <summary>Đặt tên từ HTML (xem tham số của constructor): lưu cả bản định dạng và chữ thường; chống trùng theo chữ thường.</summary>
    public void SetName(string name)
    {
        FormattedName = MeasureUnitText.Format(name);
        Name = MeasureUnitText.Plain(FormattedName);
        NormalizedName = MeasureUnitText.Key(Name);
    }
}
