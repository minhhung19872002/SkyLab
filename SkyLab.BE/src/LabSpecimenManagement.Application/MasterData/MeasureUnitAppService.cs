using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.MasterData.MeasureUnits;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Danh mục Đơn vị tính (Ngân hàng dữ liệu → Mẫu). Dữ liệu tách theo chi nhánh; quyền thao tác kiểm tra ở controller.
/// Xoá / ngừng ĐVT không ảnh hưởng dữ liệu đã lưu (nơi dùng lưu bản chụp chữ ĐVT).
/// </summary>
[RemoteService(IsEnabled = false)]
public class MeasureUnitAppService : ApplicationService, IMeasureUnitAppService
{
    private const string CodePrefix = "DVT";

    private readonly IRepository<MeasureUnit, Guid> _repository;
    private readonly ICurrentBranch _currentBranch;

    public MeasureUnitAppService(
        IRepository<MeasureUnit, Guid> repository,
        ICurrentBranch currentBranch)
    {
        _repository = repository;
        _currentBranch = currentBranch;
    }

    public async Task<PagedResultDto<MeasureUnitDto>> GetListAsync(MeasureUnitFilterDto input)
    {
        var query = await _repository.GetQueryableAsync();

        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.Trim().ToLower();
            query = query.Where(x => x.Code.ToLower().Contains(search) || x.Name.ToLower().Contains(search));
        }

        if (input.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == input.IsActive.Value);
        }

        var totalCount = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(
            query
                .OrderBy(x => x.Code)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount));

        return new PagedResultDto<MeasureUnitDto>(
            totalCount,
            ObjectMapper.Map<List<MeasureUnit>, List<MeasureUnitDto>>(items));
    }

    public async Task<MeasureUnitDto> GetAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        return ObjectMapper.Map<MeasureUnit, MeasureUnitDto>(entity);
    }

    public async Task<MeasureUnitDto> CreateAsync(CreateUpdateMeasureUnitDto input)
    {
        var name = ValidateName(input.Name);
        await EnsureNameNotDuplicatedAsync(name, _currentBranch.Id, excludeId: null);

        var entity = new MeasureUnit(GuidGenerator.Create(), await GenerateCodeAsync(), name)
        {
            IsActive = input.IsActive,
        };
        await _repository.InsertAsync(entity, autoSave: true);

        return ObjectMapper.Map<MeasureUnit, MeasureUnitDto>(entity);
    }

    public async Task<MeasureUnitDto> UpdateAsync(Guid id, CreateUpdateMeasureUnitDto input)
    {
        var entity = await _repository.GetAsync(id);
        var name = ValidateName(input.Name);
        await EnsureNameNotDuplicatedAsync(name, entity.BranchId, excludeId: id);

        entity.SetName(name);
        entity.IsActive = input.IsActive;
        await _repository.UpdateAsync(entity, autoSave: true);

        return ObjectMapper.Map<MeasureUnit, MeasureUnitDto>(entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        // Không chặn khi đang được dùng: dịch vụ / chỉ tiêu đã lưu bản chụp chữ ĐVT
        await _repository.DeleteAsync(id);
    }

    public async Task<MeasureUnitDto> ToggleActiveAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        entity.IsActive = !entity.IsActive;
        await _repository.UpdateAsync(entity, autoSave: true);
        return ObjectMapper.Map<MeasureUnit, MeasureUnitDto>(entity);
    }

    public async Task<List<MeasureUnitLookupDto>> GetActiveAsync()
    {
        var query = await _repository.GetQueryableAsync();
        var items = await AsyncExecuter.ToListAsync(
            query
                .WhereActive()
                .OrderBy(x => x.Name)
                .Select(x => new MeasureUnitLookupDto { Id = x.Id, Code = x.Code, Name = x.Name }));
        return items;
    }

    private static string ValidateName(string? input)
    {
        var name = MeasureUnitText.Clean(input);
        if (name.Length == 0)
        {
            throw new UserFriendlyException("Vui lòng nhập tên đơn vị tính");
        }
        if (name.Length > MeasureUnitText.MaxNameLength)
        {
            throw new UserFriendlyException($"Tên đơn vị tính tối đa {MeasureUnitText.MaxNameLength} ký tự");
        }
        return name;
    }

    /// <summary>Trùng tên (không phân biệt hoa thường, bỏ khoảng trắng thừa) với ĐVT chưa xoá của cùng chi nhánh → lỗi.</summary>
    private async Task EnsureNameNotDuplicatedAsync(string name, Guid? branchId, Guid? excludeId)
    {
        var key = MeasureUnitText.Key(name);
        bool exists;
        if (branchId.HasValue)
        {
            using (DataFilter.Disable<IMultiBranch>())
            {
                var query = await _repository.GetQueryableAsync();
                exists = await AsyncExecuter.AnyAsync(query.Where(x =>
                    x.BranchId == branchId && x.NormalizedName == key && (!excludeId.HasValue || x.Id != excludeId.Value)));
            }
        }
        else
        {
            var query = await _repository.GetQueryableAsync();
            exists = await AsyncExecuter.AnyAsync(query.Where(x =>
                x.NormalizedName == key && (!excludeId.HasValue || x.Id != excludeId.Value)));
        }

        if (exists)
        {
            throw new UserFriendlyException($"Đơn vị tính \"{name}\" đã tồn tại. Vui lòng nhập tên khác.");
        }
    }

    /// <summary>Mã DVT-XXXX tăng dần theo chi nhánh (tính cả ĐVT đã xoá để không cấp lại mã cũ).</summary>
    private async Task<string> GenerateCodeAsync()
    {
        using (DataFilter.Disable<ISoftDelete>())
        {
            var query = await _repository.GetQueryableAsync();
            var codes = await AsyncExecuter.ToListAsync(
                query.Where(x => x.Code.StartsWith(CodePrefix + "-")).Select(x => x.Code));

            var max = 0;
            foreach (var code in codes)
            {
                if (int.TryParse(code.Substring(CodePrefix.Length + 1), out var number) && number > max)
                {
                    max = number;
                }
            }

            return $"{CodePrefix}-{max + 1:D4}";
        }
    }
}
