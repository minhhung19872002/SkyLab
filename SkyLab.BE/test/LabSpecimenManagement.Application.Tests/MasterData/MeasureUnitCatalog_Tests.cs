using Shouldly;
using Volo.Abp;
using Xunit;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// So khớp ĐVT với danh mục khi có chỉ số trên / dưới: chữ có định dạng phải khớp đúng định dạng,
/// chữ không định dạng (Excel, dữ liệu cũ) khớp theo chữ; ĐVT đang lưu trùng thì giữ nguyên.
/// </summary>
public class MeasureUnitCatalog_Tests
{
    private static readonly MeasureUnitValue M3 = new("m3", "m<sup>3</sup>");
    private static readonly MeasureUnitValue H2O = new("mm H2O", "mm H<sub>2</sub>O");
    private static readonly MeasureUnitValue MgKg = new("mg/kg", "mg/kg");
    private static readonly MeasureUnitValue Special = new("<1 & >0", "&lt;1 &amp; &gt;0");
    private static readonly MeasureUnitValue Legacy = new("Lít", null);

    private static MeasureUnitCatalog Catalog() => new(new[] { M3, H2O, MgKg, Special, Legacy });

    [Theory]
    [InlineData("m3")]
    [InlineData("M3")]
    [InlineData(" m3 ")]
    [InlineData("m<sup>3</sup>")]
    [InlineData("<p>M<sup>3</sup></p>")]
    // Ký tự chỉ số Unicode gõ / dán sẵn = chỉ số có định dạng
    [InlineData("m³")]
    [InlineData("M³")]
    [InlineData("m&#179;")]
    public void Find_Matches_Formatted_Unit_By_Exact_Format_Or_By_Plain_Text(string input)
    {
        Catalog().Find(input).ShouldBe(M3);
    }

    [Theory]
    [InlineData("mm H₂O")]
    [InlineData("mm H2O")]
    [InlineData("mm H<sub>2</sub>O")]
    public void Find_Matches_Unicode_Subscript(string input)
    {
        Catalog().Find(input).ShouldBe(H2O);
    }

    [Theory]
    [InlineData("m<sub>3</sub>")]
    [InlineData("<sup>m3</sup>")]
    [InlineData("mg/<sup>kg</sup>")]
    [InlineData("L<sup>ít</sup>")]
    // Unicode đúng chữ nhưng sai loại chỉ số
    [InlineData("m₃")]
    [InlineData("mm H²O")]
    [InlineData("")]
    [InlineData("<p></p>")]
    [InlineData(null)]
    public void Find_Rejects_Different_Format_And_Blank(string? input)
    {
        Catalog().Find(input).ShouldBeNull();
    }

    [Fact]
    public void Find_Plain_And_Legacy_Units()
    {
        var catalog = Catalog();
        catalog.Find("MG/KG").ShouldBe(MgKg);
        catalog.Find("lít").ShouldBe(Legacy);
        catalog.Find("<p>Lít</p>").ShouldBe(Legacy);
        catalog.Find("<1 & >0").ShouldBe(Special);
        catalog.Find("&lt;1 &amp; &gt;0").ShouldBe(Special);
        catalog.Find("mm h2o").ShouldBe(H2O);
    }

    [Fact]
    public void Names_Are_Plain_For_Excel_Dropdown()
    {
        Catalog().Names.ShouldBe(new[] { "m3", "mm H2O", "mg/kg", "<1 & >0", "Lít" }, ignoreOrder: true);
    }

    [Fact]
    public void Dirty_Catalog_With_Same_Text_Keeps_First()
    {
        var catalog = new MeasureUnitCatalog(new[] { M3, new MeasureUnitValue("m3", null) });
        catalog.Units.Count.ShouldBe(1);
        catalog.Find("m3").ShouldBe(M3);
    }

    [Fact]
    public void Same_Plain_Input_Matches_Any_Format_Formatted_Input_Needs_Same_Format()
    {
        MeasureUnitCatalog.Same("m3", "m<sup>3</sup>").ShouldBeTrue();
        MeasureUnitCatalog.Same("M3", "m3").ShouldBeTrue();
        MeasureUnitCatalog.Same("<p>m<sup>3</sup></p>", "m<sup>3</sup>").ShouldBeTrue();
        MeasureUnitCatalog.Same("m<sup>3</sup>", "m3").ShouldBeFalse();
        MeasureUnitCatalog.Same("m<sup>3</sup>", "m<sub>3</sub>").ShouldBeFalse();
        MeasureUnitCatalog.Same("", "").ShouldBeFalse();
        MeasureUnitCatalog.Same("m3", null).ShouldBeFalse();
    }

    [Fact]
    public void Stored_Builds_Value_From_Unit_And_FormattedUnit()
    {
        MeasureUnitValue.Stored("m3", "m<sup>3</sup>")!.Html.ShouldBe("m<sup>3</sup>");
        MeasureUnitValue.Stored("<1", null)!.Html.ShouldBe("&lt;1");
        MeasureUnitValue.Stored("m3", "<p></p>")!.Html.ShouldBe("m3");
        MeasureUnitValue.Stored(null, "<p>m<sup>3</sup></p>")!.Name.ShouldBe("m3");
        MeasureUnitValue.Stored(" ", "<p></p>").ShouldBeNull();
        MeasureUnitValue.Stored(null, null).ShouldBeNull();
    }

    [Fact]
    public void Stale_FormattedUnit_With_Other_Text_Falls_Back_To_Unit()
    {
        // Dữ liệu cũ: đổi Unit nhưng FormattedUnit còn bản cũ → hiển thị / so khớp theo Unit
        var stale = MeasureUnitValue.Stored("mg/L", "m<sup>3</sup>")!;
        stale.Html.ShouldBe("mg/L");
        MeasureUnitValue.Stored("<1", "&lt;2")!.Html.ShouldBe("&lt;1");
        // Cùng chữ (khác hoa thường / khoảng trắng / thẻ khác) → vẫn dùng bản định dạng
        MeasureUnitValue.Stored(" M3 ", "<p>m<sup>3</sup></p>")!.Html.ShouldBe("<p>m<sup>3</sup></p>");

        // Lưu lại không đổi (FE gửi chữ của Unit) → giữ nguyên bản đang lưu
        Catalog().TryResolve("mg/L", stale).ShouldBeSameAs(stale);
        Catalog().TryResolve("m<sup>3</sup>", stale).ShouldBe(M3);
    }

    [Fact]
    public void TryResolve_Keeps_Stored_Snapshot_When_Same()
    {
        var catalog = Catalog();
        // Dịch vụ cũ lưu "m3" (chưa có định dạng); lưu lại không đổi → giữ đúng bản cũ
        var legacyService = MeasureUnitValue.Stored("m3", null);
        catalog.TryResolve("m3", legacyService).ShouldBeSameAs(legacyService);

        // Đổi sang ĐVT có định dạng trong danh mục → lấy bản trong danh mục
        catalog.TryResolve("m<sup>3</sup>", legacyService).ShouldBe(M3);

        // ĐVT đã ngừng dùng / xoá khỏi danh mục nhưng đang lưu → vẫn giữ
        var removed = MeasureUnitValue.Stored("ppm", null);
        catalog.TryResolve("PPM", removed).ShouldBeSameAs(removed);
        catalog.TryResolve("ppm").ShouldBeNull();

        // Có định dạng nhưng không có trong danh mục
        catalog.TryResolve("ppm<sup>2</sup>", removed).ShouldBeNull();
        catalog.TryResolve("  ").ShouldBeNull();
    }

    [Fact]
    public void Resolve_Throws_Friendly_Error_With_Plain_Text()
    {
        var ex = Should.Throw<UserFriendlyException>(() => Catalog().Resolve("<p>dm<sup>3</sup></p>"));
        ex.Message.ShouldContain("\"dm3\"");
    }

    [Fact]
    public void ResolveTaskUnit_Blank_Is_Blank_Html()
    {
        Catalog().ResolveTaskUnit("<p></p>", "m<sup>3</sup>", "mg/kg").ShouldBe(MeasureUnitText.BlankHtml);
        Catalog().ResolveTaskUnit(null, null, null).ShouldBe(MeasureUnitText.BlankHtml);
    }

    [Fact]
    public void ResolveTaskUnit_Keeps_Displayed_Unit()
    {
        var catalog = Catalog();
        catalog.ResolveTaskUnit("m<sup>3</sup>", "<p>m<sup>3</sup></p>", null).ShouldBe("<p>m<sup>3</sup></p>");
        // Chưa lưu ĐVT riêng → đang hiển thị ĐVT của PP → giữ null (vẫn theo PP)
        catalog.ResolveTaskUnit("ppm", null, "ppm").ShouldBeNull();
        // Đang lưu ĐVT khác, chọn lại ĐVT mặc định của PP (kể cả không còn trong danh mục)
        catalog.ResolveTaskUnit("ppm", "mg/kg", "ppm").ShouldBe("ppm");
    }

    [Fact]
    public void ResolveTaskUnit_Changes_To_Catalog_Formatted_Html()
    {
        var catalog = Catalog();
        catalog.ResolveTaskUnit("m3", "mg/kg", null).ShouldBe("m<sup>3</sup>");
        catalog.ResolveTaskUnit("<p>mm H<sub>2</sub>O</p>", "m3", null).ShouldBe("mm H<sub>2</sub>O");
        // Đang lưu "m3" cũ, chọn "m³" trong danh mục → đổi sang bản có định dạng
        catalog.ResolveTaskUnit("m<sup>3</sup>", "m3", null).ShouldBe("m<sup>3</sup>");
        catalog.ResolveTaskUnit("<1 & >0", null, null).ShouldBe("&lt;1 &amp; &gt;0");
        // Dán ký tự Unicode → lưu bản định dạng của danh mục
        catalog.ResolveTaskUnit("m³", "mg/kg", null).ShouldBe("m<sup>3</sup>");
        catalog.ResolveTaskUnit("mm H₂O", null, null).ShouldBe("mm H<sub>2</sub>O");
    }

    [Fact]
    public void ResolveTaskUnit_Keeps_Stored_Unicode_Snapshot_When_Unchanged()
    {
        // Dữ liệu cũ lưu "m³" Unicode, gửi lại đúng ĐVT đó (dạng nào cũng vậy) → giữ nguyên
        var catalog = Catalog();
        catalog.ResolveTaskUnit("m<sup>3</sup>", "m³", null).ShouldBe("m³");
        catalog.ResolveTaskUnit("m³", "m³", null).ShouldBe("m³");
    }

    [Fact]
    public void ResolveTaskUnit_Not_In_Catalog_Throws()
    {
        Should.Throw<UserFriendlyException>(() => Catalog().ResolveTaskUnit("m<sub>3</sub>", "mg/kg", null));
        Should.Throw<UserFriendlyException>(() => Catalog().ResolveTaskUnit("ppb", null, "ppm"));
    }
}
