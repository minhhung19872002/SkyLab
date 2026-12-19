using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Users;

namespace LabSpecimenManagement.Testing.BlindCodes;

/// <summary>
/// Quyền xem Số HĐ / Mã mẫu thật của người dùng hiện tại, theo từng công việc (LaboratoryTask).
/// Xem mã thật: Admin, QLKT của phòng, QLKT của công việc, người hỗ trợ công việc, người hỗ trợ phòng còn hạn
/// (những người này vốn đã thấy mã thật ở Quản lý công việc). Còn lại (Thử nghiệm viên) thấy mã che.
/// </summary>
public class BlindCodeScope
{
    private readonly BlindCodeGenerator _generator;
    private readonly bool _isAdmin;
    private readonly HashSet<Guid> _realLabIds;
    private readonly HashSet<Guid> _realTaskIds;

    internal BlindCodeScope(BlindCodeGenerator generator, bool isAdmin, HashSet<Guid> realLabIds, HashSet<Guid> realTaskIds)
    {
        _generator = generator;
        _isAdmin = isAdmin;
        _realLabIds = realLabIds;
        _realTaskIds = realTaskIds;
    }

    /// <summary>Thấy mã thật ở mọi công việc (không cần che gì, giữ được lọc / sắp xếp dưới DB)</summary>
    public bool SeesAllRealCodes => _isAdmin;

    public bool CanSeeRealCodes(Guid laboratoryTaskId, Guid laboratoryId) =>
        _isAdmin || _realLabIds.Contains(laboratoryId) || _realTaskIds.Contains(laboratoryTaskId);

    public string? Contract(Guid laboratoryTaskId, Guid laboratoryId, string? contractNumber) =>
        CanSeeRealCodes(laboratoryTaskId, laboratoryId) ? contractNumber : _generator.Contract(contractNumber);

    public string? Sample(Guid laboratoryTaskId, Guid laboratoryId, string? sampleCode) =>
        CanSeeRealCodes(laboratoryTaskId, laboratoryId) ? sampleCode : _generator.Sample(sampleCode);

    public string Trial(Guid laboratoryTaskId, Guid laboratoryId, string? sampleCode, int trialNo) =>
        CanSeeRealCodes(laboratoryTaskId, laboratoryId)
            ? LaboratoryTaskIndicatorTrial.BuildCode(sampleCode, trialNo)
            : _generator.Trial(sampleCode, trialNo);

    /// <summary>Tìm kiếm không phân biệt hoa thường trên các giá trị đang hiển thị (mã che chứ không phải mã thật)</summary>
    public static bool MatchesSearch(string search, params string?[] displayValues)
    {
        var keyword = search.Trim();
        return displayValues.Any(v => v != null && v.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Nạp <see cref="BlindCodeScope"/> 1 lần cho mỗi instance (1 request của app service)</summary>
public class BlindCodeScopeProvider : ITransientDependency
{
    private readonly BlindCodeGenerator _generator;
    private readonly ICurrentUser _currentUser;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<LaboratoryTaskSupporter, Guid> _taskSupporterRepository;
    private readonly IRepository<LaboratoryDepartmentSupporter, Guid> _departmentSupporterRepository;

    private BlindCodeScope? _scope;

    public BlindCodeScopeProvider(
        BlindCodeGenerator generator,
        ICurrentUser currentUser,
        IAsyncQueryableExecuter asyncExecuter,
        IRepository<Laboratory, Guid> laboratoryRepository,
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<LaboratoryTaskSupporter, Guid> taskSupporterRepository,
        IRepository<LaboratoryDepartmentSupporter, Guid> departmentSupporterRepository)
    {
        _generator = generator;
        _currentUser = currentUser;
        _asyncExecuter = asyncExecuter;
        _laboratoryRepository = laboratoryRepository;
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _taskSupporterRepository = taskSupporterRepository;
        _departmentSupporterRepository = departmentSupporterRepository;
    }

    public async Task<BlindCodeScope> GetAsync()
    {
        return _scope ??= await LoadAsync();
    }

    private async Task<BlindCodeScope> LoadAsync()
    {
        var userId = _currentUser.Id;
        var isAdmin = _currentUser.IsInRole(AppConstants.RoleAdmin);
        if (isAdmin || !userId.HasValue)
        {
            return new BlindCodeScope(_generator, isAdmin, new HashSet<Guid>(), new HashSet<Guid>());
        }

        var uid = userId.Value;

        // QLKT của phòng + người hỗ trợ phòng còn hạn → mọi công việc của phòng
        var realLabIds = (await _laboratoryRepository.GetListAsync(lab => lab.TechnicalManagerIds.Contains(uid)))
            .Select(lab => lab.Id)
            .ToHashSet();
        var now = DateTime.UtcNow;
        realLabIds.UnionWith((await _departmentSupporterRepository.GetListAsync(s => s.UserId == uid && s.ExpirationDate > now))
            .Select(s => s.LaboratoryId));

        // QLKT của công việc + người hỗ trợ công việc
        var taskQuery = await _laboratoryTaskRepository.GetQueryableAsync();
        var realTaskIds = (await _asyncExecuter.ToListAsync(taskQuery
                .Where(t => t.TechnicalManagerIds.Contains(uid))
                .Select(t => t.Id)))
            .ToHashSet();
        realTaskIds.UnionWith((await _taskSupporterRepository.GetListAsync(s => s.UserId == uid))
            .Select(s => s.LaboratoryTaskId));

        return new BlindCodeScope(_generator, false, realLabIds, realTaskIds);
    }
}
