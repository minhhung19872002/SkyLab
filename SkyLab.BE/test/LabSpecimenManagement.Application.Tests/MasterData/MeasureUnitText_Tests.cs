using System.Text;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.MasterData;

/// <summary>Tên ĐVT có chỉ số trên / dưới (công thức hoá học): chuẩn hoá HTML, chữ thường, khoá so khớp.</summary>
public class MeasureUnitText_Tests
{
    [Theory]
    // Chữ thường không định dạng
    [InlineData("m3", "m3")]
    [InlineData("mg/kg", "mg/kg")]
    // Chỉ số trên / dưới giữ nguyên
    [InlineData("m<sup>3</sup>", "m<sup>3</sup>")]
    [InlineData("H<sub>2</sub>O", "H<sub>2</sub>O")]
    [InlineData("mg CaCO<sub>3</sub>/L", "mg CaCO<sub>3</sub>/L")]
    [InlineData("<sup>o</sup>C", "<sup>o</sup>C")]
    // Đoạn bọc của trình soạn thảo, thẻ hoa / có thuộc tính
    [InlineData("<p>m<sup>3</sup></p>", "m<sup>3</sup>")]
    [InlineData("<p>CFU/cm<SUP>2</SUP></p>", "CFU/cm<sup>2</sup>")]
    [InlineData("m<sup class=\"x\">3</sup>", "m<sup>3</sup>")]
    [InlineData("m< sup >3</ sup >", "m<sup>3</sup>")]
    // Đậm / nghiêng / span bị bỏ, giữ chữ
    [InlineData("<strong>mg</strong>/<em>L</em>", "mg/L")]
    [InlineData("<span style=\"color:red\">µg</span>/m<sup><b>3</b></sup>", "µg/m<sup>3</sup>")]
    // Thẻ khối / xuống dòng → khoảng trắng
    [InlineData("mg<br>/L", "mg /L")]
    [InlineData("<p>mg</p><p>/L</p>", "mg /L")]
    // Lồng nhau → theo thẻ trong cùng; đoạn liền nhau cùng loại gộp lại
    [InlineData("<sup>a<sub>b</sub>c</sup>", "<sup>a</sup><sub>b</sub><sup>c</sup>")]
    [InlineData("m<sup>2</sup><sup>3</sup>", "m<sup>23</sup>")]
    [InlineData("<sup><sup>3</sup></sup>", "<sup>3</sup>")]
    // Thẻ trống / không đóng / đóng thừa
    [InlineData("m<sup></sup>", "m")]
    [InlineData("m<sup>3", "m<sup>3</sup>")]
    [InlineData("m3</sup>", "m3")]
    [InlineData("m</sub><sup>3</sup>", "m<sup>3</sup>")]
    // Entity giải mã rồi thoát lại đúng & < >
    [InlineData("&lt;1 &amp; &gt;0", "&lt;1 &amp; &gt;0")]
    [InlineData("m&#179;", "m<sup>3</sup>")]
    [InlineData("m&sup2;", "m<sup>2</sup>")]
    [InlineData("&micro;g/L", "µg/L")]
    [InlineData("&amp;lt;", "&amp;lt;")]
    [InlineData("1 < 2", "1 &lt; 2")]
    [InlineData("a & b", "a &amp; b")]
    // Khoảng trắng: NBSP, tab, xuống dòng, gộp, cắt 2 đầu
    [InlineData("  mg \u00A0 /\tL\n ", "mg / L")]
    [InlineData("&nbsp;m<sup>3</sup>&nbsp;", "m<sup>3</sup>")]
    // Khoảng trắng chỉ thuộc chỉ số khi 2 bên cùng loại
    [InlineData("m<sup> 3 </sup>", "m <sup>3</sup>")]
    [InlineData("<sup>1 2</sup>", "<sup>1 2</sup>")]
    [InlineData("<sup>1 </sup><sup> 2</sup>", "<sup>1 2</sup>")]
    [InlineData("<sup>1 </sup>2", "<sup>1</sup> 2")]
    [InlineData("CFU/cm<sup>2</sup> ", "CFU/cm<sup>2</sup>")]
    // Trống
    [InlineData("", "")]
    [InlineData("<p></p>", "")]
    [InlineData("<sup> </sup>", "")]
    [InlineData("<p>&nbsp;</p>", "")]
    public void Format_Normalizes_To_Sup_Sub_Only_Html(string input, string expected)
    {
        MeasureUnitText.Format(input).ShouldBe(expected);
    }

    [Fact]
    public void Format_Of_Null_Is_Empty()
    {
        MeasureUnitText.Format(null).ShouldBe(string.Empty);
        MeasureUnitText.Plain(null).ShouldBe(string.Empty);
        MeasureUnitText.HasFormat(null).ShouldBeFalse();
    }

    [Fact]
    public void Format_Normalizes_Unicode_To_Nfc()
    {
        var nfd = "Lít".Normalize(NormalizationForm.FormD);
        MeasureUnitText.Format($"<sup>{nfd}</sup>").ShouldBe("<sup>Lít</sup>");
        MeasureUnitText.Plain(nfd).ShouldBe("Lít");
    }

    [Fact]
    public void Format_Is_Idempotent()
    {
        foreach (var input in new[]
                 {
                     "<p>m<sup> 3 </sup></p>", "&lt;1 &amp; &gt;0", "<sup>a<sub>b</sub>c</sup>", "&amp;lt;", "mg CaCO<sub>3</sub>/L",
                 })
        {
            var once = MeasureUnitText.Format(input);
            MeasureUnitText.Format(once).ShouldBe(once);
        }
    }

    [Theory]
    [InlineData("m<sup>3</sup>", "m3")]
    [InlineData("<p>H<sub>2</sub>O</p>", "H2O")]
    [InlineData("&lt;1 &amp; &gt;0", "<1 & >0")]
    [InlineData("m<sup> 3 </sup>", "m 3")]
    [InlineData("<b>mg</b>/L", "mg/L")]
    [InlineData("&amp;lt;", "&lt;")]
    public void Plain_Drops_Format(string input, string expected)
    {
        MeasureUnitText.Plain(input).ShouldBe(expected);
    }

    [Fact]
    public void Plain_Of_Format_Equals_Plain_Of_Input()
    {
        foreach (var input in new[] { "<p>m<sup> 3 </sup></p>", "&lt;1 &amp; &gt;0", "&amp;lt;", " a  b " })
        {
            MeasureUnitText.Plain(MeasureUnitText.Format(input)).ShouldBe(MeasureUnitText.Plain(input));
        }
    }

    [Fact]
    public void TextKey_Ignores_Format_And_Case_FormatKey_Does_Not_Ignore_Format()
    {
        MeasureUnitText.TextKey("M<sup>3</sup>").ShouldBe(MeasureUnitText.TextKey("m3"));
        MeasureUnitText.TextKey("<p>CFU/CM<sup>2</sup></p>").ShouldBe("cfu/cm2");

        MeasureUnitText.FormatKey("M<sup>3</sup>").ShouldBe(MeasureUnitText.FormatKey("<p>m<sup>3</sup></p>"));
        MeasureUnitText.FormatKey("m<sup>3</sup>").ShouldNotBe(MeasureUnitText.FormatKey("m3"));
        MeasureUnitText.FormatKey("m<sup>3</sup>").ShouldNotBe(MeasureUnitText.FormatKey("m<sub>3</sub>"));
    }

    [Theory]
    [InlineData("m<sup>3</sup>", true)]
    [InlineData("<p>H<sub>2</sub>O</p>", true)]
    [InlineData("m3", false)]
    [InlineData("<b>mg</b>", false)]
    [InlineData("m<sup></sup>", false)]
    [InlineData("&lt;sup&gt;3", false)]
    [InlineData("<1 & >0", false)]
    public void HasFormat_Only_For_Real_Sup_Sub(string input, bool expected)
    {
        MeasureUnitText.HasFormat(input).ShouldBe(expected);
    }

    [Fact]
    public void Plain_Text_Escaped_With_ToHtml_Round_Trips()
    {
        foreach (var plain in new[] { "<1 & >0", "a<b>c", "&amp;", "mg/L", "µg/L" })
        {
            var html = MeasureUnitText.Format(MeasureUnitText.ToHtml(plain));
            MeasureUnitText.Plain(html).ShouldBe(plain);
            MeasureUnitText.HasFormat(html).ShouldBeFalse();
        }
    }

    [Theory]
    [InlineData("m³", "m<sup>3</sup>", "m3")]
    [InlineData("mmH₂O", "mmH<sub>2</sub>O", "mmH2O")]
    [InlineData("mg CaCO₃/L", "mg CaCO<sub>3</sub>/L", "mg CaCO3/L")]
    [InlineData("cm⁻¹", "cm<sup>-1</sup>", "cm-1")]
    [InlineData("ng TEQ/Nm³⁻", "ng TEQ/Nm<sup>3-</sup>", "ng TEQ/Nm3-")]
    [InlineData("<p>m³</p>", "m<sup>3</sup>", "m3")]
    [InlineData("m<sup>3</sup>²", "m<sup>32</sup>", "m32")]
    [InlineData("m<sub>³</sub>", "m<sup>3</sup>", "m3")]
    [InlineData("₍⁺₎", "<sub>(</sub><sup>+</sup><sub>)</sub>", "(+)")]
    [InlineData("⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾", "<sup>0123456789+-=()</sup>", "0123456789+-=()")]
    [InlineData("₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎", "<sub>0123456789+-=()</sub>", "0123456789+-=()")]
    // Khoảng trắng giữa 2 chỉ số cùng loại thuộc chỉ số; khác loại thì không
    [InlineData("m³ ²", "m<sup>3 2</sup>", "m3 2")]
    [InlineData("H₂ ³", "H<sub>2</sub> <sup>3</sup>", "H2 3")]
    // Trộn ký tự Unicode với thẻ, mỗi ký tự theo đúng loại của nó
    [InlineData("<sup>10</sup>⁶", "<sup>106</sup>", "106")]
    [InlineData("10⁶ CFU/g", "10<sup>6</sup> CFU/g", "106 CFU/g")]
    [InlineData("  m³  ", "m<sup>3</sup>", "m3")]
    public void Unicode_Script_Chars_Become_Sup_Sub(string input, string formatted, string plain)
    {
        MeasureUnitText.Format(input).ShouldBe(formatted);
        MeasureUnitText.Plain(input).ShouldBe(plain);
        MeasureUnitText.HasFormat(input).ShouldBeTrue();
        // Chạy lại lần 2 không đổi; độ dài chữ (giới hạn 50) không đổi vì 1 ký tự → 1 ký tự
        MeasureUnitText.Format(formatted).ShouldBe(formatted);
        MeasureUnitText.Plain(formatted).ShouldBe(plain);
    }

    [Theory]
    [InlineData("°C")]
    [InlineData("µg/L")]
    [InlineData("‰")]
    [InlineData("ª")]
    [InlineData("xⁿ")]
    [InlineData("½")]
    public void Other_Special_Chars_Are_Kept_As_Is(string input)
    {
        MeasureUnitText.Plain(input).ShouldBe(input);
        MeasureUnitText.HasFormat(input).ShouldBeFalse();
    }

    [Fact]
    public void Unicode_Script_Chars_Match_Formatted_And_Plain()
    {
        MeasureUnitText.FormatKey("m³").ShouldBe(MeasureUnitText.FormatKey("m<sup>3</sup>"));
        MeasureUnitText.TextKey("M³").ShouldBe(MeasureUnitText.TextKey("m3"));
        MeasureUnitText.FormatKey("H₂O").ShouldNotBe(MeasureUnitText.FormatKey("H<sup>2</sup>O"));
    }

    [Fact]
    public void Stored_Value_With_Unicode_Name_Uses_Formatted_Html()
    {
        new MeasureUnitValue("m³", "m<sup>3</sup>").Html.ShouldBe("m<sup>3</sup>");
        new MeasureUnitValue("m3", "m<sup>3</sup>").Html.ShouldBe("m<sup>3</sup>");
        new MeasureUnitValue("kg", "m<sup>3</sup>").Html.ShouldBe("kg");
    }
}
