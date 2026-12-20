using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.TestRequests;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Content;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Xuất Excel "Sổ nhận mẫu giao việc" (QLKT, /tasks) — cùng filter, phân quyền, cột, gộp ô và màu như màn hình.
/// </summary>
public partial class LaboratoryTaskAppService
{
    private static readonly Dictionary<QLKTDisplayStatus, string> QlktDisplayStatusLabels = new()
    {
        [QLKTDisplayStatus.UnderReview] = "Đang xem xét YC",
        [QLKTDisplayStatus.MethodChangeRequested] = "Yêu cầu đổi PP",
        [QLKTDisplayStatus.MethodChanged] = "Đã đổi PP",
        [QLKTDisplayStatus.TestingRejected] = "Từ chối TN",
        [QLKTDisplayStatus.SupplementaryRequested] = "YC bổ sung",
        [QLKTDisplayStatus.CustomerCancelled] = "KH hủy",
        [QLKTDisplayStatus.CannotTest] = "Không TN được",
        [QLKTDisplayStatus.WaitingForAssignment] = "Chờ giao việc",
        [QLKTDisplayStatus.ToDo] = "Cần làm",
        [QLKTDisplayStatus.Testing] = "Đang thử nghiệm",
        [QLKTDisplayStatus.WaitingQLKTApproval] = "Chờ QLKT phê duyệt",
        [QLKTDisplayStatus.ResultRejected] = "Từ chối KQ",
        [QLKTDisplayStatus.WaitingQLCLApproval] = "Chờ QLCL Duyệt",
        [QLKTDisplayStatus.QLCLRejected] = "QLCL từ chối",
        [QLKTDisplayStatus.Completed] = "Hoàn thành",
        [QLKTDisplayStatus.RequestCancelled] = "Hủy bỏ",
        [QLKTDisplayStatus.New] = "Mới",
        [QLKTDisplayStatus.WaitingForPayment] = "Chờ thanh toán",
    };

    private static readonly SampleLogExportRules QlktSampleLogExportRules = new()
    {
        StatusLabel = item =>
        {
            var status = item.QLKTDisplayStatus ?? QLKTDisplayStatus.UnderReview;
            return QlktDisplayStatusLabels.TryGetValue(status, out var label) ? label : status.ToString();
        },
        IsDone = item => item.QLKTDisplayStatus == QLKTDisplayStatus.Completed,
        RowColor = GetSampleLogRowColor,
    };

    /// <summary>
    /// Xuất Excel Sổ nhận mẫu giao việc cho QLKT. Không phân trang: lấy toàn bộ theo filter đang chọn
    /// (không chọn khoảng ngày → xuất hết).
    /// </summary>
    [Authorize]
    public async Task<IRemoteStreamContent> ExportSampleAssignmentLogAsync(GetSampleAssignmentLogInput input)
    {
        input.SkipCount = 0;
        input.MaxResultCount = int.MaxValue;
        var rows = (await GetSampleAssignmentLogAsync(input)).Items.ToList();
        var filterDescription = await DescribeSampleLogFiltersAsync(input);
        return SampleLogExcelExporter.Export(rows, filterDescription, QlktSampleLogExportRules);
    }

    /// <summary>Giống FE getRowColorClass trong LabSampleAssignmentLogTab.</summary>
    private static string? GetSampleLogRowColor(SampleLogExportRow row)
    {
        var item = row.Item;
        if (item.IsReportPublished || item.TestRequestStatus == TestRequestStatus.Completed) return null;
        if (row.DeadlineDays.HasValue) return SampleLogExcelExporter.ColorRed;
        if (item.QualityApprovalStatus == QualityIndicatorApprovalStatus.PendingApproval) return SampleLogExcelExporter.ColorPurple;
        if (item.IndicatorApprovalStatus == IndicatorApprovalStatus.Entered) return SampleLogExcelExporter.ColorYellow;
        // Chỉ tiêu chưa gửi PTN: chỉ tô đỏ khi tới hạn (ở trên) — giống Sổ QLCL
        if (!item.LaboratoryTaskIndicatorId.HasValue) return null;
        if (item.TestRequestStatus == TestRequestStatus.New
            || item.TestRequestStatus == TestRequestStatus.UnderReview
            || item.IndicatorApprovalStatus == IndicatorApprovalStatus.Pending
            || item.QLKTDisplayStatus == QLKTDisplayStatus.Testing)
        {
            return SampleLogExcelExporter.ColorRed;
        }
        return null;
    }

    private async Task<string> DescribeSampleLogFiltersAsync(GetSampleAssignmentLogInput input)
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
            var names = (await _indicatorRepository.GetListAsync(i => ids.Contains(i.Id)))
                .Select(i => SampleLogExcelExporter.PlainText(i.Name))
                .OrderBy(n => n)
                .ToList();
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

        if (input.TechnicianIds is { Count: > 0 })
        {
            var names = await _userNameProvider.GetUserNamesAsync(input.TechnicianIds.Select(id => (Guid?)id));
            parts.Add($"Thử nghiệm viên: {string.Join(", ", names.Values.OrderBy(n => n))}");
        }

        if (input.QlktDisplayStatuses is { Count: > 0 })
        {
            var labels = input.QlktDisplayStatuses
                .Select(s => QlktDisplayStatusLabels.TryGetValue((QLKTDisplayStatus)s, out var l) ? l : s.ToString());
            parts.Add($"Tình trạng: {string.Join(", ", labels)}");
        }

        return SampleLogExcelExporter.JoinFilterParts(parts);
    }
}
