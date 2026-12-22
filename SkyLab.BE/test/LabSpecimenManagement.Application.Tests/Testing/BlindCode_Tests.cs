using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LabSpecimenManagement.Testing.BlindCodes;
using Microsoft.Extensions.Configuration;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.Testing;

public class BlindCode_Tests
{
    private static readonly Regex CodePattern = new("^[0-9A-HJKMNP-TV-Z]{4}-[0-9A-HJKMNP-TV-Z]{4}$");

    private static BlindCodeGenerator CreateGenerator(string? secret = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [BlindCodeGenerator.SecretConfigKey] = secret })
            .Build();
        return new BlindCodeGenerator(configuration);
    }

    [Fact]
    public void Code_Is_Deterministic_And_Formatted()
    {
        var generator = CreateGenerator();

        var code = generator.Contract("2612-0001");

        code.ShouldNotBeNull();
        CodePattern.IsMatch(code).ShouldBeTrue(code);
        generator.Contract("2612-0001").ShouldBe(code);
        CreateGenerator().Contract("2612-0001").ShouldBe(code);
        generator.Contract("  2612-0001 ").ShouldBe(code);
    }

    [Fact]
    public void Code_Does_Not_Contain_Original_Value()
    {
        var generator = CreateGenerator();

        generator.Contract("2612-0001")!.ShouldNotContain("2612");
        generator.Sample("2612-0001-M01")!.ShouldNotContain("M01");
        generator.Sample("2612-0001/01")!.ShouldNotContain("2612-0001");
    }

    [Fact]
    public void Different_Values_And_Kinds_Get_Different_Codes()
    {
        var generator = CreateGenerator();

        generator.Contract("2612-0001").ShouldNotBe(generator.Contract("2612-0002"));
        // Số HĐ và Mã mẫu trùng chuỗi vẫn ra mã khác nhau
        generator.Contract("ABC").ShouldNotBe(generator.Sample("ABC"));
    }

    [Fact]
    public void Secret_Changes_Codes()
    {
        CreateGenerator("secret-a").Contract("2612-0001")
            .ShouldNotBe(CreateGenerator("secret-b").Contract("2612-0001"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_Value_Is_Kept(string? value)
    {
        var generator = CreateGenerator();

        generator.Contract(value).ShouldBe(value);
        generator.Sample(value).ShouldBe(value);
    }

    [Fact]
    public void Trial_Code_Is_Built_On_Masked_Sample_Code()
    {
        var generator = CreateGenerator();

        generator.Trial("M001", 2).ShouldBe($"{generator.Sample("M001")}-02");
        generator.Trial("2612-0001/01", 1).ShouldBe($"{generator.Contract("2612-0001")}/01-01");
    }

    [Fact]
    public void Sample_Code_Masks_Only_Contract_Part_And_Keeps_Order_Number()
    {
        var generator = CreateGenerator();
        var maskedContract = generator.Contract("2612-0001");

        generator.Sample("2612-0001/01").ShouldBe($"{maskedContract}/01");
        generator.Sample(" 2612-0001/12 ").ShouldBe($"{maskedContract}/12");
        generator.Sample("2612-0001/01")!.ShouldNotContain("2612");
        // Hậu tố gõ tay vẫn giữ nguyên, cắt ở dấu "/" cuối
        generator.Sample("A/B/03").ShouldBe($"{generator.Contract("A/B")}/03");
    }

    [Theory]
    [InlineData("2612-0001/01", "2612-0001", "01")]      // dạng chuẩn
    [InlineData("2612-0001/012", "2612-0001", "012")]    // số thứ tự 3 chữ số
    [InlineData("2612-0001/A", "2612-0001", "A")]        // hậu tố gõ tay không phải số
    [InlineData("2612-0001/", "2612-0001", "")]          // hậu tố rỗng
    [InlineData("2612-0001 /01", "2612-0001", "01")]     // khoảng trắng trước "/"
    [InlineData("26338/01", "26338", "01")]              // Số HĐ cũ dạng số thuần
    [InlineData("123/2024/01", "123/2024", "01")]        // Số HĐ có chứa "/"
    [InlineData("--/01", "--", "01")]                    // phiếu chưa có Số HĐ
    public void Sample_Code_Edge_Cases_Keep_Suffix(string sampleCode, string contractPart, string suffix)
    {
        var generator = CreateGenerator();

        var masked = generator.Sample(sampleCode);

        masked.ShouldBe($"{generator.Contract(contractPart)}/{suffix}");
        masked!.ShouldNotStartWith(contractPart);
    }

    [Fact]
    public void Samples_Of_Same_Contract_Share_Prefix_And_Different_Contracts_Do_Not()
    {
        var generator = CreateGenerator();

        var first = generator.Sample("2612-0001/01")!;
        var second = generator.Sample("2612-0001/02")!;
        var other = generator.Sample("2612-0002/01")!;

        first.Split('/')[0].ShouldBe(second.Split('/')[0]);
        first.Split('/')[0].ShouldNotBe(other.Split('/')[0]);
        // Sắp xếp theo mã che giữ đúng thứ tự mẫu trong cùng 1 HĐ
        string.CompareOrdinal(first, second).ShouldBeLessThan(0);
    }

    [Fact]
    public void Scope_Masks_Sample_And_Trial_With_Order_Number()
    {
        var generator = CreateGenerator();
        var realTask = Guid.NewGuid();
        var otherTask = Guid.NewGuid();
        var lab = Guid.NewGuid();
        var scope = new BlindCodeScope(generator, false, new HashSet<Guid>(), new HashSet<Guid> { realTask });
        var maskedContract = generator.Contract("2612-0001");

        scope.Sample(realTask, lab, "2612-0001/01").ShouldBe("2612-0001/01");
        scope.Trial(realTask, lab, "2612-0001/01", 2).ShouldBe("2612-0001/01-02");
        scope.Contract(otherTask, lab, "2612-0001").ShouldBe(maskedContract);
        scope.Sample(otherTask, lab, "2612-0001/01").ShouldBe($"{maskedContract}/01");
        scope.Trial(otherTask, lab, "2612-0001/01", 2).ShouldBe($"{maskedContract}/01-02");
    }

    [Fact]
    public void Search_On_Masked_Sample_Code_Finds_By_Order_Number_Not_Real_Contract()
    {
        var masked = CreateGenerator().Sample("2612-0001/03");

        BlindCodeScope.MatchesSearch("/03", masked).ShouldBeTrue();
        BlindCodeScope.MatchesSearch("2612-0001", masked).ShouldBeFalse();
    }

    [Theory]
    [InlineData("M001")]
    [InlineData("/01")]
    [InlineData("/")]
    [InlineData("2612-0001-M01")]
    public void Sample_Code_Without_Contract_Part_Is_Fully_Masked(string sampleCode)
    {
        var masked = CreateGenerator().Sample(sampleCode);

        masked.ShouldNotBeNull();
        CodePattern.IsMatch(masked).ShouldBeTrue(masked);
    }

    [Fact]
    public void Scope_Shows_Real_Codes_Only_For_Allowed_Tasks_And_Labs()
    {
        var generator = CreateGenerator();
        var realLab = Guid.NewGuid();
        var realTask = Guid.NewGuid();
        var otherLab = Guid.NewGuid();
        var otherTask = Guid.NewGuid();
        var scope = new BlindCodeScope(generator, false, new HashSet<Guid> { realLab }, new HashSet<Guid> { realTask });

        scope.SeesAllRealCodes.ShouldBeFalse();
        scope.Contract(otherTask, realLab, "HD1").ShouldBe("HD1");
        scope.Contract(realTask, otherLab, "HD1").ShouldBe("HD1");
        scope.Contract(otherTask, otherLab, "HD1").ShouldBe(generator.Contract("HD1"));
        scope.Sample(otherTask, otherLab, "M1").ShouldBe(generator.Sample("M1"));
        scope.Trial(realTask, otherLab, "M1", 1).ShouldBe("M1-01");
        scope.Trial(otherTask, otherLab, "M1", 1).ShouldBe(generator.Trial("M1", 1));
    }

    [Fact]
    public void Admin_Scope_Sees_All_Real_Codes()
    {
        var scope = new BlindCodeScope(CreateGenerator(), true, new HashSet<Guid>(), new HashSet<Guid>());

        scope.SeesAllRealCodes.ShouldBeTrue();
        scope.Contract(Guid.NewGuid(), Guid.NewGuid(), "HD1").ShouldBe("HD1");
    }

    [Fact]
    public void Search_Matches_Displayed_Values_Ignoring_Case()
    {
        BlindCodeScope.MatchesSearch(" ab12 ", "XYAB12-QQ", null).ShouldBeTrue();
        BlindCodeScope.MatchesSearch("2612", "AB12-CD34", null).ShouldBeFalse();
    }
}
