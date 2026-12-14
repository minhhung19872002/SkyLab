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
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace LabSpecimenManagement.EntityFrameworkCore.Import;

/// <summary>
/// Import Excel Tình trạng mẫu qua ImportAppService với file .xlsx thật + DB SQLite:
/// template, đọc file, kiểm trùng theo chi nhánh, file lỗi, ghi DB.
/// </summary>
[Collection(LabSpecimenManagementTestConsts.CollectionDefinitionName)]
public class SampleConditionImportTests : LabSpecimenManagementEntityFrameworkCoreTestBase
{
    private readonly IImportAppService _importAppService;
    private readonly IRepository<SampleCondition, Guid> _conditionRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly ICurrentBranch _currentBranch;
    private readonly IDataFilter _dataFilter;

    public SampleConditionImportTests()
    {
        _importAppService = GetRequiredService<IImportAppService>();
        _conditionRepository = GetRequiredService<IRepository<SampleCondition, Guid>>();
        _branchRepository = GetRequiredService<IRepository<Branch, Guid>>();
        _currentBranch = GetRequiredService<ICurrentBranch>();
        _dataFilter = GetRequiredService<IDataFilter>();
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
        var branch = new Branch(Guid.NewGuid(), "SC" + suffix, "Chi nhánh " + suffix);
        await WithUnitOfWorkAsync(() => _branchRepository.InsertAsync(branch, autoSave: true));
        return branch;
    }

    private async Task<SampleCondition> SeedConditionAsync(Guid branchId, string name, string? description = null, bool isActive = true)
    {
        var condition = new SampleCondition(Guid.NewGuid(), name, description) { IsActive = isActive };
        using (_currentBranch.Change(branchId))
        {
            await WithUnitOfWorkAsync(() => _conditionRepository.InsertAsync(condition, autoSave: true));
        }
        return condition;
    }

    /// <summary>Tạo file xlsx: dòng 1 = header, các dòng sau = (A, B). null = ô trống.</summary>
    private static byte[] BuildFile(params (object? A, object? B)[] rows)
        => BuildFile(SampleConditionImportValidator.NameColumn, SampleConditionImportValidator.DescriptionColumn, rows);

    private static byte[] BuildFile(string headerA, string headerB, params (object? A, object? B)[] rows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        ws.Cell(1, 1).Value = headerA;
        ws.Cell(1, 2).Value = headerB;
        for (var i = 0; i < rows.Length; i++)
        {
            SetCell(ws.Cell(i + 2, 1), rows[i].A);
            SetCell(ws.Cell(i + 2, 2), rows[i].B);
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

    private async Task<List<SampleCondition>> GetConditionsAsync(Guid branchId)
    {
        using (_currentBranch.Change(branchId))
        {
            return await WithUnitOfWorkAsync(() => _conditionRepository.GetListAsync());
        }
    }

    private async Task<SampleConditionImportPreviewDto> PreviewAsync(Guid branchId, byte[] file)
    {
        using (_currentBranch.Change(branchId))
        {
            return await _importAppService.PreviewSampleConditionsAsync(file);
        }
    }

    private async Task<ImportResultDto> ImportAsync(Guid branchId, byte[] file)
    {
        using (_currentBranch.Change(branchId))
        {
            return await _importAppService.ImportSampleConditionsAsync(file);
        }
    }

    #endregion

    #region Template

    [Fact]
    public async Task Template_Has_Header_And_Prefills_Existing_Conditions_Of_Current_Branch_Only()
    {
        var branch = await CreateBranchAsync();
        var other = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Nguyên vẹn", "Mẫu còn niêm phong");
        await SeedConditionAsync(branch.Id, "Bể vỡ", null, isActive: false);
        await SeedConditionAsync(other.Id, "Của chi nhánh khác");

        byte[] template;
        using (_currentBranch.Change(branch.Id))
        {
            template = await _importAppService.GetSampleConditionTemplateAsync();
        }

        using var workbook = new XLWorkbook(new MemoryStream(template));
        var ws = workbook.Worksheet(1);
        ws.Cell(1, 1).GetString().ShouldBe("Tình trạng mẫu");
        ws.Cell(1, 2).GetString().ShouldBe("Mô tả");
        SampleConditionImportValidator.IsTemplateHeader(ws.Cell(1, 1).GetString(), ws.Cell(1, 2).GetString()).ShouldBeTrue();

        // Sắp theo tên, gồm cả tình trạng đang ngừng, không lẫn chi nhánh khác
        ws.Cell(2, 1).GetString().ShouldBe("Bể vỡ");
        ws.Cell(2, 2).GetString().ShouldBe("");
        ws.Cell(3, 1).GetString().ShouldBe("Nguyên vẹn");
        ws.Cell(3, 2).GetString().ShouldBe("Mẫu còn niêm phong");
        ws.LastRowUsed()!.RowNumber().ShouldBe(3);
    }

    [Fact]
    public async Task Template_Uploaded_Back_Unchanged_Reports_Every_Prefilled_Row_As_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Nguyên vẹn");
        await SeedConditionAsync(branch.Id, "Bể vỡ", isActive: false);

        byte[] template;
        using (_currentBranch.Change(branch.Id))
        {
            template = await _importAppService.GetSampleConditionTemplateAsync();
        }

        var result = await ImportAsync(branch.Id, template);

        result.Success.ShouldBeFalse();
        result.Errors.Count.ShouldBe(2);
        result.Errors.ShouldContain(e => e.RowNumber == 2 && e.ErrorMessage.Contains("đang ngừng sử dụng"));
        result.Errors.ShouldContain(e => e.RowNumber == 3 && e.ErrorMessage == "Tình trạng mẫu đã tồn tại");
        (await GetConditionsAsync(branch.Id)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Template_For_Empty_Branch_Has_Header_Only()
    {
        var branch = await CreateBranchAsync();

        byte[] template;
        using (_currentBranch.Change(branch.Id))
        {
            template = await _importAppService.GetSampleConditionTemplateAsync();
        }

        using var workbook = new XLWorkbook(new MemoryStream(template));
        workbook.Worksheet(1).LastRowUsed()!.RowNumber().ShouldBe(1);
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
        (await GetConditionsAsync(branch.Id)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Tên", "Mô tả")]
    [InlineData("Mô tả", "Tình trạng mẫu")]
    [InlineData("", "")]
    [InlineData("Tình trạng mẫu", "Ghi chú")]
    public async Task Wrong_Header_Throws_Friendly_Error(string headerA, string headerB)
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile(headerA, headerB, ("Nguyên vẹn", null));

        var ex = await Should.ThrowAsync<UserFriendlyException>(() => PreviewAsync(branch.Id, file));
        ex.Message.ShouldContain("File không đúng template");

        await Should.ThrowAsync<UserFriendlyException>(() => ImportAsync(branch.Id, file));
        (await GetConditionsAsync(branch.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Header_Is_Matched_Loosely_Case_And_Spaces()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile("  TÌNH TRẠNG   MẪU ", "mô tả", ("Nguyên vẹn", null));

        var preview = await PreviewAsync(branch.Id, file);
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
            ("Nguyên vẹn", null),       // dòng 2
            (null, null),               // dòng 3 — trống
            ("   ", "  "),              // dòng 4 — chỉ khoảng trắng → coi như trống
            ("Bể vỡ", "Vỡ nắp"));       // dòng 5

        var preview = await PreviewAsync(branch.Id, file);

        preview.ValidationResult.IsValid.ShouldBeTrue();
        preview.ValidationResult.TotalRows.ShouldBe(2);
        preview.Items.Select(i => i.RowNumber).ShouldBe(new[] { 2, 5 });
    }

    [Fact]
    public async Task Description_Without_Name_Is_An_Error_On_That_Row()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile(("Nguyên vẹn", null), (null, "Có mô tả mà thiếu tên"));

        var preview = await PreviewAsync(branch.Id, file);

        preview.ValidationResult.IsValid.ShouldBeFalse();
        var error = preview.ValidationResult.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(3);
        error.ErrorMessage.ShouldBe("Tình trạng mẫu không được để trống");
    }

    [Fact]
    public async Task Name_Whitespace_Is_Collapsed_And_Description_Line_Breaks_Kept()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile(("  Nguyên  \tvẹn  ", "  Dòng 1\nDòng 2  "));

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeTrue();
        var saved = (await GetConditionsAsync(branch.Id)).ShouldHaveSingleItem();
        saved.Name.ShouldBe("Nguyên vẹn");
        saved.Description.ShouldBe("Dòng 1\nDòng 2");
    }

    [Fact]
    public async Task Numeric_Cell_Is_Read_As_Text()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile((123, 4.5));

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeTrue();
        var saved = (await GetConditionsAsync(branch.Id)).ShouldHaveSingleItem();
        saved.Name.ShouldBe("123");
        saved.Description.ShouldBe("4.5");
    }

    #endregion

    #region Kiểm trùng

    [Fact]
    public async Task Existing_Name_Differing_Only_By_Case_And_Spaces_Is_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Nguyên vẹn");
        var file = BuildFile(("  NGUYÊN   vẹn ", null), ("Bể vỡ", null));

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeFalse();
        var error = result.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(2);
        error.ErrorMessage.ShouldBe("Tình trạng mẫu đã tồn tại");
        // Có lỗi → không ghi dòng hợp lệ nào
        (await GetConditionsAsync(branch.Id)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Existing_Name_In_Nfd_Form_Is_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Nguyên vẹn");
        var file = BuildFile(("Nguyên vẹn".Normalize(NormalizationForm.FormD), null));

        var preview = await PreviewAsync(branch.Id, file);

        preview.ValidationResult.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Tình trạng mẫu đã tồn tại");
    }

    [Fact]
    public async Task Inactive_Existing_Name_Is_Duplicate()
    {
        var branch = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Bể vỡ", isActive: false);

        var preview = await PreviewAsync(branch.Id, BuildFile(("Bể vỡ", null)));

        preview.ValidationResult.Errors.ShouldHaveSingleItem().ErrorMessage
            .ShouldBe("Tình trạng mẫu đã tồn tại (đang ngừng sử dụng)");
    }

    [Fact]
    public async Task Soft_Deleted_Name_Can_Be_Imported_Again()
    {
        var branch = await CreateBranchAsync();
        var deleted = await SeedConditionAsync(branch.Id, "Nguyên vẹn");
        using (_currentBranch.Change(branch.Id))
        {
            await WithUnitOfWorkAsync(() => _conditionRepository.DeleteAsync(deleted.Id));
        }

        var result = await ImportAsync(branch.Id, BuildFile(("Nguyên vẹn", null)));

        result.Success.ShouldBeTrue();
        (await GetConditionsAsync(branch.Id)).ShouldHaveSingleItem().Id.ShouldNotBe(deleted.Id);
    }

    [Fact]
    public async Task Same_Name_In_Another_Branch_Is_Not_Duplicate()
    {
        var branch = await CreateBranchAsync();
        var other = await CreateBranchAsync();
        await SeedConditionAsync(other.Id, "Nguyên vẹn");

        var result = await ImportAsync(branch.Id, BuildFile(("Nguyên vẹn", null)));

        result.Success.ShouldBeTrue();
        (await GetConditionsAsync(branch.Id)).ShouldHaveSingleItem();
        (await GetConditionsAsync(other.Id)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Duplicate_Rows_In_File_Point_To_First_Row()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile(("Nguyên vẹn", null), ("Bể vỡ", null), ("nguyên VẸN", "khác mô tả"));

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeFalse();
        var error = result.Errors.ShouldHaveSingleItem();
        error.RowNumber.ShouldBe(4);
        error.ErrorMessage.ShouldBe("Tình trạng mẫu trùng với dòng 2 trong file");
        (await GetConditionsAsync(branch.Id)).ShouldBeEmpty();
    }

    #endregion

    #region Độ dài

    [Fact]
    public async Task Too_Long_Name_And_Description_Are_Rejected()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile((new string('a', 257), new string('b', 501)));

        var preview = await PreviewAsync(branch.Id, file);

        preview.ValidationResult.Errors.Count.ShouldBe(2);
        preview.Items.ShouldHaveSingleItem().IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Max_Length_Values_Are_Saved()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile((new string('a', 256), new string('b', 500)));

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeTrue();
        var saved = (await GetConditionsAsync(branch.Id)).ShouldHaveSingleItem();
        saved.Name.Length.ShouldBe(256);
        saved.Description!.Length.ShouldBe(500);
    }

    #endregion

    #region Chi nhánh

    [Fact]
    public async Task All_Branches_Mode_Is_Rejected()
    {
        var file = BuildFile(("Nguyên vẹn", null));

        using (_currentBranch.Change(null, isAllBranches: true))
        {
            var ex = await Should.ThrowAsync<ValidationException>(() => _importAppService.PreviewSampleConditionsAsync(file));
            ex.Message.ShouldBe(BranchConsts.SelectBranchToCreateMessage);
            await Should.ThrowAsync<ValidationException>(() => _importAppService.ImportSampleConditionsAsync(file));
        }
    }

    #endregion

    #region Ghi DB + file lỗi

    [Fact]
    public async Task Valid_File_Inserts_Active_Conditions_In_Current_Branch()
    {
        var branch = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Đã có");
        var file = BuildFile(("Nguyên vẹn", "Còn niêm phong"), ("Bể vỡ", null), ("Rò rỉ", "Chảy nước"));

        var preview = await PreviewAsync(branch.Id, file);
        preview.ValidationResult.IsValid.ShouldBeTrue();
        preview.NewConditions.ShouldBe(3);
        preview.Items.ShouldAllBe(i => i.IsValid);

        var result = await ImportAsync(branch.Id, file);
        result.Success.ShouldBeTrue();
        result.ImportedRows.ShouldBe(3);
        result.TotalRows.ShouldBe(3);
        result.Message.ShouldBe("Import thành công! Đã thêm mới 3 tình trạng mẫu.");

        var saved = await GetConditionsAsync(branch.Id);
        saved.Count.ShouldBe(4);
        saved.ShouldAllBe(c => c.BranchId == branch.Id && c.IsActive);
        saved.Single(c => c.Name == "Nguyên vẹn").Description.ShouldBe("Còn niêm phong");
        saved.Single(c => c.Name == "Bể vỡ").Description.ShouldBeNull();
    }

    [Fact]
    public async Task Preview_Does_Not_Write_To_Db()
    {
        var branch = await CreateBranchAsync();

        await PreviewAsync(branch.Id, BuildFile(("Nguyên vẹn", null)));

        (await GetConditionsAsync(branch.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Importing_Same_File_Twice_Fails_The_Second_Time()
    {
        var branch = await CreateBranchAsync();
        var file = BuildFile(("Nguyên vẹn", null));

        (await ImportAsync(branch.Id, file)).Success.ShouldBeTrue();
        var second = await ImportAsync(branch.Id, file);

        second.Success.ShouldBeFalse();
        second.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Tình trạng mẫu đã tồn tại");
        (await GetConditionsAsync(branch.Id)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Error_File_Has_Error_Column_With_Messages_Per_Row()
    {
        var branch = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Nguyên vẹn");
        var file = BuildFile(
            ("Nguyên vẹn", null),                   // dòng 2: đã tồn tại
            ("Bể vỡ", null),                        // dòng 3: hợp lệ
            (null, "Thiếu tên"),                    // dòng 4: trống tên
            ("Rò rỉ", new string('x', 501)));       // dòng 5: mô tả quá dài

        var result = await ImportAsync(branch.Id, file);

        result.Success.ShouldBeFalse();
        result.ErrorFileName.ShouldBe("Tinh_Trang_Mau_Loi.xlsx");
        result.ErrorFileBase64.ShouldNotBeNullOrEmpty();

        using var workbook = new XLWorkbook(new MemoryStream(Convert.FromBase64String(result.ErrorFileBase64!)));
        var ws = workbook.Worksheet(1);
        ws.Cell(1, 3).GetString().ShouldBe("Lỗi");
        ws.Cell(2, 3).GetString().ShouldBe("Tình trạng mẫu đã tồn tại");
        ws.Cell(3, 3).GetString().ShouldBeEmpty();
        ws.Cell(4, 3).GetString().ShouldBe("Tình trạng mẫu không được để trống");
        ws.Cell(5, 3).GetString().ShouldStartWith("Mô tả tối đa 500 ký tự");
        // Dữ liệu gốc giữ nguyên để người dùng sửa
        ws.Cell(3, 1).GetString().ShouldBe("Bể vỡ");

        (await GetConditionsAsync(branch.Id)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Error_Column_Goes_After_Extra_Columns()
    {
        var branch = await CreateBranchAsync();
        await SeedConditionAsync(branch.Id, "Nguyên vẹn");

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");
        ws.Cell(1, 1).Value = "Tình trạng mẫu";
        ws.Cell(1, 2).Value = "Mô tả";
        ws.Cell(1, 3).Value = "Ghi chú riêng";
        ws.Cell(2, 1).Value = "Nguyên vẹn";
        ws.Cell(2, 3).Value = "giữ nguyên";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var preview = await PreviewAsync(branch.Id, stream.ToArray());

        using var errorBook = new XLWorkbook(new MemoryStream(Convert.FromBase64String(preview.ErrorFileBase64!)));
        var errorSheet = errorBook.Worksheet(1);
        errorSheet.Cell(2, 3).GetString().ShouldBe("giữ nguyên");
        errorSheet.Cell(1, 4).GetString().ShouldBe("Lỗi");
        errorSheet.Cell(2, 4).GetString().ShouldBe("Tình trạng mẫu đã tồn tại");
    }

    #endregion
}
