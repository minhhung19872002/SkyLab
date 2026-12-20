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
/// Danh mục ĐVT đang hoạt động của 1 chi nhánh, dùng để kiểm tra ĐVT người dùng chọn / nhập.
/// <para>Quy tắc snapshot: ĐVT đã lưu (kể cả không có / không còn trong danh mục) được giữ nguyên;
/// muốn đổi thì chỉ được đổi sang ĐVT đang hoạt động trong danh mục. So khớp không phân biệt hoa thường.</para>
/// </summary>
public sealed class MeasureUnitCatalog
{
    private readonly Dictionary<string, string> _nameByKey;

    public MeasureUnitCatalog(IEnumerable<string> names)
    {
        _nameByKey = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            var key = MeasureUnitText.Key(name);
            if (key.Length > 0)
            {
                _nameByKey.TryAdd(key, name);
            }
        }
    }

    /// <summary>Tên các ĐVT trong danh mục (đang hoạt động)</summary>
    public IReadOnlyCollection<string> Names => _nameByKey.Values;

    /// <summary>Tên ĐVT trong danh mục khớp với chữ nhập (chữ thường hoặc HTML); không có → null.</summary>
    public string? FindName(string? input)
    {
        var key = MeasureUnitText.Key(input);
        if (key.Length == 0)
        {
            return null;
        }
        if (_nameByKey.TryGetValue(key, out var name))
        {
            return name;
        }

        var htmlKey = MeasureUnitText.HtmlKey(input);
        return htmlKey.Length > 0 && _nameByKey.TryGetValue(htmlKey, out name) ? name : null;
    }

    /// <summary>
    /// ĐVT chữ thường (dịch vụ / bảng giá): trùng 1 trong các ĐVT đang có (<paramref name="keepIfSame"/>)
    /// → giữ nguyên ĐVT đó; ngược lại phải có trong danh mục → trả tên trong danh mục. Không hợp lệ → null.
    /// </summary>
    public string? TryResolvePlain(string? input, params string?[] keepIfSame)
    {
        var key = MeasureUnitText.Key(input);
        if (key.Length == 0)
        {
            return null;
        }

        foreach (var current in keepIfSame)
        {
            if (!string.IsNullOrWhiteSpace(current) && MeasureUnitText.Key(current) == key)
            {
                return current;
            }
        }

        return FindName(input);
    }

    /// <inheritdoc cref="TryResolvePlain"/>
    public string ResolvePlain(string? input, params string?[] keepIfSame)
        => TryResolvePlain(input, keepIfSame) ?? throw NotInCatalog(input);

    /// <summary>
    /// ĐVT chỉ tiêu của công việc (lưu dạng HTML):
    /// <list type="bullet">
    /// <item>Trống → <see cref="MeasureUnitText.BlankHtml"/> (ĐVT trống, không fallback về ĐVT của phương pháp).</item>
    /// <item>Trùng ĐVT đang hiển thị (<paramref name="stored"/>, hoặc ĐVT mặc định của phương pháp khi chưa lưu) → giữ nguyên.</item>
    /// <item>Trùng ĐVT mặc định của phương pháp → lấy đúng ĐVT đó.</item>
    /// <item>Còn lại phải có trong danh mục → lưu tên trong danh mục; không có → lỗi.</item>
    /// </list>
    /// </summary>
    public string? ResolveTaskUnit(string? input, string? stored, string? methodDefault)
    {
        if (MeasureUnitText.IsBlankHtml(input))
        {
            return MeasureUnitText.BlankHtml;
        }

        var key = MeasureUnitText.HtmlKey(input);
        var displayed = string.IsNullOrEmpty(stored) ? methodDefault : stored;
        if (!string.IsNullOrEmpty(displayed) && MeasureUnitText.HtmlKey(displayed) == key)
        {
            return stored;
        }
        if (!string.IsNullOrEmpty(methodDefault) && MeasureUnitText.HtmlKey(methodDefault) == key)
        {
            return methodDefault;
        }

        var name = FindName(input) ?? throw NotInCatalog(input);
        return MeasureUnitText.ToHtml(name);
    }

    public static string NotInCatalogMessage(string? input)
        => $"Đơn vị tính \"{MeasureUnitText.CleanHtml(input)}\" không có trong danh mục Đơn vị tính (hoặc đã ngừng hoạt động) của chi nhánh. Vui lòng chọn ĐVT trong danh mục.";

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
        return catalog.ResolveTaskUnit(unit, indicator.Unit, method?.FormattedUnit ?? method?.Unit);
    }

    public async Task<MeasureUnitCatalog> GetAsync(Guid? branchId = null)
    {
        branchId ??= _currentBranch.Id;
        if (!branchId.HasValue)
        {
            // Không xác định được chi nhánh → theo filter chi nhánh mặc định của request
            var query = await _repository.GetQueryableAsync();
            return new MeasureUnitCatalog(await _asyncExecuter.ToListAsync(
                query.Where(x => x.IsActive).Select(x => x.Name)));
        }

        // Lấy đúng chi nhánh của dữ liệu đang sửa (kể cả khi đang xem "Tất cả chi nhánh")
        using (_dataFilter.Disable<IMultiBranch>())
        {
            var query = await _repository.GetQueryableAsync();
            return new MeasureUnitCatalog(await _asyncExecuter.ToListAsync(
                query.Where(x => x.BranchId == branchId && x.IsActive).Select(x => x.Name)));
        }
    }
}
