using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.Dashboard;

/// <summary>
/// Số liệu tiền cho tab Tổng quan (bảng Loại mẫu) và tab Tài chính của "Báo cáo tổng quan".
/// Phạm vi: phiếu tạo trong kỳ (CreationTime, giống thẻ tổng quan), bỏ phiếu Hủy,
/// bỏ mẫu KH hủy, chỉ tiêu KH hủy / từ chối TN đã KH xác nhận không tính tiền
/// (cùng quy tắc với RecalculateTotalCostExcludingCancelledAsync).
/// </summary>
public partial class DashboardAppService
{
    private const string UncategorizedName = "Chưa phân loại";

    private MasterDataSnapshotService Snapshot => LazyServiceProvider.LazyGetRequiredService<MasterDataSnapshotService>();

    private IRepository<LaboratoryTaskIndicator, Guid> LaboratoryTaskIndicatorRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<LaboratoryTaskIndicator, Guid>>();

    private sealed record FinanceRequest(Guid Id, string ContractNumber, string CustomerName, decimal TotalCost);

    private sealed record FinanceSample(Guid Id, Guid TestRequestId, Guid? SpecimenTypeId, string? SpecimenTypeName);

    /// <summary>1 chỉ tiêu tính tiền của 1 mẫu. IndicatorId đã quy về chỉ tiêu cha nếu là chỉ tiêu phụ.</summary>
    private sealed record FinanceLine(Guid RequestId, Guid SampleId, Guid? SpecimenTypeId, Guid IndicatorId, bool IsSubIndicator, decimal Amount);

    private sealed class FinanceData
    {
        public List<FinanceRequest> Requests { get; init; } = new();
        public List<FinanceSample> Samples { get; init; } = new();
        public List<FinanceLine> Lines { get; init; } = new();
        public Dictionary<Guid, string> IndicatorNames { get; init; } = new();
        public Dictionary<Guid, SpecimenType> SpecimenTypes { get; init; } = new();
    }

    private async Task<IQueryable<TestRequest>> GetFinanceRequestQueryAsync(DateTime fromDate, DateTime toDate)
    {
        var from = fromDate.Date;
        var to = toDate.Date.AddDays(1);
        return (await _testRequestRepository.GetQueryableAsync())
            .Where(r => r.Status != TestRequestStatus.Cancelled)
            .Where(r => r.CreationTime >= from && r.CreationTime < to);
    }

    private async Task<FinanceData> LoadFinanceDataAsync(DateTime fromDate, DateTime toDate)
    {
        var requestQuery = await GetFinanceRequestQueryAsync(fromDate, toDate);
        var requests = (await AsyncExecuter.ToListAsync(requestQuery.Select(r => new
            {
                r.Id,
                r.ContractNumber,
                r.RequestNumber,
                r.CustomerName,
                r.TotalCost
            })))
            .Select(r => new FinanceRequest(r.Id, r.ContractNumber ?? r.RequestNumber ?? string.Empty, r.CustomerName ?? string.Empty, r.TotalCost))
            .ToList();

        var requestIds = requestQuery.Select(r => r.Id);
        var sampleQuery = (await _sampleRepository.GetQueryableAsync())
            .Where(s => !s.IsCustomerCancelled && requestIds.Contains(s.TestRequestId));
        var samples = (await AsyncExecuter.ToListAsync(sampleQuery.Select(s => new
            {
                s.Id,
                s.TestRequestId,
                s.SpecimenTypeId,
                s.SpecimenTypeName
            })))
            .Select(s => new FinanceSample(s.Id, s.TestRequestId, s.SpecimenTypeId, s.SpecimenTypeName))
            .ToList();

        var sampleIds = sampleQuery.Select(s => s.Id);
        var sampleIndicatorQuery = (await _indicatorRepository.GetQueryableAsync())
            .Where(i => sampleIds.Contains(i.TestRequestSampleId));
        var sampleIndicators = await AsyncExecuter.ToListAsync(sampleIndicatorQuery.Select(i => new
        {
            i.Id,
            i.TestRequestSampleId,
            i.IndicatorId,
            i.SpecimenTypeId,
            i.UnitPrice,
            i.IndicatorName
        }));

        // Chỉ tiêu KH hủy / từ chối TN đã KH xác nhận → không tính tiền, không đếm
        var sampleIndicatorIds = sampleIndicatorQuery.Select(i => i.Id);
        var excludedIds = (await AsyncExecuter.ToListAsync(
                (await LaboratoryTaskIndicatorRepository.GetQueryableAsync())
                .Where(l => sampleIndicatorIds.Contains(l.TestRequestSampleIndicatorId))
                .Where(l => l.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled
                            || (l.ApprovalStatus == IndicatorApprovalStatus.TestingRejected && l.CustomerConfirmationDate != null))
                .Select(l => l.TestRequestSampleIndicatorId)))
            .ToHashSet();

        var indicatorById = await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(sampleIndicators.Select(i => i.IndicatorId));
        var parentIds = indicatorById.Values
            .Where(i => i.ParentIndicatorId.HasValue)
            .Select(i => i.ParentIndicatorId!.Value)
            .Where(id => !indicatorById.ContainsKey(id))
            .ToList();
        foreach (var parent in await Snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(parentIds))
        {
            indicatorById[parent.Key] = parent.Value;
        }

        var indicatorNames = indicatorById.ToDictionary(x => x.Key, x => x.Value.Name);
        foreach (var si in sampleIndicators.Where(i => !indicatorNames.ContainsKey(i.IndicatorId) && !string.IsNullOrWhiteSpace(i.IndicatorName)))
        {
            indicatorNames[si.IndicatorId] = si.IndicatorName!;
        }

        var sampleById = samples.ToDictionary(s => s.Id);
        var lines = new List<FinanceLine>(sampleIndicators.Count);
        foreach (var si in sampleIndicators)
        {
            if (excludedIds.Contains(si.Id) || !sampleById.TryGetValue(si.TestRequestSampleId, out var sample))
            {
                continue;
            }

            // Chỉ tiêu phụ: giá nằm ở cha → quy tiền (nếu có) về chỉ tiêu cha
            var indicatorId = si.IndicatorId;
            var isSub = false;
            if (indicatorById.TryGetValue(si.IndicatorId, out var master) && master.ParentIndicatorId.HasValue)
            {
                indicatorId = master.ParentIndicatorId.Value;
                isSub = true;
            }

            lines.Add(new FinanceLine(
                sample.TestRequestId,
                sample.Id,
                sample.SpecimenTypeId ?? si.SpecimenTypeId,
                indicatorId,
                isSub,
                si.UnitPrice));
        }

        var specimenTypes = await Snapshot.GetDictionaryIncludingDeletedAsync<SpecimenType>(
            samples.Select(s => s.SpecimenTypeId).Concat(lines.Select(l => l.SpecimenTypeId)));

        return new FinanceData
        {
            Requests = requests,
            Samples = samples,
            Lines = lines,
            IndicatorNames = indicatorNames,
            SpecimenTypes = specimenTypes
        };
    }

    private static string GetSpecimenTypeName(FinanceData data, Guid? specimenTypeId, string? fallback = null)
    {
        if (!specimenTypeId.HasValue)
        {
            return UncategorizedName;
        }

        if (data.SpecimenTypes.TryGetValue(specimenTypeId.Value, out var specimenType))
        {
            return specimenType.Name;
        }

        if (!string.IsNullOrWhiteSpace(fallback))
        {
            return fallback;
        }

        return data.Samples.FirstOrDefault(s => s.SpecimenTypeId == specimenTypeId && !string.IsNullOrWhiteSpace(s.SpecimenTypeName))?.SpecimenTypeName
               ?? UncategorizedName;
    }

    public async Task<List<SampleCategorySummaryDto>> GetSampleCategorySummaryAsync(DateTime fromDate, DateTime toDate)
    {
        var data = await LoadFinanceDataAsync(fromDate, toDate);

        Guid? CategoryOf(Guid? specimenTypeId) =>
            specimenTypeId.HasValue && data.SpecimenTypes.TryGetValue(specimenTypeId.Value, out var st)
                ? st.SampleTypeCategoryId
                : null;

        var categoryIds = data.SpecimenTypes.Values.Select(s => s.SampleTypeCategoryId);
        var categoryById = await Snapshot.GetDictionaryIncludingDeletedAsync<SampleTypeCategory>(categoryIds);

        var linesBySample = data.Lines.ToLookup(l => l.SampleId);

        var result = data.Samples
            .GroupBy(s => CategoryOf(s.SpecimenTypeId))
            .Select(g =>
            {
                var sampleLines = g.SelectMany(s => linesBySample[s.Id]).ToList();
                return new SampleCategorySummaryDto
                {
                    CategoryId = g.Key,
                    CategoryName = g.Key.HasValue && categoryById.TryGetValue(g.Key.Value, out var category)
                        ? category.Name
                        : UncategorizedName,
                    SampleCount = g.Count(),
                    ContractCount = g.Select(s => s.TestRequestId).Distinct().Count(),
                    // Đếm theo chỉ tiêu cha / chỉ tiêu thường (không đếm chỉ tiêu phụ)
                    IndicatorCount = sampleLines.Count(l => !l.IsSubIndicator),
                    TotalAmount = sampleLines.Sum(l => l.Amount)
                };
            })
            .OrderBy(x => x.CategoryId.HasValue ? 0 : 1)
            .ThenByDescending(x => x.SampleCount)
            .ThenBy(x => x.CategoryName)
            .ToList();

        return result;
    }

    public async Task<MoneyBreakdownDto> GetMoneyBreakdownAsync(DateTime fromDate, DateTime toDate)
    {
        var data = await LoadFinanceDataAsync(fromDate, toDate);

        var lines = data.Lines
            .Where(l => l.Amount != 0)
            .GroupBy(l => new { l.RequestId, l.SpecimenTypeId, l.IndicatorId })
            .Select(g => new MoneyBreakdownLineDto
            {
                RequestId = g.Key.RequestId,
                SpecimenTypeId = g.Key.SpecimenTypeId,
                IndicatorId = g.Key.IndicatorId,
                SampleCount = g.Select(l => l.SampleId).Distinct().Count(),
                Amount = g.Sum(l => l.Amount)
            })
            .ToList();

        return new MoneyBreakdownDto
        {
            TotalCost = data.Requests.Sum(r => r.TotalCost),
            Requests = data.Requests
                .Select(r => new MoneyBreakdownRequestDto
                {
                    Id = r.Id,
                    ContractNumber = r.ContractNumber,
                    CustomerName = r.CustomerName,
                    TotalCost = r.TotalCost
                })
                .ToList(),
            SpecimenTypes = lines
                .Select(l => l.SpecimenTypeId)
                .Distinct()
                .Select(id => new MoneyBreakdownNameDto { Id = id, Name = GetSpecimenTypeName(data, id) })
                .ToList(),
            Indicators = lines
                .Select(l => l.IndicatorId)
                .Distinct()
                .Select(id => new MoneyBreakdownNameDto
                {
                    Id = id,
                    Name = data.IndicatorNames.TryGetValue(id, out var name) ? name : "Không xác định"
                })
                .ToList(),
            Lines = lines
        };
    }

    public async Task<ContractRevenuePagedResultDto> GetContractRevenueAsync(
        DateTime fromDate,
        DateTime toDate,
        string? filter,
        int skipCount,
        int maxResultCount)
    {
        var query = await GetFinanceRequestQueryAsync(fromDate, toDate);

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var keyword = filter.Trim().ToLower();
            query = query.Where(r =>
                (r.ContractNumber != null && r.ContractNumber.ToLower().Contains(keyword))
                || (r.RequestNumber != null && r.RequestNumber.ToLower().Contains(keyword))
                || (r.CustomerName != null && r.CustomerName.ToLower().Contains(keyword)));
        }

        var requests = await AsyncExecuter.ToListAsync(query
            .OrderByDescending(r => r.CreationTime)
            .Select(r => new
            {
                r.Id,
                r.ContractNumber,
                r.RequestNumber,
                r.CustomerName,
                r.TotalCost
            }));

        // Doanh thu thực tế = tổng tiền đã thu theo phiếu thu của hợp đồng (không lọc ngày thu)
        var requestIds = query.Select(r => r.Id);
        var receiptQuery = (await _receiptRepository.GetQueryableAsync())
            .Where(rc => requestIds.Contains(rc.TestRequestId));
        var paymentQuery = await _paymentHistoryRepository.GetQueryableAsync();
        var paidByRequest = (await AsyncExecuter.ToListAsync(
                from p in paymentQuery
                join rc in receiptQuery on p.ReceiptId equals rc.Id
                group p by rc.TestRequestId
                into g
                select new { TestRequestId = g.Key, Amount = g.Sum(x => x.Amount) }))
            .ToDictionary(x => x.TestRequestId, x => x.Amount);

        var items = requests
            .Skip(Math.Max(0, skipCount))
            .Take(Math.Clamp(maxResultCount, 1, 200))
            .Select(r => new ContractRevenueDto
            {
                Id = r.Id,
                ContractNumber = r.ContractNumber ?? r.RequestNumber ?? string.Empty,
                CustomerName = r.CustomerName ?? string.Empty,
                TotalCost = r.TotalCost,
                PaidAmount = paidByRequest.TryGetValue(r.Id, out var paid) ? paid : 0m
            })
            .ToList();

        return new ContractRevenuePagedResultDto
        {
            Items = items,
            TotalCount = requests.Count,
            SumTotalCost = requests.Sum(r => r.TotalCost),
            SumPaidAmount = paidByRequest.Values.Sum()
        };
    }
}
