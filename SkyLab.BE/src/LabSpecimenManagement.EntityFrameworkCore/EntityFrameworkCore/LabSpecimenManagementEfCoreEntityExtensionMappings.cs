using System;
using LabSpecimenManagement.Branches;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging;
using Volo.Abp.Identity;
using Volo.Abp.ObjectExtending;
using Volo.Abp.Threading;

namespace LabSpecimenManagement.EntityFrameworkCore;

public static class LabSpecimenManagementEfCoreEntityExtensionMappings
{
    private static readonly OneTimeRunner OneTimeRunner = new OneTimeRunner();

    public static void Configure()
    {
        LabSpecimenManagementGlobalFeatureConfigurator.Configure();
        LabSpecimenManagementModuleExtensionConfigurator.Configure();

        OneTimeRunner.Run(() =>
        {
                // Chi nhánh của audit log (ghi bởi BranchAuditLogContributor) → cột thật để lọc + index theo thời gian
                ObjectExtensionManager.Instance
                    .MapEfCoreProperty<AuditLog, Guid?>(
                        BranchConsts.AuditLogBranchIdPropertyName,
                        (entityBuilder, _) =>
                        {
                            entityBuilder.HasIndex(BranchConsts.AuditLogBranchIdPropertyName, nameof(AuditLog.ExecutionTime));
                        }
                    );

                /* You can configure extra properties for the
                 * entities defined in the modules used by your application.
                 *
                 * This class can be used to map these extra properties to table fields in the database.
                 *
                 * USE THIS CLASS ONLY TO CONFIGURE EF CORE RELATED MAPPING.
                 * USE LabSpecimenManagementModuleExtensionConfigurator CLASS (in the Domain.Shared project)
                 * FOR A HIGH LEVEL API TO DEFINE EXTRA PROPERTIES TO ENTITIES OF THE USED MODULES
                 *
                 * Example: Map a property to a table field:

                     ObjectExtensionManager.Instance
                         .MapEfCoreProperty<IdentityUser, string>(
                             "MyProperty",
                             (entityBuilder, propertyBuilder) =>
                             {
                                 propertyBuilder.HasMaxLength(128);
                             }
                         );

                 * See the documentation for more:
                 * https://docs.abp.io/en/abp/latest/Customizing-Application-Modules-Extending-Entities
                 */
        });
    }
}
