using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LabSpecimenManagement.Branches;

public interface IUserBranchAccessProvider
{
    Task<UserBranchAccess> GetAsync(Guid userId);

    Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync();

    Task ClearUserCacheAsync(Guid userId);

    Task ClearBranchCacheAsync();
}
