using LabSpecimenManagement.Sync;
using LabSpecimenManagement.Sync.Handlers;
using LabSpecimenManagement.Permissions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Account;
using Volo.Abp.Authorization.Permissions;
using System.Threading.Tasks;
using LabSpecimenManagement.MasterData;
using Volo.Abp;
using Volo.Abp.AutoMapper;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace LabSpecimenManagement;

[DependsOn(
    typeof(LabSpecimenManagementDomainModule),
    typeof(AbpAccountApplicationModule),
    typeof(LabSpecimenManagementApplicationContractsModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpSettingManagementApplicationModule)
    )]
public class LabSpecimenManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<LabSpecimenManagementApplicationModule>();
        });

        // Register sync handlers for offline-first functionality
        context.Services.AddTransient<ISyncEntityHandler, TestRequestSyncHandler>();
        context.Services.AddTransient<ISyncEntityHandler, QuotationSyncHandler>();
        context.Services.AddTransient<ISyncEntityHandler, NCRSyncHandler>();
        context.Services.AddTransient<ISyncEntityHandler, SpecimenSyncHandler>();
        context.Services.AddTransient<ISyncEntityHandler, SubcontractorSyncHandler>();
        context.Services.AddTransient<ISyncEntityHandler, EmployeeSyncHandler>();
        context.Services.AddTransient<ISyncEntityHandler, TestResultSyncHandler>();

        // Quyền nghiệp vụ vẫn cho qua ở BE (FE chặn theo quyền); nhóm quyền quản trị (phân quyền, tài khoản,
        // chi nhánh, quyền tạm, cài đặt, audit log, ABP Identity...) kiểm tra thật — xem AdminPermissionChecker.
        context.Services.Replace(ServiceDescriptor.Transient<IPermissionChecker, AdminPermissionChecker>());
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        // Áp giá dịch vụ đến ngày hiệu lực (L2 · Bảng giá theo phiên bản)
        await context.AddBackgroundWorkerAsync<ServicePriceApplyWorker>();
    }
}
