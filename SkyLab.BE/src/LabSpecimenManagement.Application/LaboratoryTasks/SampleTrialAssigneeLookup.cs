using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Tra người thực hiện (TNV) của chỉ tiêu theo phân công mẫu thử — dùng cho Sổ nhận mẫu / thống kê / báo cáo.
/// TNV của 1 chỉ tiêu = những người được phân công ít nhất 1 mẫu thử; dữ liệu cũ chưa có phân công mẫu thử thì dùng TechnicianId.
/// </summary>
public class SampleTrialAssigneeLookup : ITransientDependency
{
    private readonly IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> _assigneeRepository;
    private readonly IRepository<LaboratoryTaskIndicatorTrial, Guid> _trialRepository;
    private readonly IAsyncQueryableExecuter _asyncExecuter;

    public SampleTrialAssigneeLookup(
        IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> assigneeRepository,
        IRepository<LaboratoryTaskIndicatorTrial, Guid> trialRepository,
        IAsyncQueryableExecuter asyncExecuter)
    {
        _assigneeRepository = assigneeRepository;
        _trialRepository = trialRepository;
        _asyncExecuter = asyncExecuter;
    }

    /// <summary>Queryable phân công mẫu thử (để ghép vào truy vấn lọc theo TNV)</summary>
    public Task<IQueryable<LaboratoryTaskIndicatorTrialAssignee>> GetQueryableAsync() =>
        _assigneeRepository.GetQueryableAsync();

    /// <summary>
    /// Người được phân công theo chỉ tiêu (LaboratoryTaskIndicatorId → UserId, không trùng, theo thứ tự mẫu thử).
    /// Chỉ tiêu không có phân công mẫu thử thì không có key.
    /// </summary>
    public async Task<Dictionary<Guid, List<Guid>>> GetAssigneeIdsAsync(IEnumerable<Guid> taskIndicatorIds)
    {
        var ids = taskIndicatorIds.Distinct().ToList();
        var result = new Dictionary<Guid, List<Guid>>();
        if (ids.Count == 0) return result;

        var assigneeQueryable = await _assigneeRepository.GetQueryableAsync();
        var trialQueryable = await _trialRepository.GetQueryableAsync();

        const int chunkSize = 2000;
        for (var i = 0; i < ids.Count; i += chunkSize)
        {
            var chunk = ids.Skip(i).Take(chunkSize).ToList();
            var rows = await _asyncExecuter.ToListAsync(
                from a in assigneeQueryable
                join t in trialQueryable on a.TrialId equals t.Id
                where chunk.Contains(a.LaboratoryTaskIndicatorId)
                select new { a.LaboratoryTaskIndicatorId, a.UserId, t.TrialNo, a.AssignedDate });

            foreach (var g in rows.GroupBy(r => r.LaboratoryTaskIndicatorId))
            {
                result[g.Key] = g
                    .OrderBy(r => r.TrialNo)
                    .ThenBy(r => r.AssignedDate)
                    .Select(r => r.UserId)
                    .Distinct()
                    .ToList();
            }
        }

        return result;
    }

    /// <summary>TNV của chỉ tiêu: người được phân công mẫu thử, không có thì TechnicianId (dữ liệu cũ)</summary>
    public static List<Guid> ResolveTechnicianIds(
        Guid taskIndicatorId,
        Guid? technicianId,
        IReadOnlyDictionary<Guid, List<Guid>> assigneeIdsByIndicator)
    {
        if (assigneeIdsByIndicator.TryGetValue(taskIndicatorId, out var ids) && ids.Count > 0)
            return ids;
        return technicianId.HasValue ? new List<Guid> { technicianId.Value } : new List<Guid>();
    }

    /// <summary>Tên TNV của chỉ tiêu, nối bằng ", "; không có ai thì null</summary>
    public static string? ResolveTechnicianNames(
        Guid taskIndicatorId,
        Guid? technicianId,
        IReadOnlyDictionary<Guid, List<Guid>> assigneeIdsByIndicator,
        IReadOnlyDictionary<Guid, string> userNameMap)
    {
        var names = ResolveTechnicianIds(taskIndicatorId, technicianId, assigneeIdsByIndicator)
            .Select(id => userNameMap.TryGetValue(id, out var name) ? name : null)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .ToList();
        return names.Count > 0 ? string.Join(", ", names) : null;
    }
}
