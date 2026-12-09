using System;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace LabSpecimenManagement.Employees;

/// <summary>
/// Tạo tài khoản nhân viên (họ tên, SĐT, trạng thái, tài khoản tạm thời, mật khẩu nhập tay/tự sinh)
/// và gửi email chào mừng. Dùng chung cho màn Nhân viên và "Tạo nhân viên mới" làm giám đốc chi nhánh.
/// Không phân công chi nhánh: người gọi tự làm.
/// </summary>
public class EmployeeAccountFactory : ITransientDependency
{
    private readonly IdentityUserManager _userManager;
    private readonly IEmailService _emailService;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;

    public ILogger<EmployeeAccountFactory> Logger { get; set; } = NullLogger<EmployeeAccountFactory>.Instance;

    public EmployeeAccountFactory(
        IdentityUserManager userManager,
        IEmailService emailService,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant)
    {
        _userManager = userManager;
        _emailService = emailService;
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
    }

    /// <summary>Tạo user (chưa có phân công). Trả về mật khẩu để gửi email nếu mật khẩu tự sinh.</summary>
    public async Task<(IdentityUser User, string Password)> CreateAsync(CreateEmployeeDto input)
    {
        var nameParts = input.FullName.Trim().Split(' ', 2);
        var surname = nameParts.Length > 1 ? nameParts[0] : string.Empty;
        var name = nameParts.Length > 1 ? nameParts[1] : nameParts[0];

        var user = new IdentityUser(_guidGenerator.Create(), input.Username, input.Email, _currentTenant.Id)
        {
            Name = name,
            Surname = surname
        };
        user.SetPhoneNumber(input.Phone ?? string.Empty, false);
        user.SetIsActive(input.IsActive);

        if (input.IsTemporaryAccount && input.AccountExpirationDate.HasValue)
        {
            user.SetProperty("AccountExpirationDate", VietnamTime.EndOfDayToServerTime(input.AccountExpirationDate.Value));
        }

        string password;
        if (input.UseManualPassword)
        {
            if (string.IsNullOrEmpty(input.Password))
            {
                throw new ValidationException("password", "Vui lòng nhập mật khẩu");
            }

            if (input.Password != input.ConfirmPassword)
            {
                throw new ValidationException("confirmPassword", "Mật khẩu xác nhận không khớp");
            }

            password = input.Password;
        }
        else
        {
            password = GenerateRandomPassword();
        }

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new ValidationException("user", string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        return (user, password);
    }

    /// <summary>Gửi email tài khoản mới (chỉ khi mật khẩu tự sinh). Lỗi gửi mail chỉ ghi log.</summary>
    public async Task SendWelcomeEmailAsync(CreateEmployeeDto input, string password)
    {
        if (input.UseManualPassword)
        {
            return;
        }

        try
        {
            await _emailService.SendAccountCreatedEmailAsync(input.Email, input.FullName, input.Username, password);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Failed to send welcome email to {Email}", input.Email);
        }
    }

    public static string GenerateRandomPassword()
    {
        const string uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lowercase = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "0123456789";
        const string special = "!@#$%^&*";

        var random = new Random();
        var password = new char[12];

        // Ít nhất 1 ký tự mỗi loại
        password[0] = uppercase[random.Next(uppercase.Length)];
        password[1] = lowercase[random.Next(lowercase.Length)];
        password[2] = digits[random.Next(digits.Length)];
        password[3] = special[random.Next(special.Length)];

        var allChars = uppercase + lowercase + digits + special;
        for (var i = 4; i < 12; i++)
        {
            password[i] = allChars[random.Next(allChars.Length)];
        }

        return new string(password.OrderBy(_ => random.Next()).ToArray());
    }
}
