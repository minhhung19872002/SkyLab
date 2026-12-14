using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.Import;

public class SampleConditionImportValidator_Tests
{
    private static SampleConditionImportRow Row(int rowNumber, string name, string? description = null)
        => new() { RowNumber = rowNumber, Name = name, Description = description };

    private static readonly (string Name, bool IsActive)[] NoExisting = Array.Empty<(string, bool)>();

    [Fact]
    public void Valid_Rows_Are_All_New()
    {
        var result = SampleConditionImportValidator.Validate(
            new[] { Row(2, "Nguyên vẹn", "Mẫu còn niêm phong"), Row(3, "Rò rỉ") },
            NoExisting);

        result.ValidationResult.IsValid.ShouldBeTrue();
        result.ValidationResult.TotalRows.ShouldBe(2);
        result.NewConditions.ShouldBe(2);
        result.Items.ShouldAllBe(x => x.IsValid);
        result.Items[0].Description.ShouldBe("Mẫu còn niêm phong");
    }

    [Fact]
    public void Empty_Name_Is_Error()
    {
        var result = SampleConditionImportValidator.Validate(new[] { Row(2, "", "Chỉ có mô tả") }, NoExisting);

        result.ValidationResult.IsValid.ShouldBeFalse();
        var error = result.ValidationResult.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(2);
        error.ColumnName.ShouldBe(SampleConditionImportValidator.NameColumn);
        result.NewConditions.ShouldBe(0);
    }

    [Fact]
    public void Duplicate_In_File_Ignores_Case_And_Extra_Spaces()
    {
        var result = SampleConditionImportValidator.Validate(
            new[] { Row(2, "Nguyên vẹn"), Row(3, "Bình thường"), Row(5, "NGUYÊN  VẸN ") },
            NoExisting);

        result.Items[0].IsValid.ShouldBeTrue();
        result.Items[1].IsValid.ShouldBeTrue();
        result.Items[2].IsValid.ShouldBeFalse();
        result.Items[2].Errors.ShouldHaveSingleItem().ShouldContain("dòng 2");
        result.NewConditions.ShouldBe(2);
    }

    [Fact]
    public void Existing_Name_Is_Error_Including_Inactive()
    {
        var existing = new List<(string, bool)> { ("Nguyên vẹn", true), ("Hư hỏng", false) };

        var result = SampleConditionImportValidator.Validate(
            new[] { Row(2, "nguyên vẹn"), Row(3, "Hư hỏng"), Row(4, "Rò rỉ") },
            existing);

        result.Items[0].Errors.ShouldHaveSingleItem().ShouldBe("Tình trạng mẫu đã tồn tại");
        result.Items[1].Errors.ShouldHaveSingleItem().ShouldBe("Tình trạng mẫu đã tồn tại (đang ngừng sử dụng)");
        result.Items[2].IsValid.ShouldBeTrue();
        result.ValidationResult.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Too_Long_Name_And_Description_Are_Errors()
    {
        var result = SampleConditionImportValidator.Validate(
            new[] { Row(2, new string('a', 257), new string('b', 501)) },
            NoExisting);

        result.ValidationResult.Errors.Select(e => e.ColumnName).ShouldBe(new[]
        {
            SampleConditionImportValidator.NameColumn,
            SampleConditionImportValidator.DescriptionColumn
        });
    }

    [Fact]
    public void Max_Length_Values_Are_Valid()
    {
        var result = SampleConditionImportValidator.Validate(
            new[] { Row(2, new string('a', 256), new string('b', 500)) },
            NoExisting);

        result.ValidationResult.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Tình trạng mẫu", "Mô tả", true)]
    [InlineData(" TÌNH TRẠNG MẪU ", "mô tả (không bắt buộc)", true)]
    [InlineData("Nền mẫu", "Mô tả", false)]
    [InlineData("Tình trạng mẫu", "", false)]
    [InlineData("", "", false)]
    public void Template_Header_Check(string headerA, string headerB, bool expected)
    {
        SampleConditionImportValidator.IsTemplateHeader(headerA, headerB).ShouldBe(expected);
    }
}
