using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.Import;

// Import Tình trạng mẫu — template 2 cột "Tình trạng mẫu" | "Mô tả".
// Tải template = đổ sẵn tình trạng mẫu đang có của chi nhánh (cả đang ngừng) để người nhập biết cái gì đã có.
// Import chỉ thêm mới: tên trùng tình trạng đã có / trùng trong file → lỗi, không ghi gì
// (dòng đổ sẵn phải xóa đi trước khi nhập).
public partial class ImportAppService
{
    private IRepository<SampleCondition, Guid> SampleConditionRepository
        => LazyServiceProvider.LazyGetRequiredService<IRepository<SampleCondition, Guid>>();

    private ICurrentBranch CurrentBranch
        => LazyServiceProvider.LazyGetRequiredService<ICurrentBranch>();

    public async Task<byte[]> GetSampleConditionTemplateAsync()
    {
        var conditions = (await SampleConditionRepository.GetListAsync())
            .OrderBy(x => x.Name)
            .ToList();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Tình trạng mẫu");
        ws.Cell(1, 1).Value = SampleConditionImportValidator.NameColumn;
        ws.Cell(1, 2).Value = SampleConditionImportValidator.DescriptionColumn;
        ws.Row(1).Style.Font.Bold = true;
        ws.Column(1).Width = 40;
        ws.Column(2).Width = 60;
        ws.SheetView.FreezeRows(1);

        var rowNum = 2;
        foreach (var condition in conditions)
        {
            ws.Cell(rowNum, 1).Value = condition.Name ?? "";
            ws.Cell(rowNum, 2).Value = condition.Description ?? "";
            rowNum++;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<SampleConditionImportPreviewDto> PreviewSampleConditionsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewSampleConditionsInternalAsync(memoryStream);
    }

    public async Task<ImportResultDto> ImportSampleConditionsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewSampleConditionsInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        if (preview.Items.Count == 0)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = 0,
                Message = "File không có dòng dữ liệu nào."
            };
        }

        // Không bắt exception: lỗi giữa chừng → UoW rollback, không lưu nửa vời
        var entities = preview.Items
            .Select(item => new SampleCondition(_guidGenerator.Create(), item.Name, item.Description))
            .ToList();
        await SampleConditionRepository.InsertManyAsync(entities);

        return new ImportResultDto
        {
            Success = true,
            TotalRows = preview.ValidationResult.TotalRows,
            ImportedRows = entities.Count,
            Message = $"Import thành công! Đã thêm mới {entities.Count} tình trạng mẫu."
        };
    }

    private async Task<SampleConditionImportPreviewDto> PreviewSampleConditionsInternalAsync(MemoryStream memoryStream)
    {
        // Tình trạng mẫu thuộc 1 chi nhánh: đang xem "Tất cả chi nhánh" thì báo ngay, khỏi đợi tới lúc lưu
        if (CurrentBranch.IsResolved && CurrentBranch.Id == null)
            throw new ValidationException(BranchConsts.SelectBranchErrorField, BranchConsts.SelectBranchToCreateMessage);

        var rows = ReadSampleConditionExcelRows(memoryStream);

        // Repository đã lọc theo chi nhánh hiện tại + bỏ bản ghi đã xóa — giống kiểm trùng khi thêm tay
        var existing = (await SampleConditionRepository.GetListAsync())
            .Select(x => (x.Name, x.IsActive));

        var result = SampleConditionImportValidator.Validate(rows, existing);

        if (!result.ValidationResult.IsValid)
        {
            result.ErrorFileBase64 = Convert.ToBase64String(
                GenerateSampleConditionErrorFile(memoryStream, result.ValidationResult.Errors));
            result.ErrorFileName = "Tinh_Trang_Mau_Loi.xlsx";
        }

        return result;
    }

    private static List<SampleConditionImportRow> ReadSampleConditionExcelRows(MemoryStream memoryStream)
    {
        memoryStream.Position = 0;
        using var workbook = OpenUploadedWorkbook(memoryStream);
        var worksheet = workbook.Worksheet(1);

        if (!SampleConditionImportValidator.IsTemplateHeader(worksheet.Cell(1, 1).GetString(), worksheet.Cell(1, 2).GetString()))
            throw new UserFriendlyException("File không đúng template: cột A phải là 'Tình trạng mẫu', cột B là 'Mô tả'. Vui lòng tải lại template.");

        var rows = new List<SampleConditionImportRow>();
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            // Tên: gộp khoảng trắng thừa (cả NBSP/tab) — tên lưu ra giống tên dùng để so trùng.
            // Mô tả: chỉ bỏ khoảng trắng đầu/cuối, giữ xuống dòng.
            var name = CleanImportName(worksheet.Cell(rowNum, 1).GetString());
            var description = StringHelper.NormalizeAndTrim(worksheet.Cell(rowNum, 2).GetString());

            if (name.Length == 0 && description.Length == 0)
                continue;

            rows.Add(new SampleConditionImportRow
            {
                RowNumber = rowNum,
                Name = name,
                Description = description.Length == 0 ? null : description
            });
        }

        return rows;
    }

    private byte[] GenerateSampleConditionErrorFile(MemoryStream originalStream, List<ImportRowError> errors)
    {
        originalStream.Position = 0;
        using var workbook = new XLWorkbook(originalStream);
        var worksheet = workbook.Worksheet(1);

        var errorColumnIndex = Math.Max(3, (worksheet.LastColumnUsed()?.ColumnNumber() ?? 2) + 1);
        var headerCell = worksheet.Cell(1, errorColumnIndex);
        headerCell.Value = "Lỗi";
        headerCell.Style.Font.Bold = true;
        headerCell.Style.Fill.BackgroundColor = XLColor.Yellow;

        foreach (var rowErrors in errors.GroupBy(e => e.RowNumber))
        {
            var row = worksheet.Row(rowErrors.Key);
            if (rowErrors.Any(e => e.ColumnName == SampleConditionImportValidator.NameColumn))
                ApplyErrorStyle(row.Cell(1));
            if (rowErrors.Any(e => e.ColumnName == SampleConditionImportValidator.DescriptionColumn))
                ApplyErrorStyle(row.Cell(2));

            var errorCell = row.Cell(errorColumnIndex);
            errorCell.Value = string.Join("; ", rowErrors.Select(e => e.ErrorMessage));
            errorCell.Style.Font.FontColor = XLColor.Red;
        }

        worksheet.Column(errorColumnIndex).Width = 60;

        using var outputStream = new MemoryStream();
        workbook.SaveAs(outputStream);
        return outputStream.ToArray();
    }
}
