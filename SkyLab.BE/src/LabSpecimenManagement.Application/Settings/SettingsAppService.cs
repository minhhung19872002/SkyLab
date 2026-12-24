using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace LabSpecimenManagement.Settings;

[Authorize]
public class SettingsAppService : ApplicationService, ISettingsAppService
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IdentityUserManager _userManager;
    private readonly ISettingManager _settingManager;
    private readonly ISettingProvider _settingProvider;
    private readonly IRepository<Department, Guid> _departmentRepository;

    public SettingsAppService(
        IIdentityUserRepository userRepository,
        IdentityUserManager userManager,
        ISettingManager settingManager,
        ISettingProvider settingProvider,
        IRepository<Department, Guid> departmentRepository)
    {
        _userRepository = userRepository;
        _userManager = userManager;
        _settingManager = settingManager;
        _settingProvider = settingProvider;
        _departmentRepository = departmentRepository;
    }

    #region User Profile

    public async Task<UserProfileDto> GetUserProfileAsync()
    {
        var userId = CurrentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");
        var user = await _userRepository.GetAsync(userId);

        var profile = await LazyServiceProvider.LazyGetRequiredService<UserBranchProfileProvider>().GetAsync(user);
        var departmentId = profile.DepartmentId;
        string? departmentName = null;
        if (departmentId.HasValue)
        {
            var department = await _departmentRepository.FindAsync(departmentId.Value);
            departmentName = department?.Name;
        }

        var fullName = $"{user.Surname} {user.Name}".Trim();

        return new UserProfileDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = string.IsNullOrWhiteSpace(fullName) ? user.UserName ?? string.Empty : fullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Department = departmentName,
            DepartmentId = departmentId,
            Position = profile.Position
        };
    }

    public async Task<UserProfileDto> UpdateUserProfileAsync(UpdateUserProfileDto input)
    {
        var userId = CurrentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");
        var user = await _userRepository.GetAsync(userId);

        // Parse fullName
        if (!string.IsNullOrEmpty(input.FullName))
        {
            var nameParts = input.FullName.Trim().Split(' ', 2);
            user.Surname = nameParts.Length > 1 ? nameParts[0] : string.Empty;
            user.Name = nameParts.Length > 1 ? nameParts[1] : nameParts[0];
        }

        if (!string.IsNullOrEmpty(input.Email))
        {
            await _userManager.SetEmailAsync(user, input.Email);
        }

        if (input.PhoneNumber != null)
        {
            user.SetPhoneNumber(input.PhoneNumber, false);
        }

        await _userManager.UpdateAsync(user);

        return await GetUserProfileAsync();
    }

    public async Task ChangePasswordAsync(ChangePasswordDto input)
    {
        var userId = CurrentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");
        var user = await _userRepository.GetAsync(userId);

        var result = await _userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new ValidationException("password", $"Đổi mật khẩu thất bại: {errors}");
        }
    }

    #endregion

    #region System Settings

    private static readonly string[] SystemSettingNames =
    {
        LabSpecimenManagementSettings.System.LabName,
        LabSpecimenManagementSettings.System.LabCode,
        LabSpecimenManagementSettings.System.Address,
        LabSpecimenManagementSettings.System.DefaultTAT,
        LabSpecimenManagementSettings.System.WorkingDays,
        LabSpecimenManagementSettings.System.Language,
        LabSpecimenManagementSettings.System.Timezone
    };

    private ICurrentBranch CurrentBranch => LazyServiceProvider.LazyGetRequiredService<ICurrentBranch>();
    private IUserBranchAccessProvider BranchAccessProvider => LazyServiceProvider.LazyGetRequiredService<IUserBranchAccessProvider>();
    private IRepository<Branch, Guid> BranchRepository => LazyServiceProvider.LazyGetRequiredService<IRepository<Branch, Guid>>();

    /// <summary>
    /// Cài đặt chung của 1 chi nhánh. Không truyền <paramref name="branchId"/> → chi nhánh đang chọn.
    /// Chế độ "Tất cả chi nhánh" truyền chi nhánh muốn xem (chỉ xem); không truyền → giá trị chung.
    /// </summary>
    public async Task<SystemSettingsDto> GetSystemSettingsAsync(Guid? branchId = null)
    {
        var currentBranchId = GetCurrentSpecificBranchId();
        var targetBranchId = branchId ?? currentBranchId;

        Branch? branch = null;
        if (targetBranchId.HasValue)
        {
            var userId = CurrentUser.Id ?? throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập");
            if (!(await BranchAccessProvider.GetAsync(userId)).CanAccess(targetBranchId.Value))
                throw new ValidationException(BranchConsts.SelectBranchErrorField, "Bạn không có quyền xem cài đặt của chi nhánh này.");

            branch = await BranchRepository.FindAsync(targetBranchId.Value);
        }

        var values = new Dictionary<string, string?>();
        foreach (var name in SystemSettingNames)
        {
            values[name] = targetBranchId.HasValue
                ? await _settingManager.GetOrNullAsync(name, BranchSettingManagementProvider.ProviderName, targetBranchId.Value.ToString())
                : await _settingManager.GetOrNullGlobalAsync(name);
        }

        var workingDaysStr = values[LabSpecimenManagementSettings.System.WorkingDays];
        return new SystemSettingsDto
        {
            LabName = values[LabSpecimenManagementSettings.System.LabName] ?? string.Empty,
            LabCode = values[LabSpecimenManagementSettings.System.LabCode] ?? string.Empty,
            Address = values[LabSpecimenManagementSettings.System.Address] ?? string.Empty,
            DefaultTAT = int.TryParse(values[LabSpecimenManagementSettings.System.DefaultTAT], out var tat) ? tat : 5,
            WorkingDays = string.IsNullOrEmpty(workingDaysStr)
                ? new List<string>()
                : workingDaysStr.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
            Language = values[LabSpecimenManagementSettings.System.Language] ?? "vi",
            Timezone = values[LabSpecimenManagementSettings.System.Timezone] ?? "Asia/Ho_Chi_Minh",
            BranchId = targetBranchId,
            BranchName = branch?.Name,
            IsReadOnly = !currentBranchId.HasValue || currentBranchId != targetBranchId
        };
    }

    /// <summary>Chỉ sửa được cài đặt của chi nhánh đang chọn.</summary>
    [Authorize(LabSpecimenManagementPermissions.Settings.Edit)]
    public async Task<SystemSettingsDto> UpdateSystemSettingsAsync(SystemSettingsDto input)
    {
        var branchId = GetCurrentSpecificBranchId()
            ?? throw new ValidationException(BranchConsts.SelectBranchErrorField,
                "Vui lòng chọn 1 chi nhánh cụ thể để thay đổi cài đặt chung.");

        if (input.BranchId.HasValue && input.BranchId != branchId)
            throw new ValidationException(BranchConsts.SelectBranchErrorField,
                "Chỉ được thay đổi cài đặt của chi nhánh đang chọn.");

        var key = branchId.ToString();
        async Task SetAsync(string name, string? value) =>
            await _settingManager.SetAsync(name, value ?? string.Empty, BranchSettingManagementProvider.ProviderName, key, forceToSet: true);

        var labName = RequireTrimmed(input.LabName, "labName", "Vui lòng nhập tên phòng thí nghiệm");
        var labCode = RequireTrimmed(input.LabCode, "labCode", "Vui lòng nhập mã VILAS");

        await SetAsync(LabSpecimenManagementSettings.System.LabName, labName);
        await SetAsync(LabSpecimenManagementSettings.System.LabCode, labCode);
        await SetAsync(LabSpecimenManagementSettings.System.Address, input.Address);
        await SetAsync(LabSpecimenManagementSettings.System.DefaultTAT, input.DefaultTAT.ToString());
        await SetAsync(LabSpecimenManagementSettings.System.WorkingDays, string.Join(",", input.WorkingDays ?? new List<string>()));
        await SetAsync(LabSpecimenManagementSettings.System.Language, input.Language);
        await SetAsync(LabSpecimenManagementSettings.System.Timezone, input.Timezone);

        return await GetSystemSettingsAsync(branchId);
    }

    private Guid? GetCurrentSpecificBranchId() =>
        CurrentBranch.IsResolved && !CurrentBranch.IsAllBranches ? CurrentBranch.Id : null;

    #endregion

    #region Email Settings

    public async Task<EmailSettingsDto> GetEmailSettingsAsync()
    {
        return new EmailSettingsDto
        {
            SmtpHost = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.SmtpHost) ?? string.Empty,
            SmtpPort = int.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.SmtpPort), out var port) ? port : 587,
            SmtpUsername = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.SmtpUsername) ?? string.Empty,
            SmtpPassword = null, // Don't return password
            EnableSsl = bool.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.EnableSsl), out var ssl) && ssl,
            FromEmail = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.FromEmail) ?? string.Empty,
            FromName = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.FromName) ?? string.Empty
        };
    }

    [Authorize(LabSpecimenManagementPermissions.Settings.Edit)]
    public async Task<EmailSettingsDto> UpdateEmailSettingsAsync(UpdateEmailSettingsDto input)
    {
        var smtpHost = RequireTrimmed(input.SmtpHost, "smtpHost", "Vui lòng nhập SMTP Server");

        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Email.SmtpHost, smtpHost);
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Email.SmtpPort, input.SmtpPort.ToString());
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Email.SmtpUsername, input.SmtpUsername);

        // Only update password if provided
        if (!string.IsNullOrEmpty(input.SmtpPassword))
        {
            await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Email.SmtpPassword, input.SmtpPassword);
        }

        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Email.EnableSsl, input.EnableSsl.ToString().ToLower());
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Email.FromEmail, input.FromEmail);
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Email.FromName, input.FromName);

        return await GetEmailSettingsAsync();
    }

    [Authorize(LabSpecimenManagementPermissions.Settings.Edit)]
    public async Task TestEmailAsync(TestEmailDto input)
    {
        var smtpHost = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.SmtpHost);
        var smtpPortStr = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.SmtpPort);
        var smtpUsername = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.SmtpUsername);
        var smtpPassword = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.SmtpPassword);
        var enableSslStr = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.EnableSsl);
        var fromEmail = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.FromEmail);
        var fromName = await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Email.FromName);

        if (string.IsNullOrEmpty(smtpHost) || string.IsNullOrEmpty(smtpUsername) || string.IsNullOrEmpty(fromEmail))
        {
            throw new ValidationException("smtp", "Vui lòng cấu hình đầy đủ thông tin SMTP trước khi test.");
        }

        var smtpPort = int.TryParse(smtpPortStr, out var port) ? port : 587;
        var enableSsl = bool.TryParse(enableSslStr, out var ssl) && ssl;

        try
        {
            using var client = new SmtpClient(smtpHost, smtpPort)
            {
                Credentials = new NetworkCredential(smtpUsername, smtpPassword),
                EnableSsl = enableSsl
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName ?? "Lab Specimen Management"),
                Subject = "Test Email - Lab Specimen Management",
                Body = @"
                    <h2>Email Test thành công!</h2>
                    <p>Đây là email test từ hệ thống Lab Specimen Management.</p>
                    <p>Nếu bạn nhận được email này, cấu hình SMTP đã hoạt động đúng.</p>
                    <br/>
                    <p><em>Email được gửi tự động, vui lòng không trả lời.</em></p>
                ",
                IsBodyHtml = true
            };
            mailMessage.To.Add(input.ToEmail);

            await client.SendMailAsync(mailMessage);
        }
        catch (Exception ex)
        {
            throw new Common.Exceptions.InvalidOperationException($"Gửi email thất bại: {ex.Message}");
        }
    }

    #endregion

    #region Notification Settings

    // Cài đặt thông báo là cài đặt cá nhân: ISettingProvider đọc giá trị của tài khoản đang đăng nhập,
    // chưa đặt thì lấy giá trị chung rồi tới mặc định; lưu thì chỉ ghi cho tài khoản đó.
    public async Task<NotificationSettingsDto> GetNotificationSettingsAsync()
    {
        async Task<bool> GetBoolAsync(string name) =>
            bool.TryParse(await _settingProvider.GetOrNullAsync(name), out var value) && value;

        return new NotificationSettingsDto
        {
            EmailEnabled = await GetBoolAsync(LabSpecimenManagementSettings.Notification.EmailEnabled),
            NewRequestAlert = await GetBoolAsync(LabSpecimenManagementSettings.Notification.NewRequestAlert),
            ResultApprovalAlert = await GetBoolAsync(LabSpecimenManagementSettings.Notification.ResultApprovalAlert),
            TATWarningAlert = await GetBoolAsync(LabSpecimenManagementSettings.Notification.TATWarningAlert),
            NCRAlert = await GetBoolAsync(LabSpecimenManagementSettings.Notification.NCRAlert),
            WeeklyReport = await GetBoolAsync(LabSpecimenManagementSettings.Notification.WeeklyReport),
            MonthlyReport = await GetBoolAsync(LabSpecimenManagementSettings.Notification.MonthlyReport),
            ReminderIntervalMinutes = ParseReminderIntervalMinutes(
                await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Notification.ReminderIntervalMinutes)),
            // Chưa đặt / giá trị hỏng → bật (mặc định)
            WorkPanelEnabled = !bool.TryParse(
                await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Notification.WorkPanelEnabled),
                out var workPanelEnabled) || workPanelEnabled
        };
    }

    public async Task<NotificationSettingsDto> UpdateNotificationSettingsAsync(NotificationSettingsDto input)
    {
        if (input.ReminderIntervalMinutes < NotificationSettingsConsts.MinReminderIntervalMinutes)
        {
            throw new ValidationException("reminderIntervalMinutes",
                $"Tần suất hiển thị thông báo phải là số nguyên từ {NotificationSettingsConsts.MinReminderIntervalMinutes} phút trở lên");
        }

        async Task SetAsync(string name, string value) =>
            await _settingManager.SetForCurrentUserAsync(name, value, forceToSet: true);
        async Task SetBoolAsync(string name, bool value) => await SetAsync(name, value.ToString().ToLower());

        await SetBoolAsync(LabSpecimenManagementSettings.Notification.EmailEnabled, input.EmailEnabled);
        await SetBoolAsync(LabSpecimenManagementSettings.Notification.NewRequestAlert, input.NewRequestAlert);
        await SetBoolAsync(LabSpecimenManagementSettings.Notification.ResultApprovalAlert, input.ResultApprovalAlert);
        await SetBoolAsync(LabSpecimenManagementSettings.Notification.TATWarningAlert, input.TATWarningAlert);
        await SetBoolAsync(LabSpecimenManagementSettings.Notification.NCRAlert, input.NCRAlert);
        await SetBoolAsync(LabSpecimenManagementSettings.Notification.WeeklyReport, input.WeeklyReport);
        await SetBoolAsync(LabSpecimenManagementSettings.Notification.MonthlyReport, input.MonthlyReport);
        await SetAsync(LabSpecimenManagementSettings.Notification.ReminderIntervalMinutes, input.ReminderIntervalMinutes.ToString(CultureInfo.InvariantCulture));
        await SetBoolAsync(LabSpecimenManagementSettings.Notification.WorkPanelEnabled, input.WorkPanelEnabled);

        return await GetNotificationSettingsAsync();
    }

    // Giá trị lưu hỏng / nhỏ hơn mức tối thiểu → dùng mặc định thay vì để popup hiện liên tục.
    private static int ParseReminderIntervalMinutes(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes) && minutes >= NotificationSettingsConsts.MinReminderIntervalMinutes
            ? minutes
            : NotificationSettingsConsts.DefaultReminderIntervalMinutes;

    #endregion

    #region Security Settings

    public async Task<SecuritySettingsDto> GetSecuritySettingsAsync()
    {
        return new SecuritySettingsDto
        {
            RequireStrongPassword = bool.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Security.RequireStrongPassword), out var strong) && strong,
            SessionTimeout = int.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Security.SessionTimeout), out var timeout) ? timeout : 30,
            MaxLoginAttempts = int.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Security.MaxLoginAttempts), out var attempts) ? attempts : 5,
            LockoutDuration = int.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Security.LockoutDuration), out var lockout) ? lockout : 15,
            PasswordExpiryDays = int.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Security.PasswordExpiryDays), out var expiry) ? expiry : 90,
            TwoFactorEnabled = bool.TryParse(await _settingProvider.GetOrNullAsync(LabSpecimenManagementSettings.Security.TwoFactorEnabled), out var tfa) && tfa
        };
    }

    [Authorize(LabSpecimenManagementPermissions.Settings.Edit)]
    public async Task<SecuritySettingsDto> UpdateSecuritySettingsAsync(SecuritySettingsDto input)
    {
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Security.RequireStrongPassword, input.RequireStrongPassword.ToString().ToLower());
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Security.SessionTimeout, input.SessionTimeout.ToString());
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Security.MaxLoginAttempts, input.MaxLoginAttempts.ToString());
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Security.LockoutDuration, input.LockoutDuration.ToString());
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Security.PasswordExpiryDays, input.PasswordExpiryDays.ToString());
        await _settingManager.SetGlobalAsync(LabSpecimenManagementSettings.Security.TwoFactorEnabled, input.TwoFactorEnabled.ToString().ToLower());

        return await GetSecuritySettingsAsync();
    }

    #endregion

    // Chuỗi toàn khoảng trắng coi như bỏ trống: trim rồi chặn, tránh lưu "   ".
    private static string RequireTrimmed(string? value, string field, string message)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new ValidationException(field, message);
        }
        return trimmed;
    }
}
