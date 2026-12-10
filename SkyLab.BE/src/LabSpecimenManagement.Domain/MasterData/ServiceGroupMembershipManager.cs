using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Tên dịch vụ của 1 bộ PP + Nền mẫu + Chỉ tiêu (BA 07/12: 1 bộ thuộc được nhiều tên dịch vụ, dùng chung ĐVT / giá / HĐ phụ —
/// giống nhóm chỉ tiêu P1). Tên chính = TestMethodIndicator.ServiceGroupId, tên thêm = ServiceGroupLink.
/// Bất biến: tên chính null ⇒ không có tên thêm (gỡ tên chính → đẩy tên thêm cũ nhất lên làm chính).
/// Hàm nào đổi ServiceGroupId của bộ thì bộ phải đang được track (lấy qua repository) — người gọi lưu.
/// </summary>
public class ServiceGroupMembershipManager : DomainService
{
    private readonly IRepository<ServiceGroupLink, Guid> _linkRepository;
    private readonly IRepository<TestMethodIndicator, Guid> _serviceRepository;

    public ServiceGroupMembershipManager(
        IRepository<ServiceGroupLink, Guid> linkRepository,
        IRepository<TestMethodIndicator, Guid> serviceRepository)
    {
        _linkRepository = linkRepository;
        _serviceRepository = serviceRepository;
    }

    /// <summary>Query link tên thêm — để ghép vào điều kiện lọc "bộ thuộc tên dịch vụ X".</summary>
    public Task<IQueryable<ServiceGroupLink>> GetLinkQueryableAsync() => _linkRepository.GetQueryableAsync();

    /// <summary>Link tên thêm của các bộ, theo thứ tự gắn (cũ trước).</summary>
    public async Task<List<ServiceGroupLink>> GetLinksAsync(IEnumerable<Guid> serviceIds)
    {
        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0) return new List<ServiceGroupLink>();

        var links = await _linkRepository.GetListAsync(l => ids.Contains(l.TestMethodIndicatorId));
        return links.OrderBy(l => l.CreationTime).ThenBy(l => l.Id).ToList();
    }

    /// <summary>Tên thêm (không gồm tên chính) của từng bộ, theo thứ tự gắn.</summary>
    public async Task<Dictionary<Guid, List<Guid>>> GetExtraGroupIdsAsync(IEnumerable<Guid> serviceIds)
    {
        var links = await GetLinksAsync(serviceIds);
        return ToExtraMap(links);
    }

    public static Dictionary<Guid, List<Guid>> ToExtraMap(IEnumerable<ServiceGroupLink> links)
        => links
            .GroupBy(l => l.TestMethodIndicatorId)
            .ToDictionary(g => g.Key, g => g.Select(l => l.ServiceGroupId).ToList());

    /// <summary>Tên chính trước, rồi các tên thêm.</summary>
    public static List<Guid> GroupIdsOf(TestMethodIndicator service, IEnumerable<Guid>? extraGroupIds)
    {
        var result = new List<Guid>();
        if (service.ServiceGroupId.HasValue) result.Add(service.ServiceGroupId.Value);
        if (extraGroupIds != null)
        {
            result.AddRange(extraGroupIds.Where(id => !result.Contains(id)).Distinct());
        }
        return result;
    }

    /// <summary>
    /// Đặt lại toàn bộ tên dịch vụ của bộ: tên đầu danh sách = tên chính, còn lại = tên thêm.
    /// <paramref name="currentLinks"/> = link hiện có (đã load sẵn — tránh query lại khi xử lý hàng loạt; lọc theo bộ bên trong).
    /// </summary>
    public async Task SetGroupsAsync(TestMethodIndicator service, IEnumerable<Guid> groupIds, IEnumerable<ServiceGroupLink> currentLinks)
    {
        var desired = groupIds.Distinct().ToList();
        var links = currentLinks.Where(l => l.TestMethodIndicatorId == service.Id).ToList();

        Guid? primary = desired.Count > 0 ? desired[0] : null;
        service.ServiceGroupId = primary;

        var extras = desired.Skip(1).ToHashSet();
        var toDelete = links.Where(l => !extras.Contains(l.ServiceGroupId)).ToList();
        var kept = links.Except(toDelete).Select(l => l.ServiceGroupId).ToHashSet();
        var toInsert = extras
            .Where(id => !kept.Contains(id))
            .Select(id => new ServiceGroupLink(GuidGenerator.Create(), service.Id, id))
            .ToList();

        if (toDelete.Count > 0) await _linkRepository.DeleteManyAsync(toDelete);
        if (toInsert.Count > 0) await _linkRepository.InsertManyAsync(toInsert);
    }

    /// <summary>Thêm tên dịch vụ cho bộ (đã có → không làm gì; bộ chưa có tên → thành tên chính).</summary>
    public async Task AddAsync(TestMethodIndicator service, Guid serviceGroupId)
    {
        var links = await GetLinksAsync(new[] { service.Id });
        var current = GroupIdsOf(service, links.Select(l => l.ServiceGroupId));
        if (current.Contains(serviceGroupId)) return;

        current.Add(serviceGroupId);
        await SetGroupsAsync(service, current, links);
    }

    /// <summary>Gỡ 1 tên dịch vụ khỏi bộ (gỡ tên chính → tên thêm cũ nhất lên làm chính). Trả về true nếu bộ còn tên khác.</summary>
    public async Task<bool> RemoveAsync(TestMethodIndicator service, Guid serviceGroupId)
    {
        var links = await GetLinksAsync(new[] { service.Id });
        var current = GroupIdsOf(service, links.Select(l => l.ServiceGroupId));
        current.Remove(serviceGroupId);
        await SetGroupsAsync(service, current, links);
        return current.Count > 0;
    }

    /// <summary>
    /// Đổi 1 tên dịch vụ của bộ sang tên khác (giữ vị trí chính / thêm).
    /// <paramref name="toServiceGroupId"/> null → gỡ tên. Bộ đã có tên đích → chỉ gỡ tên nguồn.
    /// Bộ không thuộc tên nguồn (dữ liệu vừa đổi ở chỗ khác) → thêm tên đích.
    /// </summary>
    public async Task ReplaceAsync(TestMethodIndicator service, Guid fromServiceGroupId, Guid? toServiceGroupId)
    {
        var links = await GetLinksAsync(new[] { service.Id });
        var current = GroupIdsOf(service, links.Select(l => l.ServiceGroupId));
        var index = current.IndexOf(fromServiceGroupId);

        if (index < 0)
        {
            if (!toServiceGroupId.HasValue || current.Contains(toServiceGroupId.Value)) return;
            current.Add(toServiceGroupId.Value);
        }
        else if (toServiceGroupId.HasValue && !current.Contains(toServiceGroupId.Value))
        {
            current[index] = toServiceGroupId.Value;
        }
        else
        {
            current.RemoveAt(index);
        }

        await SetGroupsAsync(service, current, links);
    }

    /// <summary>Gỡ hết tên thêm (khi xóa mềm bộ). Tên chính giữ lại để còn tra lịch sử.</summary>
    public async Task RemoveAllLinksAsync(IEnumerable<Guid> serviceIds)
    {
        var links = await GetLinksAsync(serviceIds);
        if (links.Count > 0) await _linkRepository.DeleteManyAsync(links);
    }

    /// <summary>
    /// Xóa tên dịch vụ: gỡ khỏi mọi bộ; bộ có tên này là tên chính → tên thêm cũ nhất lên làm chính, hết tên → "Chưa thuộc dịch vụ".
    /// Trả về số bộ bị gỡ tên.
    /// </summary>
    public async Task<int> DetachGroupAsync(Guid serviceGroupId)
    {
        var primaries = await _serviceRepository.GetListAsync(s => s.ServiceGroupId == serviceGroupId);
        var groupLinks = await _linkRepository.GetListAsync(l => l.ServiceGroupId == serviceGroupId);
        var affected = primaries.Select(s => s.Id)
            .Concat(groupLinks.Select(l => l.TestMethodIndicatorId))
            .Distinct()
            .Count();

        if (groupLinks.Count > 0) await _linkRepository.DeleteManyAsync(groupLinks);
        if (primaries.Count == 0) return affected;

        var links = await GetLinksAsync(primaries.Select(s => s.Id));
        foreach (var service in primaries)
        {
            var current = GroupIdsOf(service, links.Where(l => l.TestMethodIndicatorId == service.Id).Select(l => l.ServiceGroupId));
            current.Remove(serviceGroupId);
            await SetGroupsAsync(service, current, links);
        }
        await _serviceRepository.UpdateManyAsync(primaries);

        return affected;
    }
}
