using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.TestRequests;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>
/// Tab "Quản lý phiên bản báo cáo": danh sách, lịch sử (thay đổi so với bản trước + nhật ký), tiêu hủy, In lại.
/// In / In lại / Tiêu hủy dùng chung quyền "In báo cáo" (TestResults.Print).
/// </summary>
[Authorize]
public class ReportVersionAppService : ApplicationService, IReportVersionAppService
{
    private readonly IRepository<ReportVersion, Guid> _versionRepository;
    private readonly IRepository<ReportVersionLog, Guid> _logRepository;
    private readonly IRepository<QualityManagementTask, Guid> _qualityTaskRepository;
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly ReportVersionManager _versionManager;
    private readonly IUserNameProvider _userNameProvider;

    public ReportVersionAppService(
        IRepository<ReportVersion, Guid> versionRepository,
        IRepository<ReportVersionLog, Guid> logRepository,
        IRepository<QualityManagementTask, Guid> qualityTaskRepository,
        IRepository<TestRequest, Guid> testRequestRepository,
        ReportVersionManager versionManager,
        IUserNameProvider userNameProvider)
    {
        _versionRepository = versionRepository;
        _logRepository = logRepository;
        _qualityTaskRepository = qualityTaskRepository;
        _testRequestRepository = testRequestRepository;
        _versionManager = versionManager;
        _userNameProvider = userNameProvider;
    }

    public async Task<ReportVersionListDto> GetListByTaskAsync(Guid qualityTaskId)
    {
        var task = await _qualityTaskRepository.GetAsync(qualityTaskId);

        await _versionManager.TryEnsureLegacyVersionInNewUowAsync(task.TestRequestId);

        var versions = await LoadVersionsWithFilesAsync(task.TestRequestId);
        var items = versions
            .OrderByDescending(v => v.VersionNumber)
            .Select(MapToDto)
            .ToList();

        return new ReportVersionListDto
        {
            Items = items,
            ActiveCount = items.Count(v => v.Status == ReportVersionStatus.Active),
            PendingDestructionCount = items.Count(v => v.Status == ReportVersionStatus.PendingDestruction),
            DestroyedCount = items.Count(v => v.Status == ReportVersionStatus.Destroyed),
        };
    }

    public async Task<ReportVersionHistoryDto> GetHistoryAsync(Guid id)
    {
        var version = await GetVersionWithFilesAsync(id);
        var siblings = await _versionRepository.GetListAsync(v => v.TestRequestId == version.TestRequestId);
        var previous = siblings
            .Where(v => v.VersionNumber < version.VersionNumber)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefault();

        // Nhật ký xuyên suốt cả báo cáo (mọi phiên bản của phiếu), mới nhất ở trên.
        var versionById = siblings.ToDictionary(v => v.Id);
        var versionIds = versionById.Keys.ToList();
        var logs = (await _logRepository.GetListAsync(l => versionIds.Contains(l.ReportVersionId)))
            .Select(l => new { Log = l, Version = versionById[l.ReportVersionId] })
            .OrderByDescending(x => x.Log.CreationTime)
            .ThenByDescending(x => x.Version.VersionNumber)
            .Select(x => new ReportVersionLogDto
            {
                Id = x.Log.Id,
                ReportVersionId = x.Version.Id,
                VersionNumber = x.Version.VersionNumber,
                VersionCode = x.Version.Code,
                Action = x.Log.Action,
                Detail = x.Log.Detail,
                CreatorName = x.Log.CreatorName,
                CreationTime = x.Log.CreationTime,
            })
            .ToList();

        return new ReportVersionHistoryDto
        {
            Version = MapToDto(version),
            PreviousVersionCode = previous?.Code,
            PreviousIsLegacy = previous?.IsLegacy ?? false,
            Changes = previous == null ? new List<ReportVersionChangeDto>() : ReportVersionDiff.Compare(previous, version),
            Logs = logs,
        };
    }

    [Authorize(LabSpecimenManagementPermissions.TestResults.Print)]
    public async Task<ReportVersionDto> DestroyAsync(Guid id)
    {
        var version = await GetVersionWithFilesAsync(id);
        if (version.Status != ReportVersionStatus.PendingDestruction)
        {
            throw new Common.Exceptions.InvalidOperationException(
                version.Status == ReportVersionStatus.Destroyed
                    ? $"Phiên bản {version.Code} đã được tiêu hủy trước đó."
                    : $"Phiên bản {version.Code} đang hiệu lực, không tiêu hủy được.",
                "reportVersion");
        }

        var userName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);
        version.Status = ReportVersionStatus.Destroyed;
        version.DestroyedAt = Clock.Now;
        version.DestroyedById = CurrentUser.Id;
        version.DestroyedByName = userName;
        await _versionRepository.UpdateAsync(version);
        await _logRepository.InsertAsync(new ReportVersionLog(
            GuidGenerator.Create(), version.Id, ReportVersionLogAction.Destroyed,
            "Xác nhận đã tiêu hủy phiên bản.", userName));

        return MapToDto(version);
    }

    /// <summary>
    /// Khung "Việc cần làm": phiếu còn phiên bản Chờ tiêu hủy (lọc chi nhánh tự động qua IMultiBranch).
    /// Bỏ phiếu đã xóa / task QLCL đã xóa (không mở được màn tiêu hủy). Cũ nhất lên trước.
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.TestResults.Print)]
    public async Task<List<PendingDestructionSummaryDto>> GetPendingDestructionSummaryAsync()
    {
        var pending = await AsyncExecuter.ToListAsync(
            (await _versionRepository.GetQueryableAsync())
                .Where(v => v.Status == ReportVersionStatus.PendingDestruction)
                .Select(v => new { v.TestRequestId, v.QualityManagementTaskId, v.PendingDestructionAt, v.PrintedAt }));
        if (pending.Count == 0) return new List<PendingDestructionSummaryDto>();

        var testRequestIds = pending.Select(v => v.TestRequestId).Distinct().ToList();
        var taskIds = pending.Select(v => v.QualityManagementTaskId).Distinct().ToList();

        var testRequests = (await AsyncExecuter.ToListAsync(
                (await _testRequestRepository.GetQueryableAsync())
                    .Where(t => testRequestIds.Contains(t.Id))
                    .Select(t => new { t.Id, t.ContractNumber, t.RequestNumber, t.CustomerName })))
            .ToDictionary(t => t.Id);
        var existingTaskIds = (await AsyncExecuter.ToListAsync(
                (await _qualityTaskRepository.GetQueryableAsync())
                    .Where(t => taskIds.Contains(t.Id))
                    .Select(t => t.Id)))
            .ToHashSet();

        var result = new List<PendingDestructionSummaryDto>();
        foreach (var group in pending.GroupBy(v => v.TestRequestId))
        {
            if (!testRequests.TryGetValue(group.Key, out var testRequest)) continue;

            // Task của phiên bản Chờ tiêu hủy mới nhất mà còn tồn tại
            var taskId = group
                .OrderByDescending(v => v.PrintedAt)
                .Select(v => v.QualityManagementTaskId)
                .FirstOrDefault(existingTaskIds.Contains);
            if (taskId == Guid.Empty) continue;

            result.Add(new PendingDestructionSummaryDto
            {
                TestRequestId = group.Key,
                QualityManagementTaskId = taskId,
                ContractNumber = testRequest.ContractNumber ?? testRequest.RequestNumber ?? string.Empty,
                CustomerName = testRequest.CustomerName,
                PendingCount = group.Count(),
                OldestPendingAt = group.Min(v => v.PendingDestructionAt ?? v.PrintedAt),
            });
        }

        return result.OrderBy(r => r.OldestPendingAt).ToList();
    }

    [Authorize(LabSpecimenManagementPermissions.TestResults.Print)]
    public async Task<PrintMultiResultOutputDto> ReprintAsync(Guid id, ReprintReportVersionInput input)
    {
        var version = await GetVersionWithFilesAsync(id);
        if (version.Status != ReportVersionStatus.Active)
        {
            throw new Common.Exceptions.InvalidOperationException(
                $"Chỉ In lại được phiên bản đang hiệu lực. {version.Code} đã có phiên bản mới hơn.", "reportVersion");
        }
        if (version.IsLegacy || version.Files.Count == 0)
        {
            throw new Common.Exceptions.InvalidOperationException(
                $"{version.Code} là bản in trước khi có quản lý phiên bản, không có file lưu để In lại. Vui lòng bấm \"In kết quả\" để tạo phiên bản mới.",
                "reportVersion");
        }
        var hasNewer = await _versionRepository.AnyAsync(v =>
            v.TestRequestId == version.TestRequestId && v.VersionNumber > version.VersionNumber);
        if (hasNewer)
        {
            throw new Common.Exceptions.InvalidOperationException(
                $"{version.Code} không còn là phiên bản mới nhất. Vui lòng tải lại trang.", "reportVersion");
        }

        var files = version.Files.OrderBy(f => f.SortOrder).ToList();
        var samples = ParseSnapshot(version.SnapshotJson)
            .GroupBy(s => s.SampleId).ToDictionary(g => g.Key, g => g.First());
        // Danh sách mẫu ở FE lấy từ snapshot → mẫu hợp lệ = mẫu trong snapshot + mẫu trong file
        var versionSampleIds = files.SelectMany(f => ParseGuids(f.SampleIds)).Concat(samples.Keys).ToHashSet();
        var selected = (input?.SampleIds ?? new List<Guid>()).Distinct().ToList();
        if (selected.Any(s => !versionSampleIds.Contains(s)))
        {
            throw new Common.Exceptions.ValidationException("sampleIds", $"Có mẫu không thuộc phiên bản {version.Code}.");
        }
        if (selected.Count > 0)
        {
            var selectedSet = selected.ToHashSet();
            files = files.Where(f => ParseGuids(f.SampleIds).Any(selectedSet.Contains)).ToList();
        }
        if (files.Count == 0)
        {
            throw new Common.Exceptions.ValidationException("sampleIds", "Các mẫu đã chọn không có file nào trong phiên bản này để In lại.");
        }

        var missing = files.Where(f => !_versionManager.StoredFileExists(version, f)).ToList();
        if (missing.Count > 0)
        {
            throw new Common.Exceptions.InvalidOperationException(
                $"Không tìm thấy file đã lưu của {version.Code} trên máy chủ ({string.Join(", ", missing.Select(f => f.SampleCodes ?? f.TemplateName))}). "
                    + "Vui lòng bấm \"In kết quả\" để tạo phiên bản mới.",
                "reportVersion");
        }

        var results = new List<PrintResultItemDto>();
        foreach (var file in files)
        {
            var fileSampleIds = ParseGuids(file.SampleIds);
            var singleSample = fileSampleIds.Count == 1 ? samples.GetValueOrDefault(fileSampleIds[0]) : null;
            results.Add(new PrintResultItemDto
            {
                FileName = _versionManager.CopyStoredFileToTemp(version, file),
                LaboratoryName = file.LaboratoryName ?? string.Empty,
                SampleId = fileSampleIds.Count == 1 ? fileSampleIds[0] : Guid.Empty,
                SampleCode = file.SampleCodes ?? string.Empty,
                SampleName = singleSample?.SampleName ?? string.Empty,
                TemplateName = file.TemplateName ?? string.Empty,
            });
        }

        var printedCodes = files.SelectMany(f => ParseGuids(f.SampleIds))
            .Distinct()
            .Select(sid => samples.GetValueOrDefault(sid)?.SampleCode)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .ToList();
        var userName = await _userNameProvider.GetUserNameAsync(CurrentUser.Id);
        await _logRepository.InsertAsync(new ReportVersionLog(
            GuidGenerator.Create(), version.Id, ReportVersionLogAction.Reprinted,
            $"In lại {results.Count} file · {printedCodes.Count} mẫu ({string.Join(", ", printedCodes)})",
            userName));

        return new PrintMultiResultOutputDto { Results = results };
    }

    // ===================== Helpers =====================

    private async Task<List<ReportVersion>> LoadVersionsWithFilesAsync(Guid testRequestId)
    {
        var query = await _versionRepository.WithDetailsAsync(v => v.Files);
        return await AsyncExecuter.ToListAsync(query.Where(v => v.TestRequestId == testRequestId));
    }

    private async Task<ReportVersion> GetVersionWithFilesAsync(Guid id)
    {
        var query = await _versionRepository.WithDetailsAsync(v => v.Files);
        return await AsyncExecuter.FirstOrDefaultAsync(query.Where(v => v.Id == id))
            ?? throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(ReportVersion), id);
    }

    private static ReportVersionDto MapToDto(ReportVersion v)
    {
        var snapshot = ParseSnapshot(v.SnapshotJson);
        var files = v.Files.OrderBy(f => f.SortOrder).ToList();
        return new ReportVersionDto
        {
            Id = v.Id,
            TestRequestId = v.TestRequestId,
            QualityManagementTaskId = v.QualityManagementTaskId,
            VersionNumber = v.VersionNumber,
            Code = v.Code,
            Status = v.Status,
            Source = v.Source,
            IsLegacy = v.IsLegacy,
            PrintedAt = v.PrintedAt,
            PrinterName = v.PrinterName,
            PendingDestructionAt = v.PendingDestructionAt,
            DestroyedAt = v.DestroyedAt,
            DestroyedByName = v.DestroyedByName,
            TemplateNames = v.TemplateNames,
            VicePresidentName = v.VicePresidentName,
            CanReprint = v.Status == ReportVersionStatus.Active && !v.IsLegacy && files.Count > 0,
            Samples = snapshot
                .GroupBy(s => s.SampleId)
                .Select(g => new ReportVersionSampleDto { SampleId = g.Key, SampleCode = g.First().SampleCode, SampleName = g.First().SampleName })
                .OrderBy(s => s.SampleCode, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            Files = files.Select(f => new ReportVersionFileDto
            {
                Id = f.Id,
                TemplateName = f.TemplateName,
                LaboratoryName = f.LaboratoryName,
                SampleIds = ParseGuids(f.SampleIds),
                SampleCodes = f.SampleCodes,
            }).ToList(),
        };
    }

    internal static List<ReportVersionSnapshotItem> ParseSnapshot(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<ReportVersionSnapshotItem>();
        try
        {
            return JsonSerializer.Deserialize<List<ReportVersionSnapshotItem>>(json) ?? new List<ReportVersionSnapshotItem>();
        }
        catch (JsonException)
        {
            return new List<ReportVersionSnapshotItem>();
        }
    }

    private static List<Guid> ParseGuids(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<Guid>();
        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(json) ?? new List<Guid>();
        }
        catch (JsonException)
        {
            return new List<Guid>();
        }
    }
}
