using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using LabSpecimenManagement.LaboratoryTasks;

namespace LabSpecimenManagement.Statistics;

/// <summary>
/// Một dòng của sheet "Sổ nhận mẫu" (= 1 chỉ tiêu trong tab "Sổ nhận mẫu giao việc" của QLKT).
/// </summary>
internal sealed class SampleReceiptLogRow
{
    public Guid SampleId { get; init; }
    public string? ContractNumber { get; init; }
    public string? SampleCode { get; init; }
    public string? SampleName { get; init; }
    public string? SampleQuantity { get; init; }
    public string? SampleStatusText { get; init; }
    public DateTime? TransferDate { get; init; }
    public DateTime? RequestCompletionDate { get; init; }
    public DateTime? TestDate { get; init; }
    public string? IndicatorName { get; init; }
    public string? MethodName { get; init; }
    public string? Unit { get; init; }
    public string? Result { get; init; }
    public string? TechnicalManagerName { get; init; }
    public string? TechnicianName { get; init; }
    public DateTime? EntryDate { get; init; }
    public DateTime? ApprovalDate { get; init; }
    public string Status { get; init; } = "";
    public string? LaboratoryName { get; init; }
}

/// <summary>
/// Ghi sheet "Sổ nhận mẫu" theo file BA: cột + gộp ô y như tab "Sổ nhận mẫu giao việc" ở /tasks.
/// </summary>
internal static class SampleReceiptLogSheet
{
    public const string SheetName = "Sổ nhận mẫu";

    /// <summary>Nhãn cột "Tình trạng" — giống QLKTDisplayStatusLabels ở FE.</summary>
    public static string GetStatusLabel(QLKTDisplayStatus status) => status switch
    {
        QLKTDisplayStatus.UnderReview => "Đang xem xét YC",
        QLKTDisplayStatus.MethodChangeRequested => "Yêu cầu đổi PP",
        QLKTDisplayStatus.MethodChanged => "Đã đổi PP",
        QLKTDisplayStatus.TestingRejected => "Từ chối TN",
        QLKTDisplayStatus.SupplementaryRequested => "YC bổ sung",
        QLKTDisplayStatus.CustomerCancelled => "KH hủy",
        QLKTDisplayStatus.CannotTest => "Không TN được",
        QLKTDisplayStatus.WaitingForAssignment => "Chờ giao việc",
        QLKTDisplayStatus.ToDo => "Cần làm",
        QLKTDisplayStatus.Testing => "Đang thử nghiệm",
        QLKTDisplayStatus.WaitingQLKTApproval => "Chờ QLKT phê duyệt",
        QLKTDisplayStatus.ResultRejected => "Từ chối KQ",
        QLKTDisplayStatus.WaitingQLCLApproval => "Chờ QLCL Duyệt",
        QLKTDisplayStatus.QLCLRejected => "QLCL từ chối",
        QLKTDisplayStatus.Completed => "Hoàn thành",
        QLKTDisplayStatus.RequestCancelled => "Hủy bỏ",
        _ => "",
    };

    private enum CellKind { Text, Date, Html }

    /// <summary>Phạm vi gộp ô của cột (giống rowSpan trên màn hình).</summary>
    private enum MergeScope
    {
        None,
        /// <summary>Gộp cả hợp đồng.</summary>
        Contract,
        /// <summary>Gộp theo mẫu.</summary>
        Sample,
        /// <summary>Gộp các dòng liền nhau cùng mẫu và cùng giá trị.</summary>
        SampleSameValue,
        /// <summary>Gộp các dòng liền nhau cùng hợp đồng và cùng giá trị.</summary>
        ContractSameValue,
    }

    private sealed record Column(string Header, Func<SampleReceiptLogRow, object?> Value, CellKind Kind, double Width, MergeScope Merge);

    private static readonly Column[] Columns =
    {
        new("Số hợp đồng", r => r.ContractNumber, CellKind.Text, 12, MergeScope.Contract),
        new("Mã số mẫu", r => r.SampleCode, CellKind.Text, 13, MergeScope.Sample),
        new("Tên mẫu", r => r.SampleName, CellKind.Text, 30, MergeScope.Sample),
        new("Lượng mẫu gửi", r => r.SampleQuantity, CellKind.Text, 16, MergeScope.Sample),
        new("Tình trạng mẫu", r => r.SampleStatusText, CellKind.Text, 20, MergeScope.Sample),
        new("Ngày nhận mẫu", r => r.TransferDate, CellKind.Date, 12, MergeScope.SampleSameValue),
        new("Ngày YC xong", r => r.RequestCompletionDate, CellKind.Date, 12, MergeScope.SampleSameValue),
        new("Thời gian TN", r => r.TestDate, CellKind.Date, 12, MergeScope.SampleSameValue),
        new("Tên chỉ tiêu", r => r.IndicatorName, CellKind.Html, 34, MergeScope.None),
        new("Phương pháp", r => r.MethodName, CellKind.Text, 26, MergeScope.None),
        new("ĐVT", r => r.Unit, CellKind.Html, 10, MergeScope.None),
        new("Kết quả", r => r.Result, CellKind.Html, 22, MergeScope.None),
        new("QL kỹ thuật", r => r.TechnicalManagerName, CellKind.Text, 20, MergeScope.ContractSameValue),
        new("Kỹ thuật viên", r => r.TechnicianName, CellKind.Text, 20, MergeScope.ContractSameValue),
        new("Ngày nhập", r => r.EntryDate, CellKind.Date, 12, MergeScope.SampleSameValue),
        new("Ngày QL duyệt", r => r.ApprovalDate, CellKind.Date, 12, MergeScope.SampleSameValue),
        new("Tình trạng", r => r.Status, CellKind.Text, 18, MergeScope.None),
        new("Phòng thí nghiệm", r => r.LaboratoryName, CellKind.Text, 22, MergeScope.ContractSameValue),
    };

    private const string DateFormat = "dd/mm/yyyy";
    private static readonly XLColor HeaderFill = XLColor.FromHtml("#DDEBF7");
    private static readonly XLColor BorderColor = XLColor.FromHtml("#999999");

    /// <param name="rows">Đã sắp theo HĐ → mẫu → chỉ tiêu (các dòng cùng HĐ / cùng mẫu phải liền nhau).</param>
    public static void Write(IXLWorksheet ws, IReadOnlyList<SampleReceiptLogRow> rows)
    {
        WriteHeader(ws);

        for (var i = 0; i < rows.Count; i++)
        {
            for (var c = 0; c < Columns.Length; c++)
            {
                WriteValue(ws.Cell(i + 2, c + 1), Columns[c], rows[i]);
            }
        }

        if (rows.Count > 0)
        {
            var data = ws.Range(2, 1, rows.Count + 1, Columns.Length);
            ApplyBorder(data.Style);
            data.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            data.Style.Alignment.WrapText = true;

            for (var c = 0; c < Columns.Length; c++)
            {
                if (Columns[c].Kind == CellKind.Date)
                {
                    ws.Range(2, c + 1, rows.Count + 1, c + 1).Style.NumberFormat.Format = DateFormat;
                }
            }

            MergeCells(ws, rows);
        }

        ws.SheetView.Freeze(1, 1);
    }

    private static void WriteHeader(IXLWorksheet ws)
    {
        for (var c = 0; c < Columns.Length; c++)
        {
            ws.Cell(1, c + 1).Value = Columns[c].Header;
            ws.Column(c + 1).Width = Columns[c].Width;
        }

        ws.Row(1).Height = 30;
        var header = ws.Range(1, 1, 1, Columns.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = HeaderFill;
        header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        header.Style.Alignment.WrapText = true;
        ApplyBorder(header.Style);
    }

    private static void ApplyBorder(IXLStyle style)
    {
        style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        style.Border.InsideBorder = XLBorderStyleValues.Thin;
        style.Border.OutsideBorderColor = BorderColor;
        style.Border.InsideBorderColor = BorderColor;
    }

    private static void WriteValue(IXLCell cell, Column column, SampleReceiptLogRow row)
    {
        var value = column.Value(row);
        if (value is string raw)
        {
            // Tên trên phiếu có thể lưu dạng dấu tách rời (NFD) → chuẩn NFC để Ctrl+F / lọc trong Excel khớp chữ gõ từ bàn phím
            value = raw.Normalize(NormalizationForm.FormC);
        }
        switch (value)
        {
            case null:
                return;
            case DateTime date:
                cell.Value = date.Date;
                return;
            case string text when column.Kind == CellKind.Html:
                WriteHtml(cell, text);
                return;
            case string text:
                if (text.Length > 0)
                {
                    cell.Value = text;
                }
                return;
        }
    }

    private static readonly Regex FormatTagRegex = new(@"(<\s*/?\s*(?:sup|sub|b|strong|i|em)\s*>|<\s*br\s*/?\s*>)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AnyTagRegex = new(@"</?[a-zA-Z][^>]*>", RegexOptions.Compiled);

    private sealed record TextRun(string Text, bool Sup, bool Sub, bool Bold, bool Italic)
    {
        public bool IsPlain => !(Sup || Sub || Bold || Italic);
    }

    /// <summary>Tên chỉ tiêu / ĐVT / kết quả có thể chứa HTML (10&lt;sup&gt;2&lt;/sup&gt;) → rich text trong Excel.</summary>
    private static void WriteHtml(IXLCell cell, string html)
    {
        if (!html.Contains('<') && !html.Contains('&'))
        {
            if (html.Length > 0)
            {
                cell.Value = html;
            }
            return;
        }

        var runs = ParseHtml(html);
        if (runs.Count == 0)
        {
            return;
        }

        if (runs.All(r => r.IsPlain))
        {
            cell.Value = string.Concat(runs.Select(r => r.Text));
            return;
        }

        var richText = cell.CreateRichText();
        foreach (var run in runs)
        {
            var part = richText.AddText(run.Text);
            if (run.Sup)
            {
                part.SetVerticalAlignment(XLFontVerticalTextAlignmentValues.Superscript);
            }
            else if (run.Sub)
            {
                part.SetVerticalAlignment(XLFontVerticalTextAlignmentValues.Subscript);
            }
            if (run.Bold)
            {
                part.SetBold();
            }
            if (run.Italic)
            {
                part.SetItalic();
            }
        }
    }

    private static List<TextRun> ParseHtml(string html)
    {
        bool sup = false, sub = false, bold = false, italic = false;
        var runs = new List<TextRun>();
        foreach (var part in FormatTagRegex.Split(html))
        {
            if (part.Length == 0)
            {
                continue;
            }

            if (FormatTagRegex.IsMatch(part) && FormatTagRegex.Match(part).Length == part.Length)
            {
                var isClosing = part.Replace(" ", "").StartsWith("</", StringComparison.Ordinal);
                var tag = part.Trim('<', '>', '/', ' ').ToLowerInvariant();
                switch (tag)
                {
                    case "br":
                        runs.Add(new TextRun("\n", sup, sub, bold, italic));
                        break;
                    case "sup":
                        sup = !isClosing;
                        break;
                    case "sub":
                        sub = !isClosing;
                        break;
                    case "b":
                    case "strong":
                        bold = !isClosing;
                        break;
                    case "i":
                    case "em":
                        italic = !isClosing;
                        break;
                }
                continue;
            }

            var plain = WebUtility.HtmlDecode(AnyTagRegex.Replace(part, ""));
            if (plain.Length > 0)
            {
                runs.Add(new TextRun(plain, sup, sub, bold, italic));
            }
        }
        return runs;
    }

    private static void MergeCells(IXLWorksheet ws, IReadOnlyList<SampleReceiptLogRow> rows)
    {
        var contractGroups = new List<(int Start, int End)>();
        for (var i = 0; i < rows.Count;)
        {
            var j = i + 1;
            while (j < rows.Count && (rows[j].ContractNumber ?? "") == (rows[i].ContractNumber ?? ""))
            {
                j++;
            }
            contractGroups.Add((i, j - 1));
            i = j;
        }

        for (var c = 0; c < Columns.Length; c++)
        {
            var column = Columns[c];
            if (column.Merge == MergeScope.None)
            {
                continue;
            }

            Func<SampleReceiptLogRow, SampleReceiptLogRow, bool> sameGroup = column.Merge switch
            {
                MergeScope.Contract => (_, _) => true,
                MergeScope.Sample => (a, b) => a.SampleId == b.SampleId,
                MergeScope.SampleSameValue => (a, b) => a.SampleId == b.SampleId && SameValue(column, a, b),
                _ => (a, b) => SameValue(column, a, b),
            };

            foreach (var (start, end) in contractGroups)
            {
                for (var k = start; k <= end;)
                {
                    var m = k;
                    while (m + 1 <= end && sameGroup(rows[k], rows[m + 1]))
                    {
                        m++;
                    }
                    if (m > k)
                    {
                        var range = ws.Range(k + 2, c + 1, m + 2, c + 1);
                        range.Merge();
                        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    }
                    k = m + 1;
                }
            }
        }
    }

    private static bool SameValue(Column column, SampleReceiptLogRow a, SampleReceiptLogRow b)
    {
        var va = column.Value(a);
        var vb = column.Value(b);
        if (va is DateTime da && vb is DateTime db)
        {
            return da.Date == db.Date;
        }
        return (va as string ?? va?.ToString() ?? "") == (vb as string ?? vb?.ToString() ?? "");
    }
}
