using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>Dữ liệu 1 chỉ tiêu trong phiên bản tại thời điểm in — dùng để so sánh thay đổi giữa các phiên bản.</summary>
public class ReportVersionSnapshotItem
{
    public Guid QualityIndicatorId { get; set; }

    /// <summary>Khóa so sánh giữa các phiên bản (chỉ tiêu của mẫu trong phiếu).</summary>
    public Guid SampleIndicatorId { get; set; }

    public Guid SampleId { get; set; }
    public string SampleCode { get; set; } = string.Empty;
    public string? SampleName { get; set; }
    public Guid LaboratoryId { get; set; }
    public string? LaboratoryName { get; set; }
    public string? IndicatorName { get; set; }
    public string? ParentIndicatorName { get; set; }
    public string? MethodName { get; set; }
    public string? Unit { get; set; }
    public string? Result { get; set; }
    public string? StandardName { get; set; }
    public string? Limit { get; set; }
    public string? Note { get; set; }
}

/// <summary>Đọc dữ liệu hiển thị của các chỉ tiêu QLCL (cùng nguồn với màn chi tiết QLCL) để lưu snapshot phiên bản.</summary>
public class ReportVersionSnapshotBuilder : ITransientDependency
{
    private static readonly Regex HtmlTagRegex = new("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex SpacesRegex = new(@"\s+", RegexOptions.Compiled);

    private readonly IRepository<QualityManagementIndicator, Guid> _qualityIndicatorRepository;
    private readonly IRepository<LaboratoryTaskIndicator, Guid> _labIndicatorRepository;
    private readonly IRepository<LaboratoryTask, Guid> _labTaskRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly IRepository<StandardIndicator, Guid> _standardIndicatorRepository;
    private readonly MasterDataSnapshotService _snapshot;

    public ReportVersionSnapshotBuilder(
        IRepository<QualityManagementIndicator, Guid> qualityIndicatorRepository,
        IRepository<LaboratoryTaskIndicator, Guid> labIndicatorRepository,
        IRepository<LaboratoryTask, Guid> labTaskRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        IRepository<StandardIndicator, Guid> standardIndicatorRepository,
        MasterDataSnapshotService snapshot)
    {
        _qualityIndicatorRepository = qualityIndicatorRepository;
        _labIndicatorRepository = labIndicatorRepository;
        _labTaskRepository = labTaskRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _sampleRepository = sampleRepository;
        _standardIndicatorRepository = standardIndicatorRepository;
        _snapshot = snapshot;
    }

    public async Task<List<ReportVersionSnapshotItem>> BuildAsync(IReadOnlyCollection<Guid> qualityIndicatorIds)
    {
        var ids = qualityIndicatorIds.Distinct().ToList();
        if (ids.Count == 0) return new List<ReportVersionSnapshotItem>();

        var indicators = await _qualityIndicatorRepository.GetListAsync(x => ids.Contains(x.Id));

        var labIndicatorIds = indicators.Select(i => i.LaboratoryTaskIndicatorId).Distinct().ToList();
        var labIndicatorById = (await _labIndicatorRepository.GetListAsync(li => labIndicatorIds.Contains(li.Id)))
            .ToDictionary(li => li.Id);

        var sampleIndicatorIds = labIndicatorById.Values.Select(li => li.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicatorById = (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id)))
            .ToDictionary(si => si.Id);

        var sampleIds = sampleIndicatorById.Values.Select(si => si.TestRequestSampleId).Distinct().ToList();
        var sampleById = (await _sampleRepository.GetListAsync(s => sampleIds.Contains(s.Id))).ToDictionary(s => s.Id);

        var labTaskIds = labIndicatorById.Values.Select(li => li.LaboratoryTaskId).Distinct().ToList();
        var labTaskById = (await _labTaskRepository.GetListAsync(lt => labTaskIds.Contains(lt.Id))).ToDictionary(lt => lt.Id);
        var labNameById = await _snapshot.GetLaboratoryNamesIncludingDeletedAsync(
            labTaskById.Values.Where(lt => string.IsNullOrWhiteSpace(lt.LaboratoryName)).Select(lt => lt.LaboratoryId));

        var masterIndicatorById = await _snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            sampleIndicatorById.Values.Select(si => si.IndicatorId));
        var parentIndicatorById = await _snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(
            masterIndicatorById.Values.Select(i => i.ParentIndicatorId));
        var methodById = await _snapshot.GetDictionaryIncludingDeletedAsync<TestMethod>(
            labIndicatorById.Values.Select(li => li.MethodId));

        var standardIds = indicators
            .Select(i => labIndicatorById.TryGetValue(i.LaboratoryTaskIndicatorId, out var li) ? (li.StandardId ?? i.StandardId) : i.StandardId)
            .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        var standardById = await _snapshot.GetDictionaryIncludingDeletedAsync<Standard>(standardIds);
        var standardIndicators = standardIds.Count == 0
            ? new List<StandardIndicator>()
            : await _standardIndicatorRepository.GetListAsync(si => standardIds.Contains(si.StandardId));

        var noteById = await _snapshot.GetDictionaryIncludingDeletedAsync<Note>(
            labIndicatorById.Values.SelectMany(li => ParseNoteIds(li.MasterDataNoteIds)).Distinct());

        var items = new List<ReportVersionSnapshotItem>();
        foreach (var indicator in indicators)
        {
            if (!labIndicatorById.TryGetValue(indicator.LaboratoryTaskIndicatorId, out var labIndicator)) continue;
            if (!sampleIndicatorById.TryGetValue(labIndicator.TestRequestSampleIndicatorId, out var sampleIndicator)) continue;
            if (!sampleById.TryGetValue(sampleIndicator.TestRequestSampleId, out var sample)) continue;
            labTaskById.TryGetValue(labIndicator.LaboratoryTaskId, out var labTask);

            var master = masterIndicatorById.GetValueOrDefault(sampleIndicator.IndicatorId);
            var parent = master?.ParentIndicatorId is Guid parentId ? parentIndicatorById.GetValueOrDefault(parentId) : null;

            string? methodName = null;
            if (labIndicator.MethodId.HasValue)
            {
                methodName = MasterDataSnapshotService.Pick(labIndicator.MethodName, methodById.GetValueOrDefault(labIndicator.MethodId.Value)?.Name);
            }
            if (!string.IsNullOrWhiteSpace(labIndicator.SubContractMethodName))
            {
                methodName = labIndicator.SubContractMethodName;
            }

            string? standardName = null;
            string? limit = null;
            var standardId = labIndicator.StandardId ?? indicator.StandardId;
            if (standardId.HasValue)
            {
                standardName = labIndicator.StandardId.HasValue
                    ? MasterDataSnapshotService.Pick(labIndicator.StandardName, standardById.GetValueOrDefault(standardId.Value)?.Name)
                    : standardById.GetValueOrDefault(standardId.Value)?.Name;

                var standardIndicator = (labIndicator.MethodId.HasValue
                        ? standardIndicators.FirstOrDefault(si => si.StandardId == standardId.Value
                            && si.IndicatorId == sampleIndicator.IndicatorId && si.TestMethodId == labIndicator.MethodId.Value)
                        : null)
                    ?? standardIndicators.FirstOrDefault(si => si.StandardId == standardId.Value && si.IndicatorId == sampleIndicator.IndicatorId);
                limit = FormatLimit(standardIndicator);
            }
            limit ??= Clean(indicator.ReferenceLimit);

            var notes = new List<string>();
            foreach (var noteId in ParseNoteIds(labIndicator.MasterDataNoteIds))
            {
                var content = Clean(noteById.GetValueOrDefault(noteId)?.Content);
                if (!string.IsNullOrEmpty(content)) notes.Add(content);
            }
            var freeText = Clean(labIndicator.FreeTextNote);
            if (!string.IsNullOrEmpty(freeText)) notes.Add(freeText);

            items.Add(new ReportVersionSnapshotItem
            {
                QualityIndicatorId = indicator.Id,
                SampleIndicatorId = sampleIndicator.Id,
                SampleId = sample.Id,
                SampleCode = sample.SampleCode ?? string.Empty,
                SampleName = sample.SampleName,
                LaboratoryId = labTask?.LaboratoryId ?? Guid.Empty,
                LaboratoryName = labTask == null
                    ? null
                    : MasterDataSnapshotService.Pick(labTask.LaboratoryName, labNameById.GetValueOrDefault(labTask.LaboratoryId)),
                IndicatorName = Clean(MasterDataSnapshotService.Pick(sampleIndicator.IndicatorName, master?.Name)),
                ParentIndicatorName = Clean(parent?.Name),
                MethodName = Clean(methodName),
                Unit = Clean(labIndicator.Unit),
                Result = Clean(labIndicator.Result),
                StandardName = Clean(standardName),
                Limit = limit,
                Note = notes.Count == 0 ? null : string.Join(" | ", notes),
            });
        }

        return items
            .OrderBy(i => i.SampleCode, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => i.ParentIndicatorName ?? i.IndicatorName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => i.IndicatorName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Bỏ thẻ HTML, decode entity, gộp khoảng trắng → so sánh theo nội dung người đọc thấy.</summary>
    public static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = HtmlTagRegex.Replace(value.Replace("<br", " <br").Replace("</p>", " </p>"), "");
        text = WebUtility.HtmlDecode(text);
        text = SpacesRegex.Replace(text, " ").Trim();
        return text.Length == 0 ? null : text;
    }

    private static string? FormatLimit(StandardIndicator? si)
    {
        if (si == null) return null;
        var hasLower = !string.IsNullOrWhiteSpace(si.LowerLimit);
        var hasUpper = !string.IsNullOrWhiteSpace(si.UpperLimit);
        if (hasLower || hasUpper)
        {
            var parts = new List<string>();
            if (hasLower) parts.Add($"{si.LowerOperator} {si.LowerLimit}".Trim());
            if (hasUpper) parts.Add($"{si.UpperOperator} {si.UpperLimit}".Trim());
            return Clean(string.Join(" ; ", parts));
        }
        return string.IsNullOrWhiteSpace(si.AllowedLimit) ? null : Clean($"{si.ComparisonOperator} {si.AllowedLimit}");
    }

    private static List<Guid> ParseNoteIds(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<Guid>();
        List<string> parts;
        try
        {
            parts = raw.Contains('[')
                ? JsonSerializer.Deserialize<List<string>>(raw) ?? new List<string>()
                : raw.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
        }
        catch (JsonException)
        {
            return new List<Guid>();
        }
        return parts.Select(p => Guid.TryParse(p, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).Distinct().ToList();
    }
}
