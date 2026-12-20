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

// Import Đơn vị tính — template 1 cột "Tên đơn vị tính" (mã ĐVT tự sinh, không nhập).
// Tải template = đổ sẵn ĐVT đang có của chi nhánh (cả đang ngừng) để người nhập biết cái gì đã có.
// Import chỉ thêm mới: tên trùng ĐVT đã có / trùng trong file → lỗi, không ghi gì
// (dòng đổ sẵn phải xóa đi trước khi nhập). Giống import Tình trạng mẫu.
// Chỉ số trên / dưới (m³, H₂O): đọc từ định dạng Superscript / Subscript của chữ trong ô, template ghi ra đúng định dạng.
public partial class ImportAppService
{
    private IRepository<MeasureUnit, Guid> MeasureUnitRepository
        => LazyServiceProvider.LazyGetRequiredService<IRepository<MeasureUnit, Guid>>();

    public async Task<byte[]> GetMeasureUnitTemplateAsync()
    {
        var units = (await MeasureUnitRepository.GetListAsync())
            .OrderBy(x => x.Name)
            .ToList();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Đơn vị tính");
        ws.Cell(1, 1).Value = MeasureUnitImportValidator.NameColumn;
        ws.Row(1).Style.Font.Bold = true;
        ws.Column(1).Width = 40;
        // Ô tên để dạng Text: gõ "1/2", "1-2"... không bị Excel tự đổi thành ngày / số
        ws.Column(1).Style.NumberFormat.Format = "@";
        ws.SheetView.FreezeRows(1);

        var rowNum = 2;
        foreach (var unit in units)
        {
            ExcelHtmlText.Write(ws.Cell(rowNum, 1), string.IsNullOrEmpty(unit.FormattedName)
                ? MeasureUnitText.ToHtml(unit.Name ?? "")
                : unit.FormattedName);
            rowNum++;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<MeasureUnitImportPreviewDto> PreviewMeasureUnitsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewMeasureUnitsInternalAsync(memoryStream);
    }

    public async Task<ImportResultDto> ImportMeasureUnitsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewMeasureUnitsInternalAsync(memoryStream);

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

        // Mã DVT-XXXX nối tiếp mã lớn nhất của chi nhánh (tính cả ĐVT đã xoá, giống thêm tay)
        int maxNumber;
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var query = await MeasureUnitRepository.GetQueryableAsync();
            var codes = await AsyncExecuter.ToListAsync(
                query.Where(x => x.Code.StartsWith(MeasureUnitCode.Prefix)).Select(x => x.Code));
            maxNumber = MeasureUnitCode.MaxNumber(codes);
        }

        // Không bắt exception: lỗi giữa chừng → UoW rollback, không lưu nửa vời
        var entities = preview.Items
            .Select((item, index) => new MeasureUnit(
                _guidGenerator.Create(),
                MeasureUnitCode.Format(maxNumber + index + 1),
                item.FormattedName))
            .ToList();
        await MeasureUnitRepository.InsertManyAsync(entities);

        return new ImportResultDto
        {
            Success = true,
            TotalRows = preview.ValidationResult.TotalRows,
            ImportedRows = entities.Count,
            Message = $"Import thành công! Đã thêm mới {entities.Count} đơn vị tính."
        };
    }

    private async Task<MeasureUnitImportPreviewDto> PreviewMeasureUnitsInternalAsync(MemoryStream memoryStream)
    {
        // ĐVT thuộc 1 chi nhánh: đang xem "Tất cả chi nhánh" thì báo ngay, khỏi đợi tới lúc lưu
        if (CurrentBranch.IsResolved && CurrentBranch.Id == null)
            throw new ValidationException(BranchConsts.SelectBranchErrorField, BranchConsts.SelectBranchToCreateMessage);

        var rows = ReadMeasureUnitExcelRows(memoryStream);

        // Repository đã lọc theo chi nhánh hiện tại + bỏ bản ghi đã xóa — giống kiểm trùng khi thêm tay
        var existing = (await MeasureUnitRepository.GetListAsync())
            .Select(x => (x.Name, x.IsActive));

        var result = MeasureUnitImportValidator.Validate(rows, existing);

        if (!result.ValidationResult.IsValid)
        {
            result.ErrorFileBase64 = Convert.ToBase64String(
                GenerateMeasureUnitErrorFile(memoryStream, result.ValidationResult.Errors));
            result.ErrorFileName = "Don_Vi_Tinh_Loi.xlsx";
        }

        return result;
    }

    private static List<MeasureUnitImportRow> ReadMeasureUnitExcelRows(MemoryStream memoryStream)
    {
        memoryStream.Position = 0;
        using var workbook = OpenUploadedWorkbook(memoryStream);
        var worksheet = workbook.Worksheet(1);

        if (!MeasureUnitImportValidator.IsTemplateHeader(worksheet.Cell(1, 1).GetString()))
            throw new UserFriendlyException("File không đúng template: cột A phải là 'Tên đơn vị tính'. Vui lòng tải lại template.");

        var rows = new List<MeasureUnitImportRow>();
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            // Chuẩn hoá đúng như khi lưu ĐVT (NFC, NBSP, gộp khoảng trắng, chỉ giữ chỉ số trên / dưới)
            // — tên lưu ra giống tên dùng để so trùng
            var formattedName = MeasureUnitText.Format(ReadMeasureUnitCellHtml(worksheet.Cell(rowNum, 1)));
            var name = MeasureUnitText.Plain(formattedName);
            if (name.Length == 0)
                continue;

            rows.Add(new MeasureUnitImportRow
            {
                RowNumber = rowNum,
                Name = name,
                FormattedName = formattedName
            });
        }

        return rows;
    }

    /// <summary>
    /// Ô tên ĐVT → HTML chỉ có &lt;sup&gt; / &lt;sub&gt;: chữ thoát HTML ("&lt;1 &amp; &gt;0" giữ nguyên chữ),
    /// Superscript / Subscript theo từng đoạn chữ (rich text) hoặc cả ô. Đậm / nghiêng... bỏ qua.
    /// </summary>
    private static string ReadMeasureUnitCellHtml(IXLCell cell)
    {
        if (cell.IsEmpty())
            return string.Empty;

        static string Wrap(string text, XLFontVerticalTextAlignmentValues align)
        {
            var html = MeasureUnitText.ToHtml(text);
            return align switch
            {
                XLFontVerticalTextAlignmentValues.Superscript => $"<sup>{html}</sup>",
                XLFontVerticalTextAlignmentValues.Subscript => $"<sub>{html}</sub>",
                _ => html,
            };
        }

        if (!cell.HasRichText)
            return Wrap(cell.GetString(), cell.Style.Font.VerticalAlignment);

        var sb = new System.Text.StringBuilder();
        foreach (var run in cell.GetRichText())
        {
            if (!string.IsNullOrEmpty(run.Text))
                sb.Append(Wrap(run.Text, run.VerticalAlignment));
        }
        return sb.ToString();
    }

    private byte[] GenerateMeasureUnitErrorFile(MemoryStream originalStream, List<ImportRowError> errors)
    {
        originalStream.Position = 0;
        using var workbook = new XLWorkbook(originalStream);
        var worksheet = workbook.Worksheet(1);

        var errorColumnIndex = Math.Max(2, (worksheet.LastColumnUsed()?.ColumnNumber() ?? 1) + 1);
        var headerCell = worksheet.Cell(1, errorColumnIndex);
        headerCell.Value = "Lỗi";
        headerCell.Style.Font.Bold = true;
        headerCell.Style.Fill.BackgroundColor = XLColor.Yellow;

        foreach (var rowErrors in errors.GroupBy(e => e.RowNumber))
        {
            var row = worksheet.Row(rowErrors.Key);
            ApplyErrorStyle(row.Cell(1));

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
