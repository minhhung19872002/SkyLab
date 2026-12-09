using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;

namespace LabSpecimenManagement.Branches;

/// <summary>Xóa cache phân công/chi nhánh khi dữ liệu thay đổi.</summary>
public class BranchCacheInvalidator :
    ILocalEventHandler<EntityChangedEventData<UserBranchAssignment>>,
    ILocalEventHandler<EntityChangedEventData<Branch>>,
    ITransientDependency
{
    private readonly IUserBranchAccessProvider _accessProvider;

    public BranchCacheInvalidator(IUserBranchAccessProvider accessProvider)
    {
        _accessProvider = accessProvider;
    }

    public Task HandleEventAsync(EntityChangedEventData<UserBranchAssignment> eventData)
        => _accessProvider.ClearUserCacheAsync(eventData.Entity.UserId);

    public Task HandleEventAsync(EntityChangedEventData<Branch> eventData)
        => _accessProvider.ClearBranchCacheAsync();
}
