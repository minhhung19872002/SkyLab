using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.QualityManagement;

/// <summary>
/// In kết quả theo mẫu (BA 2026-12-15): mẫu chỉ được in khi TẤT CẢ chỉ tiêu của mẫu đã được QLCL duyệt.
/// Còn 1 chỉ tiêu chưa QLCL duyệt → mẫu không hiện trong modal In kết quả và API in từ chối.
/// <list type="bullet">
/// <item>Xét mọi chỉ tiêu của mẫu (mọi phòng, kể cả chưa giao việc / chưa gửi QLKT).</item>
/// <item>Bỏ qua dòng cha của combo (cha có chỉ tiêu phụ) — chỉ xét các chỉ tiêu phụ.</item>
/// <item>Bỏ qua chỉ tiêu đã chốt không thử nghiệm (<see cref="LaboratoryTaskIndicator.IsExcludedFromCost()"/>: KH hủy, QLKT từ chối TN đã được KH xác nhận).</item>
/// </list>
/// </summary>
public class SampleResultPrintGuard : ITransientDependency
{
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _laboratoryTaskIndicatorRepository;
    private readonly IRepository<QualityManagementIndicator, Guid> _qualityIndicatorRepository;
    private readonly MasterDataSnapshotService _snapshot;

    public SampleResultPrintGuard(
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        IRepository<LaboratoryTaskIndicator, Guid> laboratoryTaskIndicatorRepository,
        IRepository<QualityManagementIndicator, Guid> qualityIndicatorRepository,
        MasterDataSnapshotService snapshot)
    {
        _sampleRepository = sampleRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _laboratoryTaskIndicatorRepository = laboratoryTaskIndicatorRepository;
        _qualityIndicatorRepository = qualityIndicatorRepository;
        _snapshot = snapshot;
    }

    /// <summary>
    /// Id các mẫu của phiếu yêu cầu còn chỉ tiêu chưa được QLCL duyệt (không được in kết quả).
    /// </summary>
    public async Task<HashSet<Guid>> GetNotReadySampleIdsAsync(Guid testRequestId)
    {
        var samples = await _sampleRepository.GetListAsync(s => s.TestRequestId == testRequestId);
        return await GetNotReadySampleIdsAsync(samples.Select(s => s.Id).ToList());
    }

    /// <summary>
    /// Chặn in khi chỉ tiêu được chọn thuộc mẫu còn chỉ tiêu chưa được QLCL duyệt.
    /// </summary>
    public async Task EnsureSamplesReadyToPrintAsync(IEnumerable<Guid> qualityIndicatorIds)
    {
        var ids = qualityIndicatorIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var labIndicatorIds = (await _qualityIndicatorRepository.GetListAsync(q => ids.Contains(q.Id)))
            .Select(q => q.LaboratoryTaskIndicatorId)
            .Distinct()
            .ToList();
        var sampleIndicatorIds = (await _laboratoryTaskIndicatorRepository.GetListAsync(li => labIndicatorIds.Contains(li.Id)))
            .Select(li => li.TestRequestSampleIndicatorId)
            .Distinct()
            .ToList();
        var sampleIds = (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id)))
            .Select(si => si.TestRequestSampleId)
            .Distinct()
            .ToList();

        var notReadySampleIds = await GetNotReadySampleIdsAsync(sampleIds);
        if (notReadySampleIds.Count == 0)
        {
            return;
        }

        var sampleCodes = (await _sampleRepository.GetListAsync(s => notReadySampleIds.Contains(s.Id)))
            .Select(s => s.SampleCode)
            .OrderBy(code => code)
            .ToList();
        throw new Common.Exceptions.InvalidOperationException(
            $"Không thể in kết quả: mẫu {string.Join(", ", sampleCodes)} còn chỉ tiêu chưa được QLCL duyệt.",
            "indicator");
    }

    private async Task<HashSet<Guid>> GetNotReadySampleIdsAsync(List<Guid> sampleIds)
    {
        var result = new HashSet<Guid>();
        if (sampleIds.Count == 0)
        {
            return result;
        }

        var sampleIndicators = await _sampleIndicatorRepository.GetListAsync(si => sampleIds.Contains(si.TestRequestSampleId));
        if (sampleIndicators.Count == 0)
        {
            return result;
        }

        // Dòng cha của combo: (mẫu, chỉ tiêu cha, phương pháp) có ít nhất 1 chỉ tiêu phụ trong mẫu.
        // 1 chỉ tiêu + cùng PP có nhiều dòng (khác nền mẫu) → chỉ dòng cùng nền mẫu với chỉ tiêu phụ mới là dòng cha.
        var masterIndicatorById = await _snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            sampleIndicators.Select(si => si.IndicatorId));
        var parentRowIds = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(sampleIndicators
            .Select(si => new SubIndicatorParentMatcher.Row(
                si.Id,
                si.TestRequestSampleId,
                si.IndicatorId,
                masterIndicatorById.TryGetValue(si.IndicatorId, out var master) ? master.ParentIndicatorId : null,
                si.TestMethodId,
                si.SpecimenTypeId))
            .ToList());

        var sampleIndicatorIds = sampleIndicators.Select(si => si.Id).ToList();
        var labIndicators = await _laboratoryTaskIndicatorRepository.GetListAsync(
            li => sampleIndicatorIds.Contains(li.TestRequestSampleIndicatorId));
        var labIndicatorsBySampleIndicator = labIndicators.ToLookup(li => li.TestRequestSampleIndicatorId);

        var labIndicatorIds = labIndicators.Select(li => li.Id).ToList();
        var approvedLabIndicatorIds = labIndicatorIds.Count == 0
            ? new HashSet<Guid>()
            : (await _qualityIndicatorRepository.GetListAsync(q =>
                    labIndicatorIds.Contains(q.LaboratoryTaskIndicatorId) &&
                    q.ApprovalStatus == QualityIndicatorApprovalStatus.Approved))
                .Select(q => q.LaboratoryTaskIndicatorId)
                .ToHashSet();

        foreach (var si in sampleIndicators)
        {
            if (result.Contains(si.TestRequestSampleId) ||
                parentRowIds.Contains(si.Id))
            {
                continue;
            }

            var lis = labIndicatorsBySampleIndicator[si.Id].ToList();
            var isApproved = lis.Any(li => approvedLabIndicatorIds.Contains(li.Id));
            var isExcluded = lis.Count > 0 && lis.All(li => li.IsExcludedFromCost());
            if (!isApproved && !isExcluded)
            {
                result.Add(si.TestRequestSampleId);
            }
        }

        return result;
    }
}
