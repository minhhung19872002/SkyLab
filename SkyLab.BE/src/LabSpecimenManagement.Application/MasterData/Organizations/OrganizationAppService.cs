using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.MasterData.Organizations;

[Authorize]
public class OrganizationAppService : CrudAppService<
    Organization,
    OrganizationDto,
    Guid,
    GetOrganizationListDto,
    CreateUpdateOrganizationDto>, IOrganizationAppService
{
    public OrganizationAppService(IRepository<Organization, Guid> repository)
        : base(repository)
    {
    }

    protected override async Task<IQueryable<Organization>> CreateFilteredQueryAsync(GetOrganizationListDto input)
    {
        var query = await base.CreateFilteredQueryAsync(input);

        if (!string.IsNullOrWhiteSpace(input.Search))
        {
            var search = input.Search.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(search));
        }

        if (input.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == input.IsActive.Value);
        }

        return query;
    }

    protected override IQueryable<Organization> ApplyDefaultSorting(IQueryable<Organization> query)
    {
        return query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name);
    }

    public override async Task<OrganizationDto> CreateAsync(CreateUpdateOrganizationDto input)
    {
        await ValidateDuplicateNameAsync(input.Name, null);
        return await base.CreateAsync(input);
    }

    public override async Task<OrganizationDto> UpdateAsync(Guid id, CreateUpdateOrganizationDto input)
    {
        // Chỉ kiểm tra khi đổi tên → bản ghi cũ đã trùng sẵn (dữ liệu PROD) vẫn sửa được các trường khác.
        var entity = await Repository.GetAsync(id);
        if (StringHelper.ToComparisonKey(entity.Name) != StringHelper.ToComparisonKey(input.Name))
        {
            await ValidateDuplicateNameAsync(input.Name, id);
        }

        return await base.UpdateAsync(id, input);
    }

    /// <summary>
    /// Tên các CS/DN khác đang dùng SĐT (chính hoặc phụ) trùng với SĐT nhập vào.
    /// Chỉ để FE cảnh báo — trùng SĐT vẫn được lưu (chi nhánh / chung người liên hệ).
    /// </summary>
    public async Task<List<string>> GetDuplicatePhoneNamesAsync(GetDuplicatePhoneNamesInput input)
    {
        var excludeId = input.ExcludeId;
        var keys = new[] { input.Phone, input.SecondaryPhone }
            .Select(NormalizePhone)
            .Where(x => x.Length > 0)
            .ToHashSet();
        if (keys.Count == 0)
        {
            return new List<string>();
        }

        var query = await Repository.GetQueryableAsync();
        var others = await AsyncExecuter.ToListAsync(
            query.Where(x => excludeId == null || x.Id != excludeId)
                 .Select(x => new { x.Name, x.Phone, x.SecondaryPhone }));

        return others
            .Where(x => keys.Contains(NormalizePhone(x.Phone)) || keys.Contains(NormalizePhone(x.SecondaryPhone)))
            .Select(x => x.Name)
            .Distinct()
            .OrderBy(x => x)
            .ToList();
    }

    // Trùng tên: không phân biệt hoa thường, gộp khoảng trắng; tính cả CS/DN đang Ngừng,
    // bỏ qua CS/DN đã xóa (soft delete). Cùng khóa so sánh với import Excel CS/DN.
    private async Task ValidateDuplicateNameAsync(string? name, Guid? excludeId)
    {
        var nameKey = StringHelper.ToComparisonKey(name);
        if (nameKey.Length == 0)
        {
            return;
        }

        var query = await Repository.GetQueryableAsync();
        var others = await AsyncExecuter.ToListAsync(
            query.Where(x => excludeId == null || x.Id != excludeId)
                 .Select(x => new { x.Name, x.IsActive }));

        var duplicate = others.FirstOrDefault(x => StringHelper.ToComparisonKey(x.Name) == nameKey);
        if (duplicate != null)
        {
            var suffix = duplicate.IsActive ? "" : " (đang Ngừng hoạt động)";
            throw new ValidationException(
                "name", $"Tên CS/DN đã tồn tại{suffix}. Vui lòng nhập tên khác.");
        }
    }

    // +84xxxxxxxxx và 0xxxxxxxxx coi là một số; bỏ khoảng trắng, dấu chấm, gạch nối.
    private static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.StartsWith("84") && digits.Length >= 11 ? "0" + digits[2..] : digits;
    }

    public async Task<List<OrganizationDto>> GetActiveOrganizationsAsync()
    {
        var query = await Repository.GetQueryableAsync();
        var list = await AsyncExecuter.ToListAsync(
            query.WhereActive()
                 .OrderByThenBy(x => x.SortOrder, x => x.Name)
        );
        return ObjectMapper.Map<List<Organization>, List<OrganizationDto>>(list);
    }
}
