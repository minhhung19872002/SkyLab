using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.PublishedReports;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.TestRequests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>1 file vừa sinh ra trong lần in (nằm trong wwwroot/temp).</summary>
public class GeneratedReportFile
{
    public string FileName { get; set; } = string.Empty;
    public string? TemplateName { get; set; }

    /// <summary>Chỉ tiêu (QualityManagementIndicator) trong file. Null → suy theo <see cref="SampleCodeHint"/> hoặc toàn bộ chỉ tiêu của lần in.</summary>
    public IReadOnlyCollection<Guid>? IndicatorIds { get; set; }

    /// <summary>Mã mẫu của file (khi hàm sinh file chỉ trả mã mẫu, vd in hỗn hợp theo từng mẫu).</summary>
    public string? SampleCodeHint { get; set; }
}

/// <summary>
/// Tạo phiên bản báo cáo mỗi lần "In kết quả" (QLCL + Phiếu yêu cầu), lưu vĩnh viễn file để In lại y chang,
/// chuyển các phiên bản Đang hiệu lực trước đó sang Chờ tiêu hủy.
/// Tách riêng khỏi QualityManagementAppService / TestRequestAppService để 2 bên cùng dùng (QLCL đã inject TestRequestAppService).
/// </summary>
public class ReportVersionManager : ITransientDependency
{
    private static readonly Regex GeneratedPrefixRegex = new("^[0-9a-fA-F]{32}_", RegexOptions.Compiled);
    private static readonly string[] SiblingExtensions = { ".docx", ".pdf" };

    private readonly IRepository<ReportVersion, Guid> _versionRepository;
    private readonly IRepository<ReportVersionLog, Guid> _logRepository;
    private readonly IRepository<QualityManagementTask, Guid> _qualityTaskRepository;
    private readonly IRepository<QualityManagementIndicator, Guid> _qualityIndicatorRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<PublishedReport, Guid> _publishedReportRepository;
    private readonly ReportVersionSnapshotBuilder _snapshotBuilder;
    private readonly IUserNameProvider _userNameProvider;
    private readonly ICurrentUser _currentUser;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ReportVersionManager> _logger;

    public ReportVersionManager(
        IRepository<ReportVersion, Guid> versionRepository,
        IRepository<ReportVersionLog, Guid> logRepository,
        IRepository<QualityManagementTask, Guid> qualityTaskRepository,
        IRepository<QualityManagementIndicator, Guid> qualityIndicatorRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<PublishedReport, Guid> publishedReportRepository,
        ReportVersionSnapshotBuilder snapshotBuilder,
        IUserNameProvider userNameProvider,
        ICurrentUser currentUser,
        IGuidGenerator guidGenerator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager,
        IWebHostEnvironment environment,
        ILogger<ReportVersionManager> logger)
    {
        _versionRepository = versionRepository;
        _logRepository = logRepository;
        _qualityTaskRepository = qualityTaskRepository;
        _qualityIndicatorRepository = qualityIndicatorRepository;
        _testRequestRepository = testRequestRepository;
        _publishedReportRepository = publishedReportRepository;
        _snapshotBuilder = snapshotBuilder;
        _userNameProvider = userNameProvider;
        _currentUser = currentUser;
        _guidGenerator = guidGenerator;
        _clock = clock;
        _unitOfWorkManager = unitOfWorkManager;
        _environment = environment;
        _logger = logger;
    }

    // ===================== Tạo phiên bản khi In kết quả =====================

    /// <summary>
    /// Gọi TRƯỚC khi đánh dấu đã in các chỉ tiêu của lần in hiện tại: phiếu đã từng in trước khi có tính năng
    /// mà chưa có phiên bản nào → ghi nhận V1 "bản in trước khi quản lý phiên bản" (Đang hiệu lực, không có file).
    /// </summary>
    public async Task EnsureLegacyVersionAsync(Guid testRequestId)
    {
        if (await _versionRepository.AnyAsync(v => v.TestRequestId == testRequestId)) return;

        var taskIds = (await _qualityTaskRepository.GetListAsync(t => t.TestRequestId == testRequestId))
            .Select(t => t.Id).ToList();
        if (taskIds.Count == 0) return;

        var printed = await _qualityIndicatorRepository.GetListAsync(i => taskIds.Contains(i.QualityManagementTaskId) && i.IsPrinted);
        if (printed.Count == 0) return;

        var taskId = printed.GroupBy(i => i.QualityManagementTaskId).OrderByDescending(g => g.Count()).First().Key;
        var task = await _qualityTaskRepository.GetAsync(taskId);
        var snapshot = await _snapshotBuilder.BuildAsync(printed.Select(i => i.Id).ToList());

        var lastReport = (await _publishedReportRepository.GetQueryableAsync())
            .Where(r => taskIds.Contains(r.QualityManagementTaskId))
            .OrderByDescending(r => r.CreationTime)
            .FirstOrDefault();
        var printerName = lastReport?.CreatorId != null ? await _userNameProvider.GetUserNameAsync(lastReport.CreatorId) : null;

        var printedAt = printed
            .Select(i => i.LastPrintedDate ?? i.PrintedDate)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .DefaultIfEmpty(lastReport?.CreationTime ?? _clock.Now)
            .Max();

        var version = new ReportVersion(_guidGenerator.Create())
        {
            TestRequestId = testRequestId,
            QualityManagementTaskId = task.Id,
            VersionNumber = 1,
            Code = await BuildCodeAsync(task, 1),
            Status = ReportVersionStatus.Active,
            Source = ReportVersionSource.Legacy,
            IsLegacy = true,
            PrintedAt = printedAt,
            PrinterId = lastReport?.CreatorId,
            PrinterName = printerName,
            SnapshotJson = JsonSerializer.Serialize(snapshot),
        };
        try
        {
            await _versionRepository.InsertAsync(version, autoSave: true);
        }
        catch (Exception ex) when (ex is not Common.Exceptions.BusinessException)
        {
            // 2 lần in cùng lúc trên phiếu cũ → đụng unique index (TestRequestId, VersionNumber)
            _logger.LogWarning(ex, "Ghi nhận phiên bản cũ cho phiếu {TestRequestId} thất bại", testRequestId);
            throw new Common.Exceptions.InvalidOperationException(
                "Phiếu này vừa được in ở nơi khác. Vui lòng tải lại trang rồi in lại.", "reportVersion");
        }

        var sampleCodes = snapshot.Select(s => s.SampleCode).Distinct().ToList();
        await _logRepository.InsertAsync(new ReportVersionLog(
            _guidGenerator.Create(), version.Id, ReportVersionLogAction.LegacyCreated,
            $"Ghi nhận bản in trước khi có quản lý phiên bản: {sampleCodes.Count} mẫu ({string.Join(", ", sampleCodes)}). "
                + "Không có file lưu nên không In lại được.",
            "Hệ thống"), autoSave: true);
    }

    /// <summary>
    /// Bản ghi nhận cũ cho màn danh sách (request GET): chạy UoW riêng, 2 request cùng lúc đụng unique index thì bỏ qua.
    /// </summary>
    public async Task TryEnsureLegacyVersionInNewUowAsync(Guid testRequestId)
    {
        try
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            await EnsureLegacyVersionAsync(testRequestId);
            await uow.CompleteAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không ghi nhận được phiên bản cũ cho phiếu {TestRequestId}", testRequestId);
        }
    }

    /// <summary>
    /// Tạo phiên bản mới cho lần in vừa sinh file. Gọi trong cùng UoW với lần in → in lỗi thì không có phiên bản.
    /// </summary>
    public async Task<ReportVersion> CreateVersionAsync(
        QualityManagementTask task,
        ReportVersionSource source,
        IReadOnlyList<GeneratedReportFile> files,
        IReadOnlyCollection<Guid> indicatorIds,
        string? printNote,
        Guid? vicePresidentId)
    {
        var now = _clock.Now;
        var snapshot = await _snapshotBuilder.BuildAsync(indicatorIds);
        var existing = await _versionRepository.GetListAsync(v => v.TestRequestId == task.TestRequestId);
        var versionNumber = existing.Count == 0 ? 1 : existing.Max(v => v.VersionNumber) + 1;
        var printerName = await _userNameProvider.GetUserNameAsync(_currentUser.Id);

        var version = new ReportVersion(_guidGenerator.Create())
        {
            TestRequestId = task.TestRequestId,
            QualityManagementTaskId = task.Id,
            VersionNumber = versionNumber,
            Code = await BuildCodeAsync(task, versionNumber),
            Status = ReportVersionStatus.Active,
            Source = source,
            IsLegacy = false,
            PrintedAt = now,
            PrinterId = _currentUser.Id,
            PrinterName = printerName,
            PrintNote = printNote,
            VicePresidentId = vicePresidentId,
            VicePresidentName = vicePresidentId.HasValue ? await _userNameProvider.GetUserNameAsync(vicePresidentId) : null,
            SnapshotJson = JsonSerializer.Serialize(snapshot),
        };

        var versionDir = GetVersionDirectory(version.TestRequestId, version.Id);
        try
        {
            var order = 0;
            foreach (var file in files)
            {
                var fileIndicatorIds = ResolveFileIndicatorIds(file, snapshot);
                var items = snapshot.Where(s => fileIndicatorIds.Contains(s.QualityIndicatorId)).ToList();
                var samples = items.GroupBy(s => s.SampleId).Select(g => g.First()).OrderBy(s => s.SampleCode, StringComparer.OrdinalIgnoreCase).ToList();

                var storedName = StoreGeneratedFile(file.FileName, versionDir);
                version.Files.Add(new ReportVersionFile(_guidGenerator.Create(), version.Id)
                {
                    StoredFileName = storedName,
                    TemplateName = file.TemplateName,
                    LaboratoryName = Truncate(string.Join(", ", items.Select(s => s.LaboratoryName).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct()), ReportVersionConsts.MaxNameLength),
                    SampleIds = JsonSerializer.Serialize(samples.Select(s => s.SampleId)),
                    SampleCodes = Truncate(string.Join(", ", samples.Select(s => s.SampleCode)), ReportVersionConsts.MaxSampleCodesLength)
                        ?? file.SampleCodeHint,
                    IndicatorIds = JsonSerializer.Serialize(fileIndicatorIds),
                    SortOrder = order++,
                });
            }

            version.TemplateNames = Truncate(
                string.Join(", ", files.Select(f => f.TemplateName).Where(t => !string.IsNullOrWhiteSpace(t)).Distinct()),
                ReportVersionConsts.MaxTemplateNamesLength);

            // Bản đang hiệu lực trước đó → Chờ tiêu hủy (in nhiều lần: mọi bản trước đều Chờ tiêu hủy)
            foreach (var previous in existing.Where(v => v.Status == ReportVersionStatus.Active))
            {
                previous.Status = ReportVersionStatus.PendingDestruction;
                previous.PendingDestructionAt = now;
                await _versionRepository.UpdateAsync(previous);
                await _logRepository.InsertAsync(new ReportVersionLog(
                    _guidGenerator.Create(), previous.Id, ReportVersionLogAction.MarkedPendingDestruction,
                    $"Chuyển sang Chờ tiêu hủy do in phiên bản mới {version.Code}.", printerName));
            }

            try
            {
                await _versionRepository.InsertAsync(version, autoSave: true);
            }
            catch (Exception ex) when (ex is not Common.Exceptions.BusinessException)
            {
                _logger.LogWarning(ex, "Tạo phiên bản {Code} thất bại", version.Code);
                throw new Common.Exceptions.InvalidOperationException(
                    "Phiếu này vừa được in ở nơi khác. Vui lòng tải lại trang rồi in lại.", "reportVersion");
            }
        }
        catch
        {
            TryDeleteDirectory(versionDir);
            throw;
        }

        var allSampleCodes = snapshot.Select(s => s.SampleCode).Distinct().ToList();
        var detail = $"In {files.Count} file · {allSampleCodes.Count} mẫu ({string.Join(", ", allSampleCodes)})";
        if (!string.IsNullOrWhiteSpace(version.TemplateNames)) detail += $" · Biểu mẫu: {version.TemplateNames}";
        detail += source == ReportVersionSource.TestRequest ? " · In từ Phiếu yêu cầu" : " · In từ Quản lý báo cáo kết quả";
        await _logRepository.InsertAsync(new ReportVersionLog(
            _guidGenerator.Create(), version.Id, ReportVersionLogAction.Created, detail, printerName));

        return version;
    }

    // ===================== File lưu vĩnh viễn =====================

    public string GetVersionDirectory(Guid testRequestId, Guid versionId)
        => Path.Combine(GetStorageRoot(), testRequestId.ToString("N"), versionId.ToString("N"));

    public bool StoredFileExists(ReportVersion version, ReportVersionFile file)
        => File.Exists(Path.Combine(GetVersionDirectory(version.TestRequestId, version.Id), file.StoredFileName));

    /// <summary>
    /// Chép file đã lưu của phiên bản sang temp với tên mới (giống lúc in) để FE mở xem / in như file vừa sinh.
    /// Trả tên file mới trong temp.
    /// </summary>
    public string CopyStoredFileToTemp(ReportVersion version, ReportVersionFile file)
    {
        var versionDir = GetVersionDirectory(version.TestRequestId, version.Id);
        var tempDir = GetTempDirectory();
        Directory.CreateDirectory(tempDir);

        var newPrefix = Guid.NewGuid().ToString("N") + "_";
        var primaryNewName = newPrefix + GeneratedPrefixRegex.Replace(file.StoredFileName, "");
        foreach (var name in GetSiblingNames(file.StoredFileName))
        {
            var source = Path.Combine(versionDir, name);
            if (!File.Exists(source)) continue;
            var target = Path.Combine(tempDir, newPrefix + GeneratedPrefixRegex.Replace(name, ""));
            File.Copy(source, target, overwrite: false);
        }
        return primaryNewName;
    }

    private string StoreGeneratedFile(string generatedFileName, string versionDir)
    {
        var safeName = Path.GetFileName(generatedFileName);
        if (string.IsNullOrWhiteSpace(safeName) || safeName != generatedFileName)
        {
            throw new Common.Exceptions.InvalidOperationException("Tên file kết quả không hợp lệ, không lưu được phiên bản.", "reportVersion");
        }

        var tempDir = GetTempDirectory();
        var source = Path.Combine(tempDir, safeName);
        if (!File.Exists(source))
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Không tìm thấy file kết quả vừa tạo để lưu phiên bản. Vui lòng in lại.", "reportVersion");
        }

        Directory.CreateDirectory(versionDir);
        // Lưu cả bản .docx/.pdf cùng tên (nếu có) để In lại mở được như lúc in
        foreach (var name in GetSiblingNames(safeName))
        {
            var from = Path.Combine(tempDir, name);
            if (File.Exists(from))
            {
                File.Copy(from, Path.Combine(versionDir, name), overwrite: true);
            }
        }
        return safeName;
    }

    private static IEnumerable<string> GetSiblingNames(string fileName)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileName);
        return new[] { fileName }
            .Concat(SiblingExtensions.Select(ext => baseName + ext))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private string GetStorageRoot()
        => Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, ReportVersionConsts.StorageFolder);

    // Cùng cách lấy thư mục temp với ResultFormAppService / ResultFormController
    private string GetTempDirectory() => Path.Combine(_environment.WebRootPath ?? "", "temp");

    private void TryDeleteDirectory(string dir)
    {
        try
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không xoá được thư mục phiên bản lỗi {Dir}", dir);
        }
    }

    // ===================== Helpers =====================

    private static List<Guid> ResolveFileIndicatorIds(GeneratedReportFile file, List<ReportVersionSnapshotItem> snapshot)
    {
        if (file.IndicatorIds != null) return file.IndicatorIds.Distinct().ToList();
        if (!string.IsNullOrWhiteSpace(file.SampleCodeHint))
        {
            var bySample = snapshot.Where(s => string.Equals(s.SampleCode, file.SampleCodeHint, StringComparison.OrdinalIgnoreCase))
                .Select(s => s.QualityIndicatorId).ToList();
            if (bySample.Count > 0) return bySample;
        }
        return snapshot.Select(s => s.QualityIndicatorId).ToList();
    }

    private async Task<string> BuildCodeAsync(QualityManagementTask task, int versionNumber)
    {
        var contract = task.ContractNumber;
        if (string.IsNullOrWhiteSpace(contract))
        {
            contract = (await _testRequestRepository.FindAsync(task.TestRequestId))?.ContractNumber;
        }
        if (string.IsNullOrWhiteSpace(contract)) contract = "KQ";
        var suffix = $"-V{versionNumber}";
        var maxPrefix = ReportVersionConsts.MaxCodeLength - suffix.Length;
        return (contract.Length > maxPrefix ? contract[..maxPrefix] : contract) + suffix;
    }

    private static string? Truncate(string? value, int max)
    {
        if (string.IsNullOrEmpty(value)) return null;
        return value.Length <= max ? value : value[..(max - 1)] + "…";
    }
}
