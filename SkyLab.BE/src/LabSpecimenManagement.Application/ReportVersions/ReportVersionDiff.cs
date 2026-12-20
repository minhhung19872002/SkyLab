using System;
using System.Collections.Generic;
using System.Linq;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>So sánh nội dung 2 phiên bản (mẫu, chỉ tiêu, giá trị hiển thị trên phiếu, cấu hình in).</summary>
public static class ReportVersionDiff
{
    public const string SampleAdded = "SampleAdded";
    public const string SampleRemoved = "SampleRemoved";
    public const string IndicatorAdded = "IndicatorAdded";
    public const string IndicatorRemoved = "IndicatorRemoved";
    public const string FieldChanged = "FieldChanged";
    public const string SettingChanged = "SettingChanged";

    private static readonly (string Name, Func<ReportVersionSnapshotItem, string?> Get)[] Fields =
    {
        ("Tên mẫu", s => s.SampleName),
        ("Phòng thử nghiệm", s => s.LaboratoryName),
        ("Tên chỉ tiêu", s => s.IndicatorName),
        ("Phương pháp", s => s.MethodName),
        ("Đơn vị tính", s => s.Unit),
        ("Kết quả", s => s.Result),
        ("Tiêu chuẩn", s => s.StandardName),
        ("Giới hạn", s => s.Limit),
        ("Ghi chú", s => s.Note),
    };

    public static List<ReportVersionChangeDto> Compare(ReportVersion previous, ReportVersion current)
    {
        var oldItems = ReportVersionAppService.ParseSnapshot(previous.SnapshotJson);
        var newItems = ReportVersionAppService.ParseSnapshot(current.SnapshotJson);
        var changes = new List<ReportVersionChangeDto>();

        // Cấu hình in: bản cũ (trước khi có quản lý phiên bản) không lưu → không so
        if (!previous.IsLegacy && !current.IsLegacy)
        {
            AddSetting(changes, "Biểu mẫu", previous.TemplateNames, current.TemplateNames);
            AddSetting(changes, "Ghi chú in", ReportVersionSnapshotBuilder.Clean(previous.PrintNote), ReportVersionSnapshotBuilder.Clean(current.PrintNote));
            AddSetting(changes, "Người ký", previous.VicePresidentName, current.VicePresidentName);
        }

        var oldSamples = oldItems.GroupBy(s => s.SampleId).ToDictionary(g => g.Key, g => g.ToList());
        var newSamples = newItems.GroupBy(s => s.SampleId).ToDictionary(g => g.Key, g => g.ToList());

        foreach (var (sampleId, items) in newSamples.Where(kv => !oldSamples.ContainsKey(kv.Key)))
        {
            changes.Add(new ReportVersionChangeDto
            {
                ChangeType = SampleAdded,
                SampleCode = items[0].SampleCode,
                SampleName = items[0].SampleName,
                NewValue = $"{items.Count} chỉ tiêu",
            });
        }
        foreach (var (sampleId, items) in oldSamples.Where(kv => !newSamples.ContainsKey(kv.Key)))
        {
            changes.Add(new ReportVersionChangeDto
            {
                ChangeType = SampleRemoved,
                SampleCode = items[0].SampleCode,
                SampleName = items[0].SampleName,
                OldValue = $"{items.Count} chỉ tiêu",
            });
        }

        // Mẫu có ở cả 2 bản: so từng chỉ tiêu
        foreach (var (sampleId, newList) in newSamples.Where(kv => oldSamples.ContainsKey(kv.Key)))
        {
            var oldByKey = oldSamples[sampleId].GroupBy(Key).ToDictionary(g => g.Key, g => g.First());
            var newByKey = newList.GroupBy(Key).ToDictionary(g => g.Key, g => g.First());

            foreach (var item in newList.Where(i => !oldByKey.ContainsKey(Key(i))).GroupBy(Key).Select(g => g.First()))
            {
                changes.Add(Indicator(IndicatorAdded, item, newValue: item.Result));
            }
            foreach (var item in oldSamples[sampleId].Where(i => !newByKey.ContainsKey(Key(i))).GroupBy(Key).Select(g => g.First()))
            {
                changes.Add(Indicator(IndicatorRemoved, item, oldValue: item.Result));
            }
            foreach (var (key, item) in newByKey.Where(kv => oldByKey.ContainsKey(kv.Key)))
            {
                var old = oldByKey[key];
                foreach (var (name, get) in Fields)
                {
                    var oldValue = Normalize(get(old));
                    var newValue = Normalize(get(item));
                    if (string.Equals(oldValue, newValue, StringComparison.Ordinal)) continue;
                    var change = Indicator(FieldChanged, item, oldValue, newValue);
                    change.FieldName = name;
                    changes.Add(change);
                }
            }
        }

        return changes;
    }

    private static Guid Key(ReportVersionSnapshotItem item)
        => item.SampleIndicatorId != Guid.Empty ? item.SampleIndicatorId : item.QualityIndicatorId;

    private static ReportVersionChangeDto Indicator(string type, ReportVersionSnapshotItem item, string? oldValue = null, string? newValue = null)
        => new()
        {
            ChangeType = type,
            SampleCode = item.SampleCode,
            SampleName = item.SampleName,
            IndicatorName = DisplayName(item),
            OldValue = Normalize(oldValue),
            NewValue = Normalize(newValue),
        };

    private static string? DisplayName(ReportVersionSnapshotItem item)
        => string.IsNullOrWhiteSpace(item.ParentIndicatorName)
            ? item.IndicatorName
            : $"{item.ParentIndicatorName} › {item.IndicatorName}";

    private static void AddSetting(List<ReportVersionChangeDto> changes, string name, string? oldValue, string? newValue)
    {
        oldValue = Normalize(oldValue);
        newValue = Normalize(newValue);
        if (string.Equals(oldValue, newValue, StringComparison.Ordinal)) return;
        changes.Add(new ReportVersionChangeDto { ChangeType = SettingChanged, FieldName = name, OldValue = oldValue, NewValue = newValue });
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
