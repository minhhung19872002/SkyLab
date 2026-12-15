using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Import;
using LabSpecimenManagement.MasterData;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Import;

/// <summary>
/// Import "Nhập danh sách" mẫu trong form Tạo phiếu yêu cầu, file mẫu 13 cột:
/// cột 8 Số mẫu lấy (trống = 1, phải là số nguyên ≥ 1) + cột 9–13 các mã truy xuất.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class SpecimenForTestRequestImportTests : LabSpecimenManagementEntityFrameworkCoreTestBase
{
    private const string SpecimenTypeName = "Trái cây tươi";
    private const string IndicatorName = "Chlorpyrifos";
    private const string MethodName = "LC-MS/MS";

    private readonly IImportAppService _importAppService;
    private readonly ICurrentBranch _currentBranch;

    public SpecimenForTestRequestImportTests()
    {
        _importAppService = GetRequiredService<IImportAppService>();
        _currentBranch = GetRequiredService<ICurrentBranch>();
    }

    protected override void AfterAddApplication(IServiceCollection services)
    {
        services.TryAddSingleton(Substitute.For<IWebHostEnvironment>());
        base.AfterAddApplication(services);
    }

    #region Helpers

    private async Task<Guid> SeedMasterDataAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var branch = new Branch(Guid.NewGuid(), "SI" + suffix, "Chi nhánh " + suffix);
        await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Branch, Guid>>().InsertAsync(branch, autoSave: true));

        using (_currentBranch.Change(branch.Id))
        {
            await WithUnitOfWorkAsync(async () =>
            {
                var specimenType = new SpecimenType(Guid.NewGuid(), "ST" + suffix, SpecimenTypeName);
                var method = new TestMethod(Guid.NewGuid(), "TM" + suffix, MethodName);
                var indicator = new Indicator(Guid.NewGuid(), "IN" + suffix, IndicatorName, null, Guid.NewGuid());
                await GetRequiredService<IRepository<SpecimenType, Guid>>().InsertAsync(specimenType, autoSave: true);
                await GetRequiredService<IRepository<TestMethod, Guid>>().InsertAsync(method, autoSave: true);
                await GetRequiredService<IRepository<Indicator, Guid>>().InsertAsync(indicator, autoSave: true);
                await GetRequiredService<IRepository<TestMethodIndicator, Guid>>().InsertAsync(
                    new TestMethodIndicator(Guid.NewGuid(), method.Id, indicator.Id, 100_000m, specimenType.Id), autoSave: true);
            });
        }

        return branch.Id;
    }

    /// <summary>1 dòng Excel: (tên mẫu, Số mẫu lấy, Mã vùng trồng, Số container). Các cột còn lại hợp lệ sẵn.</summary>
    private static byte[] BuildFile(params (string SampleName, object? TakenCount, string? Orchard, string? Container)[] rows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        var headers = new[]
        {
            "Loại mẫu", "Tên mẫu", "Lượng mẫu", "Chỉ tiêu kiểm nghiệm", "Tình trạng mẫu", "Phương pháp", "Địa chỉ lấy mẫu",
            "Số mẫu lấy", "Mã vùng trồng / Orchard Code", "Mã đóng gói / Packing house Code",
            "Biển số xe / Truck plate number", "Số rơ-moóc / Trailer number", "Số container / Container number",
        };
        for (var c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];

        for (var i = 0; i < rows.Length; i++)
        {
            var r = i + 2;
            ws.Cell(r, 1).Value = SpecimenTypeName;
            ws.Cell(r, 2).Value = rows[i].SampleName;
            ws.Cell(r, 4).Value = IndicatorName;
            ws.Cell(r, 6).Value = MethodName;
            switch (rows[i].TakenCount)
            {
                case null: break;
                case int n: ws.Cell(r, 8).Value = n; break;
                case double d: ws.Cell(r, 8).Value = d; break;
                default: ws.Cell(r, 8).Value = rows[i].TakenCount!.ToString(); break;
            }
            if (rows[i].Orchard != null) ws.Cell(r, 9).Value = rows[i].Orchard;
            if (rows[i].Container != null) ws.Cell(r, 13).Value = rows[i].Container;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private async Task<SpecimenForTestRequestImportPreviewDto> PreviewAsync(Guid branchId, byte[] file)
    {
        using (_currentBranch.Change(branchId))
        {
            return await WithUnitOfWorkAsync(() => _importAppService.PreviewSpecimensForTestRequestAsync(file));
        }
    }

    #endregion

    [Fact]
    public async Task Empty_Count_Defaults_To_One_And_Valid_Count_And_Codes_Are_Read()
    {
        var branchId = await SeedMasterDataAsync();
        var file = BuildFile(
            ("Mẫu A", null, null, null),
            ("Mẫu B", 3, "  VN-ORC-0123 ", "MSKU1234567"),
            ("Mẫu C", "2", null, null),
            ("Mẫu D", 4.0, null, null));

        var result = await PreviewAsync(branchId, file);

        result.ValidationResult.Errors.ShouldBeEmpty();
        result.ValidSpecimens.ShouldBe(4);
        var byName = result.Specimens.ToDictionary(s => s.SampleName);
        byName["Mẫu A"].TakenSampleCount.ShouldBe(1);
        byName["Mẫu A"].OrchardCode.ShouldBeNull();
        byName["Mẫu B"].TakenSampleCount.ShouldBe(3);
        byName["Mẫu B"].OrchardCode.ShouldBe("VN-ORC-0123");
        byName["Mẫu B"].ContainerNumber.ShouldBe("MSKU1234567");
        byName["Mẫu C"].TakenSampleCount.ShouldBe(2);
        byName["Mẫu D"].TakenSampleCount.ShouldBe(4);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("2.5")]
    public async Task Invalid_Count_Is_Row_Error_Marks_Sample_Invalid_And_Goes_To_Error_File(string badValue)
    {
        var branchId = await SeedMasterDataAsync();
        var file = BuildFile(("Mẫu lỗi", badValue, null, null), ("Mẫu đúng", 1, null, null));

        var result = await PreviewAsync(branchId, file);

        var error = result.ValidationResult.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(2);
        error.ColumnName.ShouldBe("Số mẫu lấy");
        result.Specimens.Single(s => s.SampleName == "Mẫu lỗi").IsValid.ShouldBeFalse();
        result.Specimens.Single(s => s.SampleName == "Mẫu đúng").IsValid.ShouldBeTrue();

        // File lỗi giữ đủ 13 cột + cột "Lỗi" ở cột 14, ô Số mẫu lấy giữ giá trị gốc
        result.ErrorFileBase64.ShouldNotBeNull();
        using var workbook = new XLWorkbook(new MemoryStream(Convert.FromBase64String(result.ErrorFileBase64!)));
        var ws = workbook.Worksheets.First();
        ws.Cell(1, 8).GetString().ShouldBe("Số mẫu lấy");
        ws.Cell(1, 13).GetString().ShouldBe("Số container / Container number");
        ws.Cell(1, 14).GetString().ShouldBe("Lỗi");
        ws.Cell(2, 8).GetString().ShouldBe(badValue);
        ws.Cell(2, 14).GetString().ShouldContain("Số mẫu lấy");
    }

    [Fact]
    public async Task Multi_Row_Sample_Takes_First_Filled_Value()
    {
        var branchId = await SeedMasterDataAsync();
        // Cùng 1 mẫu, 2 dòng (2 chỉ tiêu trùng → dòng 2 báo trùng, nhưng giá trị mẫu vẫn lấy từ dòng có nhập đầu tiên)
        var file = BuildFile(("Mẫu X", null, null, null), ("Mẫu X", 5, "ORC-9", null));

        var result = await PreviewAsync(branchId, file);

        var specimen = result.Specimens.ShouldHaveSingleItem();
        specimen.TakenSampleCount.ShouldBe(5);
        specimen.OrchardCode.ShouldBe("ORC-9");
    }

    [Fact]
    public async Task Code_Longer_Than_100_Chars_Is_Row_Error()
    {
        var branchId = await SeedMasterDataAsync();
        var file = BuildFile(("Mẫu dài", 1, new string('O', 101), null));

        var result = await PreviewAsync(branchId, file);

        var error = result.ValidationResult.Errors.ShouldHaveSingleItem();
        error.ColumnName.ShouldBe("Mã vùng trồng / Orchard Code");
        result.Specimens.Single().IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Old_Template_With_7_Columns_Still_Imports_With_Count_One()
    {
        var branchId = await SeedMasterDataAsync();
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        var headers = new[] { "Loại mẫu", "Tên mẫu", "Lượng mẫu", "Chỉ tiêu kiểm nghiệm", "Tình trạng mẫu", "Phương pháp", "Địa chỉ lấy mẫu" };
        for (var c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];
        ws.Cell(2, 1).Value = SpecimenTypeName;
        ws.Cell(2, 2).Value = "Mẫu cũ";
        ws.Cell(2, 4).Value = IndicatorName;
        ws.Cell(2, 6).Value = MethodName;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var result = await PreviewAsync(branchId, stream.ToArray());

        result.ValidationResult.Errors.ShouldBeEmpty();
        result.Specimens.Single().TakenSampleCount.ShouldBe(1);
    }
}
