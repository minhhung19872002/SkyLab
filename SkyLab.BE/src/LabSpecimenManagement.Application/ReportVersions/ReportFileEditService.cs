using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.Security.Encryption;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>
/// Save trong trình soạn thảo → ghi đè file đã lưu của phiên bản Đang hiệu lực (không giữ bản gốc) + nhật ký "Chỉnh sửa file"
/// (người sửa + thay đổi phần chữ). Mỗi lượt mở trình soạn thảo chỉ 1 dòng nhật ký: các lần lưu sau cập nhật lại dòng đó,
/// so với nội dung lúc bắt đầu lượt sửa.
/// </summary>
public class ReportFileEditService : IReportFileEditService, ITransientDependency
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(12);
    private static readonly string[] SiblingExtensions = { ".docx", ".pdf" };

    private readonly IRepository<ReportVersion, Guid> _versionRepository;
    private readonly IRepository<ReportVersionLog, Guid> _logRepository;
    private readonly ReportVersionManager _versionManager;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly IAuthorizationService _authorizationService;
    private readonly ICurrentUser _currentUser;
    private readonly IUserNameProvider _userNameProvider;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IPdfConversionService _pdfConversionService;
    private readonly IMemoryCache _memoryCache;
    private readonly byte[] _signingKey;
    private readonly ILogger<ReportFileEditService> _logger;

    public ReportFileEditService(
        IRepository<ReportVersion, Guid> versionRepository,
        IRepository<ReportVersionLog, Guid> logRepository,
        ReportVersionManager versionManager,
        IAsyncQueryableExecuter asyncExecuter,
        IAuthorizationService authorizationService,
        ICurrentUser currentUser,
        IUserNameProvider userNameProvider,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator,
        IPdfConversionService pdfConversionService,
        IMemoryCache memoryCache,
        IOptions<AbpStringEncryptionOptions> encryptionOptions,
        ILogger<ReportFileEditService> logger)
    {
        _versionRepository = versionRepository;
        _logRepository = logRepository;
        _versionManager = versionManager;
        _asyncExecuter = asyncExecuter;
        _authorizationService = authorizationService;
        _currentUser = currentUser;
        _userNameProvider = userNameProvider;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
        _pdfConversionService = pdfConversionService;
        _memoryCache = memoryCache;
        _logger = logger;
        _signingKey = SHA256.HashData(Encoding.UTF8.GetBytes(
            "SkyLab.Wopi.AccessToken:" + (encryptionOptions.Value.DefaultPassPhrase ?? string.Empty)));
    }

    // ===================== Token =====================

    public async Task<WopiAccessToken> CreateAccessTokenAsync(string fileName)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(TokenLifetime);
        var payload = new TokenPayload
        {
            UserId = _currentUser.Id ?? Guid.Empty,
            UserName = _currentUser.Id.HasValue ? await _userNameProvider.GetUserNameAsync(_currentUser.Id) : null,
            FileName = fileName,
            VersionFileId = await FindEditableVersionFileIdAsync(fileName),
            SessionId = Guid.NewGuid(),
            ExpiresAt = expiresAt.ToUnixTimeSeconds(),
        };

        var body = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(payload));
        return new WopiAccessToken
        {
            Token = body + "." + Sign(body),
            ExpiresAtUnixMs = expiresAt.ToUnixTimeMilliseconds(),
        };
    }

    public ReportFileEditUser? GetUser(string? accessToken, string fileName)
    {
        var payload = ReadToken(accessToken, fileName);
        return payload == null || payload.UserId == Guid.Empty
            ? null
            : new ReportFileEditUser { UserId = payload.UserId, UserName = payload.UserName };
    }

    /// <summary>File thuộc phiên bản Đang hiệu lực (theo tên file lưu hoặc bản .docx/.pdf cùng tên) và người mở có quyền In báo cáo.</summary>
    private async Task<Guid?> FindEditableVersionFileIdAsync(string fileName)
    {
        if (!_currentUser.IsAuthenticated) return null;

        var baseName = Path.GetFileNameWithoutExtension(fileName);
        var candidates = SiblingExtensions.Select(ext => baseName + ext).Append(fileName).Distinct().ToList();

        var query = await _versionRepository.WithDetailsAsync(v => v.Files);
        var version = await _asyncExecuter.FirstOrDefaultAsync(query.Where(v =>
            v.Status == ReportVersionStatus.Active && v.Files.Any(f => candidates.Contains(f.StoredFileName))));
        if (version == null) return null;

        if (!await _authorizationService.IsGrantedAsync(LabSpecimenManagementPermissions.TestResults.Print)) return null;

        return version.Files.First(f => candidates.Contains(f.StoredFileName)).Id;
    }

    // ===================== Ghi ngược về phiên bản =====================

    public async Task SaveToReportVersionAsync(string? accessToken, string fileName, string tempFilePath, bool isAutosave)
    {
        var payload = ReadToken(accessToken, fileName);
        if (payload?.VersionFileId == null) return;

        using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        var query = await _versionRepository.WithDetailsAsync(v => v.Files);
        var version = await _asyncExecuter.FirstOrDefaultAsync(query.Where(v => v.Files.Any(f => f.Id == payload.VersionFileId)));
        if (version == null || version.Status != ReportVersionStatus.Active)
        {
            // Phiên bản đã bị thay thế trong lúc đang sửa → chỉ lưu file tạm như trước
            _logger.LogInformation("[ReportFileEdit] Bỏ qua ghi ngược {FileName}: phiên bản không còn hiệu lực", fileName);
            return;
        }

        var file = version.Files.First(f => f.Id == payload.VersionFileId);
        var versionDir = _versionManager.GetVersionDirectory(version.TestRequestId, version.Id);
        var storedBase = Path.Combine(versionDir, Path.GetFileNameWithoutExtension(file.StoredFileName));
        var storedDocx = storedBase + ".docx";

        var session = _memoryCache.Get<EditSession>(SessionKey(payload.SessionId));
        var baseline = session?.Baseline ?? ReportFileTextDiff.ExtractLines(storedDocx);

        Directory.CreateDirectory(versionDir);
        File.Copy(tempFilePath, storedDocx, overwrite: true);

        // Bản .pdf cùng tên (nếu phiên bản có lưu) — tạo lại khi bấm Save / đóng, bỏ qua lần tự lưu để đỡ tải Collabora.
        // FE luôn mở .docx nên PDF cũ còn sót cũng không hiển thị sai.
        var storedPdf = storedBase + ".pdf";
        if (!isAutosave && File.Exists(storedPdf))
        {
            try
            {
                await _pdfConversionService.ConvertDocxToPdfAsync(storedDocx, storedPdf);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[ReportFileEdit] Không tạo lại được PDF cho {File}", storedDocx);
            }
        }

        var changes = ReportFileTextDiff.Compare(baseline, ReportFileTextDiff.ExtractLines(storedDocx));
        var detail = BuildDetail(file, changes);

        ReportVersionLog? log = session != null ? await _logRepository.FindAsync(session.LogId) : null;
        if (log != null)
        {
            log.Detail = detail;
            await _logRepository.UpdateAsync(log);
        }
        else
        {
            log = new ReportVersionLog(_guidGenerator.Create(), version.Id, ReportVersionLogAction.Edited, detail,
                payload.UserName ?? "-")
            {
                // Request từ Collabora không có ngữ cảnh chi nhánh → gán theo phiên bản
                BranchId = version.BranchId,
            };
            await _logRepository.InsertAsync(log);
        }

        await uow.CompleteAsync();

        _memoryCache.Set(SessionKey(payload.SessionId), new EditSession { LogId = log.Id, Baseline = baseline },
            new MemoryCacheEntryOptions { SlidingExpiration = TokenLifetime });
    }

    private static string BuildDetail(ReportVersionFile file, List<string> changes)
    {
        var template = file.TemplateName?.Replace(TemplateConstants.TemplateExtension, string.Empty);
        var label = string.Join(" · ", new[] { template, file.SampleCodes }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var header = string.IsNullOrEmpty(label) ? "Sửa file trong trình soạn thảo" : $"Sửa file {label}";
        return changes.Count == 0
            ? header + ": chỉ đổi định dạng, không đổi nội dung chữ."
            : header + ":\n" + string.Join("\n", changes.Select(c => "• " + c));
    }

    private static string SessionKey(Guid sessionId) => "ReportFileEdit:" + sessionId.ToString("N");

    // ===================== Helpers token =====================

    private TokenPayload? ReadToken(string? accessToken, string fileName)
    {
        if (string.IsNullOrWhiteSpace(accessToken)) return null;
        var parts = accessToken.Split('.');
        if (parts.Length != 2) return null;

        var expected = Encoding.ASCII.GetBytes(Sign(parts[0]));
        if (!CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(parts[1]))) return null;

        try
        {
            var payload = JsonSerializer.Deserialize<TokenPayload>(Base64UrlDecode(parts[0]));
            if (payload == null
                || payload.ExpiresAt < DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                || !string.Equals(payload.FileName, fileName, StringComparison.Ordinal))
            {
                return null;
            }
            return payload;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private string Sign(string body)
    {
        using var hmac = new HMACSHA256(_signingKey);
        return Base64UrlEncode(hmac.ComputeHash(Encoding.ASCII.GetBytes(body)));
    }

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static byte[] Base64UrlDecode(string s)
    {
        var padded = s.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch { 2 => "==", 3 => "=", _ => "" };
        return Convert.FromBase64String(padded);
    }

    private class TokenPayload
    {
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public string FileName { get; set; } = string.Empty;
        public Guid? VersionFileId { get; set; }
        public Guid SessionId { get; set; }
        public long ExpiresAt { get; set; }
    }

    private class EditSession
    {
        public Guid LogId { get; set; }
        public List<string> Baseline { get; set; } = new();
    }
}
