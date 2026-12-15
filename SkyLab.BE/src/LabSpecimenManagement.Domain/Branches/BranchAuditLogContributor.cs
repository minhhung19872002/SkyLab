using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;
using Volo.Abp.Data;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Ghi chi nhánh đang làm việc của request vào audit log (cột <see cref="BranchConsts.AuditLogBranchIdPropertyName"/>)
/// để màn Lịch sử thay đổi lọc được theo chi nhánh.
/// Chỉ ghi khi đang ở 1 chi nhánh cụ thể; "Tất cả chi nhánh" / chưa có ngữ cảnh → để trống
/// (log đó chỉ hiện khi xem "Tất cả chi nhánh").
/// </summary>
public class BranchAuditLogContributor : AuditLogContributor
{
    public override void PreContribute(AuditLogContributionContext context)
    {
        var branchId = context.ServiceProvider.GetService<ICurrentBranch>()?.Id;
        if (branchId.HasValue)
        {
            context.AuditInfo.SetProperty(BranchConsts.AuditLogBranchIdPropertyName, branchId.Value);
        }
    }
}
