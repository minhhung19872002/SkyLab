using System;
using LabSpecimenManagement.TestRequests;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.Samples;

public class SampleExtraInfoTests
{
    private sealed class Info : ISampleExtraInfo
    {
        public int? TakenSampleCount { get; set; }
        public string? OrchardCode { get; set; }
        public string? PackingHouseCode { get; set; }
        public string? TruckPlateNumber { get; set; }
        public string? TrailerNumber { get; set; }
        public string? ContainerNumber { get; set; }
    }

    private static TestRequestSample NewSample() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "HD01/01", "Mẫu sầu riêng");

    [Fact]
    public void New_Sample_Without_Count_Defaults_To_One()
    {
        var sample = NewSample();

        sample.ApplyExtraInfo(new Info(), isNew: true);

        sample.TakenSampleCount.ShouldBe(1);
    }

    [Fact]
    public void Existing_Sample_Without_Count_Keeps_Current_Value()
    {
        var oldSample = NewSample(); // mẫu cũ: chưa có số
        oldSample.ApplyExtraInfo(new Info(), isNew: false);
        oldSample.TakenSampleCount.ShouldBeNull();

        var sample = NewSample();
        sample.TakenSampleCount = 5;
        sample.ApplyExtraInfo(new Info(), isNew: false);
        sample.TakenSampleCount.ShouldBe(5);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Provided_Count_Overrides_And_Below_One_Is_Raised_To_One(bool isNew)
    {
        var sample = NewSample();
        sample.TakenSampleCount = 5;

        sample.ApplyExtraInfo(new Info { TakenSampleCount = 3 }, isNew);
        sample.TakenSampleCount.ShouldBe(3);

        sample.ApplyExtraInfo(new Info { TakenSampleCount = 0 }, isNew);
        sample.TakenSampleCount.ShouldBe(1);

        sample.ApplyExtraInfo(new Info { TakenSampleCount = -2 }, isNew);
        sample.TakenSampleCount.ShouldBe(1);
    }

    [Fact]
    public void Codes_Are_Trimmed_Blank_Clears_And_Too_Long_Is_Cut()
    {
        var sample = NewSample();
        sample.OrchardCode = "OLD";
        sample.ContainerNumber = "OLD";

        sample.ApplyExtraInfo(new Info
        {
            OrchardCode = "  VN-ORC-0123 ",
            PackingHouseCode = "   ",
            TruckPlateNumber = "63C-123.45",
            TrailerNumber = new string('R', 150),
            ContainerNumber = null,
        }, isNew: false);

        sample.OrchardCode.ShouldBe("VN-ORC-0123");
        sample.PackingHouseCode.ShouldBeNull();
        sample.TruckPlateNumber.ShouldBe("63C-123.45");
        sample.TrailerNumber!.Length.ShouldBe(TestRequestSampleConsts.ExtraCodeMaxLength);
        sample.ContainerNumber.ShouldBeNull(); // người dùng xoá ô → xoá giá trị cũ
    }
}
