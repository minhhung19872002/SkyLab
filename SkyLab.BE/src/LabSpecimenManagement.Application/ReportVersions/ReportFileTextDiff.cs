using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>
/// So khác biệt phần chữ giữa 2 bản .docx (trước / sau khi sửa trong trình soạn thảo).
/// Mỗi đoạn văn = 1 dòng, mỗi hàng bảng = 1 dòng (các ô nối bằng " | ") để dòng thay đổi có ngữ cảnh (vd tên mục + giá trị).
/// Không so định dạng (đậm, font, căn lề...).
/// </summary>
public static class ReportFileTextDiff
{
    private const int MaxChanges = 30;
    private const int MaxLineLength = 300;
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    public static List<string> ExtractLines(string docxPath)
    {
        var lines = new List<string>();
        if (!File.Exists(docxPath)) return lines;
        try
        {
            using var stream = new FileStream(docxPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var doc = WordprocessingDocument.Open(stream, false);
            var main = doc.MainDocumentPart;
            var body = main?.Document?.Body;
            if (main != null && body != null)
            {
                CollectBlocks(body, lines);
                CollectUnknownTextBoxes(body, lines);
                CollectHeadersFooters(main, body, lines);
            }
        }
        catch (Exception)
        {
            // File hỏng / không phải docx → coi như không có chữ, vẫn ghi nhật ký đã sửa
        }
        return lines;
    }

    /// <summary>Danh sách thay đổi dạng chữ, rỗng nếu nội dung chữ không đổi.</summary>
    public static List<string> Compare(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        var ops = Diff(before, after);
        var changes = new List<string>();
        var removed = new List<string>();
        var added = new List<string>();

        void Flush()
        {
            var paired = Math.Min(removed.Count, added.Count);
            for (var i = 0; i < paired; i++) changes.Add($"Sửa: \"{Shorten(removed[i])}\" → \"{Shorten(added[i])}\"");
            for (var i = paired; i < removed.Count; i++) changes.Add($"Xóa: \"{Shorten(removed[i])}\"");
            for (var i = paired; i < added.Count; i++) changes.Add($"Thêm: \"{Shorten(added[i])}\"");
            removed.Clear();
            added.Clear();
        }

        foreach (var (kind, text) in ops)
        {
            if (kind == '-') removed.Add(text);
            else if (kind == '+') added.Add(text);
            else Flush();
        }
        Flush();

        if (changes.Count > MaxChanges)
        {
            var more = changes.Count - MaxChanges;
            changes = changes.Take(MaxChanges).ToList();
            changes.Add($"... và {more} thay đổi khác");
        }
        return changes;
    }

    private static void CollectBlocks(OpenXmlElement container, List<string> lines)
    {
        foreach (var child in container.ChildElements)
        {
            switch (child)
            {
                case Paragraph p:
                    AddLine(lines, ParagraphText(p));
                    break;
                case Table t:
                    foreach (var row in t.Elements<TableRow>())
                    {
                        var cells = row.Elements<TableCell>().Select(CellText).ToList();
                        if (cells.Any(c => c.Length > 0)) AddLine(lines, string.Join(" | ", cells));
                    }
                    break;
                case SdtBlock sdt when sdt.SdtContentBlock != null:
                    CollectBlocks(sdt.SdtContentBlock, lines);
                    break;
            }
        }
    }

    /// <summary>
    /// Chữ ở đầu/chân trang (vd khung chữ, tiêu đề công ty). Đi theo tham chiếu trong sectPr (first/default/even)
    /// chứ không theo thứ tự part trong gói, vì Collabora lưu lại có thể đổi rId → tránh báo sửa ảo.
    /// Collabora còn chép đầu trang mặc định sang đầu trang trang đầu/chẵn đang trống → dòng trùng chỉ lấy 1 lần.
    /// </summary>
    private static void CollectHeadersFooters(MainDocumentPart main, Body body, List<string> lines)
    {
        var visited = new HashSet<OpenXmlPart>();
        var seen = new HashSet<string>();
        foreach (var sect in body.Descendants<SectionProperties>())
        {
            foreach (var reference in sect.Elements<HeaderReference>().OrderBy(r => r.Type?.Value.ToString()))
                CollectPart(main, reference.Id?.Value, "Đầu trang", visited, seen, lines);
            foreach (var reference in sect.Elements<FooterReference>().OrderBy(r => r.Type?.Value.ToString()))
                CollectPart(main, reference.Id?.Value, "Chân trang", visited, seen, lines);
        }
    }

    /// <summary>
    /// Khung chữ nằm trong phần tử SDK không nhận ra (vd pic:txbx Collabora ghi cho ảnh watermark):
    /// đoạn văn trong đó cũng là phần tử lạ nên <see cref="ParagraphText"/> không thấy → đọc chữ thô.
    /// </summary>
    private static void CollectUnknownTextBoxes(OpenXmlElement root, List<string> lines)
    {
        foreach (var box in root.Descendants<OpenXmlUnknownElement>().Where(e => e.LocalName == "txbxContent"))
        {
            var text = Normalize(string.Concat(box.Descendants<OpenXmlUnknownElement>()
                .Where(e => e.LocalName == "t")
                .Select(e => e.InnerText)));
            if (text.Length > 0) lines.Add($"Khung chữ: {text}");
        }
    }

    private static void CollectPart(MainDocumentPart main, string? relationshipId, string label,
        HashSet<OpenXmlPart> visited, HashSet<string> seen, List<string> lines)
    {
        if (string.IsNullOrEmpty(relationshipId)) return;
        OpenXmlPart part;
        try { part = main.GetPartById(relationshipId); }
        catch (ArgumentOutOfRangeException) { return; }
        if (!visited.Add(part)) return;

        OpenXmlElement? root = part switch
        {
            HeaderPart h => h.Header,
            FooterPart f => f.Footer,
            _ => null,
        };
        if (root == null) return;

        var partLines = new List<string>();
        CollectBlocks(root, partLines);
        CollectUnknownTextBoxes(root, partLines);
        lines.AddRange(partLines.Select(l => $"{label}: {l}").Where(seen.Add));
    }

    private static string CellText(TableCell cell)
        => Normalize(string.Join(" ", cell.Descendants<Paragraph>()
            .Where(p => !p.Ancestors<Paragraph>().Any())
            .Select(ParagraphText)
            .Where(s => s.Length > 0)));

    // Khung chữ được Word lưu 2 lần (mc:Choice + mc:Fallback) → bỏ bản Fallback để không đếm trùng
    private static string ParagraphText(Paragraph p) => Normalize(string.Concat(p.Descendants<Text>()
        .Where(t => !t.Ancestors<AlternateContentFallback>().Any())
        .Select(t => t.Text)));

    private static string Normalize(string s) => Whitespace.Replace(s, " ").Trim();

    private static void AddLine(List<string> lines, string text)
    {
        if (text.Length > 0) lines.Add(text);
    }

    private static string Shorten(string s) => s.Length <= MaxLineLength ? s : s[..(MaxLineLength - 1)] + "…";

    /// <summary>Diff theo dòng (LCS): ' ' giữ nguyên, '-' bỏ, '+' thêm.</summary>
    private static List<(char Kind, string Text)> Diff(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        // Bỏ phần đầu/cuối giống nhau để bảng LCS nhỏ
        var start = 0;
        while (start < a.Count && start < b.Count && a[start] == b[start]) start++;
        var endA = a.Count;
        var endB = b.Count;
        while (endA > start && endB > start && a[endA - 1] == b[endB - 1]) { endA--; endB--; }

        var n = endA - start;
        var m = endB - start;
        var lcs = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
        for (var j = m - 1; j >= 0; j--)
            lcs[i, j] = a[start + i] == b[start + j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);

        var result = new List<(char, string)>();
        int x = 0, y = 0;
        while (x < n && y < m)
        {
            if (a[start + x] == b[start + y]) { result.Add((' ', a[start + x])); x++; y++; }
            else if (lcs[x + 1, y] >= lcs[x, y + 1]) { result.Add(('-', a[start + x])); x++; }
            else { result.Add(('+', b[start + y])); y++; }
        }
        for (; x < n; x++) result.Add(('-', a[start + x]));
        for (; y < m; y++) result.Add(('+', b[start + y]));
        return result;
    }
}
