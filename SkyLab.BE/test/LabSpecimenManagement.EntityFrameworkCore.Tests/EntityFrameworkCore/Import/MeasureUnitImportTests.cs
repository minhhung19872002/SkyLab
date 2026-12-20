using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Import;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.MeasureUnits;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Import;

/// <summary>
/// Import Excel Đơn vị tính qua ImportAppService với file .xlsx thật + DB SQLite:
/// template, đọc file, kiểm trùng theo chi nhánh, sinh mã DVT-XXXX, file lỗi, ghi DB.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class MeasureUnitImportTests : LabSpecimenManagementEntityFrameworkCoreTestBase
{
    private readonly IImportAppService _importAppService;
    private readonly IMeasureUnitAppService _measureUnitAppService;
    private readonly IRepository<MeasureUnit, Guid> _unitRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly ICurrentBranch _currentBranch;

    public MeasureUnitImportTests()
    {
        _importAppService = GetRequiredService<IImportAppService>();
        _measureUnitAppService = GetRequiredService<IMeasureUnitAppService>();
        _unitRepository = GetRequiredService<IRepository<MeasureUnit, Guid>>();
        _branchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        _currentBranch = GetRequiredService<ICurrentBranch>();
    }

    // ImportAppService cần IWebHostEnvironment (host web) — môi trường test không có sẵn
    protected override void AfterAddApplication(IServiceCollection services)
    {
        services.TryAddSingleton(Substitute.For<IWebHostEnvironment>());
        base.AfterAddApplication(services);
    }

    #region Helpers

    private async Task<Branch> CreateBranchAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var branch = new Branch(Guid.NewGuid(), "MU" + suffix, "Chi nhánh " + suffix);
        await WithUnitOfWorkAsync(() => _branchRepository.InsertAsync(branch, autoSave: true));
        return branch;
    }

    private async Task<MeasureUnit> SeedUnitAsync(Guid branchId, string code, string name, bool isActive = true)
    {
        var unit = new MeasureUnit(Guid.NewGuid(), code, name) { IsActive = isActive };
        using (_currentBranch.Change(branchId))
        {
            await WithUnitOfWorkAsync(() => _unitRepository.InsertAsync(unit, autoSave: true));
        }
        return unit;
    }

    private async Task DeleteUnitAsync(Guid branchId, Guid id)
    {
        using (_currentBranch.Change(branchId))
        {
            await WithUnitOfWorkAsync(() => _unitRepository.DeleteAsync(id));
        }
    }

    /// <summary>Tạo file xlsx: dòng 1 = header, các dòng sau = cột A. null = ô trống.</summary>
    private static byte[] BuildFile(params object?[] names)
        => BuildFileWithHeader(MeasureUnitImportValidator.NameColumn, names);

    private static byte[] BuildFileWithHeader(string header, params object?[] names)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        ws.Cell(1, 1).Value = header;
        for (var i = 0; i < names.Length; i++)
        {
            SetCell(ws.Cell(i + 2, 1), names[i]);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void SetCell(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null: break;
            case int i: cell.Value = i; break;
            case double d: cell.Value = d; break;
            default: cell.Value = value.ToString(); break;
        }
    }

    private async Task<List<MeasureUnit>> GetUnitsAsync(Guid branchId)
    {
        using (_currentBranch.Change(branchId))
        {
            return (await WithUnitOfWorkAsync(() => _unitRepository.GetListAsync()))
                .OrderBy(x => x.Code)
                .ToList();
        }
    }

    private async Task<MeasureUnitImportPreviewDto> PreviewAsync(Guid branchId, byte[] file)
    {
        using (_currentBranch.Change(branchId))
        {
            return await _importAppService.PreviewMeasureUnitsAsync(file);
        }
    }

    private async Task<ImportResultDto> ImportAsync(Guid branchId, byte[] file)
    {
        using (_currentBranch.Change(branchId))
        {
            return await WithUnitOfWorkAsync(() => _importAppService.ImportMeasureUnitsAsync(file));
        }
    }

    private async Task<byte[]> GetTemplateAsync(Guid branchId)
    {
        using (_currentBranch.Change(branchId))
        {
            return await _importAppService.GetMeasureUnitTemplateAsync();
        }
    }

    #endregion

    #region Template

    [Fact]
    public async Task Template_Has_Header_And_Prefills_Existing_Units_Of_Current_Branch_Only()
    {
        var branch = await CreateBranchAsync();
        var other = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");
        await SeedUnitAsync(branch.Id, "DVT-0002", "Lít", isActive: false);
        await SeedUnitAsync(other.Id, "DVT-0001", "Của chi nhánh khác");

        var template = await GetTemplateAsync(branch.Id);

        using var workbook = new XLWorkbook(new MemoryStream(template));
        var ws = workbook.Worksheet(1);
        ws.Cell(1, 1).GetString().ShouldBe("Tên đơn vị tính");
        MeasureUnitImportValidator.IsTemplateHeader(ws.Cell(1, 1).GetString()).ShouldBeTrue();

        // Sắp theo tên, gồm cả ĐVT đang ngừng, không lẫn chi nhánh khác, không có cột mã
        ws.Cell(2, 1).GetString().ShouldBe("Lít");
        ws.Cell(3, 1).GetString().ShouldBe("mg/kg");
        ws.LastRowUsed()!.RowNumber().ShouldBe(3);
        ws.LastColumnUsed()!.ColumnNumber().ShouldBe(1);
    }

    [Fact]
    public async Task Template_Name_Column_Is_Text_Formatted()
    {
        var branch = await CreateBranchAsync();

        var template = await GetTemplateAsync(branch.Id);

        using var workbook = new XLWorkbook(new MemoryStream(template));
        // Ô trống bên dưới (người dùng sẽ gõ vào) cũng là Text → "1/2" không bị Excel đổi thành ngày
        var numberFormat = workbook.Worksheet(1).Cell(50, 1).Style.NumberFormat;
        (numberFormat.Format == "@" || numberFormat.NumberFormatId == 49).ShouldBeTrue();
    }

    [Fact]
    public async Task Template_Uploaded_Back_Unchanged_Reports_Every_Prefilled_Row_As_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");
        await SeedUnitAsync(branch.Id, "DVT-0002", "Lít", isActive: false);

        var result = await ImportAsync(branch.Id, await GetTemplateAsync(branch.Id));

        result.Success.ShouldBeFalse();
        result.Errors.Count.ShouldBe(2);
        result.Errors.ShouldContain(e => e.RowNumber == 2 && e.ErrorMessage == "Đơn vị tính đã tồn tại (đang ngừng sử dụng)");
        result.Errors.ShouldContain(e => e.RowNumber == 3 && e.ErrorMessage == "Đơn vị tính đã tồn tại");
        (await GetUnitsAsync(branch.Id)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Template_For_Empty_Branch_Has_Header_Only()
    {
        var branch = await CreateBranchAsync();

        using var workbook = new XLWorkbook(new MemoryStream(await GetTemplateAsync(branch.Id)));
        workbook.Worksheet(1).LastRowUsed()!.RowNumber().ShouldBe(1);
    }

    [Fact]
    public async Task Template_Filled_With_New_Rows_After_Prefilled_Ones_Removed_Imports()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");

        using var workbook = new XLWorkbook(new MemoryStream(await GetTemplateAsync(branch.Id)));
        var ws = workbook.Worksheet(1);
        ws.Cell(2, 1).Value = "µg/L";   // ghi đè dòng đổ sẵn
        ws.Cell(3, 1).Value = "1/2";    // ô Text: giữ nguyên chữ
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var result = await ImportAsync(branch.Id, stream.ToArray());

        result.Success.ShouldBeTrue();
        (await GetUnitsAsync(branch.Id)).Select(x => x.Name).ShouldBe(new[] { "mg/kg", "µg/L", "1/2" });
    }

    #endregion

    #region Đọc file

    [Fact]
    public async Task Header_Only_File_Previews_Zero_Rows_And_Import_Fails_Without_Writing()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile();

        var preview = await PreviewAsync(branch.Id, file);
        preview.ValidationResult.IsValid.ShouldBeTrue();
        preview.ValidationResult.TotalRows.ShouldBe(0);
        preview.Items.ShouldBeEmpty();
        preview.ErrorFileBase64.ShouldBeNull();

        var result = await ImportAsync(branch.Id, file);
        result.Success.ShouldBeFalse();
        result.Message.ShouldBe("File không có dòng dữ liệu nào.");
        (await GetUnitsAsync(branch.Id)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Tên")]
    [InlineData("Tình trạng mẫu")]
    [InlineData("")]
    public async Task Wrong_Header_Throws_Friendly_Error(string header)
    {
        var branch = await CreateBranchAsync();
        var file = BuildFileWithHeader(header, "mg/kg");

        var ex = await Should.ThrowAsync<UserFriendlyException>(() => PreviewAsync(branch.Id, file));
        ex.Message.ShouldContain("File không đúng template");

        await Should.ThrowAsync<UserFriendlyException>(() => ImportAsync(branch.Id, file));
        (await GetUnitsAsync(branch.Id)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("  TÊN   ĐƠN VỊ TÍNH ")]
    [InlineData("ĐVT")]
    public async Task Header_Is_Matched_Loosely(string header)
    {
        var branch = await CreateBranchAsync();

        var preview = await PreviewAsync(branch.Id, BuildFileWithHeader(header, "mg/kg"));

        preview.ValidationResult.IsValid.ShouldBeTrue();
        preview.Items.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("not an excel file")]
    [InlineData("")]
    public async Task Non_Xlsx_Bytes_Throw_Friendly_Error(string content)
    {
        var branch = await CreateBranchAsync();
        var bytes = Encoding.UTF8.GetBytes(content);

        var ex = await Should.ThrowAsync<UserFriendlyException>(() => PreviewAsync(branch.Id, bytes));
        ex.Message.ShouldContain("Không đọc được file Excel");
    }

    [Fact]
    public async Task Blank_Rows_Are_Skipped_And_Original_Row_Numbers_Are_Kept()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile(
            "mg/kg",        // dòng 2
            null,           // dòng 3 — trống
            "  \u00A0 ",    // dòng 4 — chỉ khoảng trắng / NBSP → coi như trống
            "Lít");         // dòng 5

        var preview = await PreviewAsync(branch.Id, file);

        preview.ValidationResult.IsValid.ShouldBeTrue();
        preview.ValidationResult.TotalRows.ShouldBe(2);
        preview.Items.Select(i => i.RowNumber).ShouldBe(new[] { 2, 5 });
    }

    [Fact]
    public async Task Name_Is_Cleaned_Like_Manual_Create()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile("  mg\u00A0 /\tkg  ", "Lít".Normalize(NormalizationForm.FormD));

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeTrue();
        var saved = await GetUnitsAsync(branch.Id);
        saved[0].Name.ShouldBe("mg / kg");
        saved[0].NormalizedName.ShouldBe("mg / kg");
        saved[1].Name.ShouldBe("Lít".Normalize(NormalizationForm.FormC));
        saved[1].NormalizedName.ShouldBe("lít");
    }

    [Fact]
    public async Task Numeric_Cell_Is_Read_As_Text()
    {
        var branch = await CreateBranchAsync();

        var result = await ImportAsync(branch.Id, BuildFile(100));

        result.Success.ShouldBeTrue();
        (await GetUnitsAsync(branch.Id)).ShouldHaveSingleItem().Name.ShouldBe("100");
    }

    [Fact]
    public async Task Special_Characters_Are_Kept()
    {
        var branch = await CreateBranchAsync();

        var result = await ImportAsync(branch.Id, BuildFile("µg/L", "°C", "CFU/g", "mg/100g", "<1 & >0"));

        result.Success.ShouldBeTrue();
        (await GetUnitsAsync(branch.Id)).Select(x => x.Name)
            .ShouldBe(new[] { "µg/L", "°C", "CFU/g", "mg/100g", "<1 & >0" });
    }

    #endregion

    #region Kiểm trùng

    [Fact]
    public async Task Existing_Name_Differing_Only_By_Case_And_Spaces_Is_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");
        var file = BuildFile("  MG/KG ", "Lít");

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeFalse();
        var error = result.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(2);
        error.ErrorMessage.ShouldBe("Đơn vị tính đã tồn tại");
        // Có lỗi → không ghi dòng hợp lệ nào
        (await GetUnitsAsync(branch.Id)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Existing_Name_In_Nfd_Form_Is_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "Lít");

        var preview = await PreviewAsync(branch.Id, BuildFile("Lít".Normalize(NormalizationForm.FormD)));

        preview.ValidationResult.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Đơn vị tính đã tồn tại");
    }

    [Fact]
    public async Task Inactive_Existing_Name_Is_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "Lít", isActive: false);

        var preview = await PreviewAsync(branch.Id, BuildFile("Lít"));

        preview.ValidationResult.Errors.ShouldHaveSingleItem().ErrorMessage
            .ShouldBe("Đơn vị tính đã tồn tại (đang ngừng sử dụng)");
    }

    [Fact]
    public async Task Soft_Deleted_Name_Can_Be_Imported_Again_With_New_Code()
    {
        var branch = await CreateBranchAsync();
        var deleted = await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");
        await DeleteUnitAsync(branch.Id, deleted.Id);

        var result = await ImportAsync(branch.Id, BuildFile("mg/kg"));

        result.Success.ShouldBeTrue();
        var saved = (await GetUnitsAsync(branch.Id)).ShouldHaveSingleItem();
        saved.Id.ShouldNotBe(deleted.Id);
        // Không cấp lại mã của ĐVT đã xoá
        saved.Code.ShouldBe("DVT-0002");
    }

    [Fact]
    public async Task Same_Name_In_Another_Branch_Is_Not_Duplicate()
    {
        var branch = await CreateBranchAsync();
        var other = await CreateBranchAsync();
        await SeedUnitAsync(other.Id, "DVT-0001", "mg/kg");

        var result = await ImportAsync(branch.Id, BuildFile("mg/kg"));

        result.Success.ShouldBeTrue();
        (await GetUnitsAsync(branch.Id)).ShouldHaveSingleItem();
        (await GetUnitsAsync(other.Id)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Duplicate_Rows_In_File_Point_To_First_Row()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile("mg/kg", "Lít", "MG/KG");

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeFalse();
        var error = result.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(4);
        error.ErrorMessage.ShouldBe("Đơn vị tính trùng với dòng 2 trong file");
        (await GetUnitsAsync(branch.Id)).ShouldBeEmpty();
    }

    #endregion

    #region Độ dài

    [Fact]
    public async Task Name_Longer_Than_50_After_Cleaning_Is_Rejected()
    {
        var branch = await CreateBranchAsync();

        var preview = await PreviewAsync(branch.Id, BuildFile(new string('a', 51)));

        preview.ValidationResult.Errors.ShouldHaveSingleItem().ErrorMessage
            .ShouldBe("Tên đơn vị tính tối đa 50 ký tự (hiện 51)");
    }

    [Fact]
    public async Task Name_Of_50_Chars_With_Extra_Spaces_Around_Is_Saved()
    {
        var branch = await CreateBranchAsync();
        var name = new string('a', 50);

        var result = await ImportAsync(branch.Id, BuildFile("   " + name + "   "));

        result.Success.ShouldBeTrue();
        (await GetUnitsAsync(branch.Id)).ShouldHaveSingleItem().Name.ShouldBe(name);
    }

    #endregion

    #region Mã ĐVT

    [Fact]
    public async Task Codes_Continue_From_Branch_Max_Including_Deleted_And_Follow_File_Order()
    {
        var branch = await CreateBranchAsync();
        var other = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");
        var deleted = await SeedUnitAsync(branch.Id, "DVT-0005", "Đã xoá");
        await DeleteUnitAsync(branch.Id, deleted.Id);
        await SeedUnitAsync(other.Id, "DVT-0099", "Chi nhánh khác");

        var result = await ImportAsync(branch.Id, BuildFile("Lít", null, "mL", "µg/L"));

        result.Success.ShouldBeTrue();
        var imported = (await GetUnitsAsync(branch.Id)).Where(x => x.Name != "mg/kg").ToList();
        imported.Select(x => (x.Code, x.Name)).ShouldBe(new[]
        {
            ("DVT-0006", "Lít"),
            ("DVT-0007", "mL"),
            ("DVT-0008", "µg/L")
        });
    }

    [Fact]
    public async Task Manual_Create_After_Import_Continues_Numbering()
    {
        var branch = await CreateBranchAsync();
        (await ImportAsync(branch.Id, BuildFile("Lít", "mL"))).Success.ShouldBeTrue();

        MeasureUnitDto created;
        using (_currentBranch.Change(branch.Id))
        {
            created = await WithUnitOfWorkAsync(() => _measureUnitAppService.CreateAsync(
                new CreateUpdateMeasureUnitDto { Name = "µg/L", IsActive = true }));
        }

        created.Code.ShouldBe("DVT-0003");
    }

    [Fact]
    public async Task Import_After_Manual_Create_Continues_Numbering_And_Detects_Duplicate()
    {
        var branch = await CreateBranchAsync();
        using (_currentBranch.Change(branch.Id))
        {
            await WithUnitOfWorkAsync(() => _measureUnitAppService.CreateAsync(
                new CreateUpdateMeasureUnitDto { Name = "Lít", IsActive = true }));
        }

        var duplicate = await ImportAsync(branch.Id, BuildFile("LÍT"));
        duplicate.Success.ShouldBeFalse();

        (await ImportAsync(branch.Id, BuildFile("mL"))).Success.ShouldBeTrue();
        (await GetUnitsAsync(branch.Id)).Select(x => x.Code).ShouldBe(new[] { "DVT-0001", "DVT-0002" });
    }

    [Fact]
    public async Task Imported_Units_Show_Up_In_Active_Lookup_Of_Their_Branch_Only()
    {
        var branch = await CreateBranchAsync();
        var other = await CreateBranchAsync();

        (await ImportAsync(branch.Id, BuildFile("Lít"))).Success.ShouldBeTrue();

        using (_currentBranch.Change(branch.Id))
        {
            (await WithUnitOfWorkAsync(() => _measureUnitAppService.GetActiveAsync()))
                .ShouldHaveSingleItem().Name.ShouldBe("Lít");
        }
        using (_currentBranch.Change(other.Id))
        {
            (await WithUnitOfWorkAsync(() => _measureUnitAppService.GetActiveAsync())).ShouldBeEmpty();
        }
    }

    #endregion

    #region Chỉ số trên / dưới (công thức hoá học)

    /// <summary>1 đoạn chữ trong ô Excel: chữ + chỉ số trên (sup) / dưới (sub) / thường (null) + đậm.</summary>
    private sealed record Run(string Text, string? Script = null, bool Bold = false);

    /// <summary>File xlsx: mỗi dòng 1 ô rich text ghép từ các đoạn.</summary>
    private static byte[] BuildRichFile(params Run[][] rows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        ws.Cell(1, 1).Value = MeasureUnitImportValidator.NameColumn;
        for (var i = 0; i < rows.Length; i++)
        {
            // CreateRichText() dựng lại ô (mất định dạng các đoạn trước) → chỉ gọi 1 lần mỗi ô
            var richText = ws.Cell(i + 2, 1).CreateRichText();
            foreach (var run in rows[i])
            {
                var rich = richText.AddText(run.Text);
                if (run.Script == "sup") rich.SetVerticalAlignment(XLFontVerticalTextAlignmentValues.Superscript);
                if (run.Script == "sub") rich.SetVerticalAlignment(XLFontVerticalTextAlignmentValues.Subscript);
                if (run.Bold) rich.SetBold();
            }
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static Run[] R(params Run[] runs) => runs;

    [Fact]
    public async Task Rich_Text_Superscript_Subscript_Is_Imported_As_Formatted_Name()
    {
        var branch = await CreateBranchAsync();
        var file = BuildRichFile(
            R(new Run("m"), new Run("3", "sup")),
            R(new Run("mg CaCO"), new Run("3", "sub"), new Run("/L")),
            R(new Run("CFU/cm"), new Run("2", "sup"), new Run("  ")),
            R(new Run("µg", Bold: true), new Run("/Nm"), new Run("3", "sup", Bold: true)),
            R(new Run("<1 & >0")));

        var preview = await PreviewAsync(branch.Id, file);
        preview.ValidationResult.IsValid.ShouldBeTrue();
        preview.Items.Select(x => x.FormattedName).ShouldBe(new[]
        {
            "m<sup>3</sup>", "mg CaCO<sub>3</sub>/L", "CFU/cm<sup>2</sup>", "µg/Nm<sup>3</sup>", "&lt;1 &amp; &gt;0"
        });
        preview.Items.Select(x => x.Name).ShouldBe(new[] { "m3", "mg CaCO3/L", "CFU/cm2", "µg/Nm3", "<1 & >0" });

        (await ImportAsync(branch.Id, file)).Success.ShouldBeTrue();
        var units = await GetUnitsAsync(branch.Id);
        units.Select(x => (x.Name, x.FormattedName, x.NormalizedName)).ShouldBe(new[]
        {
            ("m3", "m<sup>3</sup>", "m3"),
            ("mg CaCO3/L", "mg CaCO<sub>3</sub>/L", "mg caco3/l"),
            ("CFU/cm2", "CFU/cm<sup>2</sup>", "cfu/cm2"),
            ("µg/Nm3", "µg/Nm<sup>3</sup>", "µg/nm3"),
            ("<1 & >0", "&lt;1 &amp; &gt;0", "<1 & >0"),
        });
    }

    [Fact]
    public async Task Whole_Cell_Superscript_Style_Is_Read()
    {
        var branch = await CreateBranchAsync();
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        ws.Cell(1, 1).Value = MeasureUnitImportValidator.NameColumn;
        ws.Cell(2, 1).Value = "o";
        ws.Cell(2, 1).Style.Font.VerticalAlignment = XLFontVerticalTextAlignmentValues.Superscript;
        ws.Cell(3, 1).Value = "mL";
        ws.Cell(3, 1).Style.Font.Bold = true;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var preview = await PreviewAsync(branch.Id, stream.ToArray());

        preview.Items.Select(x => x.FormattedName).ShouldBe(new[] { "<sup>o</sup>", "mL" });
    }

    [Fact]
    public async Task Plain_And_Formatted_Same_Text_Are_Duplicates_In_File_And_Against_Existing()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "H<sub>2</sub>O");

        var preview = await PreviewAsync(branch.Id, BuildRichFile(
            R(new Run("m3")),
            R(new Run("M"), new Run("3", "sup")),
            R(new Run("h2o"))));

        preview.ValidationResult.IsValid.ShouldBeFalse();
        preview.ValidationResult.Errors.ShouldContain(e => e.RowNumber == 3 && e.ErrorMessage == "Đơn vị tính trùng với dòng 2 trong file");
        preview.ValidationResult.Errors.ShouldContain(e => e.RowNumber == 4 && e.ErrorMessage == "Đơn vị tính đã tồn tại");
    }

    [Fact]
    public async Task Fifty_Plain_Chars_With_Format_Are_Saved()
    {
        var branch = await CreateBranchAsync();
        var runs = Enumerable.Range(0, 25).SelectMany(_ => new[] { new Run("a"), new Run("2", "sup") }).ToArray();

        var result = await ImportAsync(branch.Id, BuildRichFile(runs));

        result.Success.ShouldBeTrue();
        var unit = (await GetUnitsAsync(branch.Id)).ShouldHaveSingleItem();
        unit.Name.Length.ShouldBe(50);
        unit.FormattedName.ShouldStartWith("a<sup>2</sup>a<sup>2</sup>");
    }

    [Fact]
    public async Task Template_Writes_Formatted_Name_As_Rich_Text_And_Round_Trips_As_Duplicates()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "m<sup>3</sup>");
        await SeedUnitAsync(branch.Id, "DVT-0002", "&lt;1 &amp; &gt;0");
        await SeedUnitAsync(branch.Id, "DVT-0003", "mm H<sub>2</sub>O");

        var template = await GetTemplateAsync(branch.Id);

        using (var workbook = new XLWorkbook(new MemoryStream(template)))
        {
            var ws = workbook.Worksheet(1);
            // Sắp theo chữ thường: "<1 & >0", "m3", "mm H2O"
            ws.Cell(2, 1).GetString().ShouldBe("<1 & >0");
            ws.Cell(3, 1).GetString().ShouldBe("m3");
            ws.Cell(3, 1).HasRichText.ShouldBeTrue();
            var runs = ws.Cell(3, 1).GetRichText().ToList();
            runs.Select(r => r.Text).ShouldBe(new[] { "m", "3" });
            runs[1].VerticalAlignment.ShouldBe(XLFontVerticalTextAlignmentValues.Superscript);
            ws.Cell(4, 1).GetRichText().Last().VerticalAlignment.ShouldBe(XLFontVerticalTextAlignmentValues.Baseline);
        }

        // Tải template lên lại nguyên vẹn → mọi dòng đã tồn tại; định dạng đọc lại đúng như đã lưu
        var preview = await PreviewAsync(branch.Id, template);
        preview.Items.Select(x => x.FormattedName).ShouldBe(new[] { "&lt;1 &amp; &gt;0", "m<sup>3</sup>", "mm H<sub>2</sub>O" });
        preview.Items.ShouldAllBe(x => x.Errors.Contains("Đơn vị tính đã tồn tại"));
    }

    [Fact]
    public async Task Error_File_Keeps_Rich_Text_Of_Uploaded_Cells()
    {
        var branch = await CreateBranchAsync();
        var preview = await PreviewAsync(branch.Id, BuildRichFile(
            R(new Run("m"), new Run("3", "sup")),
            R(new Run("m3"))));

        preview.ErrorFileBase64.ShouldNotBeNullOrEmpty();
        using var workbook = new XLWorkbook(new MemoryStream(Convert.FromBase64String(preview.ErrorFileBase64!)));
        var cell = workbook.Worksheet(1).Cell(2, 1);
        cell.GetRichText().Last().VerticalAlignment.ShouldBe(XLFontVerticalTextAlignmentValues.Superscript);
    }

    [Fact]
    public async Task Manual_Create_Update_Use_Formatted_Name_And_Plain_Duplicate_Check()
    {
        var branch = await CreateBranchAsync();
        using (_currentBranch.Change(branch.Id))
        {
            var m3 = await WithUnitOfWorkAsync(() => _measureUnitAppService.CreateAsync(
                new CreateUpdateMeasureUnitDto { Name = "m3", FormattedName = "<p>m<sup>3</sup></p>", IsActive = true }));
            m3.Name.ShouldBe("m3");
            m3.FormattedName.ShouldBe("m<sup>3</sup>");

            // Chỉ có Name (client cũ) → chữ thường thoát HTML, không hiểu nhầm thành thẻ
            var special = await WithUnitOfWorkAsync(() => _measureUnitAppService.CreateAsync(
                new CreateUpdateMeasureUnitDto { Name = "<1 & >0", IsActive = true }));
            special.Name.ShouldBe("<1 & >0");
            special.FormattedName.ShouldBe("&lt;1 &amp; &gt;0");

            // m3 / M³ / m₃ đều trùng chữ với m³
            foreach (var dup in new[] { "m3", "M<sup>3</sup>", "<p>m<sub>3</sub></p>" })
            {
                var ex = await Should.ThrowAsync<UserFriendlyException>(() => WithUnitOfWorkAsync(() =>
                    _measureUnitAppService.CreateAsync(new CreateUpdateMeasureUnitDto { FormattedName = dup, IsActive = true })));
                ex.Message.ShouldBe($"Đơn vị tính \"{MeasureUnitText.Plain(dup)}\" đã tồn tại. Vui lòng nhập tên khác.");
            }

            // Chỉ đổi định dạng của chính nó → được
            var updated = await WithUnitOfWorkAsync(() => _measureUnitAppService.UpdateAsync(m3.Id,
                new CreateUpdateMeasureUnitDto { FormattedName = "m<sub>3</sub>", IsActive = true }));
            updated.FormattedName.ShouldBe("m<sub>3</sub>");

            // Trống / chỉ có thẻ / quá 50 chữ
            await Should.ThrowAsync<UserFriendlyException>(() => WithUnitOfWorkAsync(() =>
                _measureUnitAppService.CreateAsync(new CreateUpdateMeasureUnitDto { FormattedName = "<p><sup> </sup></p>", IsActive = true })));
            var tooLong = await Should.ThrowAsync<UserFriendlyException>(() => WithUnitOfWorkAsync(() =>
                _measureUnitAppService.CreateAsync(new CreateUpdateMeasureUnitDto
                    { FormattedName = "<sup>" + new string('x', 51) + "</sup>", IsActive = true })));
            tooLong.Message.ShouldBe("Tên đơn vị tính tối đa 50 ký tự");

            var lookup = await WithUnitOfWorkAsync(() => _measureUnitAppService.GetActiveAsync());
            lookup.Select(x => (x.Name, x.FormattedName)).ShouldBe(new[]
            {
                ("<1 & >0", "&lt;1 &amp; &gt;0"),
                ("m3", "m<sub>3</sub>"),
            });
        }
    }

    #endregion

    #region Chi nhánh

    [Fact]
    public async Task All_Branches_Mode_Is_Rejected()
    {
        var file = BuildFile("mg/kg");

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            var ex = await Should.ThrowAsync<ValidationException>(() => _importAppService.PreviewMeasureUnitsAsync(file));
            ex.Message.ShouldBe(BranchConsts.SelectBranchToCreateMessage);
            await Should.ThrowAsync<ValidationException>(() => _importAppService.ImportMeasureUnitsAsync(file));
        }
    }

    #endregion

    #region Ghi DB + file lỗi

    [Fact]
    public async Task Valid_File_Inserts_Active_Units_In_Current_Branch()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "Đã có");
        var file = BuildFile("mg/kg", "Lít", "mL");

        var preview = await PreviewAsync(branch.Id, file);
        preview.ValidationResult.IsValid.ShouldBeTrue();
        preview.NewUnits.ShouldBe(3);
        preview.Items.ShouldAllBe(i => i.IsValid);

        var result = await ImportAsync(branch.Id, file);
        result.Success.ShouldBeTrue();
        result.ImportedRows.ShouldBe(3);
        result.TotalRows.ShouldBe(3);
        result.Message.ShouldBe("Import thành công! Đã thêm mới 3 đơn vị tính.");

        var saved = await GetUnitsAsync(branch.Id);
        saved.Count.ShouldBe(4);
        saved.ShouldAllBe(u => u.BranchId == branch.Id && u.IsActive);
    }

    [Fact]
    public async Task Preview_Does_Not_Write_To_Db()
    {
        var branch = await CreateBranchAsync();

        await PreviewAsync(branch.Id, BuildFile("mg/kg"));

        (await GetUnitsAsync(branch.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Importing_Same_File_Twice_Fails_The_Second_Time()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile("mg/kg");

        (await ImportAsync(branch.Id, file)).Success.ShouldBeTrue();
        var second = await ImportAsync(branch.Id, file);

        second.Success.ShouldBeFalse();
        second.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Đơn vị tính đã tồn tại");
        (await GetUnitsAsync(branch.Id)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Error_File_Has_Error_Column_With_Messages_Per_Row()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");
        var file = BuildFile(
            "mg/kg",                // dòng 2: đã tồn tại
            "Lít",                  // dòng 3: hợp lệ
            new string('x', 51),    // dòng 4: quá dài
            "LÍT");                 // dòng 5: trùng dòng 3

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeFalse();
        result.ErrorFileName.ShouldBe("Don_Vi_Tinh_Loi.xlsx");
        result.ErrorFileBase64.ShouldNotBeNullOrEmpty();

        using var workbook = new XLWorkbook(new MemoryStream(Convert.FromBase64String(result.ErrorFileBase64!)));
        var ws = workbook.Worksheet(1);
        ws.Cell(1, 2).GetString().ShouldBe("Lỗi");
        ws.Cell(2, 2).GetString().ShouldBe("Đơn vị tính đã tồn tại");
        ws.Cell(3, 2).GetString().ShouldBeEmpty();
        ws.Cell(4, 2).GetString().ShouldStartWith("Tên đơn vị tính tối đa 50 ký tự");
        ws.Cell(5, 2).GetString().ShouldBe("Đơn vị tính trùng với dòng 3 trong file");
        // Dữ liệu gốc giữ nguyên để người dùng sửa
        ws.Cell(3, 1).GetString().ShouldBe("Lít");
        // Sửa file lỗi rồi nhập lại được (cột "Lỗi" thừa không làm hỏng template)
        MeasureUnitImportValidator.IsTemplateHeader(ws.Cell(1, 1).GetString()).ShouldBeTrue();

        (await GetUnitsAsync(branch.Id)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Fixed_Error_File_Can_Be_Imported()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");
        var preview = await PreviewAsync(branch.Id, BuildFile("mg/kg", "Lít"));

        using var workbook = new XLWorkbook(new MemoryStream(Convert.FromBase64String(preview.ErrorFileBase64!)));
        workbook.Worksheet(1).Row(2).Delete();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var result = await ImportAsync(branch.Id, stream.ToArray());

        result.Success.ShouldBeTrue();
        (await GetUnitsAsync(branch.Id)).Select(x => x.Name).ShouldBe(new[] { "mg/kg", "Lít" });
    }

    [Fact]
    public async Task Error_Column_Goes_After_Extra_Columns()
    {
        var branch = await CreateBranchAsync();
        await SeedUnitAsync(branch.Id, "DVT-0001", "mg/kg");

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        ws.Cell(1, 1).Value = "Tên đơn vị tính";
        ws.Cell(1, 2).Value = "Ghi chú riêng";
        ws.Cell(2, 1).Value = "mg/kg";
        ws.Cell(2, 2).Value = "giữ nguyên";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var preview = await PreviewAsync(branch.Id, stream.ToArray());

        using var errorBook = new XLWorkbook(new MemoryStream(Convert.FromBase64String(preview.ErrorFileBase64!)));
        var errorSheet = errorBook.Worksheet(1);
        errorSheet.Cell(2, 2).GetString().ShouldBe("giữ nguyên");
        errorSheet.Cell(1, 3).GetString().ShouldBe("Lỗi");
        errorSheet.Cell(2, 3).GetString().ShouldBe("Đơn vị tính đã tồn tại");
    }

    #endregion
}
