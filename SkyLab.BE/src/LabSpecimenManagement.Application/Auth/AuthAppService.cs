using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.TemporaryAccess;
using LabSpecimenManagement.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Users;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace LabSpecimenManagement.Auth;

[RemoteService(IsEnabled = false)]
public class AuthAppService : ApplicationService, IAuthAppService
{
    private readonly IdentityUserManager _userManager;
    private readonly IConfiguration _configuration;
    private readonly IPermissionChecker _permissionChecker;
    private readonly IPermissionManager _permissionManager;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IRepository<TemporaryAccessGrant, Guid> _temporaryAccessRepository;

    private IUserBranchAccessProvider BranchAccessProvider => LazyServiceProvider.LazyGetRequiredService<IUserBranchAccessProvider>();
    private ICurrentBranch CurrentBranch => LazyServiceProvider.LazyGetRequiredService<ICurrentBranch>();
    private BranchUserPermissionManager UserPermissionManager => LazyServiceProvider.LazyGetRequiredService<BranchUserPermissionManager>();

    // Dùng chung một HttpClient cho mọi lần lấy/làm mới token.
    // Tạo mới mỗi request sẽ đốt socket và có lúc không xin được kết nối nữa.
    private static readonly HttpClient TokenHttpClient = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    })
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    public AuthAppService(
        IdentityUserManager userManager,
        IConfiguration configuration,
        IPermissionChecker permissionChecker,
        IPermissionManager permissionManager,
        IPermissionGrantRepository permissionGrantRepository,
        IRepository<Department, Guid> departmentRepository,
        IIdentityRoleRepository roleRepository,
        IHttpContextAccessor httpContextAccessor,
        IRepository<TemporaryAccessGrant, Guid> temporaryAccessRepository)
    {
        _userManager = userManager;
        _configuration = configuration;
        _permissionChecker = permissionChecker;
        _permissionManager = permissionManager;
        _permissionGrantRepository = permissionGrantRepository;
        _departmentRepository = departmentRepository;
        _roleRepository = roleRepository;
        _httpContextAccessor = httpContextAccessor;
        _temporaryAccessRepository = temporaryAccessRepository;
    }

    public async Task<LoginResultDto> LoginAsync(LoginDto input)
    {
        var user = await _userManager.FindByNameAsync(input.UserNameOrEmail)
                   ?? await _userManager.FindByEmailAsync(input.UserNameOrEmail);

        if (user == null)
        {
            return new LoginResultDto
            {
                Success = false,
                ErrorMessage = "Tên đăng nhập hoặc mật khẩu không đúng."
            };
        }

        if (!user.IsActive)
        {
            return new LoginResultDto
            {
                Success = false,
                ErrorMessage = "Tài khoản đã bị vô hiệu hóa."
            };
        }

        // Check account expiration
        var expirationDate = user.GetProperty<DateTime?>("AccountExpirationDate");
        if (expirationDate.HasValue && expirationDate.Value <= DateTime.Now)
        {
            // Auto-deactivate expired account
            user.SetIsActive(false);
            await _userManager.UpdateAsync(user);
            Logger.LogInformation("Auto-deactivated expired account on login attempt: {Username}", user.UserName);

            return new LoginResultDto
            {
                Success = false,
                ErrorMessage = "Tài khoản đã hết hạn sử dụng. Vui lòng liên hệ quản trị viên."
            };
        }

        // Verify password
        var isPasswordValid = await _userManager.CheckPasswordAsync(user, input.Password);
        if (!isPasswordValid)
        {
            return new LoginResultDto
            {
                Success = false,
                ErrorMessage = "Tên đăng nhập hoặc mật khẩu không đúng."
            };
        }

        // Check lockout
        if (await _userManager.IsLockedOutAsync(user))
        {
            return new LoginResultDto
            {
                Success = false,
                ErrorMessage = "Tài khoản đã bị khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau."
            };
        }

        // Check login time window for external temporary accounts (after password verified)
        var isTemporaryExternal = user.GetProperty<bool?>("IsTemporaryExternalAccount");
        if (isTemporaryExternal == true)
        {
            var now = DateTime.Now;
            TemporaryAccessGrant? activeGrant;
            // Lịch trực thuộc 1 chi nhánh; lúc đăng nhập chưa có ngữ cảnh chi nhánh (header cũ có thể còn gửi kèm) → không lọc.
            using (DataFilter.Disable<IMultiBranch>())
            {
                activeGrant = await _temporaryAccessRepository.FirstOrDefaultAsync(
                    g => g.ExternalUserId == user.Id &&
                         g.Status == GrantStatus.Active &&
                         g.StartDate <= now &&
                         g.ExpiryDate >= now);
            }

            if (activeGrant == null)
            {
                return new LoginResultDto
                {
                    Success = false,
                    ErrorMessage = "Tài khoản tạm thời không hoạt động ngoài cửa sổ thời gian được phân công."
                };
            }
        }

        // Get token from OpenIddict
        var tokenResult = await GetTokenAsync(input.UserNameOrEmail, input.Password);

        if (!tokenResult.Success)
        {
            return tokenResult;
        }

        tokenResult.User = await BuildCurrentUserDtoAsync(user, forLogin: true, preferredBranch: input.BranchId);
        return tokenResult;
    }

    public Task LogoutAsync()
    {
        // Client-side should discard the token
        // Server-side token revocation can be implemented if needed
        return Task.CompletedTask;
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync()
    {
        if (CurrentUser.Id == null)
        {
            throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập.");
        }

        var user = await _userManager.GetByIdAsync(CurrentUser.Id.Value);
        return await BuildCurrentUserDtoAsync(user);
    }

    public async Task<CurrentUserDto> UpdateProfileAsync(UpdateProfileDto input)
    {
        if (CurrentUser.Id == null)
        {
            throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập.");
        }

        var user = await _userManager.GetByIdAsync(CurrentUser.Id.Value);

        if (!string.IsNullOrWhiteSpace(input.Name))
        {
            user.Name = input.Name;
        }

        if (!string.IsNullOrWhiteSpace(input.Surname))
        {
            user.Surname = input.Surname;
        }

        if (!string.IsNullOrWhiteSpace(input.PhoneNumber))
        {
            await _userManager.SetPhoneNumberAsync(user, input.PhoneNumber);
        }

        if (!string.IsNullOrWhiteSpace(input.Position))
        {
            user.SetProperty("Position", input.Position);

            // Chức vụ hiển thị lấy theo dòng phân công của chi nhánh đang chọn → cập nhật luôn dòng đó
            var assignmentRepository = LazyServiceProvider.LazyGetRequiredService<IRepository<UserBranchAssignment, Guid>>();
            var rows = await assignmentRepository.GetListAsync(a => a.UserId == user.Id);
            var target = CurrentBranch.IsResolved && !CurrentBranch.IsAllBranches
                ? rows.FirstOrDefault(a => a.BranchId == CurrentBranch.Id) ?? rows.FirstOrDefault(a => a.BranchId == null)
                : rows.FirstOrDefault(a => a.BranchId == null);
            if (target != null)
            {
                target.Position = input.Position.Trim();
                await assignmentRepository.UpdateAsync(target, autoSave: true);
                // Cache phân công chỉ bị xoá khi UoW hoàn tất → xoá ngay để response trả về chức vụ mới
                await BranchAccessProvider.ClearUserCacheAsync(user.Id);
            }
        }

        await _userManager.UpdateAsync(user);

        return await BuildCurrentUserDtoAsync(user);
    }

    public async Task<bool> ChangePasswordAsync(ChangePasswordDto input)
    {
        if (CurrentUser.Id == null)
        {
            throw new Common.Exceptions.UnauthorizedAccessException("Người dùng chưa đăng nhập.");
        }

        var user = await _userManager.GetByIdAsync(CurrentUser.Id.Value);

        var result = await _userManager.ChangePasswordAsync(
            user,
            input.CurrentPassword,
            input.NewPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new ValidationException("password", $"Đổi mật khẩu thất bại: {errors}");
        }

        return true;
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto input)
    {
        var user = await _userManager.FindByEmailAsync(input.Email);

        if (user == null)
        {
            // Don't reveal that user doesn't exist
            return true;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);

        // TODO: Send email with reset token
        // For now, just log the token (in production, send email)
        Logger.LogInformation($"Password reset token for {input.Email}: {token}");

        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto input)
    {
        var user = await _userManager.FindByEmailAsync(input.Email);

        if (user == null)
        {
            throw new Common.Exceptions.EntityNotFoundException("User");
        }

        var result = await _userManager.ResetPasswordAsync(user, input.ResetToken, input.NewPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new ValidationException("password", $"Đặt lại mật khẩu thất bại: {errors}");
        }

        return true;
    }

    public async Task<RegisterResultDto> RegisterAsync(RegisterDto input)
    {
        var existingUser = await _userManager.FindByNameAsync(input.UserName);
        if (existingUser != null)
        {
            return new RegisterResultDto
            {
                Success = false,
                Message = "Tên đăng nhập đã tồn tại.",
                Errors = new List<string> { "Tên đăng nhập đã tồn tại." }
            };
        }

        existingUser = await _userManager.FindByEmailAsync(input.Email);
        if (existingUser != null)
        {
            return new RegisterResultDto
            {
                Success = false,
                Message = "Email đã được sử dụng.",
                Errors = new List<string> { "Email đã được sử dụng." }
            };
        }

        var user = new Volo.Abp.Identity.IdentityUser(
            GuidGenerator.Create(),
            input.UserName,
            input.Email,
            CurrentTenant.Id);

        user.Name = input.Name;
        user.Surname = input.Surname;

        var result = await _userManager.CreateAsync(user, input.Password);

        if (!result.Succeeded)
        {
            return new RegisterResultDto
            {
                Success = false,
                Message = "Đăng ký thất bại.",
                Errors = result.Errors.Select(e => e.Description).ToList()
            };
        }

        if (!string.IsNullOrWhiteSpace(input.PhoneNumber))
        {
            await _userManager.SetPhoneNumberAsync(user, input.PhoneNumber);
        }

        return new RegisterResultDto
        {
            Success = true,
            UserId = user.Id,
            Message = "Đăng ký thành công."
        };
    }

    public async Task<LoginResultDto> RefreshTokenAsync(string refreshToken)
    {
        var clientId = _configuration["AuthServer:ClientId"] ?? "LabSpecimenManagement_App";

        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "grant_type", "refresh_token" },
            { "refresh_token", refreshToken },
            { "client_id", clientId },
            { "scope", "LabSpecimenManagement offline_access" }
        });

        try
        {
            using var tokenRequest = BuildTokenRequest(content);
            var response = await TokenHttpClient.SendAsync(tokenRequest);

            if (!response.IsSuccessStatusCode)
            {
                return new LoginResultDto
                {
                    Success = false,
                    ErrorMessage = "Không thể làm mới token. Vui lòng đăng nhập lại."
                };
            }

            var json = await response.Content.ReadAsStringAsync();
            var tokenResponse = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(json);

            if (tokenResponse == null)
            {
                return new LoginResultDto
                {
                    Success = false,
                    ErrorMessage = "Phản hồi không hợp lệ từ server."
                };
            }

            return new LoginResultDto
            {
                Success = true,
                AccessToken = tokenResponse.GetValueOrDefault("access_token")?.ToString(),
                RefreshToken = tokenResponse.GetValueOrDefault("refresh_token")?.ToString(),
                ExpiresIn = int.TryParse(tokenResponse.GetValueOrDefault("expires_in")?.ToString(), out var exp) ? exp : 3600,
                TokenType = "Bearer"
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error refreshing token");
            return new LoginResultDto
            {
                Success = false,
                ErrorMessage = "Lỗi khi làm mới token."
            };
        }
    }

    #region Private Methods

    private async Task<LoginResultDto> GetTokenAsync(string username, string password)
    {
        var clientId = _configuration["AuthServer:ClientId"] ?? "LabSpecimenManagement_App";

        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "grant_type", "password" },
            { "username", username },
            { "password", password },
            { "client_id", clientId },
            { "scope", "LabSpecimenManagement offline_access" }
        });

        try
        {
            using var tokenRequest = BuildTokenRequest(content);
            var response = await TokenHttpClient.SendAsync(tokenRequest);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Logger.LogWarning($"Token request failed: {errorContent}");

                return new LoginResultDto
                {
                    Success = false,
                    ErrorMessage = "Đăng nhập thất bại. Vui lòng kiểm tra thông tin đăng nhập."
                };
            }

            var json = await response.Content.ReadAsStringAsync();
            var tokenResponse = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(json);

            if (tokenResponse == null)
            {
                return new LoginResultDto
                {
                    Success = false,
                    ErrorMessage = "Phản hồi không hợp lệ từ server."
                };
            }

            return new LoginResultDto
            {
                Success = true,
                AccessToken = tokenResponse.GetValueOrDefault("access_token")?.ToString(),
                RefreshToken = tokenResponse.GetValueOrDefault("refresh_token")?.ToString(),
                ExpiresIn = int.TryParse(tokenResponse.GetValueOrDefault("expires_in")?.ToString(), out var exp) ? exp : 3600,
                TokenType = "Bearer"
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error getting token from {Authority}", GetInternalAuthority());
            return new LoginResultDto
            {
                Success = false,
                ErrorMessage = $"Lỗi kết nối đến server xác thực: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Địa chỉ nội bộ để tự gọi endpoint token của chính process này.
    /// </summary>
    private string GetInternalAuthority()
    {
        return (_configuration["AuthServer:InternalAuthority"] ?? "http://127.0.0.1:5002").TrimEnd('/');
    }

    /// <summary>
    /// Dựng request tới /connect/token đi thẳng vào chính process này thay vì vòng ra
    /// địa chỉ public rồi quay lại qua nginx. Địa chỉ public được giữ lại trong các
    /// header X-Forwarded-* nên OpenIddict vẫn phát token với issuer y như cũ
    /// (vd https://tihelab.vn/) — token cũ của user không bị mất hiệu lực.
    /// </summary>
    private HttpRequestMessage BuildTokenRequest(FormUrlEncodedContent content)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, $"{GetInternalAuthority()}/connect/token")
        {
            Content = content
        };

        var httpRequest = _httpContextAccessor.HttpContext?.Request;
        var publicAuthority = httpRequest != null
            ? $"{httpRequest.Scheme}://{httpRequest.Host}"
            : _configuration["AuthServer:Authority"];

        if (!string.IsNullOrWhiteSpace(publicAuthority)
            && Uri.TryCreate(publicAuthority, UriKind.Absolute, out var publicUri))
        {
            message.Headers.Host = publicUri.Authority;
            message.Headers.TryAddWithoutValidation("X-Forwarded-Proto", publicUri.Scheme);
            message.Headers.TryAddWithoutValidation("X-Forwarded-Host", publicUri.Authority);
            message.Headers.TryAddWithoutValidation("X-Forwarded-For", "127.0.0.1");
        }

        return message;
    }

    /// <param name="forLogin">Đang đăng nhập: bỏ qua ngữ cảnh chi nhánh của request (có thể còn token cũ gửi kèm).</param>
    /// <param name="preferredBranch">Chỉ dùng lúc đăng nhập: chi nhánh dùng lần trước (xem <see cref="UserBranchAccess.ResolveDefault"/>).</param>
    private async Task<CurrentUserDto> BuildCurrentUserDtoAsync(
        Volo.Abp.Identity.IdentityUser user, bool forLogin = false, string? preferredBranch = null)
    {
        var dto = new CurrentUserDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            Name = user.Name,
            Surname = user.Surname,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            TenantId = user.TenantId,
            Position = user.GetProperty<string>("Position")
        };

        // Chi nhánh: request đã qua CurrentBranchMiddleware thì dùng chi nhánh đang chọn,
        // còn lúc đăng nhập (chưa có ngữ cảnh) thì dùng chi nhánh dùng lần trước nếu còn hợp lệ, không thì chi nhánh mặc định.
        var branchAccess = await BranchAccessProvider.GetAsync(user.Id);
        var (branchId, isAllBranches) = !forLogin && CurrentBranch.IsResolved && CurrentUser.Id == user.Id
            ? (CurrentBranch.Id, CurrentBranch.IsAllBranches)
            : branchAccess.ResolveDefault(preferredBranch);

        dto.Branches = branchAccess.AccessibleBranches
            .Select(b => new BranchLookupDto { Id = b.Id, Code = b.Code, Name = b.Name })
            .ToList();
        dto.CanViewAllBranches = branchAccess.CanViewAllBranches;
        dto.IsSystemAdmin = branchAccess.IsSystemAdmin;
        dto.CurrentBranchId = branchId;
        dto.IsAllBranches = isAllBranches;

        // Phòng ban / chức vụ theo dòng phân công của chi nhánh đang chọn, fallback dữ liệu cũ trên user
        var assignment = isAllBranches ? null : branchAccess.FindAssignment(branchId);
        if (!string.IsNullOrWhiteSpace(assignment?.Position))
        {
            dto.Position = assignment.Position;
        }

        var departmentId = assignment?.DepartmentId ?? user.GetProperty<Guid?>("DepartmentId");
        if (departmentId.HasValue)
        {
            dto.DepartmentId = departmentId;
            var department = await _departmentRepository.FindAsync(departmentId.Value);
            dto.DepartmentName = department?.Name;
        }

        // Get UserRole
        dto.UserRole = user.GetProperty<UserRole>("UserRole");

        // Nhóm quyền hiệu lực tại chi nhánh đang chọn (tên nội bộ, để tra quyền đã cấp).
        var roles = branchAccess.GetRoleNames(branchId, isAllBranches);
        // FE chỉ thấy tên hiển thị (bỏ hậu tố chi nhánh), vd. kiểm tra "LabTechnicalManager".
        dto.Roles = roles.Select(BranchRoleNames.ToDisplayName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // Get effective permissions = User Permissions OR Role Permissions
        var permissions = new HashSet<string>();

        // 1. Quyền riêng của nhân viên tại chi nhánh đang chọn (provider "UB"); "Tất cả chi nhánh" = hợp mọi chi nhánh được vào.
        permissions.UnionWith(await UserPermissionManager.GetNamesAsync(
            user.Id, BranchUserPermissions.GetEffectiveBranchIds(branchAccess, branchId, isAllBranches)));

        // 2. Get role permissions (Quyền Role)
        foreach (var role in roles)
        {
            // Thêm role marker để backward compatibility
            permissions.Add($"Role:{BranchRoleNames.ToDisplayName(role)}");

            // Lấy tất cả permissions được grant cho role này
            var grantedPermissions = await _permissionManager.GetAllForRoleAsync(role);
            foreach (var perm in grantedPermissions.Where(p => p.IsGranted))
            {
                permissions.Add(perm.Name);
            }
        }

        dto.Permissions = permissions.ToList();

        return dto;
    }

    #endregion
}
