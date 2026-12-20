using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Chuẩn hoá chữ Đơn vị tính (ĐVT) để so khớp với danh mục <see cref="MeasureUnit"/>.
/// <list type="bullet">
/// <item><see cref="Clean"/> / <see cref="Key"/>: chữ thường (tên trong danh mục, ĐVT của dịch vụ, ô Excel).</item>
/// <item><see cref="CleanHtml"/> / <see cref="HtmlKey"/>: ĐVT lưu dạng HTML (ĐVT chỉ tiêu của công việc, FormattedUnit)
/// → bỏ thẻ + giải mã entity trước khi so.</item>
/// <item><see cref="Format"/> / <see cref="Plain"/>: ĐVT có chỉ số trên / dưới (công thức hoá học: m³, H₂O)
/// → HTML chuẩn chỉ giữ &lt;sup&gt; / &lt;sub&gt;, và chữ thường tương ứng.</item>
/// </list>
/// So khớp không phân biệt hoa thường; khoảng trắng thừa / NBSP / dạng Unicode (NFC) không làm khác ĐVT.
/// </summary>
public static class MeasureUnitText
{
    public const int MaxNameLength = 50;

    /// <summary>
    /// ĐVT chỉ tiêu của công việc khi người dùng xoá trống: giữ chữ HTML rỗng (không để null)
    /// vì null làm màn hình fallback về ĐVT mặc định của phương pháp.
    /// </summary>
    public const string BlankHtml = "<p></p>";

    private static readonly Regex TagRegex = new("<[^>]*>", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    /// <summary>Chữ thường: NFC, NBSP → khoảng trắng, gộp khoảng trắng, cắt 2 đầu. Trống → "".</summary>
    public static string Clean(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var text = value.Normalize(NormalizationForm.FormC).Replace('\u00A0', ' ');
        return WhitespaceRegex.Replace(text, " ").Trim();
    }

    /// <summary>Chữ dạng HTML: bỏ thẻ, giải mã entity (&amp;#181; → µ) rồi <see cref="Clean"/>.</summary>
    public static string CleanHtml(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return Clean(WebUtility.HtmlDecode(TagRegex.Replace(value, string.Empty)));
    }

    /// <summary>Khoá so khớp của chữ thường (không phân biệt hoa thường).</summary>
    public static string Key(string? value) => Clean(value).ToLowerInvariant();

    /// <summary>Khoá so khớp của chữ dạng HTML (không phân biệt hoa thường).</summary>
    public static string HtmlKey(string? value) => CleanHtml(value).ToLowerInvariant();

    /// <summary>Tên ĐVT (chữ thường) → HTML để lưu vào ĐVT chỉ tiêu của công việc (chỉ thoát &amp; &lt; &gt;, giữ nguyên chữ có dấu).</summary>
    public static string ToHtml(string name)
        => name.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>ĐVT dạng HTML không còn chữ nào (vd. "&lt;p&gt;&lt;/p&gt;" khi người dùng xoá trống).</summary>
    public static bool IsBlankHtml(string? value) => CleanHtml(value).Length == 0;

    /// <summary>
    /// Độ dài tối đa của tên ĐVT có định dạng (HTML) = độ dài cột FormattedUnit của dịch vụ.
    /// Giới hạn 50 ký tự của người dùng chỉ tính trên chữ thường; cái này chỉ chặn trường hợp định dạng quá vụn.
    /// </summary>
    public const int MaxFormattedNameLength = 500;

    private static readonly Regex FormatTokenRegex = new(
        @"<\s*(?<close>/)?\s*(?<tag>[a-zA-Z][a-zA-Z0-9]*)\b[^>]*>",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> SpaceTags = new(System.StringComparer.OrdinalIgnoreCase)
    {
        "p", "div", "br", "li", "ul", "ol", "tr", "td", "th", "table", "h1", "h2", "h3", "h4", "h5", "h6",
    };

    private enum Script : byte { None, Sup, Sub }

    /// <summary>
    /// HTML chuẩn của tên ĐVT: chỉ giữ chỉ số trên (&lt;sup&gt;) / dưới (&lt;sub&gt;).
    /// <list type="bullet">
    /// <item>Thẻ khác (b, i, span...) bị bỏ, giữ chữ; thẻ khối (p, div, br...) thành khoảng trắng.</item>
    /// <item>Lồng nhau → theo thẻ trong cùng; thẻ trống / không đóng / đóng thừa không lỗi.</item>
    /// <item>Entity được giải mã (&amp;#179; → ³) rồi thoát lại đúng &amp; &lt; &gt;; NFC; NBSP / khoảng trắng thừa gộp lại, cắt 2 đầu.</item>
    /// <item>Khoảng trắng chỉ thuộc chỉ số khi 2 bên đều là chỉ số cùng loại.</item>
    /// <item>Chữ thường (không thẻ) cũng dùng được: "m3" → "m3".</item>
    /// </list>
    /// Trống → "".
    /// </summary>
    public static string Format(string? value)
    {
        var chars = ToScriptChars(value);
        var sb = new StringBuilder();
        var i = 0;
        while (i < chars.Count)
        {
            var script = chars[i].Script;
            var run = new StringBuilder();
            while (i < chars.Count && chars[i].Script == script)
            {
                run.Append(chars[i].Char);
                i++;
            }

            var text = ToHtml(run.ToString());
            sb.Append(script switch
            {
                Script.Sup => $"<sup>{text}</sup>",
                Script.Sub => $"<sub>{text}</sub>",
                _ => text,
            });
        }

        return sb.ToString();
    }

    /// <summary>Chữ thường của tên ĐVT (có thể có định dạng): bỏ định dạng, đã chuẩn hoá như <see cref="Format"/>.</summary>
    public static string Plain(string? value)
    {
        var sb = new StringBuilder();
        foreach (var c in ToScriptChars(value))
        {
            sb.Append(c.Char);
        }
        return sb.ToString();
    }

    /// <summary>Khoá so khớp bỏ qua định dạng (m3 = m³, không phân biệt hoa thường) – dùng chống trùng tên.</summary>
    public static string TextKey(string? value) => Plain(value).ToLowerInvariant();

    /// <summary>Khoá so khớp tính cả định dạng (m3 ≠ m³, không phân biệt hoa thường).</summary>
    public static string FormatKey(string? value) => Format(value).ToLowerInvariant();

    /// <summary>Tên ĐVT có chỉ số trên / dưới.</summary>
    public static bool HasFormat(string? value) => Format(value).Contains('<');

    private readonly record struct ScriptChar(char Char, Script Script);

    /// <summary>
    /// Ký tự chỉ số Unicode gõ / dán sẵn (m³, H₂O, cm⁻¹) → chữ thường + định dạng &lt;sup&gt; / &lt;sub&gt;,
    /// để "m³" Unicode trùng với "m&lt;sup&gt;3&lt;/sup&gt;" và khớp "m3" khi so bỏ định dạng.
    /// </summary>
    private static readonly Dictionary<char, ScriptChar> UnicodeScriptChars = BuildUnicodeScriptChars();

    private static Dictionary<char, ScriptChar> BuildUnicodeScriptChars()
    {
        const string normal = "0123456789+-=()";
        const string sup = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾";
        const string sub = "₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎";
        var map = new Dictionary<char, ScriptChar>();
        for (var i = 0; i < normal.Length; i++)
        {
            map[sup[i]] = new ScriptChar(normal[i], Script.Sup);
            map[sub[i]] = new ScriptChar(normal[i], Script.Sub);
        }
        return map;
    }

    /// <summary>Tách HTML thành từng ký tự kèm loại chỉ số, đã chuẩn hoá khoảng trắng.</summary>
    private static List<ScriptChar> ToScriptChars(string? value)
    {
        var raw = new List<ScriptChar>();
        if (string.IsNullOrEmpty(value))
        {
            return raw;
        }

        var stack = new List<Script>();
        Script Current() => stack.Count == 0 ? Script.None : stack[^1];

        void AddText(string text)
        {
            if (text.Length == 0)
            {
                return;
            }
            var decoded = WebUtility.HtmlDecode(text).Normalize(NormalizationForm.FormC);
            var script = Current();
            foreach (var ch in decoded)
            {
                if (UnicodeScriptChars.TryGetValue(ch, out var mapped))
                {
                    raw.Add(mapped);
                    continue;
                }
                raw.Add(new ScriptChar(char.IsWhiteSpace(ch) ? ' ' : ch, script));
            }
        }

        var last = 0;
        foreach (Match m in FormatTokenRegex.Matches(value))
        {
            AddText(value[last..m.Index]);
            last = m.Index + m.Length;

            var tag = m.Groups["tag"].Value.ToLowerInvariant();
            var closing = m.Groups["close"].Success;
            if (tag is "sup" or "sub")
            {
                var script = tag == "sup" ? Script.Sup : Script.Sub;
                if (!closing)
                {
                    stack.Add(script);
                }
                else
                {
                    var idx = stack.LastIndexOf(script);
                    if (idx >= 0)
                    {
                        stack.RemoveAt(idx);
                    }
                }
            }
            else if (SpaceTags.Contains(tag))
            {
                raw.Add(new ScriptChar(' ', Script.None));
            }
        }
        AddText(value[last..]);

        // Gộp khoảng trắng, cắt 2 đầu; khoảng trắng giữ loại chỉ số chỉ khi 2 bên cùng loại
        var result = new List<ScriptChar>(raw.Count);
        for (var i = 0; i < raw.Count; i++)
        {
            if (raw[i].Char != ' ')
            {
                result.Add(raw[i]);
                continue;
            }

            var next = i + 1;
            while (next < raw.Count && raw[next].Char == ' ')
            {
                next++;
            }
            if (result.Count > 0 && next < raw.Count)
            {
                var before = result[^1].Script;
                result.Add(new ScriptChar(' ', before == raw[next].Script ? before : Script.None));
            }
            i = next - 1;
        }

        return result;
    }
}
