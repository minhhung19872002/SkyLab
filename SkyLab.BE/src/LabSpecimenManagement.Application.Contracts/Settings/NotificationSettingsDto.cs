using LabSpecimenManagement.Notifications;

namespace LabSpecimenManagement.Settings;

/// <summary>Cài đặt thông báo cá nhân: lưu riêng từng tài khoản, chưa đặt thì lấy giá trị chung.</summary>
public class NotificationSettingsDto
{
    public bool EmailEnabled { get; set; } = true;
    public bool NewRequestAlert { get; set; } = true;
    public bool ResultApprovalAlert { get; set; } = true;
    public bool TATWarningAlert { get; set; } = true;
    public bool NCRAlert { get; set; } = true;
    public bool WeeklyReport { get; set; } = false;
    public bool MonthlyReport { get; set; } = true;

    /// <summary>Tần suất hiện popup nhắc việc giữa màn hình (giờ, số nguyên ≥ 1).</summary>
    public int ReminderIntervalHours { get; set; } = NotificationSettingsConsts.DefaultReminderIntervalHours;
}
