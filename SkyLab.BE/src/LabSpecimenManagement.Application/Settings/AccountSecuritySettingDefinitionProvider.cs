using Volo.Abp.Account.Settings;
using Volo.Abp.Settings;

namespace LabSpecimenManagement.Settings;

/// <summary>
/// Tắt tự đăng ký tài khoản của ABP (/api/account/register, trang /Account/Register): tài khoản chỉ do quản trị tạo
/// ở màn Nhân viên. Chạy sau provider của module Account nên ghi đè được giá trị mặc định.
/// </summary>
public class AccountSecuritySettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var selfRegistration = context.GetOrNull(AccountSettingNames.IsSelfRegistrationEnabled);
        if (selfRegistration != null)
        {
            selfRegistration.DefaultValue = "false";
            selfRegistration.IsVisibleToClients = false;
        }
    }
}
