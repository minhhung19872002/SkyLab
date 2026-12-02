using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

namespace LabSpecimenManagement.Common;

/// <summary>
/// Ghi chuỗi HTML định dạng (tên chỉ tiêu / phương pháp / ĐVT: BOD&lt;sub&gt;5&lt;/sub&gt;, 10&lt;sup&gt;2&lt;/sup&gt;)
/// vào ô Excel dạng rich text — chỉ số trên/dưới, đậm, nghiêng giống màn hình.
/// </summary>
internal static class ExcelHtmlText
{
    private static readonly Regex FormatTagRegex = new(@"(<\s*/?\s*(?:sup|sub|b|strong|i|em)\s*>|<\s*br\s*/?\s*>)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AnyTagRegex = new(@"</?[a-zA-Z][^>]*>", RegexOptions.Compiled);

    private sealed record TextRun(string Text, bool Sup, bool Sub, bool Bold, bool Italic)
    {
        public bool IsPlain => !(Sup || Sub || Bold || Italic);
    }

    /// <summary>Tên chỉ tiêu / ĐVT / kết quả có thể chứa HTML (10&lt;sup&gt;2&lt;/sup&gt;) → rich text trong Excel.</summary>
    public static void Write(IXLCell cell, string html)
    {
        if (!html.Contains('<') && !html.Contains('&'))
        {
            if (html.Length > 0)
            {
                cell.Value = html;
            }
            return;
        }

        var runs = TrimEdges(ParseHtml(html));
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

    /// <summary>Bỏ khoảng trắng đầu/cuối cả chuỗi kể cả khi nằm trong thẻ (vd "&lt;i&gt;Pseudomonas &lt;/i&gt;").</summary>
    private static List<TextRun> TrimEdges(List<TextRun> runs)
    {
        runs.RemoveAll(r => r.Text.Length == 0);
        while (runs.Count > 0 && string.IsNullOrWhiteSpace(runs[0].Text))
        {
            runs.RemoveAt(0);
        }
        while (runs.Count > 0 && string.IsNullOrWhiteSpace(runs[^1].Text))
        {
            runs.RemoveAt(runs.Count - 1);
        }
        if (runs.Count > 0)
        {
            runs[0] = runs[0] with { Text = runs[0].Text.TrimStart() };
            runs[^1] = runs[^1] with { Text = runs[^1].Text.TrimEnd() };
        }
        return runs;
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
}
