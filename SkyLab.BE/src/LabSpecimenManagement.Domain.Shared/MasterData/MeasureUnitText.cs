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
}
