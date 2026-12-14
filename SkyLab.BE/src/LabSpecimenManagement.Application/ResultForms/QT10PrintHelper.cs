using System;
using System.Collections.Generic;
using System.Linq;
using LabSpecimenManagement.QualityManagement;

namespace LabSpecimenManagement.ResultForms;

/// <summary>
/// Helper dùng chung cho QM và Phiếu yêu cầu khi in QT.10-BM02 (1 file cho nhiều mẫu / nhiều lab).
/// </summary>
internal static class QT10PrintHelper
{
    /// <summary>
    /// Dòng kết quả cho file gộp: 1 lab/1 mẫu thì giữ Id, nhiều thì Guid.Empty; tên gộp bằng ", ".
    /// SampleCode lấy từ output (dạng dải "xxx/01 - 05").
    /// </summary>
    public static PrintResultItemDto BuildCombinedPrintResultItem(
        GenerateResultFormOutput result,
        string templateName,
        IEnumerable<(Guid LabId, string LabName, Guid SampleId, string SampleName)> items)
    {
        var list = items.ToList();
        var labIds = list.Select(x => x.LabId).Distinct().ToList();
        var sampleIds = list.Select(x => x.SampleId).Distinct().ToList();

        return new PrintResultItemDto
        {
            FileName = result.FileName,
            LaboratoryId = labIds.Count == 1 ? labIds[0] : Guid.Empty,
            LaboratoryName = JoinDistinct(list.Select(x => x.LabName)),
            SampleId = sampleIds.Count == 1 ? sampleIds[0] : Guid.Empty,
            SampleCode = result.SampleCode,
            SampleName = JoinDistinct(list.Select(x => x.SampleName)),
            TemplateName = templateName
        };
    }

    private static string JoinDistinct(IEnumerable<string?> values) =>
        string.Join(", ", values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim()).Distinct());
}
