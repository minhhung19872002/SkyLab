using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LabSpecimenManagement.Common;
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
    /// <summary>BA TIHE_3011: cảnh báo khi còn ≤ 14 ngày tới "Ngày YC xong" (gồm cả đã quá hạn).</summary>
    private const int SampleLogDeadlineWarningDays = 14;

    private const string ExportColorRed = "#FFCCC7";
    private const string ExportColorYellow = "#FFF7E6";
    private const string ExportColorPurple = "#EFDBFF";
    private const string ExportColorHeader = "#D9E1F2";
    private const string ExportColorDeadlineText = "#CF1322";

    private static readonly Regex HtmlTagRegex = new("<[^>]+>", RegexOptions.Compiled);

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
    };

    private static readonly HashSet<IndicatorApprovalStatus> TerminalIndicatorStatuses = new()
    {
        IndicatorApprovalStatus.CustomerCancelled,
        IndicatorApprovalStatus.TestingRejected,
        IndicatorApprovalStatus.CannotTest,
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

        var today = VietnamTime.Today;
        var exportRows = BuildSampleLogExportRows(rows, today);
        var filterDescription = await DescribeSampleLogFiltersAsync(input);

        using var workbook = new XLWorkbook();
        WriteSampleLogMergedSheet(workbook.Worksheets.Add("Sổ nhận mẫu"), exportRows, filterDescription);
        WriteSampleLogFlatSheet(workbook.Worksheets.Add("Dữ liệu lọc"), exportRows);

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var now = DateTimeOffset.UtcNow.ToOffset(VietnamTime.Offset);
        var fileName = $"SoNhanMauGiaoViec_{now:yyyyMMdd_HHmm}.xlsx";
        return new RemoteStreamContent(stream, fileName,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }

    #region Build rows

    private sealed class SampleLogExportRow
    {
        public SampleAssignmentLogDto Item { get; init; } = default!;
        public DateTime? TransferDate { get; init; }
        public DateTime? RequestCompletionDate { get; init; }
        public DateTime? TestDate { get; init; }
        public DateTime? EntryDate { get; init; }
        public DateTime? QlktApprovalDate { get; init; }
        public string StatusLabel { get; init; } = "";
        public int? DeadlineDays { get; init; }
        public int? ContractDeadlineDays { get; set; }
        public int? SampleDeadlineDays { get; set; }
        public string? FillColor { get; set; }
    }

    private static List<SampleLogExportRow> BuildSampleLogExportRows(List<SampleAssignmentLogDto> items, DateTime today)
    {
        var rows = items.Select(item =>
        {
            var status = item.QLKTDisplayStatus ?? QLKTDisplayStatus.UnderReview;
            var requestDate = ToVietnamDate(item.RequestCompletionDate);
            return new SampleLogExportRow
            {
                Item = item,
                TransferDate = ToVietnamDate(item.TransferDate),
                RequestCompletionDate = requestDate,
                TestDate = ToVietnamDate(item.TestDate),
                EntryDate = ToVietnamDate(item.EntryDate),
                QlktApprovalDate = ToVietnamDate(item.QlktApprovalDate),
                StatusLabel = QlktDisplayStatusLabels.TryGetValue(status, out var label) ? label : status.ToString(),
                DeadlineDays = GetSampleLogDeadlineDays(item, requestDate, today),
            };
        }).ToList();

        // Hạn gần nhất theo Số HĐ / theo mẫu → chữ đỏ đậm ở cột Số HĐ / Mã mẫu (giống màn hình)
        var contractDeadlines = NearestDeadlineBy(rows, r => r.Item.ContractNumber ?? "");
        var sampleDeadlines = NearestDeadlineBy(rows, r => r.Item.SampleId.ToString());
        foreach (var row in rows)
        {
            row.ContractDeadlineDays = contractDeadlines.TryGetValue(row.Item.ContractNumber ?? "", out var c) ? c : null;
            row.SampleDeadlineDays = sampleDeadlines.TryGetValue(row.Item.SampleId.ToString(), out var s) ? s : null;
            row.FillColor = GetSampleLogRowColor(row);
        }

        return rows;
    }

    /// <summary>Giống FE getSampleLogDeadlineDays: dòng "Hoàn thành" / đã đóng → không cảnh báo.</summary>
    private static int? GetSampleLogDeadlineDays(SampleAssignmentLogDto item, DateTime? requestDate, DateTime today)
    {
        var isClosed = item.IsReportPublished
            || item.TestRequestStatus == TestRequestStatus.Completed
            || item.TestRequestStatus == TestRequestStatus.Cancelled
            || (item.IndicatorApprovalStatus.HasValue && TerminalIndicatorStatuses.Contains(item.IndicatorApprovalStatus.Value))
            || item.QLKTDisplayStatus == QLKTDisplayStatus.Completed;
        if (isClosed || !requestDate.HasValue) return null;

        var days = (requestDate.Value - today).Days;
        return days <= SampleLogDeadlineWarningDays ? days : null;
    }

    /// <summary>Giống FE getRowColorClass trong LabSampleAssignmentLogTab.</summary>
    private static string? GetSampleLogRowColor(SampleLogExportRow row)
    {
        var item = row.Item;
        if (item.IsReportPublished || item.TestRequestStatus == TestRequestStatus.Completed) return null;
        if (row.DeadlineDays.HasValue) return ExportColorRed;
        if (item.QualityApprovalStatus == QualityIndicatorApprovalStatus.PendingApproval) return ExportColorPurple;
        if (item.IndicatorApprovalStatus == IndicatorApprovalStatus.Entered) return ExportColorYellow;
        if (item.TestRequestStatus == TestRequestStatus.New
            || item.TestRequestStatus == TestRequestStatus.UnderReview
            || item.IndicatorApprovalStatus == IndicatorApprovalStatus.Pending
            || item.QLKTDisplayStatus == QLKTDisplayStatus.Testing)
        {
            return ExportColorRed;
        }
        return null;
    }

    private static Dictionary<string, int> NearestDeadlineBy(List<SampleLogExportRow> rows, Func<SampleLogExportRow, string> keyOf)
    {
        var nearest = new Dictionary<string, int>();
        foreach (var row in rows.Where(r => r.DeadlineDays.HasValue))
        {
            var key = keyOf(row);
            if (!nearest.TryGetValue(key, out var current) || row.DeadlineDays!.Value < current)
                nearest[key] = row.DeadlineDays!.Value;
        }
        return nearest;
    }

    /// <summary>Ngày theo lịch Việt Nam (server có thể chạy UTC).</summary>
    private static DateTime? ToVietnamDate(DateTime? value)
    {
        if (!value.HasValue) return null;
        var v = value.Value;
        var kind = v.Kind == DateTimeKind.Unspecified ? DateTimeKind.Local : v.Kind;
        return new DateTimeOffset(DateTime.SpecifyKind(v, kind)).ToOffset(VietnamTime.Offset).Date;
    }

    private static string DescribeDeadline(int days) =>
        days < 0 ? $"Trễ hạn {-days} ngày" : days == 0 ? "Hết hạn hôm nay" : $"Còn {days} ngày tới hạn";

    private static string PlainText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var text = WebUtility.HtmlDecode(HtmlTagRegex.Replace(value, ""));
        return text.Trim().Normalize(NormalizationForm.FormC);
    }

    private async Task<string> DescribeSampleLogFiltersAsync(GetSampleAssignmentLogInput input)
    {
        var parts = new List<string>();

        if (input.FromDate.HasValue || input.ToDate.HasValue)
        {
            var from = input.FromDate.HasValue ? input.FromDate.Value.ToString("dd/MM/yyyy") : "...";
            var to = input.ToDate.HasValue ? input.ToDate.Value.ToString("dd/MM/yyyy") : "...";
            parts.Add($"Ngày nhận mẫu: {from} - {to}");
        }
        else
        {
            parts.Add("Ngày nhận mẫu: tất cả");
        }

        if (!string.IsNullOrWhiteSpace(input.Search))
            parts.Add($"Tìm kiếm: \"{input.Search.Trim()}\"");

        if (input.IndicatorIds is { Count: > 0 })
        {
            var ids = input.IndicatorIds.ToList();
            var names = (await _indicatorRepository.GetListAsync(i => ids.Contains(i.Id)))
                .Select(i => PlainText(i.Name))
                .OrderBy(n => n)
                .ToList();
            parts.Add($"Chỉ tiêu: {string.Join(", ", names)}");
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

        return string.Join("  |  ", parts);
    }

    #endregion

    #region Write sheets

    private static readonly string[] SampleLogHeaders =
    {
        "Số hợp đồng", "Mã số mẫu", "Tên mẫu", "Lượng mẫu gửi", "Tình trạng mẫu", "Ngày nhận mẫu",
        "Ngày YC xong", "Thời gian TN", "Tên chỉ tiêu", "Phương pháp", "ĐVT", "Kết quả",
        "QL kỹ thuật", "Kỹ thuật viên", "Ngày nhập", "Ngày QL duyệt", "Tình trạng",
    };

    private static readonly double[] SampleLogColumnWidths =
    {
        14, 14, 28, 14, 16, 13, 13, 13, 34, 28, 10, 18, 22, 22, 13, 13, 20,
    };

    private const int SampleLogColumnCount = 17;

    /// <summary>Giá trị cell theo thứ tự cột của SampleLogHeaders.</summary>
    private static object?[] SampleLogCellValues(SampleLogExportRow row)
    {
        var item = row.Item;
        return new object?[]
        {
            PlainText(item.ContractNumber),
            PlainText(item.SampleCode),
            PlainText(item.SampleName),
            PlainText(item.SampleQuantity),
            PlainText(item.SampleStatusText),
            row.TransferDate,
            row.RequestCompletionDate,
            row.TestDate,
            PlainText(item.IndicatorName),
            PlainText(item.MethodName),
            PlainText(item.Unit),
            PlainText(item.Result),
            PlainText(item.TechnicalManagerName),
            PlainText(item.TechnicianName),
            row.EntryDate,
            row.QlktApprovalDate,
            row.StatusLabel,
        };
    }

    private static void SetCellValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case DateTime date:
                cell.Value = date;
                cell.Style.DateFormat.Format = "dd/MM/yyyy";
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                break;
            case string text when text.Length > 0:
                cell.Value = text;
                break;
            default:
                cell.Value = Blank.Value;
                break;
        }
    }

    private static void WriteSampleLogHeader(IXLWorksheet ws, int headerRow)
    {
        for (var c = 0; c < SampleLogColumnCount; c++)
        {
            ws.Cell(headerRow, c + 1).Value = SampleLogHeaders[c];
            ws.Column(c + 1).Width = SampleLogColumnWidths[c];
        }

        var header = ws.Range(headerRow, 1, headerRow, SampleLogColumnCount);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml(ExportColorHeader);
        header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        header.Style.Alignment.WrapText = true;
        header.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        header.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    /// <summary>Sheet 1: giống màn hình — gộp ô theo Số HĐ / mẫu / ngày / người, tô màu dòng, chú thích.</summary>
    private static void WriteSampleLogMergedSheet(IXLWorksheet ws, List<SampleLogExportRow> rows, string filterDescription)
    {
        ws.Style.Font.FontName = "Times New Roman";
        ws.Style.Font.FontSize = 11;

        var titleCell = ws.Cell(1, 1);
        titleCell.Value = "SỔ NHẬN MẪU GIAO VIỆC";
        titleCell.Style.Font.Bold = true;
        titleCell.Style.Font.FontSize = 14;

        var now = DateTimeOffset.UtcNow.ToOffset(VietnamTime.Offset);
        ws.Cell(2, 1).Value = $"Xuất lúc {now:HH:mm dd/MM/yyyy}  |  {filterDescription}  |  Số dòng: {rows.Count}";
        ws.Cell(2, 1).Style.Font.Italic = true;

        // Chú thích màu (giống SampleLogColorLegend, có màu tím QLCL)
        ws.Cell(3, 1).Value = "Chú thích:";
        ws.Cell(3, 1).Style.Font.Bold = true;
        var deadlineLegend = ws.Cell(3, 2);
        deadlineLegend.Value = $"Số HĐ / Mã mẫu chữ đỏ đậm = Sắp tới hạn / trễ hạn (còn ≤ {SampleLogDeadlineWarningDays} ngày tới Ngày YC xong), cả dòng nền đỏ";
        deadlineLegend.Style.Font.FontColor = XLColor.FromHtml(ExportColorDeadlineText);
        deadlineLegend.Style.Font.Bold = true;
        WriteLegendSwatch(ws, 4, 2, ExportColorRed, "Nền đỏ, chữ thường = Cần làm / Đang thử nghiệm (chưa tới hạn)");
        WriteLegendSwatch(ws, 5, 2, ExportColorYellow, "Chờ QLKT duyệt");
        WriteLegendSwatch(ws, 6, 2, ExportColorPurple, "Chờ QLCL duyệt");

        const int headerRow = 8;
        WriteSampleLogHeader(ws, headerRow);
        ws.Row(headerRow).Height = 30;

        var firstDataRow = headerRow + 1;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = firstDataRow + i;
            var row = rows[i];
            var values = SampleLogCellValues(row);
            for (var c = 0; c < SampleLogColumnCount; c++)
                SetCellValue(ws.Cell(r, c + 1), values[c]);

            if (row.FillColor != null)
                ws.Range(r, 1, r, SampleLogColumnCount).Style.Fill.BackgroundColor = XLColor.FromHtml(row.FillColor);

            // Chỉ đánh dấu ô đầu của vùng sẽ gộp (ô ẩn trong vùng gộp không hiển thị)
            var prev = i > 0 ? rows[i - 1].Item : null;
            var isContractStart = prev == null || prev.ContractNumber != row.Item.ContractNumber;
            var isSampleStart = isContractStart || prev!.SampleId != row.Item.SampleId;
            if (isContractStart && row.ContractDeadlineDays.HasValue)
                MarkDeadlineCell(ws.Cell(r, 1), row.ContractDeadlineDays.Value);
            if (isSampleStart && row.SampleDeadlineDays.HasValue)
                MarkDeadlineCell(ws.Cell(r, 2), row.SampleDeadlineDays.Value);
        }

        if (rows.Count > 0)
        {
            MergeSampleLogCells(ws, rows, firstDataRow);

            var data = ws.Range(firstDataRow, 1, firstDataRow + rows.Count - 1, SampleLogColumnCount);
            data.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            data.Style.Alignment.WrapText = true;
            data.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            data.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        }
        else
        {
            WriteNoDataRow(ws, firstDataRow, SampleLogColumnCount);
        }

        ws.SheetView.FreezeRows(headerRow);
    }

    private static void WriteNoDataRow(IXLWorksheet ws, int row, int columnCount)
    {
        var range = ws.Range(row, 1, row, columnCount);
        range.Merge();
        range.Value = "Không có dữ liệu phù hợp với bộ lọc";
        range.Style.Font.Italic = true;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
    }

    private static void WriteLegendSwatch(IXLWorksheet ws, int row, int col, string color, string label)
    {
        ws.Cell(row, col).Value = label;
        var swatch = ws.Range(row, col, row, col + 4).Merge();
        swatch.Style.Fill.BackgroundColor = XLColor.FromHtml(color);
    }

    private static void MarkDeadlineCell(IXLCell cell, int days)
    {
        cell.Style.Font.FontColor = XLColor.FromHtml(ExportColorDeadlineText);
        cell.Style.Font.Bold = true;
        // Đặt Author cố định: mặc định ClosedXML lấy Environment.UserName của máy chủ
        cell.GetComment().SetAuthor("LIMS").AddText(DescribeDeadline(days));
    }

    /// <summary>
    /// Gộp ô giống processDataForRowSpan trên màn hình:
    /// Số HĐ theo HĐ; thông tin mẫu theo mẫu trong HĐ; ngày theo mẫu trong HĐ;
    /// QL kỹ thuật / Kỹ thuật viên theo giá trị liên tiếp trong HĐ.
    /// </summary>
    private static void MergeSampleLogCells(IXLWorksheet ws, List<SampleLogExportRow> rows, int firstDataRow)
    {
        string Contract(SampleLogExportRow r) => r.Item.ContractNumber ?? "";
        string ContractSample(SampleLogExportRow r) => $"{Contract(r)}|{r.Item.SampleId}";
        string DateKey(DateTime? d) => d?.ToString("yyyy-MM-dd") ?? "";

        MergeRuns(ws, rows, firstDataRow, 1, Contract, _ => "");
        foreach (var col in new[] { 2, 3, 4, 5 })
            MergeRuns(ws, rows, firstDataRow, col, Contract, r => r.Item.SampleId.ToString());

        MergeRuns(ws, rows, firstDataRow, 6, ContractSample, r => DateKey(r.TransferDate));
        MergeRuns(ws, rows, firstDataRow, 7, ContractSample, r => DateKey(r.RequestCompletionDate));
        MergeRuns(ws, rows, firstDataRow, 8, ContractSample, r => DateKey(r.TestDate));
        MergeRuns(ws, rows, firstDataRow, 13, Contract, r => r.Item.TechnicalManagerName ?? "");
        MergeRuns(ws, rows, firstDataRow, 14, Contract, r => r.Item.TechnicianName ?? "");
        MergeRuns(ws, rows, firstDataRow, 15, ContractSample, r => DateKey(r.EntryDate));
        MergeRuns(ws, rows, firstDataRow, 16, ContractSample, r => DateKey(r.QlktApprovalDate));
    }

    /// <summary>Gộp các dòng liên tiếp cùng nhóm (boundaryKey) và cùng giá trị (valueKey).</summary>
    private static void MergeRuns(
        IXLWorksheet ws,
        List<SampleLogExportRow> rows,
        int firstDataRow,
        int column,
        Func<SampleLogExportRow, string> boundaryKey,
        Func<SampleLogExportRow, string> valueKey)
    {
        var start = 0;
        while (start < rows.Count)
        {
            var end = start;
            while (end + 1 < rows.Count
                   && boundaryKey(rows[end + 1]) == boundaryKey(rows[start])
                   && valueKey(rows[end + 1]) == valueKey(rows[start]))
            {
                end++;
            }

            if (end > start)
                ws.Range(firstDataRow + start, column, firstDataRow + end, column).Merge();

            start = end + 1;
        }
    }

    /// <summary>Sheet 2: bảng phẳng không gộp ô, có AutoFilter (ô gộp làm hỏng filter của Excel).</summary>
    private static void WriteSampleLogFlatSheet(IXLWorksheet ws, List<SampleLogExportRow> rows)
    {
        ws.Style.Font.FontName = "Times New Roman";
        ws.Style.Font.FontSize = 11;

        const int headerRow = 1;
        WriteSampleLogHeader(ws, headerRow);
        var deadlineCol = SampleLogColumnCount + 1;
        ws.Cell(headerRow, deadlineCol).Value = "Cảnh báo hạn";
        ws.Cell(headerRow, deadlineCol).Style = ws.Cell(headerRow, 1).Style;
        ws.Column(deadlineCol).Width = 22;

        for (var i = 0; i < rows.Count; i++)
        {
            var r = headerRow + 1 + i;
            var row = rows[i];
            var values = SampleLogCellValues(row);
            for (var c = 0; c < SampleLogColumnCount; c++)
                SetCellValue(ws.Cell(r, c + 1), values[c]);
            SetCellValue(ws.Cell(r, deadlineCol), row.DeadlineDays.HasValue ? DescribeDeadline(row.DeadlineDays.Value) : null);

            if (row.FillColor != null)
                ws.Range(r, 1, r, deadlineCol).Style.Fill.BackgroundColor = XLColor.FromHtml(row.FillColor);
        }
        if (rows.Count == 0)
            ws.Cell(headerRow + 1, 1).Value = "Không có dữ liệu phù hợp với bộ lọc";

        var lastRow = headerRow + Math.Max(rows.Count, 1);
        var range = ws.Range(headerRow, 1, lastRow, deadlineCol);
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range.SetAutoFilter();
        ws.SheetView.FreezeRows(headerRow);
    }

    #endregion
}
