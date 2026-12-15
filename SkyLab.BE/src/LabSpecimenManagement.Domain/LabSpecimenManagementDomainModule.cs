using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MultiTenancy;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.AuditLogging;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Emailing;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.OpenIddict;
using Volo.Abp.PermissionManagement.Identity;
using Volo.Abp.PermissionManagement.OpenIddict;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace LabSpecimenManagement;

[DependsOn(
    typeof(LabSpecimenManagementDomainSharedModule),
    typeof(AbpAuditLoggingDomainModule),
    typeof(AbpBackgroundJobsDomainModule),
    typeof(AbpFeatureManagementDomainModule),
    typeof(AbpIdentityDomainModule),
    typeof(AbpOpenIddictDomainModule),
    typeof(AbpPermissionManagementDomainOpenIddictModule),
    typeof(AbpPermissionManagementDomainIdentityModule),
    typeof(AbpSettingManagementDomainModule),
    typeof(AbpTenantManagementDomainModule),
    typeof(AbpEmailingModule)
)]
public class LabSpecimenManagementDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("ar", "ar", "العربية"));
            options.Languages.Add(new LanguageInfo("cs", "cs", "Čeština"));
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
            options.Languages.Add(new LanguageInfo("en-GB", "en-GB", "English (UK)"));
            options.Languages.Add(new LanguageInfo("hu", "hu", "Magyar"));
            options.Languages.Add(new LanguageInfo("hr", "hr", "Croatian"));
            options.Languages.Add(new LanguageInfo("fi", "fi", "Finnish"));
            options.Languages.Add(new LanguageInfo("fr", "fr", "Français"));
            options.Languages.Add(new LanguageInfo("hi", "hi", "Hindi"));
            options.Languages.Add(new LanguageInfo("it", "it", "Italiano"));
            options.Languages.Add(new LanguageInfo("pt-BR", "pt-BR", "Português"));
            options.Languages.Add(new LanguageInfo("ru", "ru", "Русский"));
            options.Languages.Add(new LanguageInfo("sk", "sk", "Slovak"));
            options.Languages.Add(new LanguageInfo("tr", "tr", "Türkçe"));
            options.Languages.Add(new LanguageInfo("zh-Hans", "zh-Hans", "简体中文"));
            options.Languages.Add(new LanguageInfo("zh-Hant", "zh-Hant", "繁體中文"));
            options.Languages.Add(new LanguageInfo("de-DE", "de-DE", "Deutsch"));
            options.Languages.Add(new LanguageInfo("es", "es", "Español"));
        });

        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = MultiTenancyConsts.IsEnabled;
        });

        // Nhóm quyền của user được tính theo chi nhánh đang chọn (header X-Branch-Id),
        // không theo role claim (hợp mọi chi nhánh) như mặc định của ABP.
        Configure<AbpPermissionOptions>(options =>
        {
            var index = options.ValueProviders.IndexOf(typeof(RolePermissionValueProvider));
            if (index >= 0)
            {
                options.ValueProviders[index] = typeof(BranchRolePermissionValueProvider);
            }
            else
            {
                options.ValueProviders.Add<BranchRolePermissionValueProvider>();
            }

            // Quyền riêng của nhân viên cũng tách theo chi nhánh (provider "UB" thay "U").
            var userIndex = options.ValueProviders.IndexOf(typeof(UserPermissionValueProvider));
            if (userIndex >= 0)
            {
                options.ValueProviders[userIndex] = typeof(BranchUserPermissionValueProvider);
            }
            else
            {
                options.ValueProviders.Add<BranchUserPermissionValueProvider>();
            }
        });

        // Cài đặt chung (tên PTN, TAT, ngày làm việc...) riêng từng chi nhánh, fallback về giá trị Global.
        Configure<SettingManagementOptions>(options =>
        {
            var globalIndex = options.Providers.IndexOf(typeof(GlobalSettingManagementProvider));
            options.Providers.Insert(globalIndex + 1, typeof(BranchSettingManagementProvider));
        });

        // Ghi lịch sử tạo / sửa / ngừng hoạt động / xóa (mềm) của master data
        Configure<AbpAuditingOptions>(options =>
        {
            options.EntityHistorySelectors.Add(
                new NamedTypeSelector("MasterData", MasterDataHistoryTypes.IsTracked));

            // Gắn chi nhánh đang làm việc vào mỗi log → Lịch sử thay đổi lọc theo chi nhánh
            options.Contributors.Add(new BranchAuditLogContributor());
        });

        // Phân công chi nhánh phải chạy sau cùng: các seeder khác (admin, user mẫu...) tạo user trước,
        // rồi mới gán chi nhánh cho user chưa có phân công.
        PostConfigure<Volo.Abp.Data.AbpDataSeedOptions>(options =>
        {
            options.Contributors.Remove<LabSpecimenManagement.Data.BranchAssignmentDataSeedContributor>();
            options.Contributors.Add<LabSpecimenManagement.Data.BranchAssignmentDataSeedContributor>();
        });

#if DEBUG
        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, NullEmailSender>());
#endif
    }
}
