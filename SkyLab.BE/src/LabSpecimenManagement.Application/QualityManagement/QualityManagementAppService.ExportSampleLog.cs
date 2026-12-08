using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.Content;

namespace LabSpecimenManagement.QualityManagement;

/// <summary>
/// Xuất Excel "Sổ nhận mẫu giao việc" trang QLCL — cùng filter, cột, gộp ô và màu như màn hình.
/// </summary>
public partial class QualityManagementAppService
{
    /// <summary>Giống QLCLDisplayStatusLabels ở FE.</summary>
    private static readonly Dictionary<QLCLDisplayStatus, string> QlclDisplayStatusLabels = new()
    {
        [QLCLDisplayStatus.New] = "Mới",
        [QLCLDisplayStatus.WaitingForPayment] = "Chờ thanh toán",
        [QLCLDisplayStatus.UnderReview] = "Đang xem xét YC",
        [QLCLDisplayStatus.Rejected] = "Từ chối",
        [QLCLDisplayStatus.WaitingForAssignment] = "Chờ giao việc",
        [QLCLDisplayStatus.ToDo] = "Cần làm",
        [QLCLDisplayStatus.Testing] = "Đang thử nghiệm",
        [QLCLDisplayStatus.WaitingQLKTApproval] = "Chờ QLKT phê duyệt",
        [QLCLDisplayStatus.ResultRejected] = "Từ chối KQ",
        [QLCLDisplayStatus.WaitingQLCLApproval] = "Chờ QLCL Duyệt",
        [QLCLDisplayStatus.QLCLRejected] = "QLCL từ chối",
        [QLCLDisplayStatus.WaitingForPublishing] = "Chờ phát hành",
        [QLCLDisplayStatus.Published] = "Đã phát hành",
        [QLCLDisplayStatus.RequestCancelled] = "Hủy bỏ",
    };

    private static readonly SampleLogExportRules QlclSampleLogExportRules = new()
    {
        StatusLabel = item => QlclStatusLabel(item.QLCLDisplayStatus ?? QLCLDisplayStatus.New),
        IsDone = IsQlclSampleLogRowDone,
        RowColor = GetQlclSampleLogRowColor,
    };

    /// <summary>
    /// Xuất Excel Sổ nhận mẫu giao việc cho QLCL. Không phân trang: lấy toàn bộ theo filter đang chọn
    /// (không chọn khoảng ngày → xuất hết).
    /// </summary>
    public async Task<IRemoteStreamContent> ExportSampleAssignmentLogAsync(GetSampleAssignmentLogInput input)
    {
        input.SkipCount = 0;
        input.MaxResultCount = int.MaxValue;
        var rows = (await GetSampleAssignmentLogAsync(input)).Items.ToList();
        var filterDescription = await DescribeQlclSampleLogFiltersAsync(input);
        return SampleLogExcelExporter.Export(rows, filterDescription, QlclSampleLogExportRules);
    }

    private static string QlclStatusLabel(QLCLDisplayStatus status) =>
        QlclDisplayStatusLabels.TryGetValue(status, out var label) ? label : status.ToString();

    /// <summary>Giống FE isQlclRowDone: đã / chờ phát hành, hủy yêu cầu → không tô màu, không cảnh báo hạn.</summary>
    private static bool IsQlclSampleLogRowDone(SampleAssignmentLogDto item) =>
        item.IsReportPublished
        || item.QLCLDisplayStatus == QLCLDisplayStatus.Published
        || item.QLCLDisplayStatus == QLCLDisplayStatus.WaitingForPublishing
        || item.QLCLDisplayStatus == QLCLDisplayStatus.RequestCancelled;

    /// <summary>Giống FE getRowColorClass trong QualityManagement SampleAssignmentLogTab.</summary>
    private static string? GetQlclSampleLogRowColor(SampleLogExportRow row)
    {
        var item = row.Item;
        if (IsQlclSampleLogRowDone(item)) return null;
        if (row.DeadlineDays.HasValue) return SampleLogExcelExporter.ColorRed;
        if (item.QLCLDisplayStatus == QLCLDisplayStatus.WaitingQLCLApproval) return SampleLogExcelExporter.ColorPurple;
        if (item.QLCLDisplayStatus == QLCLDisplayStatus.WaitingQLKTApproval
            || item.IndicatorApprovalStatus == IndicatorApprovalStatus.Entered)
        {
            return SampleLogExcelExporter.ColorYellow;
        }
        if (item.QLCLDisplayStatus == QLCLDisplayStatus.ToDo || item.QLCLDisplayStatus == QLCLDisplayStatus.Testing)
            return SampleLogExcelExporter.ColorRed;
        return null;
    }

    private async Task<string> DescribeQlclSampleLogFiltersAsync(GetSampleAssignmentLogInput input)
    {
        var parts = SampleLogExcelExporter.DescribeCommonFilters(input);

        if (input.LaboratoryIds is { Count: > 0 })
        {
            var labIds = input.LaboratoryIds.ToList();
            var departmentIds = (await _laboratoryRepository.GetListAsync(l => labIds.Contains(l.Id)))
                .Select(l => l.DepartmentId)
                .ToList();
            var names = (await _departmentRepository.GetListAsync(d => departmentIds.Contains(d.Id)))
                .Select(d => SampleLogExcelExporter.PlainText(d.Name))
                .OrderBy(n => n);
            parts.Add($"Phòng lab: {string.Join(", ", names)}");
        }

        if (input.IndicatorIds is { Count: > 0 })
        {
            var ids = input.IndicatorIds.ToList();
            var names = (await _masterIndicatorRepository.GetListAsync(i => ids.Contains(i.Id)))
                .Select(i => SampleLogExcelExporter.PlainText(i.Name))
                .OrderBy(n => n);
            parts.Add($"Chỉ tiêu: {string.Join(", ", names)}");
        }

        if (input.MethodIds is { Count: > 0 })
        {
            var ids = input.MethodIds.ToList();
            var names = (await _testMethodRepository.GetListAsync(m => ids.Contains(m.Id)))
                .Select(m => SampleLogExcelExporter.PlainText(m.Name))
                .OrderBy(n => n);
            parts.Add($"Phương pháp: {string.Join(", ", names)}");
        }

        if (input.QlclDisplayStatuses is { Count: > 0 })
        {
            var labels = input.QlclDisplayStatuses.Select(s => QlclStatusLabel((QLCLDisplayStatus)s));
            parts.Add($"Tình trạng: {string.Join(", ", labels)}");
        }

        return SampleLogExcelExporter.JoinFilterParts(parts);
    }
}
