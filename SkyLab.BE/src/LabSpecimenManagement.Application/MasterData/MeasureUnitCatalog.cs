using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.LaboratoryTasks;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// 1 ĐVT gồm chữ thường (<see cref="Name"/>, lưu ở cột Unit) và bản có định dạng chỉ số trên / dưới
/// (<see cref="FormattedName"/>, HTML, lưu ở cột FormattedUnit). Bản ĐVT đã lưu có thể chưa có FormattedName.
/// </summary>
public sealed record MeasureUnitValue(string Name, string? FormattedName)
{
    /// <summary>
    /// HTML để so khớp / hiển thị: bản có định dạng; chưa có, hoặc lệch chữ với <see cref="Name"/> (dữ liệu cũ sửa ĐVT
    /// mà không cập nhật bản định dạng) → chữ thường đã thoát HTML.
    /// </summary>
    public string Html => MeasureUnitText.IsBlankHtml(FormattedName)
                          || MeasureUnitText.TextKey(FormattedName) != MeasureUnitText.TextKey(MeasureUnitText.ToHtml(Name))
        ? MeasureUnitText.ToHtml(Name)
        : FormattedName!;

    /// <summary>ĐVT đã lưu ở 1 dòng dữ liệu (Unit + FormattedUnit); không có chữ nào → null.</summary>
    public static MeasureUnitValue? Stored(string? unit, string? formattedUnit)
    {
        if (!string.IsNullOrWhiteSpace(unit))
        {
            return new MeasureUnitValue(unit, formattedUnit);
        }
        return MeasureUnitText.IsBlankHtml(formattedUnit)
            ? null
            : new MeasureUnitValue(MeasureUnitText.Plain(formattedUnit), formattedUnit);
    }
}

/// <summary>
/// Danh mục ĐVT đang hoạt động của 1 chi nhánh, dùng để kiểm tra ĐVT người dùng chọn / nhập.
/// <para>Quy tắc snapshot: ĐVT đã lưu (kể cả không có / không còn trong danh mục) được giữ nguyên;
/// muốn đổi thì chỉ được đổi sang ĐVT đang hoạt động trong danh mục. So khớp không phân biệt hoa thường.</para>
/// <para>Định dạng chỉ số trên / dưới (m³, H₂O): chữ nhập có định dạng phải khớp đúng định dạng;
/// chữ nhập không định dạng (ô Excel, dữ liệu cũ) khớp theo chữ → "m3" = "m³" trong danh mục.</para>
/// </summary>
public sealed class MeasureUnitCatalog
{
    private readonly Dictionary<string, MeasureUnitValue> _byFormatKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MeasureUnitValue> _byTextKey = new(StringComparer.Ordinal);

    public MeasureUnitCatalog(IEnumerable<MeasureUnitValue> units)
    {
        foreach (var unit in units)
        {
            var textKey = MeasureUnitText.TextKey(unit.Html);
            if (textKey.Length == 0)
            {
                continue;
            }
            // Danh mục không có 2 ĐVT trùng chữ (chống trùng bỏ qua định dạng) → chỉ phòng dữ liệu bẩn: giữ ĐVT đầu tiên
            if (_byTextKey.TryAdd(textKey, unit))
            {
                _byFormatKey[MeasureUnitText.FormatKey(unit.Html)] = unit;
            }
        }
    }

    /// <summary>Danh mục chỉ có chữ thường (không định dạng).</summary>
    public MeasureUnitCatalog(IEnumerable<string> names)
        : this(names.Select(n => new MeasureUnitValue(n, null)))
    {
    }

    /// <summary>Các ĐVT trong danh mục (đang hoạt động)</summary>
    public IReadOnlyCollection<MeasureUnitValue> Units => _byTextKey.Values;

    /// <summary>Tên chữ thường các ĐVT trong danh mục (đang hoạt động) – cho dropdown Excel.</summary>
    public IReadOnlyCollection<string> Names => _byTextKey.Values.Select(x => x.Name).ToList();

    /// <summary>
    /// Chữ nhập (chữ thường hoặc HTML) là cùng ĐVT với <paramref name="candidateHtml"/> (HTML / chữ thường):
    /// trùng cả định dạng, hoặc chữ nhập không định dạng và trùng chữ.
    /// </summary>
    public static bool Same(string? input, string? candidateHtml)
    {
        var textKey = MeasureUnitText.TextKey(input);
        if (textKey.Length == 0 || textKey != MeasureUnitText.TextKey(candidateHtml))
        {
            return false;
        }
        return !MeasureUnitText.HasFormat(input)
               || MeasureUnitText.FormatKey(input) == MeasureUnitText.FormatKey(candidateHtml);
    }

    /// <summary>ĐVT trong danh mục khớp với chữ nhập (xem <see cref="Same"/>); không có → null.</summary>
    public MeasureUnitValue? Find(string? input)
    {
        var textKey = MeasureUnitText.TextKey(input);
        if (textKey.Length == 0)
        {
            return null;
        }
        if (_byFormatKey.TryGetValue(MeasureUnitText.FormatKey(input), out var unit))
        {
            return unit;
        }
        return !MeasureUnitText.HasFormat(input) && _byTextKey.TryGetValue(textKey, out unit) ? unit : null;
    }

    /// <summary>
    /// ĐVT của dịch vụ / bảng giá (Unit + FormattedUnit): trùng 1 trong các ĐVT đang có (<paramref name="keepIfSame"/>)
    /// → giữ nguyên đúng ĐVT đó; ngược lại phải có trong danh mục → ĐVT trong danh mục. Trống / không hợp lệ → null.
    /// </summary>
    public MeasureUnitValue? TryResolve(string? input, params MeasureUnitValue?[] keepIfSame)
    {
        if (MeasureUnitText.TextKey(input).Length == 0)
        {
            return null;
        }

        foreach (var current in keepIfSame)
        {
            if (current != null && Same(input, current.Html))
            {
                return current;
            }
        }

        return Find(input);
    }

    /// <inheritdoc cref="TryResolve"/>
    public MeasureUnitValue Resolve(string? input, params MeasureUnitValue?[] keepIfSame)
        => TryResolve(input, keepIfSame) ?? throw NotInCatalog(input);

    /// <summary>
    /// ĐVT chỉ tiêu của công việc (lưu dạng HTML):
    /// <list type="bullet">
    /// <item>Trống → <see cref="MeasureUnitText.BlankHtml"/> (ĐVT trống, không fallback về ĐVT của phương pháp).</item>
    /// <item>Trùng ĐVT đang hiển thị (<paramref name="stored"/>, hoặc ĐVT mặc định của phương pháp khi chưa lưu) → giữ nguyên.</item>
    /// <item>Trùng ĐVT mặc định của phương pháp → lấy đúng ĐVT đó.</item>
    /// <item>Còn lại phải có trong danh mục → lưu tên có định dạng trong danh mục; không có → lỗi.</item>
    /// </list>
    /// </summary>
    public string? ResolveTaskUnit(string? input, string? stored, string? methodDefault)
    {
        if (MeasureUnitText.IsBlankHtml(input))
        {
            return MeasureUnitText.BlankHtml;
        }

        var displayed = string.IsNullOrEmpty(stored) ? methodDefault : stored;
        if (!string.IsNullOrEmpty(displayed) && Same(input, displayed))
        {
            return stored;
        }
        if (!string.IsNullOrEmpty(methodDefault) && Same(input, methodDefault))
        {
            return methodDefault;
        }

        return (Find(input) ?? throw NotInCatalog(input)).Html;
    }

    public static string NotInCatalogMessage(string? input)
        => $"Đơn vị tính \"{MeasureUnitText.Plain(input)}\" không có trong danh mục Đơn vị tính (hoặc đã ngừng hoạt động) của chi nhánh. Vui lòng chọn ĐVT trong danh mục.";

    public static UserFriendlyException NotInCatalog(string? input) => new(NotInCatalogMessage(input));
}

/// <summary>
/// Tải <see cref="MeasureUnitCatalog"/> theo chi nhánh của dữ liệu đang sửa (không có thì chi nhánh đang làm việc).
/// </summary>
public class MeasureUnitCatalogProvider : ITransientDependency
{
    private readonly IRepository<MeasureUnit, Guid> _repository;
    private readonly IRepository<TestMethod, Guid> _testMethodRepository;
    private readonly IDataFilter _dataFilter;
    private readonly ICurrentBranch _currentBranch;
    private readonly IAsyncQueryableExecuter _asyncExecuter;

    public MeasureUnitCatalogProvider(
        IRepository<MeasureUnit, Guid> repository,
        IRepository<TestMethod, Guid> testMethodRepository,
        IDataFilter dataFilter,
        ICurrentBranch currentBranch,
        IAsyncQueryableExecuter asyncExecuter)
    {
        _repository = repository;
        _testMethodRepository = testMethodRepository;
        _dataFilter = dataFilter;
        _currentBranch = currentBranch;
        _asyncExecuter = asyncExecuter;
    }

    /// <summary>
    /// ĐVT mới của chỉ tiêu công việc (QLCV / QLTN), theo danh mục ĐVT của chi nhánh chỉ tiêu.
    /// Xem <see cref="MeasureUnitCatalog.ResolveTaskUnit"/>.
    /// </summary>
    public async Task<string?> ResolveTaskUnitAsync(LaboratoryTaskIndicator indicator, string? unit)
    {
        TestMethod? method = null;
        if (indicator.MethodId.HasValue)
        {
            // PP đã xoá mềm vẫn là ĐVT mặc định đang hiển thị của chỉ tiêu
            using (_dataFilter.Disable<ISoftDelete>())
            {
                method = await _testMethodRepository.FindAsync(indicator.MethodId.Value);
            }
        }

        var catalog = await GetAsync(indicator.BranchId);
        var methodDefault = method == null ? null : MeasureUnitValue.Stored(method.Unit, method.FormattedUnit)?.Html;
        return catalog.ResolveTaskUnit(unit, indicator.Unit, methodDefault);
    }

    public async Task<MeasureUnitCatalog> GetAsync(Guid? branchId = null)
    {
        branchId ??= _currentBranch.Id;
        if (!branchId.HasValue)
        {
            // Không xác định được chi nhánh → theo filter chi nhánh mặc định của request
            return await LoadAsync(x => x.IsActive);
        }

        // Lấy đúng chi nhánh của dữ liệu đang sửa (kể cả khi đang xem "Tất cả chi nhánh")
        using (_dataFilter.Disable<IMultiBranch>())
        {
            return await LoadAsync(x => x.BranchId == branchId && x.IsActive);
        }
    }

    private async Task<MeasureUnitCatalog> LoadAsync(System.Linq.Expressions.Expression<Func<MeasureUnit, bool>> predicate)
    {
        var query = await _repository.GetQueryableAsync();
        var units = await _asyncExecuter.ToListAsync(
            query.Where(predicate).OrderBy(x => x.Code).Select(x => new { x.Name, x.FormattedName }));
        return new MeasureUnitCatalog(units.Select(x => new MeasureUnitValue(x.Name, x.FormattedName)));
    }
}
