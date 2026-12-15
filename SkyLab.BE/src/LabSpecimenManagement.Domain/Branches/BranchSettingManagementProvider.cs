using Volo.Abp.DependencyInjection;
using Volo.Abp.SettingManagement;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Lưu cài đặt riêng từng chi nhánh trong bảng AbpSettings (ProviderName "B", ProviderKey = id chi nhánh).
/// Đặt ngay sau provider Global → đọc theo chi nhánh mà chưa có giá trị riêng thì lấy giá trị chung.
/// </summary>
public class BranchSettingManagementProvider : SettingManagementProvider, ITransientDependency
{
    public const string ProviderName = "B";

    public override string Name => ProviderName;

    public BranchSettingManagementProvider(ISettingManagementStore settingManagementStore)
        : base(settingManagementStore)
    {
    }
}
