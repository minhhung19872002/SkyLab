using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.TestRequests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.Testing;

/// <summary>
/// Drawer "Tài liệu thử nghiệm" của 1 công việc (hợp đồng × phòng lab): tài liệu dùng chung + hình trước / sau
/// thử nghiệm theo nhóm "Hình ảnh chung" và từng mẫu (không chia mẫu thử). Mọi thêm / xóa đều ghi lịch sử.
/// Thêm / xóa: QLKT / người hỗ trợ, hoặc TNV được giao chỉ tiêu (có ủy quyền năng lực) của mẫu đó;
/// tài liệu + hình chung: QLKT / người hỗ trợ, hoặc TNV được giao ≥1 chỉ tiêu có ủy quyền trong công việc.
/// </summary>
public partial class TestingAppService
{
    private const string TestingImageFolder = "testing-images";
    private const string TestingDocumentFolder = "testing-documents";
    private const string CommonImageGroupName = "Hình ảnh chung";

    private static readonly Dictionary<string, string> DocumentContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    private IRepository<LaboratoryTaskDocument, Guid> TaskDocumentRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<LaboratoryTaskDocument, Guid>>();

    private IRepository<LaboratoryTaskFileLog, Guid> TaskFileLogRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<LaboratoryTaskFileLog, Guid>>();

    private IWebHostEnvironment WebHostEnvironment =>
        LazyServiceProvider.LazyGetRequiredService<IWebHostEnvironment>();

    /// <summary>Phạm vi được thêm / xóa tệp của người dùng hiện tại trong 1 công việc.</summary>
    private sealed class TestingFileManageScope
    {
        public bool IsManager { get; init; }

        public HashSet<Guid> SampleIds { get; init; } = new();

        /// <summary>sampleId = null → tài liệu / Hình ảnh chung.</summary>
        public bool Covers(Guid? sampleId) =>
            IsManager || (sampleId.HasValue ? SampleIds.Contains(sampleId.Value) : SampleIds.Count > 0);
    }

    private async Task<TestingFileManageScope> GetTestingFileManageScopeAsync(LaboratoryTask task)
    {
        var userId = CurrentUser.Id;
        if (!userId.HasValue) return new TestingFileManageScope();
        if (await IsTrialManagerAsync(task)) return new TestingFileManageScope { IsManager = true };

        var assignedTrialRowIds = (await TrialAssigneeRepository.GetListAsync(a =>
                a.LaboratoryTaskId == task.Id && a.UserId == userId.Value))
            .Select(a => a.LaboratoryTaskIndicatorId)
            .ToHashSet();
        var myRows = (await _laboratoryTaskIndicatorRepository.GetListAsync(x => x.LaboratoryTaskId == task.Id))
            .Where(i => (i.TechnicianId == userId.Value || assignedTrialRowIds.Contains(i.Id)) &&
                        i.ApprovalStatus != IndicatorApprovalStatus.CustomerCancelled)
            .ToList();
        var sampleIds = new HashSet<Guid>();
        if (myRows.Count == 0) return new TestingFileManageScope { SampleIds = sampleIds };

        var sampleIndicatorIds = myRows.Select(i => i.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicatorById = (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id)))
            .ToDictionary(si => si.Id);

        foreach (var row in myRows)
        {
            if (!sampleIndicatorById.TryGetValue(row.TestRequestSampleIndicatorId, out var sampleIndicator)) continue;
            if (sampleIds.Contains(sampleIndicator.TestRequestSampleId)) continue;
            if (await IsCompetentForAsync(row, row.MethodId, sampleIndicator))
            {
                sampleIds.Add(sampleIndicator.TestRequestSampleId);
            }
        }

        return new TestingFileManageScope { SampleIds = sampleIds };
    }

    /// <summary>Các mẫu của công việc (theo chỉ tiêu được chuyển cho phòng lab), xếp theo thứ tự trên phiếu.</summary>
    private async Task<List<TestRequestSample>> GetTaskSamplesAsync(Guid laboratoryTaskId)
    {
        var sampleIndicatorIds = (await _laboratoryTaskIndicatorRepository.GetListAsync(x => x.LaboratoryTaskId == laboratoryTaskId))
            .Select(x => x.TestRequestSampleIndicatorId)
            .Distinct()
            .ToList();
        var sampleIds = (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id)))
            .Select(si => si.TestRequestSampleId)
            .Distinct()
            .ToList();
        var samples = await _sampleRepository.GetListAsync(s => sampleIds.Contains(s.Id));
        return samples.OrderBy(s => s.SortOrder).ThenBy(s => s.SampleCode).ToList();
    }

    public async Task<TestingFilesDto> GetTestingFilesAsync(Guid laboratoryTaskId)
    {
        var task = await _laboratoryTaskRepository.GetAsync(laboratoryTaskId);
        var scope = await GetTestingFileManageScopeAsync(task);
        var samples = await GetTaskSamplesAsync(laboratoryTaskId);
        var documents = await TaskDocumentRepository.GetListAsync(x => x.LaboratoryTaskId == laboratoryTaskId);
        var images = await _sampleTestingImageRepository.GetListAsync(x => x.LaboratoryTaskId == laboratoryTaskId);

        var userNames = await _userNameProvider.GetUserNamesAsync(
            documents.Select(d => d.CreatorId).Concat(images.Select(i => i.CreatorId)).Distinct());

        return new TestingFilesDto
        {
            LaboratoryTaskId = task.Id,
            ContractNumber = task.ContractNumber,
            CanManageCommon = scope.Covers(null),
            Samples = samples.Select(s => new TestingFileSampleDto
            {
                SampleId = s.Id,
                SampleCode = s.SampleCode,
                SampleName = s.SampleName,
                CanManage = scope.Covers(s.Id),
            }).ToList(),
            Documents = documents
                .OrderByDescending(d => d.CreationTime)
                .Select(d => MapDocument(d, userNames))
                .ToList(),
            Images = images
                .OrderBy(i => i.DisplayNo).ThenBy(i => i.CreationTime)
                .Select(i => MapImage(i, userNames))
                .ToList(),
        };
    }

    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public async Task<List<TestingDocumentDto>> UploadTestingDocumentsAsync(Guid laboratoryTaskId, List<TestingFileContentInput> files)
    {
        var task = await _laboratoryTaskRepository.GetAsync(laboratoryTaskId);
        if (!(await GetTestingFileManageScopeAsync(task)).Covers(null))
        {
            throw new ForbiddenAccessException("Bạn không có quyền tải tài liệu cho công việc này");
        }
        if (files == null || files.Count == 0)
        {
            throw new ValidationException("files", "Vui lòng chọn ít nhất 1 tài liệu");
        }

        var prepared = files.Select(f =>
        {
            if (f.Content == null || f.Content.Length == 0)
            {
                throw new ValidationException("files", $"Tài liệu \"{f.FileName}\" trống");
            }
            if (f.Content.LongLength > TestingFileConsts.MaxDocumentFileSize)
            {
                throw new ValidationException("files", $"Tài liệu \"{f.FileName}\" vượt quá {TestingFileConsts.MaxDocumentFileSize / 1024 / 1024} MB");
            }
            var safeName = SanitizeFileName(f.FileName);
            var extension = Path.GetExtension(safeName).ToLowerInvariant();
            if (!TestingFileConsts.AllowedDocumentExtensions.Contains(extension))
            {
                throw new ValidationException("files", "Chỉ nhận file PDF, Word (.doc, .docx) hoặc Excel (.xls, .xlsx)");
            }
            return (Input: f, SafeName: safeName, Extension: extension);
        }).ToList();

        var userName = await GetCurrentUserDisplayNameAsync();
        var result = new List<TestingDocumentDto>();
        foreach (var (input, safeName, extension) in prepared)
        {
            var fileId = _guidGenerator.Create().ToString("N");
            var relativePath = await SaveUploadAsync(TestingDocumentFolder, task.Id, fileId + extension, input.Content);

            var document = new LaboratoryTaskDocument(_guidGenerator.Create(), task.Id, fileId, safeName, relativePath, input.Content.LongLength);
            await TaskDocumentRepository.InsertAsync(document);
            await InsertFileLogAsync(new LaboratoryTaskFileLog(_guidGenerator.Create(), task.Id, TestingFileKind.Document, TestingFileAction.Upload, safeName)
            {
                TargetId = document.Id,
                Detail = FormatFileSize(document.FileSize),
                UserName = userName,
            });

            result.Add(new TestingDocumentDto
            {
                Id = document.Id,
                FileId = document.FileId,
                FileName = document.FileName,
                FileSize = document.FileSize,
                CreationTime = Clock.Now,
                CreatorId = CurrentUser.Id,
                CreatorName = userName,
            });
        }

        return result;
    }

    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public async Task DeleteTestingDocumentAsync(Guid documentId)
    {
        var document = await TaskDocumentRepository.GetAsync(documentId);
        var task = await _laboratoryTaskRepository.GetAsync(document.LaboratoryTaskId);
        if (!(await GetTestingFileManageScopeAsync(task)).Covers(null))
        {
            throw new ForbiddenAccessException("Bạn không có quyền xóa tài liệu này");
        }

        await TaskDocumentRepository.DeleteAsync(document);
        await InsertFileLogAsync(new LaboratoryTaskFileLog(_guidGenerator.Create(), task.Id, TestingFileKind.Document, TestingFileAction.Delete, document.FileName)
        {
            TargetId = document.Id,
            Detail = FormatFileSize(document.FileSize),
            UserName = await GetCurrentUserDisplayNameAsync(),
        });

        TryDeleteUpload(document.FilePath);
    }

    public async Task<(Stream? Stream, string FileName, string ContentType)> GetTestingDocumentAsync(Guid documentId)
    {
        var document = await TaskDocumentRepository.FindAsync(documentId);
        if (document == null) return (null, string.Empty, string.Empty);

        var fullPath = Path.Combine(GetWebRoot(), document.FilePath.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath)) return (null, string.Empty, string.Empty);

        var contentType = DocumentContentTypes.GetValueOrDefault(Path.GetExtension(document.FileName), "application/octet-stream");
        return (new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read), document.FileName, contentType);
    }

    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public async Task<List<TestingFileImageDto>> UploadTestingImagesAsync(
        Guid laboratoryTaskId,
        Guid? sampleId,
        SampleTestingImageType imageType,
        List<TestingFileContentInput> files)
    {
        var task = await _laboratoryTaskRepository.GetAsync(laboratoryTaskId);
        if (files == null || files.Count == 0)
        {
            throw new ValidationException("files", "Vui lòng chọn ít nhất 1 hình");
        }

        var prepared = files.Select(f =>
        {
            if (f.Content == null || f.Content.Length == 0)
            {
                throw new ValidationException("files", $"Hình \"{f.FileName}\" trống");
            }
            var safeName = SanitizeFileName(f.FileName);
            var extension = Path.GetExtension(safeName).ToLowerInvariant();
            if (!TestingFileConsts.AllowedImageExtensions.Contains(extension))
            {
                throw new ValidationException("files", "Chỉ chấp nhận file hình ảnh (jpg, jpeg, png, gif, bmp, webp)");
            }
            return (Input: f, SafeName: safeName, Extension: extension);
        }).ToList();

        var result = new List<TestingFileImageDto>();
        foreach (var (input, safeName, extension) in prepared)
        {
            result.Add(await AddTestingImageAsync(task, sampleId, imageType, safeName, extension, input.Content));
        }

        return result;
    }

    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public async Task DeleteTestingImagesAsync(Guid laboratoryTaskId, DeleteTestingImagesInput input)
    {
        var ids = input?.ImageIds?.Distinct().ToList() ?? new List<Guid>();
        if (ids.Count == 0)
        {
            throw new ValidationException("imageIds", "Vui lòng chọn hình cần xóa");
        }

        var task = await _laboratoryTaskRepository.GetAsync(laboratoryTaskId);
        var images = await _sampleTestingImageRepository.GetListAsync(x => x.LaboratoryTaskId == laboratoryTaskId && ids.Contains(x.Id));
        if (images.Count != ids.Count)
        {
            throw new ValidationException("imageIds", "Có hình không còn tồn tại, vui lòng tải lại");
        }

        await DeleteImagesCoreAsync(task, images);
    }

    public async Task<List<TestingFileLogDto>> GetTestingFileHistoryAsync(Guid laboratoryTaskId, TestingFileHistoryScope scope)
    {
        var permission = scope == TestingFileHistoryScope.Testing
            ? LabSpecimenManagementPermissions.Tests.ViewFileHistory
            : LabSpecimenManagementPermissions.LaboratoryTasks.ViewFileHistory;
        if (!CurrentUser.IsInRole(AppConstants.RoleAdmin) && !await AuthorizationService.IsGrantedAsync(permission))
        {
            throw new AbpAuthorizationException("Bạn không có quyền xem lịch sử thay đổi");
        }

        var logs = await TaskFileLogRepository.GetListAsync(x => x.LaboratoryTaskId == laboratoryTaskId);
        var missingNames = await _userNameProvider.GetUserNamesAsync(
            logs.Where(l => string.IsNullOrEmpty(l.UserName)).Select(l => l.CreatorId).Distinct());

        return logs
            .OrderByDescending(l => l.CreationTime)
            .Select(l => new TestingFileLogDto
            {
                Id = l.Id,
                Kind = l.Kind,
                Action = l.Action,
                Title = l.Title,
                Detail = l.Detail,
                SampleId = l.SampleId,
                UserName = !string.IsNullOrEmpty(l.UserName)
                    ? l.UserName
                    : l.CreatorId.HasValue ? missingNames.GetValueOrDefault(l.CreatorId.Value) : null,
                CreationTime = l.CreationTime,
            })
            .ToList();
    }

    // ───────────────────────── helpers ─────────────────────────

    /// <summary>Thêm 1 hình (đã kiểm định dạng) vào nhóm: kiểm quyền, giới hạn 5 hình/loại, gán số "Hình n", ghi lịch sử.</summary>
    private async Task<TestingFileImageDto> AddTestingImageAsync(
        LaboratoryTask task,
        Guid? sampleId,
        SampleTestingImageType imageType,
        string fileName,
        string extension,
        byte[] content)
    {
        var groupName = CommonImageGroupName;
        if (sampleId.HasValue)
        {
            var taskSamples = await GetTaskSamplesAsync(task.Id);
            var sample = taskSamples.FirstOrDefault(s => s.Id == sampleId.Value)
                         ?? throw new ValidationException("sampleId", "Mẫu không thuộc công việc này");
            groupName = "Mẫu " + sample.SampleCode;
        }

        if (!(await GetTestingFileManageScopeAsync(task)).Covers(sampleId))
        {
            throw new ForbiddenAccessException(sampleId.HasValue
                ? "Bạn không có quyền tải hình ảnh cho mẫu này"
                : "Bạn không có quyền tải hình ảnh chung cho công việc này");
        }

        var existing = await _sampleTestingImageRepository.GetListAsync(x =>
            x.LaboratoryTaskId == task.Id && x.SampleId == sampleId && x.ImageType == imageType);
        var typeName = ImageTypeName(imageType);
        if (existing.Count >= TestingFileConsts.MaxImagesPerType)
        {
            throw new ValidationException("files",
                $"Đã đạt tối đa {TestingFileConsts.MaxImagesPerType} hình {typeName} cho {(sampleId.HasValue ? groupName.ToLowerInvariant() : "hình ảnh chung")}");
        }

        var maxLoggedNo = (await TaskFileLogRepository.GetListAsync(l =>
                l.LaboratoryTaskId == task.Id && l.Kind == TestingFileKind.Image &&
                l.SampleId == sampleId && l.ImageType == imageType && l.DisplayNo != null))
            .Select(l => l.DisplayNo!.Value)
            .DefaultIfEmpty(0)
            .Max();
        var displayNo = Math.Max(existing.Select(x => x.DisplayNo).DefaultIfEmpty(0).Max(), maxLoggedNo) + 1;

        var fileId = _guidGenerator.Create().ToString("N");
        var relativePath = await SaveUploadAsync(TestingImageFolder, task.Id, fileId + extension, content);

        var image = new SampleTestingImage(_guidGenerator.Create(), task.Id, sampleId, fileId, fileName, relativePath, content.LongLength, imageType)
        {
            DisplayNo = displayNo,
        };
        // autoSave: lượt sau trong cùng request (tải nhiều hình) phải thấy hình này khi tính số thứ tự + giới hạn 5 hình
        await _sampleTestingImageRepository.InsertAsync(image, autoSave: true);

        var userName = await GetCurrentUserDisplayNameAsync();
        await InsertFileLogAsync(new LaboratoryTaskFileLog(_guidGenerator.Create(), task.Id, TestingFileKind.Image, TestingFileAction.Upload,
            $"Hình {displayNo}, {typeName}")
        {
            TargetId = image.Id,
            SampleId = sampleId,
            ImageType = imageType,
            DisplayNo = displayNo,
            Detail = groupName,
            UserName = userName,
        });

        return new TestingFileImageDto
        {
            Id = image.Id,
            SampleId = image.SampleId,
            FileId = image.FileId,
            FileName = image.FileName,
            FileSize = image.FileSize,
            ImageType = image.ImageType,
            DisplayNo = image.DisplayNo,
            CreationTime = Clock.Now,
            CreatorId = CurrentUser.Id,
            CreatorName = userName,
        };
    }

    /// <summary>Xóa các hình (cùng 1 công việc): kiểm quyền theo từng nhóm, ghi lịch sử từng hình.</summary>
    private async Task DeleteImagesCoreAsync(LaboratoryTask task, List<SampleTestingImage> images)
    {
        var scope = await GetTestingFileManageScopeAsync(task);
        if (images.Any(i => !scope.Covers(i.SampleId)))
        {
            throw new ForbiddenAccessException("Bạn không có quyền xóa hình ảnh này");
        }

        var sampleCodeById = (await GetTaskSamplesAsync(task.Id)).ToDictionary(s => s.Id, s => s.SampleCode);
        var userName = await GetCurrentUserDisplayNameAsync();
        var tail = images.Count > 1 ? $" · xóa cùng lúc {images.Count} hình" : string.Empty;

        foreach (var image in images.OrderBy(i => i.SampleId.HasValue).ThenBy(i => i.ImageType).ThenBy(i => i.DisplayNo))
        {
            var groupName = image.SampleId.HasValue
                ? "Mẫu " + sampleCodeById.GetValueOrDefault(image.SampleId.Value, string.Empty)
                : CommonImageGroupName;
            await _sampleTestingImageRepository.DeleteAsync(image);
            await InsertFileLogAsync(new LaboratoryTaskFileLog(_guidGenerator.Create(), task.Id, TestingFileKind.Image, TestingFileAction.Delete,
                $"Hình {image.DisplayNo}, {ImageTypeName(image.ImageType)}")
            {
                TargetId = image.Id,
                SampleId = image.SampleId,
                ImageType = image.ImageType,
                DisplayNo = image.DisplayNo,
                Detail = groupName + tail,
                UserName = userName,
            });
        }
    }

    private async Task InsertFileLogAsync(LaboratoryTaskFileLog log)
    {
        log.Title = Truncate(log.Title, TestingFileConsts.MaxTitleLength)!;
        log.Detail = Truncate(log.Detail, TestingFileConsts.MaxDetailLength);
        await TaskFileLogRepository.InsertAsync(log, autoSave: true);
    }

    private async Task<string?> GetCurrentUserDisplayNameAsync() =>
        await _userNameProvider.GetUserNameAsync(CurrentUser.Id) ?? CurrentUser.UserName;

    private static TestingDocumentDto MapDocument(LaboratoryTaskDocument d, IReadOnlyDictionary<Guid, string> userNames) => new()
    {
        Id = d.Id,
        FileId = d.FileId,
        FileName = d.FileName,
        FileSize = d.FileSize,
        CreationTime = d.CreationTime,
        CreatorId = d.CreatorId,
        CreatorName = d.CreatorId.HasValue ? userNames.GetValueOrDefault(d.CreatorId.Value) : null,
    };

    private static TestingFileImageDto MapImage(SampleTestingImage i, IReadOnlyDictionary<Guid, string> userNames) => new()
    {
        Id = i.Id,
        SampleId = i.SampleId,
        FileId = i.FileId,
        FileName = i.FileName,
        FileSize = i.FileSize,
        ImageType = i.ImageType,
        DisplayNo = i.DisplayNo,
        CreationTime = i.CreationTime,
        CreatorId = i.CreatorId,
        CreatorName = i.CreatorId.HasValue ? userNames.GetValueOrDefault(i.CreatorId.Value) : null,
    };

    private static string ImageTypeName(SampleTestingImageType type) =>
        type == SampleTestingImageType.BeforeTesting ? "trước thử nghiệm" : "sau thử nghiệm";

    private string GetWebRoot() => WebHostEnvironment.WebRootPath ?? WebHostEnvironment.ContentRootPath;

    /// <summary>Lưu tệp vào wwwroot/uploads/{folder}/{taskId}/{storedName}; trả đường dẫn tương đối lưu DB.</summary>
    private async Task<string> SaveUploadAsync(string folder, Guid laboratoryTaskId, string storedName, byte[] content)
    {
        var directory = Path.Combine(GetWebRoot(), "uploads", folder, laboratoryTaskId.ToString());
        Directory.CreateDirectory(directory);
        await File.WriteAllBytesAsync(Path.Combine(directory, storedName), content);
        return Path.Combine("uploads", folder, laboratoryTaskId.ToString(), storedName);
    }

    private void TryDeleteUpload(string relativePath)
    {
        try
        {
            var fullPath = Path.Combine(GetWebRoot(), relativePath.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Không xóa được tệp tài liệu thử nghiệm {Path}", relativePath);
        }
    }

    private static string SanitizeFileName(string? fileName)
    {
        var safeName = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(safeName)) safeName = "tep";
        if (safeName.Length > TestingFileConsts.MaxFileNameLength)
        {
            var extension = Path.GetExtension(safeName);
            var stem = Path.GetFileNameWithoutExtension(safeName);
            safeName = stem[..(TestingFileConsts.MaxFileNameLength - extension.Length)] + extension;
        }
        return safeName;
    }

    private static string? Truncate(string? value, int maxLength) =>
        value == null || value.Length <= maxLength ? value : value[..maxLength];

    private static string FormatFileSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{Math.Round(bytes / 1024d):0} KB";
        return (bytes / 1024d / 1024d).ToString("0.#", CultureInfo.GetCultureInfo("vi-VN")) + " MB";
    }
}
