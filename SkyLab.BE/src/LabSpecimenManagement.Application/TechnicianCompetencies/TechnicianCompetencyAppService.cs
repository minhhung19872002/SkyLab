using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.MasterData;
using Microsoft.AspNetCore.Hosting;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace LabSpecimenManagement.TechnicianCompetencies;

/// <summary>
/// Năng lực thử nghiệm (tab ở Chi tiết nhân viên). Dữ liệu tách theo chi nhánh đang chọn; quyền kiểm tra ở controller.
/// Mỗi mục = 1 bộ Nền mẫu – Chỉ tiêu – Phương pháp lấy từ dịch vụ đang hoạt động của chi nhánh (bỏ chỉ tiêu phụ).
/// Giai đoạn này chỉ ghi nhận, chưa chặn phân công.
/// </summary>
[RemoteService(IsEnabled = false)]
public class TechnicianCompetencyAppService : ApplicationService, ITechnicianCompetencyAppService
{
    private const string EvidenceFolder = "uploads/competency-evidence";
    private const string NoSpecimenTypeName = "(Không nền mẫu)";
    private const string DateFormat = "dd/MM/yyyy";

    private static readonly Dictionary<string, string> EvidenceContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    private readonly IRepository<TechnicianCompetency, Guid> _competencyRepository;
    private readonly IRepository<TechnicianCompetencyHistory, Guid> _historyRepository;
    private readonly IRepository<TechnicianCompetencyProfile, Guid> _profileRepository;
    private readonly IRepository<TestMethodIndicator, Guid> _testMethodIndicatorRepository;
    private readonly IRepository<TestMethod, Guid> _testMethodRepository;
    private readonly IRepository<Indicator, Guid> _indicatorRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly UserBranchProfileProvider _branchProfileProvider;
    private readonly ICurrentBranch _currentBranch;
    private readonly IUserNameProvider _userNameProvider;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public TechnicianCompetencyAppService(
        IRepository<TechnicianCompetency, Guid> competencyRepository,
        IRepository<TechnicianCompetencyHistory, Guid> historyRepository,
        IRepository<TechnicianCompetencyProfile, Guid> profileRepository,
        IRepository<TestMethodIndicator, Guid> testMethodIndicatorRepository,
        IRepository<TestMethod, Guid> testMethodRepository,
        IRepository<Indicator, Guid> indicatorRepository,
        IRepository<SpecimenType, Guid> specimenTypeRepository,
        IIdentityUserRepository userRepository,
        UserBranchProfileProvider branchProfileProvider,
        ICurrentBranch currentBranch,
        IUserNameProvider userNameProvider,
        IWebHostEnvironment webHostEnvironment)
    {
        _competencyRepository = competencyRepository;
        _historyRepository = historyRepository;
        _profileRepository = profileRepository;
        _testMethodIndicatorRepository = testMethodIndicatorRepository;
        _testMethodRepository = testMethodRepository;
        _indicatorRepository = indicatorRepository;
        _specimenTypeRepository = specimenTypeRepository;
        _userRepository = userRepository;
        _branchProfileProvider = branchProfileProvider;
        _currentBranch = currentBranch;
        _userNameProvider = userNameProvider;
        _webHostEnvironment = webHostEnvironment;
    }

    public async Task<TechnicianCompetencyOverviewDto> GetOverviewAsync(Guid userId)
    {
        var user = await _userRepository.GetAsync(userId);

        var competencies = await GetActiveCompetenciesAsync(userId);
        var names = await LoadNamesAsync(competencies.Select(ToKey));
        var profile = await _profileRepository.FirstOrDefaultAsync(p => p.UserId == userId);

        return new TechnicianCompetencyOverviewDto
        {
            IsTechnician = await IsTechnicianAsync(user),
            Items = competencies
                .Select(c => MapToDto(c, names))
                .OrderBy(x => x.SpecimenTypeName)
                .ThenBy(x => x.IndicatorName)
                .ThenBy(x => x.TestMethodName)
                .ToList(),
            Profile = new TechnicianCompetencyProfileDto
            {
                Qualification = profile?.Qualification,
                Experience = profile?.Experience,
                Training = profile?.Training,
            },
        };
    }

    public async Task<List<CompetencyCatalogItemDto>> GetCatalogAsync(Guid userId)
    {
        var catalog = await LoadCatalogAsync();
        var authorized = (await GetActiveCompetenciesAsync(userId)).Select(ToKey).ToHashSet();

        foreach (var item in catalog)
        {
            item.IsAuthorized = authorized.Contains(new TripleKey(item.SpecimenTypeId, item.IndicatorId, item.TestMethodId));
        }

        return catalog;
    }

    public async Task<List<TechnicianCompetencyDto>> CreateManyAsync(Guid userId, CreateTechnicianCompetenciesDto input)
    {
        await EnsureCanManageAsync(userId);

        var keys = (input.Items ?? new List<CompetencyItemKeyDto>())
            .Select(i => new TripleKey(i.SpecimenTypeId, i.IndicatorId, i.TestMethodId))
            .Distinct()
            .ToList();
        if (keys.Count == 0)
        {
            throw new UserFriendlyException("Vui lòng chọn ít nhất 1 chỉ tiêu và phương pháp.");
        }

        var (evaluated, expiry) = NormalizeDates(input.EvaluatedDate, input.ExpiryDate);
        var evidence = NormalizeEvidence(input.EvidenceFileId, input.EvidenceFileName);

        var catalogKeys = (await LoadCatalogAsync())
            .Select(c => new TripleKey(c.SpecimenTypeId, c.IndicatorId, c.TestMethodId))
            .ToHashSet();
        if (keys.Any(k => !catalogKeys.Contains(k)))
        {
            throw new UserFriendlyException("Có mục Nền mẫu – Chỉ tiêu – Phương pháp không còn hoạt động. Vui lòng tải lại danh sách.");
        }

        var existing = (await GetActiveCompetenciesAsync(userId)).Select(ToKey).ToHashSet();
        if (keys.Any(existing.Contains))
        {
            throw new UserFriendlyException(
                "Thử nghiệm viên đã được ủy quyền chỉ tiêu và phương pháp này. Hãy dùng \"Đánh giá lại\" trên dòng đang có.");
        }

        var names = await LoadNamesAsync(keys);
        var detail = $"Ngày đánh giá {FormatDate(evaluated)} · Hết hạn {FormatExpiry(expiry)}";
        var created = new List<TechnicianCompetency>();

        foreach (var key in keys)
        {
            var competency = new TechnicianCompetency(
                GuidGenerator.Create(), userId, key.SpecimenTypeId, key.IndicatorId, key.TestMethodId);
            competency.SetEvaluation(evaluated, expiry);
            competency.SetEvidence(evidence.FileId, evidence.FileName);
            await _competencyRepository.InsertAsync(competency);

            await _historyRepository.InsertAsync(new TechnicianCompetencyHistory(
                GuidGenerator.Create(), competency, TechnicianCompetencyAction.Added, names.ItemName(key), detail));

            created.Add(competency);
        }

        await CurrentUnitOfWork!.SaveChangesAsync();

        return created.Select(c => MapToDto(c, names)).ToList();
    }

    public async Task<TechnicianCompetencyDto> ReevaluateAsync(Guid id, ReevaluateTechnicianCompetencyDto input)
    {
        var competency = await GetActiveCompetencyAsync(id);
        await EnsureCanManageAsync(competency.UserId);

        var (evaluated, expiry) = NormalizeDates(input.EvaluatedDate, input.ExpiryDate);
        var evidence = NormalizeEvidence(input.EvidenceFileId, input.EvidenceFileName);

        var oldExpiry = competency.ExpiryDate;
        competency.SetEvaluation(evaluated, expiry);
        competency.SetEvidence(evidence.FileId, evidence.FileName);
        await _competencyRepository.UpdateAsync(competency);

        var names = await LoadNamesAsync(new[] { ToKey(competency) });
        var detail = $"Ngày đánh giá {FormatDate(evaluated)} · Hết hạn {FormatExpiry(oldExpiry)} → {FormatExpiry(expiry)}";
        await _historyRepository.InsertAsync(new TechnicianCompetencyHistory(
            GuidGenerator.Create(), competency, TechnicianCompetencyAction.Reevaluated, names.ItemName(ToKey(competency)), detail));

        await CurrentUnitOfWork!.SaveChangesAsync();

        return MapToDto(competency, names);
    }

    public async Task RevokeAsync(Guid id, RevokeTechnicianCompetencyDto input)
    {
        var competency = await GetActiveCompetencyAsync(id);
        await EnsureCanManageAsync(competency.UserId);

        var reason = input.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            throw new UserFriendlyException("Vui lòng nhập lý do thu hồi.");
        }
        if (reason.Length > TechnicianCompetencyConsts.MaxReasonLength)
        {
            throw new UserFriendlyException($"Lý do thu hồi tối đa {TechnicianCompetencyConsts.MaxReasonLength} ký tự.");
        }

        competency.Revoke(reason, Clock.Now, CurrentUser.Id);
        await _competencyRepository.UpdateAsync(competency);

        var names = await LoadNamesAsync(new[] { ToKey(competency) });
        await _historyRepository.InsertAsync(new TechnicianCompetencyHistory(
            GuidGenerator.Create(),
            competency,
            TechnicianCompetencyAction.Revoked,
            names.ItemName(ToKey(competency)),
            "Gỡ khỏi danh sách được ủy quyền",
            reason));

        await CurrentUnitOfWork!.SaveChangesAsync();
    }

    public async Task<List<TechnicianCompetencyHistoryDto>> GetHistoryAsync(Guid userId, Guid? competencyId)
    {
        var query = (await _historyRepository.GetQueryableAsync()).Where(h => h.UserId == userId);

        if (competencyId.HasValue)
        {
            // Lọc theo bộ Nền mẫu – Chỉ tiêu – PP (gồm cả các lần ủy quyền trước khi bị thu hồi).
            var competency = await _competencyRepository.GetAsync(competencyId.Value);
            query = query.Where(h =>
                h.SpecimenTypeId == competency.SpecimenTypeId &&
                h.IndicatorId == competency.IndicatorId &&
                h.TestMethodId == competency.TestMethodId);
        }

        var rows = await AsyncExecuter.ToListAsync(query.OrderByDescending(h => h.CreationTime));
        var creatorNames = await _userNameProvider.GetUserNamesAsync(rows.Select(r => r.CreatorId));

        return rows.Select(r => new TechnicianCompetencyHistoryDto
        {
            Id = r.Id,
            CreationTime = r.CreationTime,
            CreatorName = r.CreatorId.HasValue && creatorNames.TryGetValue(r.CreatorId.Value, out var name) ? name : null,
            Action = r.Action,
            ItemName = r.ItemName,
            Detail = r.Detail,
            Reason = r.Reason,
            EvidenceFileId = r.EvidenceFileId,
            EvidenceFileName = r.EvidenceFileName,
        }).ToList();
    }

    public async Task<TechnicianCompetencyProfileDto> UpdateProfileAsync(Guid userId, UpdateTechnicianCompetencyProfileDto input)
    {
        await EnsureCanManageAsync(userId);

        var profile = await _profileRepository.FirstOrDefaultAsync(p => p.UserId == userId);
        var isNew = profile == null;
        profile ??= new TechnicianCompetencyProfile(GuidGenerator.Create(), userId);

        profile.Qualification = NormalizeProfileField(input.Qualification, "Trình độ chuyên môn");
        profile.Experience = NormalizeProfileField(input.Experience, "Kinh nghiệm phòng thử nghiệm");
        profile.Training = NormalizeProfileField(input.Training, "Đào tạo và chứng chỉ chính");

        if (isNew)
        {
            await _profileRepository.InsertAsync(profile, autoSave: true);
        }
        else
        {
            await _profileRepository.UpdateAsync(profile, autoSave: true);
        }

        return new TechnicianCompetencyProfileDto
        {
            Qualification = profile.Qualification,
            Experience = profile.Experience,
            Training = profile.Training,
        };
    }

    public async Task<CompetencyEvidenceUploadResultDto> UploadEvidenceAsync(string fileName, byte[] fileContent)
    {
        EnsureConcreteBranch();

        if (fileContent == null || fileContent.Length == 0)
        {
            throw new UserFriendlyException("Tệp minh chứng trống.");
        }
        if (fileContent.Length > TechnicianCompetencyConsts.MaxEvidenceFileSize)
        {
            throw new UserFriendlyException("Tệp minh chứng tối đa 10 MB.");
        }

        var safeName = Path.GetFileName(fileName ?? string.Empty).Trim();
        var extension = Path.GetExtension(safeName).ToLowerInvariant();
        if (!TechnicianCompetencyConsts.AllowedEvidenceExtensions.Contains(extension))
        {
            throw new UserFriendlyException("Chỉ nhận tệp PDF, Word (.doc, .docx) hoặc Excel (.xls, .xlsx).");
        }
        if (safeName.Length > TechnicianCompetencyConsts.MaxFileNameLength)
        {
            var stem = Path.GetFileNameWithoutExtension(safeName);
            safeName = stem[..(TechnicianCompetencyConsts.MaxFileNameLength - extension.Length)] + extension;
        }

        var fileId = GuidGenerator.Create().ToString("N");
        var folder = GetEvidenceFolderPath();
        Directory.CreateDirectory(folder);
        await File.WriteAllBytesAsync(Path.Combine(folder, fileId + extension), fileContent);

        return new CompetencyEvidenceUploadResultDto
        {
            FileId = fileId,
            FileName = safeName,
            FileSize = fileContent.LongLength,
        };
    }

    public async Task<(Stream? Stream, string FileName, string ContentType)> GetEvidenceAsync(string fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId) || !Guid.TryParseExact(fileId, "N", out _))
        {
            return (null, string.Empty, string.Empty);
        }

        // Chỉ trả tệp đang được dùng ở chi nhánh hiện tại (bộ lọc chi nhánh tự áp lên 2 bảng).
        var fileName =
            (await _competencyRepository.FirstOrDefaultAsync(c => c.EvidenceFileId == fileId))?.EvidenceFileName
            ?? (await _historyRepository.FirstOrDefaultAsync(h => h.EvidenceFileId == fileId))?.EvidenceFileName;
        if (fileName == null)
        {
            return (null, string.Empty, string.Empty);
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var path = Path.Combine(GetEvidenceFolderPath(), fileId + extension);
        if (!EvidenceContentTypes.TryGetValue(extension, out var contentType) || !File.Exists(path))
        {
            return (null, string.Empty, string.Empty);
        }

        return (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read), fileName, contentType);
    }

    #region Private

    private readonly record struct TripleKey(Guid? SpecimenTypeId, Guid IndicatorId, Guid TestMethodId);

    private sealed class NameLookup
    {
        public Dictionary<Guid, string> SpecimenTypes { get; init; } = new();
        public Dictionary<Guid, string> Indicators { get; init; } = new();
        public Dictionary<Guid, string> TestMethods { get; init; } = new();

        public string SpecimenTypeName(Guid? id) =>
            id.HasValue ? SpecimenTypes.GetValueOrDefault(id.Value, string.Empty) : NoSpecimenTypeName;

        public string IndicatorName(Guid id) => Indicators.GetValueOrDefault(id, string.Empty);

        public string TestMethodName(Guid id) => TestMethods.GetValueOrDefault(id, string.Empty);

        public string ItemName(TripleKey key)
        {
            var name = $"{SpecimenTypeName(key.SpecimenTypeId)} · {IndicatorName(key.IndicatorId)} · {TestMethodName(key.TestMethodId)}";
            return name.Length > TechnicianCompetencyConsts.MaxItemNameLength
                ? name[..TechnicianCompetencyConsts.MaxItemNameLength]
                : name;
        }
    }

    private static TripleKey ToKey(TechnicianCompetency c) => new(c.SpecimenTypeId, c.IndicatorId, c.TestMethodId);

    private async Task<List<TechnicianCompetency>> GetActiveCompetenciesAsync(Guid userId)
    {
        return await _competencyRepository.GetListAsync(c => c.UserId == userId && !c.IsRevoked);
    }

    private async Task<TechnicianCompetency> GetActiveCompetencyAsync(Guid id)
    {
        var competency = await _competencyRepository.GetAsync(id);
        if (competency.IsRevoked)
        {
            throw new UserFriendlyException("Ủy quyền này đã bị thu hồi. Vui lòng tải lại danh sách.");
        }
        return competency;
    }

    /// <summary>Các bộ Nền mẫu – Chỉ tiêu – PP từ dịch vụ đang hoạt động (bỏ chỉ tiêu phụ, PP/chỉ tiêu/nền mẫu ngừng hoạt động).</summary>
    private async Task<List<CompetencyCatalogItemDto>> LoadCatalogAsync()
    {
        var tmiQuery = await _testMethodIndicatorRepository.GetQueryableAsync();
        var methodQuery = await _testMethodRepository.GetQueryableAsync();
        var indicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var specimenTypeQuery = await _specimenTypeRepository.GetQueryableAsync();

        var query =
            from tmi in tmiQuery
            join method in methodQuery on tmi.TestMethodId equals method.Id
            join indicator in indicatorQuery on tmi.IndicatorId equals indicator.Id
            join st in specimenTypeQuery on tmi.SpecimenTypeId equals (Guid?)st.Id into specimenTypes
            from specimenType in specimenTypes.DefaultIfEmpty()
            where tmi.IsActive && method.IsActive && indicator.IsActive && indicator.ParentIndicatorId == null
                  && (tmi.SpecimenTypeId == null || (specimenType != null && specimenType.IsActive))
            select new CompetencyCatalogItemDto
            {
                SpecimenTypeId = tmi.SpecimenTypeId,
                SpecimenTypeName = specimenType != null ? specimenType.Name : NoSpecimenTypeName,
                IndicatorId = tmi.IndicatorId,
                IndicatorName = indicator.Name,
                TestMethodId = tmi.TestMethodId,
                TestMethodName = method.Name,
            };

        var rows = await AsyncExecuter.ToListAsync(query);

        return rows
            .DistinctBy(r => new TripleKey(r.SpecimenTypeId, r.IndicatorId, r.TestMethodId))
            .OrderBy(r => r.SpecimenTypeName)
            .ThenBy(r => r.IndicatorName)
            .ThenBy(r => r.TestMethodName)
            .ToList();
    }

    /// <summary>Tên nền mẫu / chỉ tiêu / PP (kể cả mục đã xoá mềm, để dòng cũ vẫn hiện đúng tên).</summary>
    private async Task<NameLookup> LoadNamesAsync(IEnumerable<TripleKey> keys)
    {
        var keyList = keys.ToList();
        var specimenTypeIds = keyList.Where(k => k.SpecimenTypeId.HasValue).Select(k => k.SpecimenTypeId!.Value).Distinct().ToList();
        var indicatorIds = keyList.Select(k => k.IndicatorId).Distinct().ToList();
        var methodIds = keyList.Select(k => k.TestMethodId).Distinct().ToList();

        using (DataFilter.Disable<ISoftDelete>())
        {
            return new NameLookup
            {
                SpecimenTypes = specimenTypeIds.Count == 0
                    ? new()
                    : (await _specimenTypeRepository.GetListAsync(x => specimenTypeIds.Contains(x.Id))).ToDictionary(x => x.Id, x => x.Name),
                Indicators = indicatorIds.Count == 0
                    ? new()
                    : (await _indicatorRepository.GetListAsync(x => indicatorIds.Contains(x.Id))).ToDictionary(x => x.Id, x => x.Name),
                TestMethods = methodIds.Count == 0
                    ? new()
                    : (await _testMethodRepository.GetListAsync(x => methodIds.Contains(x.Id))).ToDictionary(x => x.Id, x => x.Name),
            };
        }
    }

    private static TechnicianCompetencyDto MapToDto(TechnicianCompetency c, NameLookup names)
    {
        return new TechnicianCompetencyDto
        {
            Id = c.Id,
            SpecimenTypeId = c.SpecimenTypeId,
            SpecimenTypeName = names.SpecimenTypeName(c.SpecimenTypeId),
            IndicatorId = c.IndicatorId,
            IndicatorName = names.IndicatorName(c.IndicatorId),
            TestMethodId = c.TestMethodId,
            TestMethodName = names.TestMethodName(c.TestMethodId),
            EvaluatedDate = c.EvaluatedDate,
            ExpiryDate = c.HasNoExpiry ? null : c.ExpiryDate,
            IsExpired = !c.HasNoExpiry && c.ExpiryDate.Date < VietnamTime.Today,
            EvidenceFileId = c.EvidenceFileId,
            EvidenceFileName = c.EvidenceFileName,
        };
    }

    private async Task<bool> IsTechnicianAsync(IdentityUser user)
    {
        if (!IsConcreteBranch)
        {
            return false;
        }

        var profile = await _branchProfileProvider.GetAsync(user);
        return profile.IsMember && string.Equals(
            profile.Position?.Trim(), TechnicianCompetencyConsts.TechnicianPosition, StringComparison.OrdinalIgnoreCase);
    }

    private bool IsConcreteBranch => _currentBranch.IsResolved && !_currentBranch.IsAllBranches && _currentBranch.Id.HasValue;

    private void EnsureConcreteBranch()
    {
        if (!IsConcreteBranch)
        {
            throw new UserFriendlyException("Vui lòng chọn 1 chi nhánh cụ thể để cập nhật năng lực thử nghiệm.");
        }
    }

    private async Task EnsureCanManageAsync(Guid userId)
    {
        EnsureConcreteBranch();

        var user = await _userRepository.GetAsync(userId);
        if (!await IsTechnicianAsync(user))
        {
            throw new UserFriendlyException("Nhân viên không có chức vụ Thử nghiệm viên tại chi nhánh này.");
        }
    }

    private static (DateTime Evaluated, DateTime Expiry) NormalizeDates(DateTime evaluatedDate, DateTime? expiryDate)
    {
        if (evaluatedDate == default)
        {
            throw new UserFriendlyException("Vui lòng chọn ngày đánh giá.");
        }

        var evaluated = evaluatedDate.Date;
        if (!expiryDate.HasValue || expiryDate.Value.Year >= TechnicianCompetencyConsts.NoExpiryDate.Year)
        {
            return (evaluated, TechnicianCompetencyConsts.NoExpiryDate);
        }

        var expiry = expiryDate.Value.Date;
        if (expiry <= evaluated)
        {
            throw new UserFriendlyException("Ngày hết hạn phải sau ngày đánh giá.");
        }

        return (evaluated, expiry);
    }

    private static (string? FileId, string? FileName) NormalizeEvidence(string? fileId, string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileId))
        {
            return (null, null);
        }

        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (!Guid.TryParseExact(fileId.Trim(), "N", out _)
            || !TechnicianCompetencyConsts.AllowedEvidenceExtensions.Contains(Path.GetExtension(name).ToLowerInvariant())
            || name.Length > TechnicianCompetencyConsts.MaxFileNameLength)
        {
            throw new UserFriendlyException("Tệp minh chứng không hợp lệ. Vui lòng đính kèm lại.");
        }

        return (fileId.Trim(), name);
    }

    private static string? NormalizeProfileField(string? value, string label)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }
        if (trimmed.Length > TechnicianCompetencyConsts.MaxProfileFieldLength)
        {
            throw new UserFriendlyException($"{label} tối đa {TechnicianCompetencyConsts.MaxProfileFieldLength} ký tự.");
        }
        return trimmed;
    }

    private static string FormatDate(DateTime date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static string FormatExpiry(DateTime expiry) =>
        expiry.Year >= TechnicianCompetencyConsts.NoExpiryDate.Year ? "Không thời hạn" : FormatDate(expiry);

    private string GetEvidenceFolderPath()
    {
        var root = _webHostEnvironment.WebRootPath ?? _webHostEnvironment.ContentRootPath;
        return Path.Combine(root, EvidenceFolder.Replace('/', Path.DirectorySeparatorChar));
    }

    #endregion
}
