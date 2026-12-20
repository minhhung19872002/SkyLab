using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LabSpecimenManagement.MasterData;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.Import;

public class MeasureUnitImportValidator_Tests
{
    private static MeasureUnitImportRow Row(int rowNumber, string name)
        => new() { RowNumber = rowNumber, Name = name };

    private static readonly (string Name, bool IsActive)[] NoExisting = Array.Empty<(string, bool)>();

    [Fact]
    public void Valid_Rows_Are_All_New()
    {
        var result = MeasureUnitImportValidator.Validate(
            new[] { Row(2, "mg/kg"), Row(3, "µg/L"), Row(4, "°C") },
            NoExisting);

        result.ValidationResult.IsValid.ShouldBeTrue();
        result.ValidationResult.TotalRows.ShouldBe(3);
        result.NewUnits.ShouldBe(3);
        result.Items.ShouldAllBe(x => x.IsValid);
    }

    [Fact]
    public void Empty_Name_Is_Error()
    {
        var result = MeasureUnitImportValidator.Validate(new[] { Row(2, "") }, NoExisting);

        result.ValidationResult.IsValid.ShouldBeFalse();
        var error = result.ValidationResult.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(2);
        error.ColumnName.ShouldBe(MeasureUnitImportValidator.NameColumn);
        error.ErrorMessage.ShouldBe("Tên đơn vị tính không được để trống");
        result.NewUnits.ShouldBe(0);
    }

    [Fact]
    public void Duplicate_In_File_Ignores_Case_Spaces_Nbsp_And_Unicode_Form()
    {
        var result = MeasureUnitImportValidator.Validate(
            new[]
            {
                Row(2, "Lít"),
                Row(3, "mg/kg"),
                Row(5, " LÍT "),
                Row(6, "\u00A0MG/KG\u00A0"),
                Row(7, "Lít".Normalize(NormalizationForm.FormD))
            },
            NoExisting);

        result.Items[0].IsValid.ShouldBeTrue();
        result.Items[1].IsValid.ShouldBeTrue();
        result.Items[2].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính trùng với dòng 2 trong file");
        result.Items[3].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính trùng với dòng 3 trong file");
        result.Items[4].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính trùng với dòng 2 trong file");
        result.NewUnits.ShouldBe(2);
    }

    [Fact]
    public void Existing_Name_Is_Error_Including_Inactive()
    {
        var existing = new List<(string, bool)> { ("mg/kg", true), ("Lít", false) };

        var result = MeasureUnitImportValidator.Validate(
            new[] { Row(2, "MG/KG"), Row(3, "lít"), Row(4, "mL") },
            existing);

        result.Items[0].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính đã tồn tại");
        result.Items[1].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính đã tồn tại (đang ngừng sử dụng)");
        result.Items[2].IsValid.ShouldBeTrue();
        result.ValidationResult.IsValid.ShouldBeFalse();
        result.NewUnits.ShouldBe(1);
    }

    [Fact]
    public void Row_Duplicating_File_And_Existing_Gets_Both_Errors()
    {
        var result = MeasureUnitImportValidator.Validate(
            new[] { Row(2, "mL"), Row(3, "ml") },
            new[] { ("ML", true) });

        result.Items[0].Errors.ShouldBe(new[] { "Đơn vị tính đã tồn tại" });
        result.Items[1].Errors.ShouldBe(new[] { "Đơn vị tính trùng với dòng 2 trong file", "Đơn vị tính đã tồn tại" });
    }

    [Fact]
    public void Name_Longer_Than_50_Is_Error_And_50_Is_Valid()
    {
        MeasureUnitImportValidator.NameMaxLength.ShouldBe(50);

        var result = MeasureUnitImportValidator.Validate(
            new[] { Row(2, new string('a', 50)), Row(3, new string('b', 51)) },
            NoExisting);

        result.Items[0].IsValid.ShouldBeTrue();
        result.Items[1].Errors.ShouldHaveSingleItem().ShouldBe("Tên đơn vị tính tối đa 50 ký tự (hiện 51)");
    }

    private static MeasureUnitImportRow FormattedRow(int rowNumber, string html)
    {
        var formatted = MeasureUnitText.Format(html);
        return new() { RowNumber = rowNumber, Name = MeasureUnitText.Plain(formatted), FormattedName = formatted };
    }

    [Fact]
    public void Formatted_Name_Is_Kept_In_Preview_And_Plain_Row_Gets_Escaped_Html()
    {
        var result = MeasureUnitImportValidator.Validate(
            new[] { FormattedRow(2, "m<sup>3</sup>"), Row(3, "<1 & >0") },
            NoExisting);

        result.ValidationResult.IsValid.ShouldBeTrue();
        result.Items[0].Name.ShouldBe("m3");
        result.Items[0].FormattedName.ShouldBe("m<sup>3</sup>");
        result.Items[1].FormattedName.ShouldBe("&lt;1 &amp; &gt;0");
    }

    [Fact]
    public void Duplicate_Ignores_Sup_Sub_Format_In_File_And_Existing()
    {
        var result = MeasureUnitImportValidator.Validate(
            new[] { Row(2, "m3"), FormattedRow(3, "M<sup>3</sup>"), FormattedRow(4, "m<sub>3</sub>"), FormattedRow(5, "H<sub>2</sub>O") },
            new[] { ("h2o", true) });

        result.Items[0].IsValid.ShouldBeTrue();
        result.Items[1].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính trùng với dòng 2 trong file");
        result.Items[2].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính trùng với dòng 2 trong file");
        result.Items[3].Errors.ShouldHaveSingleItem().ShouldBe("Đơn vị tính đã tồn tại");
        result.NewUnits.ShouldBe(1);
    }

    [Fact]
    public void Max_Length_Counts_Plain_Text_Only()
    {
        // 50 chữ, mỗi chữ 1 đoạn chỉ số trên / dưới xen kẽ → HTML dài hơn 50 nhưng vẫn hợp lệ
        var html50 = string.Concat(System.Linq.Enumerable.Range(0, 25).Select(_ => "a<sup>2</sup>"));
        var html51 = html50 + "b";

        var result = MeasureUnitImportValidator.Validate(new[] { FormattedRow(2, html50), FormattedRow(3, html51) }, NoExisting);

        result.Items[0].Name.Length.ShouldBe(50);
        result.Items[0].FormattedName.Length.ShouldBeGreaterThan(50);
        result.Items[0].IsValid.ShouldBeTrue();
        result.Items[1].Errors.ShouldHaveSingleItem().ShouldBe("Tên đơn vị tính tối đa 50 ký tự (hiện 51)");
    }

    [Fact]
    public void Too_Fragmented_Format_Is_Error()
    {
        // 50 chữ xen kẽ trên / dưới → mỗi chữ 1 thẻ, HTML > 500
        var html = string.Concat(System.Linq.Enumerable.Range(0, 25).Select(_ => "<sup>a</sup><sub>b</sub>"));
        var row = FormattedRow(2, html);
        row.Name.Length.ShouldBe(50);
        row.FormattedName!.Length.ShouldBeGreaterThan(MeasureUnitText.MaxFormattedNameLength);

        var result = MeasureUnitImportValidator.Validate(new[] { row }, NoExisting);

        result.Items[0].Errors.ShouldHaveSingleItem()
            .ShouldBe("Tên đơn vị tính có quá nhiều đoạn chỉ số trên / dưới. Vui lòng gộp bớt định dạng.");
    }

    [Theory]
    [InlineData("Tên đơn vị tính", true)]
    [InlineData("  TÊN  ĐƠN VỊ TÍNH ", true)]
    [InlineData("Đơn vị tính", true)]
    [InlineData("Tên ĐVT", true)]
    [InlineData("ĐVT", true)]
    [InlineData("Tình trạng mẫu", false)]
    [InlineData("Đơn vị", false)]
    [InlineData("", false)]
    public void Template_Header_Check(string headerA, bool expected)
    {
        MeasureUnitImportValidator.IsTemplateHeader(headerA).ShouldBe(expected);
    }

    [Fact]
    public void Template_Header_In_Nfd_Form_Is_Accepted()
    {
        MeasureUnitImportValidator.IsTemplateHeader("Tên đơn vị tính".Normalize(NormalizationForm.FormD)).ShouldBeTrue();
    }
}

public class MeasureUnitCode_Tests
{
    [Fact]
    public void Max_Number_Ignores_Codes_Not_In_Dvt_Format()
    {
        MeasureUnitCode.MaxNumber(new[] { "DVT-0003", "DVT-0010", "DVT-abc", "XYZ-0099", "DVT0050", "" })
            .ShouldBe(10);
    }

    [Fact]
    public void Max_Number_Of_No_Codes_Is_Zero()
    {
        MeasureUnitCode.MaxNumber(Array.Empty<string>()).ShouldBe(0);
    }

    [Theory]
    [InlineData(1, "DVT-0001")]
    [InlineData(42, "DVT-0042")]
    [InlineData(10000, "DVT-10000")]
    public void Format_Pads_To_Four_Digits(int number, string expected)
    {
        MeasureUnitCode.Format(number).ShouldBe(expected);
    }

    [Fact]
    public void Code_Above_9999_Still_Counts()
    {
        MeasureUnitCode.MaxNumber(new[] { "DVT-9999", "DVT-10000" }).ShouldBe(10000);
    }
}
