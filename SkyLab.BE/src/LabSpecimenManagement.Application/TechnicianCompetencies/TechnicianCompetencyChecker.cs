using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>
/// Kiểm tra TNV có ủy quyền năng lực còn hiệu lực (chưa thu hồi, chưa hết hạn) cho 1 dòng chỉ tiêu
/// Nền mẫu – Chỉ tiêu – Phương pháp tại chi nhánh đang chọn (lọc chi nhánh tự động).
/// </summary>
public class TechnicianCompetencyChecker : ITransientDependency
{
    private readonly IRepository<TechnicianCompetency, Guid> _competencyRepository;

    public TechnicianCompetencyChecker(IRepository<TechnicianCompetency, Guid> competencyRepository)
    {
        _competencyRepository = competencyRepository;
    }

    public async Task<TechnicianCompetencySet> LoadValidAsync(Guid userId)
    {
        var today = VietnamTime.Today;
        var competencies = await _competencyRepository.GetListAsync(c =>
            c.UserId == userId && !c.IsRevoked && c.ExpiryDate >= today);
        return new TechnicianCompetencySet(competencies);
    }
}

/// <summary>Tập ủy quyền còn hiệu lực của 1 TNV.</summary>
public class TechnicianCompetencySet
{
    private readonly HashSet<(Guid IndicatorId, Guid MethodId)> _pairs = new();
    private readonly HashSet<(Guid? SpecimenTypeId, Guid IndicatorId, Guid MethodId)> _triples = new();
    private readonly HashSet<(Guid IndicatorId, Guid MethodId)> _pairsWithoutSpecimen = new();

    public TechnicianCompetencySet(IEnumerable<TechnicianCompetency> competencies)
    {
        foreach (var c in competencies)
        {
            _pairs.Add((c.IndicatorId, c.TestMethodId));
            _triples.Add((c.SpecimenTypeId, c.IndicatorId, c.TestMethodId));
            if (!c.SpecimenTypeId.HasValue)
            {
                _pairsWithoutSpecimen.Add((c.IndicatorId, c.TestMethodId));
            }
        }
    }

    public bool IsEmpty => _pairs.Count == 0;

    /// <summary>
    /// Dòng chỉ tiêu có được ủy quyền không.
    /// - Chưa có phương pháp → không.
    /// - Chỉ tiêu phụ xét theo chỉ tiêu cha (danh mục năng lực chỉ có chỉ tiêu gốc; con dùng chung PP với cha).
    /// - Nền mẫu: khớp đúng; dòng không nền mẫu khớp mọi nền mẫu, ủy quyền "không nền mẫu" khớp mọi dòng.
    /// </summary>
    public bool Covers(Guid? specimenTypeId, Guid indicatorId, Guid? parentIndicatorId, Guid? methodId)
    {
        if (!methodId.HasValue) return false;

        var key = parentIndicatorId ?? indicatorId;
        if (!specimenTypeId.HasValue)
        {
            return _pairs.Contains((key, methodId.Value));
        }

        return _triples.Contains((specimenTypeId, key, methodId.Value)) ||
               _pairsWithoutSpecimen.Contains((key, methodId.Value));
    }
}
