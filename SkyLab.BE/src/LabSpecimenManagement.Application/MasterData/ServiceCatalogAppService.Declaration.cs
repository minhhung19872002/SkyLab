using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.MasterData.ServiceCatalog;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.Subcontractors;
using Volo.Abp.Domain.Repositories;
using Volo.Abp;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Phiếu khai báo / chỉnh sửa dịch vụ (BA 02/12): 1 dòng giá = chỉ tiêu × nền mẫu × phương pháp, 1 chỉ tiêu có thể nhiều phương pháp.
/// BA 07/12: 1 bộ thuộc được nhiều tên dịch vụ (dùng chung ĐVT / giá / HĐ phụ) → khai báo bộ đã có = thêm tên dịch vụ này,
/// bỏ dòng mà bộ còn tên khác = chỉ gỡ tên; sửa ĐVT / giá / HĐ phụ áp cho mọi tên của bộ.
/// </summary>
public partial class ServiceCatalogAppService
{
    private const string DeclareCreateNote = "Tạo dịch vụ";
    private const string DeclareEditNote = "Chỉnh sửa dịch vụ";

    public async Task<SaveServiceDeclarationResultDto> SaveDeclarationAsync(SaveServiceDeclarationInput input)
    {
        var isEdit = input.ServiceGroupId.HasValue;
        await CheckPolicyAsync(isEdit
            ? LabSpecimenManagementPermissions.MasterData.Edit
            : LabSpecimenManagementPermissions.MasterData.Create);

        var items = input.Items ?? new List<SaveServiceDeclarationItemInput>();
        var deleteIds = (input.DeleteIds ?? new List<Guid>()).Distinct().ToList();
        if (!isEdit && items.Count == 0)
        {
            throw new UserFriendlyException("Chưa chọn chỉ tiêu");
        }
        if (isEdit)
        {
            // Sửa dịch vụ mà thêm dòng → cần cả quyền Tạo; bỏ dòng → cần cả quyền Xóa
            if (items.Any(i => !i.Id.HasValue))
            {
                await CheckPolicyAsync(LabSpecimenManagementPermissions.MasterData.Create);
            }
            if (deleteIds.Count > 0)
            {
                await CheckPolicyAsync(LabSpecimenManagementPermissions.MasterData.Delete);
            }
        }
        if (items.Where(i => i.Id.HasValue).GroupBy(i => i.Id).Any(g => g.Count() > 1))
        {
            throw new UserFriendlyException("Dữ liệu không hợp lệ: 1 dòng bị gửi trùng");
        }

        // Dịch vụ đang sửa bị người khác xóa trong lúc mở phiếu → báo rõ thay vì 404
        var editGroup = isEdit ? await _serviceGroupRepository.FindAsync(input.ServiceGroupId!.Value) : null;
        if (isEdit && editGroup == null)
        {
            throw new UserFriendlyException("Dịch vụ đang sửa không tồn tại hoặc đã bị xóa — tải lại trang");
        }

        // Dòng đang thuộc dịch vụ (chỉ khi sửa; tên chính hoặc tên thêm) — chỉ được sửa / xóa các dòng này
        var groupServices = new Dictionary<Guid, TestMethodIndicator>();
        if (isEdit)
        {
            var editGroupId = editGroup!.Id;
            var linkQuery = await _membershipManager.GetLinkQueryableAsync();
            var serviceQuery = await _serviceRepository.GetQueryableAsync();
            groupServices = (await AsyncExecuter.ToListAsync(serviceQuery.Where(s =>
                    s.ServiceGroupId == editGroupId
                    || linkQuery.Any(l => l.TestMethodIndicatorId == s.Id && l.ServiceGroupId == editGroupId))))
                .ToDictionary(s => s.Id);
        }
        var foreignId = items.Where(i => i.Id.HasValue).Select(i => i.Id!.Value).Concat(deleteIds)
            .FirstOrDefault(id => !groupServices.ContainsKey(id));
        if (foreignId != Guid.Empty)
        {
            throw new UserFriendlyException("Dòng dịch vụ không thuộc dịch vụ đang sửa hoặc đã bị xóa — tải lại trang");
        }
        if (items.Any(i => i.Id.HasValue && deleteIds.Contains(i.Id.Value)))
        {
            throw new UserFriendlyException("Dữ liệu không hợp lệ: 1 dòng vừa sửa vừa xóa");
        }

        var methodIds = items.Select(i => i.TestMethodId)
            .Concat(groupServices.Values.Select(s => s.TestMethodId))
            .Distinct().ToList();
        var methods = (await _testMethodRepository.GetListAsync(m => methodIds.Contains(m.Id))).ToDictionary(m => m.Id);
        if (items.Any(i => !methods.ContainsKey(i.TestMethodId)))
        {
            throw new UserFriendlyException("Phương pháp không tồn tại hoặc đã bị xóa");
        }

        var indicatorIds = items.Select(i => i.IndicatorId).Distinct().ToList();
        var indicators = (await _indicatorRepository.GetListAsync(i => indicatorIds.Contains(i.Id))).ToDictionary(i => i.Id);
        if (indicatorIds.Any(id => !indicators.ContainsKey(id)))
        {
            throw new UserFriendlyException("Chỉ tiêu không tồn tại hoặc đã bị xóa");
        }

        await ValidateSubcontractorsAsync(items);

        // Tên dịch vụ: tạo mới / đổi tên (trùng tên dịch vụ khác → lỗi)
        var name = input.ServiceGroupName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw new UserFriendlyException("Chưa nhập tên dịch vụ");
        }
        var sameName = await FindServiceGroupByNameAsync(name);
        if (sameName != null && sameName.Id != input.ServiceGroupId)
        {
            throw new UserFriendlyException($"Dịch vụ \"{name}\" đã tồn tại");
        }

        // ĐVT chọn trong danh mục ĐVT (theo chi nhánh của dịch vụ); ĐVT đang có của dòng / mặc định của PP
        // (kể cả ngoài danh mục — snapshot) thì giữ nguyên. Trống → ĐVT mặc định của PP như cũ.
        var unitCatalog = await MeasureUnits.GetAsync(editGroup?.BranchId);
        MeasureUnitValue ResolveUnit(SaveServiceDeclarationItemInput item, TestMethod method, TestMethodIndicator? current = null)
        {
            var methodUnit = MeasureUnitValue.Stored(method.Unit, method.FormattedUnit);
            var unit = MeasureUnitText.TextKey(item.Unit).Length == 0
                ? methodUnit
                : unitCatalog.TryResolve(item.Unit,
                      current == null ? null : MeasureUnitValue.Stored(current.Unit, current.FormattedUnit),
                      methodUnit)
                  ?? throw new UserFriendlyException(MeasureUnitCatalog.NotInCatalogMessage(item.Unit)
                                                     + " (chỉ tiêu " + indicators[item.IndicatorId].Name
                                                     + " · phương pháp " + method.Name + ")");
            if (unit == null)
            {
                throw new UserFriendlyException("Chưa nhập ĐVT cho chỉ tiêu " + indicators[item.IndicatorId].Name
                                                + " · phương pháp " + method.Name);
            }
            return unit;
        }

        // 1. Bỏ dòng (trước — tổ hợp vừa xóa được phép tạo lại, unique index chỉ tính dòng chưa xóa):
        //    bộ còn thuộc dịch vụ khác → chỉ gỡ tên dịch vụ này; hết tên → xóa mềm bộ
        var deletedCount = 0;
        var unlinkedCount = 0;
        if (deleteIds.Count > 0)
        {
            var removing = deleteIds.Select(id => groupServices[id]).ToList();
            var removingLinks = await _membershipManager.GetLinksAsync(deleteIds);
            var liveGroupIds = await LiveServiceGroupIdsAsync(removing, removingLinks);
            var toDelete = new List<TestMethodIndicator>();
            var toUnlink = new List<TestMethodIndicator>();
            foreach (var service in removing)
            {
                var remaining = MemberGroupIds(service, removingLinks, liveGroupIds);
                remaining.Remove(editGroup!.Id);
                if (remaining.Count > 0)
                {
                    await _membershipManager.SetGroupsAsync(service, remaining, removingLinks);
                    toUnlink.Add(service);
                }
                else
                {
                    toDelete.Add(service);
                }
            }
            if (toUnlink.Count > 0)
            {
                await _serviceRepository.UpdateManyAsync(toUnlink, autoSave: true);
            }
            if (toDelete.Count > 0)
            {
                await _membershipManager.RemoveAllLinksAsync(toDelete.Select(s => s.Id));
                await _serviceRepository.DeleteManyAsync(toDelete, autoSave: true);
            }
            deletedCount = toDelete.Count;
            unlinkedCount = toUnlink.Count;
        }

        // 2. Dòng mới: bộ đã có (ở dịch vụ khác / chưa thuộc dịch vụ) → thêm tên dịch vụ này, dùng chung ĐVT / giá / HĐ phụ
        //    (BA 07/12, giống nhóm chỉ tiêu P1). ĐVT / giá / HĐ phụ gửi lên khác bộ → lỗi (1 bộ chỉ có 1 bộ giá trị).
        var newItems = items.Where(i => !i.Id.HasValue).ToList();
        var skippedMessages = new List<string>();
        var toCreate = new List<SaveServiceDeclarationItemInput>();
        var toLink = new List<TestMethodIndicator>();
        var existingLinks = new List<ServiceGroupLink>();
        var existingLiveGroupIds = new HashSet<Guid>();
        if (newItems.Count > 0)
        {
            var newIndicatorIds = newItems.Select(i => i.IndicatorId).Distinct().ToList();
            var existingByKey = (await _serviceRepository.GetListAsync(s => newIndicatorIds.Contains(s.IndicatorId)))
                .GroupBy(s => (s.TestMethodId, s.IndicatorId, s.SpecimenTypeId))
                .ToDictionary(g => g.Key, g => g.First());
            var matched = newItems
                .Select(i => existingByKey.GetValueOrDefault((i.TestMethodId, i.IndicatorId, i.SpecimenTypeId)))
                .OfType<TestMethodIndicator>()
                .DistinctBy(s => s.Id)
                .ToList();
            existingLinks = await _membershipManager.GetLinksAsync(matched.Select(s => s.Id));
            existingLiveGroupIds = await LiveServiceGroupIdsAsync(matched, existingLinks);
            var groupNames = (await _serviceGroupRepository.GetListAsync(g => existingLiveGroupIds.Contains(g.Id)))
                .ToDictionary(g => g.Id, g => g.Name);
            var specimenIds = newItems.Where(i => i.SpecimenTypeId.HasValue).Select(i => i.SpecimenTypeId!.Value).Distinct().ToList();
            var specimenNames = (await _specimenTypeRepository.GetListAsync(s => specimenIds.Contains(s.Id))).ToDictionary(s => s.Id, s => s.Name);
            var seen = new HashSet<(Guid, Guid, Guid?)>();
            var conflicts = new List<string>();

            foreach (var item in newItems)
            {
                var key = (item.TestMethodId, item.IndicatorId, item.SpecimenTypeId);
                if (!seen.Add(key))
                {
                    continue;
                }
                if (!existingByKey.TryGetValue(key, out var other))
                {
                    ResolveUnit(item, methods[item.TestMethodId]);
                    toCreate.Add(item);
                    continue;
                }

                var specimen = item.SpecimenTypeId.HasValue && specimenNames.TryGetValue(item.SpecimenTypeId.Value, out var sn)
                    ? sn
                    : "Mọi nền mẫu";
                var label = $"{specimen} · {indicators[item.IndicatorId].Name} · {methods[item.TestMethodId].Name}";
                var members = MemberGroupIds(other, existingLinks, existingLiveGroupIds);
                if (isEdit && members.Contains(editGroup!.Id))
                {
                    // Phiếu mở trước khi bộ được gán vào dịch vụ này ở chỗ khác → không làm gì
                    skippedMessages.Add($"{label}: đã có trong dịch vụ này");
                    continue;
                }

                var mismatches = new List<string>();
                // Bộ đã có dùng chung ĐVT của bộ → chỉ so khớp chữ (không phân biệt hoa thường / khoảng trắng / định dạng)
                var unitKey = MeasureUnitText.TextKey(item.Unit);
                if (unitKey.Length > 0 && unitKey != MeasureUnitText.TextKey(other.Unit))
                {
                    mismatches.Add($"ĐVT \"{other.Unit}\"");
                }
                if (item.UnitPrice.HasValue && RoundPrice(item.UnitPrice) != RoundPrice(other.UnitPrice))
                {
                    mismatches.Add($"đơn giá {FormatImportPrice(other.UnitPrice)}");
                }
                if (item.IsSubcontract != other.IsSubcontract)
                {
                    mismatches.Add($"HĐ phụ {YesNo(other.IsSubcontract)}");
                }
                if (mismatches.Count > 0)
                {
                    var owner = members.Count > 0
                        ? "dịch vụ " + QuoteNames(members.Select(id => groupNames.GetValueOrDefault(id) ?? "?"))
                        : "danh mục (chưa thuộc dịch vụ)";
                    conflicts.Add($"{label}: đã có ở {owner} với {string.Join(", ", mismatches)}");
                    continue;
                }
                toLink.Add(other);
            }

            if (conflicts.Count > 0)
            {
                throw new UserFriendlyException(
                    "Bộ đã có ở dịch vụ khác nhưng khác ĐVT / đơn giá / HĐ phụ — 1 bộ chỉ có 1 ĐVT, 1 đơn giá, 1 HĐ phụ (tải lại phiếu để lấy giá trị đang dùng):\n"
                    + string.Join("\n", conflicts));
            }
        }

        // 3. Dịch vụ: khai báo mới chỉ tạo khi có dòng để tạo / thêm tên
        ServiceGroup? group;
        if (isEdit)
        {
            group = editGroup!;
            if (group.Name != name)
            {
                group.Name = name;
                await _serviceGroupRepository.UpdateAsync(group, autoSave: true);
            }
        }
        else
        {
            group = toCreate.Count > 0 || toLink.Count > 0
                ? await _serviceGroupRepository.InsertAsync(new ServiceGroup(GuidGenerator.Create(), null, name), autoSave: true)
                : null;
        }

        var today = _priceManager.Today;
        var created = new List<TestMethodIndicator>();
        if (toCreate.Count > 0)
        {
            var createMethodIds = toCreate.Select(i => i.TestMethodId).Distinct().ToList();
            var sortOrders = (await _serviceRepository.GetListAsync(s => createMethodIds.Contains(s.TestMethodId)))
                .GroupBy(s => s.TestMethodId)
                .ToDictionary(g => g.Key, g => g.Max(s => s.SortOrder));

            foreach (var item in toCreate)
            {
                var method = methods[item.TestMethodId];
                var unit = ResolveUnit(item, method);
                var sortOrder = sortOrders.GetValueOrDefault(item.TestMethodId) + 1;
                sortOrders[item.TestMethodId] = sortOrder;
                created.Add(new TestMethodIndicator(
                    GuidGenerator.Create(),
                    item.TestMethodId,
                    item.IndicatorId,
                    item.UnitPrice,
                    item.SpecimenTypeId,
                    unit.Name,
                    unit.FormattedName)
                {
                    SortOrder = sortOrder,
                    ServiceGroupId = group!.Id,
                    IsSubcontract = item.IsSubcontract,
                    SubcontractorId = item.IsSubcontract ? item.SubcontractorId : null,
                });
            }

            await _serviceRepository.InsertManyAsync(created, autoSave: true);
            await _versionRepository.InsertManyAsync(created
                .Where(s => s.UnitPrice.HasValue)
                .Select(s => new ServicePriceVersion(GuidGenerator.Create(), s.Id, s.UnitPrice!.Value, null, today,
                    isEdit ? DeclareEditNote : DeclareCreateNote)), autoSave: true);

            // Chỉ tiêu đã có phương pháp thật → bỏ cờ "cần thiết lập phương pháp"
            var setupDone = created.Where(s => methods[s.TestMethodId].Name != "-").Select(s => s.IndicatorId).ToHashSet();
            var flagged = indicators.Values.Where(i => i.NeedsMethodSetup && setupDone.Contains(i.Id)).ToList();
            foreach (var indicator in flagged)
            {
                indicator.NeedsMethodSetup = false;
            }
            if (flagged.Count > 0)
            {
                await _indicatorRepository.UpdateManyAsync(flagged, autoSave: true);
            }
        }

        // 3b. Bộ đã có → thêm tên dịch vụ này (bộ chưa thuộc dịch vụ nào → thành tên chính)
        if (toLink.Count > 0)
        {
            foreach (var service in toLink)
            {
                var next = MemberGroupIds(service, existingLinks, existingLiveGroupIds);
                next.Add(group!.Id);
                await _membershipManager.SetGroupsAsync(service, next, existingLinks);
            }
            await _serviceRepository.UpdateManyAsync(toLink, autoSave: true);
        }

        // 4. Sửa dòng cũ: ĐVT / HĐ phụ; giá đổi → phiên bản giá mới hiệu lực hôm nay (áp cho mọi tên dịch vụ của bộ)
        var updates = items.Where(i => i.Id.HasValue).ToList();
        var updatedCount = 0;
        if (updates.Count > 0)
        {
            var versionsByService = await _priceManager.GetVersionsAsync(updates.Select(i => i.Id!.Value).ToList());
            foreach (var item in updates)
            {
                var service = groupServices[item.Id!.Value];
                var method = methods[service.TestMethodId];
                var changed = false;

                var unit = ResolveUnit(item, method, service);
                if (unit.Name != service.Unit || unit.FormattedName != service.FormattedUnit)
                {
                    service.Unit = unit.Name;
                    service.FormattedUnit = unit.FormattedName;
                    changed = true;
                }
                if (item.IsSubcontract != service.IsSubcontract)
                {
                    service.IsSubcontract = item.IsSubcontract;
                    service.SubcontractorId = item.IsSubcontract ? item.SubcontractorId ?? service.SubcontractorId : null;
                    changed = true;
                }
                if (changed)
                {
                    await _serviceRepository.UpdateAsync(service, autoSave: true);
                }

                if (item.UnitPrice != service.UnitPrice)
                {
                    if (!item.UnitPrice.HasValue)
                    {
                        throw new UserFriendlyException("Dòng đã có giá không được để trống — chỉ tiêu "
                                                        + (indicators.GetValueOrDefault(item.IndicatorId)?.Name ?? "")
                                                        + " · phương pháp " + method.Name);
                    }
                    var versions = versionsByService.GetValueOrDefault(service.Id) ?? new List<ServicePriceVersion>();
                    var turnaroundDays = ServicePriceManager.ResolveAt(versions, today)?.TurnaroundDays ?? service.TurnaroundDays;
                    await _priceManager.SetPriceAsync(service, item.UnitPrice.Value, turnaroundDays, today, DeclareEditNote, versions);
                    changed = true;
                }

                if (changed)
                {
                    updatedCount++;
                }
            }
        }

        return new SaveServiceDeclarationResultDto
        {
            ServiceGroupId = group?.Id,
            CreatedCount = created.Count,
            UpdatedCount = updatedCount,
            DeletedCount = deletedCount,
            LinkedCount = toLink.Count,
            UnlinkedCount = unlinkedCount,
            SkippedCount = skippedMessages.Count,
            SkippedMessages = skippedMessages,
        };
    }

    /// <summary>Tên dịch vụ (chưa xóa) mà các bộ đang thuộc — để bỏ qua tên chính trỏ vào dịch vụ đã xóa</summary>
    private async Task<HashSet<Guid>> LiveServiceGroupIdsAsync(IEnumerable<TestMethodIndicator> services, IEnumerable<ServiceGroupLink> links)
    {
        var ids = services.Where(s => s.ServiceGroupId.HasValue).Select(s => s.ServiceGroupId!.Value)
            .Concat(links.Select(l => l.ServiceGroupId))
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return new HashSet<Guid>();
        }
        return (await _serviceGroupRepository.GetListAsync(g => ids.Contains(g.Id))).Select(g => g.Id).ToHashSet();
    }

    /// <summary>Tên dịch vụ (còn) của bộ: tên chính trước, rồi tên thêm theo thứ tự gắn</summary>
    private static List<Guid> MemberGroupIds(TestMethodIndicator service, IEnumerable<ServiceGroupLink> links, ISet<Guid> liveGroupIds)
        => ServiceGroupMembershipManager
            .GroupIdsOf(service, links.Where(l => l.TestMethodIndicatorId == service.Id).Select(l => l.ServiceGroupId))
            .Where(liveGroupIds.Contains)
            .ToList();

    private async Task ValidateSubcontractorsAsync(IEnumerable<SaveServiceDeclarationItemInput> items)
    {
        var ids = items
            .Where(i => i.IsSubcontract && i.SubcontractorId.HasValue)
            .Select(i => i.SubcontractorId!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }
        var found = await _subcontractorRepository.CountAsync(s => ids.Contains(s.Id));
        if (found != ids.Count)
        {
            throw new UserFriendlyException("Đơn vị nhận thầu không tồn tại hoặc đã bị xóa");
        }
    }
}
