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
