using System;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.TestRequests;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace LabSpecimenManagement.Notifications;

/// <summary>
/// Xác định chi nhánh của thông báo: theo phiếu / nhiệm vụ được tham chiếu (<see cref="Notification.ReferenceType"/>),
/// không xác định được thì lấy chi nhánh đang chọn; vẫn không có (job nền, chế độ "Tất cả chi nhánh") → null = thông báo chung.
/// </summary>
public class NotificationBranchResolver : DomainService
{
    public const string TestRequestReference = "TestRequest";
    public const string LaboratoryTaskReference = "LaboratoryTask";
    public const string TestingReference = "Testing";
    public const string QualityManagementReference = "QualityManagement";
    /// <summary>Quản lý mẫu: ReferenceId = Id phiếu yêu cầu (HĐ)</summary>
    public const string SampleStorageReference = "SampleStorage";

    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;
    private readonly IRepository<QualityManagementTask, Guid> _qualityTaskRepository;
    private readonly ICurrentBranch _currentBranch;
    private readonly IDataFilter _dataFilter;

    public NotificationBranchResolver(
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IRepository<QualityManagementTask, Guid> qualityTaskRepository,
        ICurrentBranch currentBranch,
        IDataFilter dataFilter)
    {
        _testRequestRepository = testRequestRepository;
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _qualityTaskRepository = qualityTaskRepository;
        _currentBranch = currentBranch;
        _dataFilter = dataFilter;
    }

    public async Task<Guid?> ResolveAsync(string? referenceType, string? referenceId)
    {
        return await FindReferenceBranchAsync(referenceType, referenceId)
               ?? (_currentBranch.IsResolved && !_currentBranch.IsAllBranches ? _currentBranch.Id : null);
    }

    private async Task<Guid?> FindReferenceBranchAsync(string? referenceType, string? referenceId)
    {
        if (string.IsNullOrWhiteSpace(referenceType)
            || !Guid.TryParse(referenceId, out var id)
            || id == Guid.Empty)
        {
            return null;
        }

        // Phiếu có thể thuộc chi nhánh khác chi nhánh đang chọn (vd. job nền) hoặc đã bị xoá.
        using (_dataFilter.Disable<IMultiBranch>())
        using (_dataFilter.Disable<ISoftDelete>())
        {
            return referenceType switch
            {
                TestRequestReference or SampleStorageReference => await FirstBranchIdAsync(
                    (await _testRequestRepository.GetQueryableAsync()).Where(x => x.Id == id).Select(x => x.BranchId)),
                LaboratoryTaskReference or TestingReference => await FirstBranchIdAsync(
                    (await _laboratoryTaskRepository.GetQueryableAsync()).Where(x => x.Id == id).Select(x => x.BranchId)),
                QualityManagementReference => await FirstBranchIdAsync(
                    (await _qualityTaskRepository.GetQueryableAsync()).Where(x => x.Id == id).Select(x => x.BranchId)),
                _ => null
            };
        }
    }

    private Task<Guid?> FirstBranchIdAsync(IQueryable<Guid?> query) => AsyncExecuter.FirstOrDefaultAsync(query);
}
