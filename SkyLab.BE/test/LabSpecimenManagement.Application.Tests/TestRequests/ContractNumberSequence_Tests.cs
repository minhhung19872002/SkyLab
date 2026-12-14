using System;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.TestRequests;

public class ContractNumberSequence_Tests
{
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);

    [Fact]
    public void Prefix_Is_Two_Digit_Year_And_Month()
    {
        ContractNumberSequence.GetPrefix(new DateTimeOffset(2026, 12, 14, 10, 0, 0, Vn)).ShouldBe("2612-");
        ContractNumberSequence.GetPrefix(new DateTimeOffset(2027, 1, 5, 10, 0, 0, Vn)).ShouldBe("2701-");
        ContractNumberSequence.GetPrefix(new DateTimeOffset(2030, 9, 1, 10, 0, 0, Vn)).ShouldBe("3009-");
    }

    [Fact]
    public void Prefix_Uses_Vietnam_Time_Not_Server_Utc()
    {
        // 31/12/2026 18:00 UTC = 01/01/2027 01:00 giờ VN → đã sang tháng mới
        ContractNumberSequence.GetPrefix(new DateTimeOffset(2026, 12, 31, 18, 0, 0, TimeSpan.Zero)).ShouldBe("2701-");
        // 30/11/2026 16:59 UTC = 30/11 23:59 giờ VN → vẫn tháng 11
        ContractNumberSequence.GetPrefix(new DateTimeOffset(2026, 11, 30, 16, 59, 0, TimeSpan.Zero)).ShouldBe("2611-");
    }

    [Fact]
    public void First_Number_Of_Month_Is_0001()
    {
        ContractNumberSequence.Next("2612-", Array.Empty<string>()).ShouldBe("2612-0001");
    }

    [Fact]
    public void Next_Is_Max_Plus_One()
    {
        ContractNumberSequence.Next("2612-", new[] { "2612-0001", "2612-0003", "2612-0002" }).ShouldBe("2612-0004");
    }

    [Fact]
    public void Gap_Is_Not_Refilled()
    {
        // 0002 bị xoá → vẫn cấp tiếp sau số lớn nhất
        ContractNumberSequence.Next("2612-", new[] { "2612-0001", "2612-0005" }).ShouldBe("2612-0006");
    }

    [Fact]
    public void Resets_Each_Month()
    {
        // Số tháng trước không ảnh hưởng tháng mới
        ContractNumberSequence.Next("2701-", new[] { "2612-0150" }).ShouldBe("2701-0001");
    }

    [Fact]
    public void Old_Numeric_Numbers_Are_Ignored()
    {
        ContractNumberSequence.Next("2612-", new[] { "26338", "26999", "2612" }).ShouldBe("2612-0001");
    }

    [Fact]
    public void Malformed_Manual_Numbers_Are_Ignored()
    {
        ContractNumberSequence.Next("2612-", new[]
        {
            "2612-ABC", "2612-", "2612-0007/01", "2612-00x9", "2612-9999999999999", null, "  ", "OFFLINE-20261214-AB12",
            "2612-0002",
        }).ShouldBe("2612-0003");
    }

    [Fact]
    public void Trims_Whitespace()
    {
        ContractNumberSequence.Next("2612-", new[] { " 2612-0004 " }).ShouldBe("2612-0005");
    }

    [Fact]
    public void Grows_Beyond_9999()
    {
        ContractNumberSequence.Next("2612-", new[] { "2612-9999" }).ShouldBe("2612-10000");
        ContractNumberSequence.Next("2612-", new[] { "2612-9999", "2612-10000" }).ShouldBe("2612-10001");
    }
}
