using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Logging;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace LabSpecimenManagement.Import;

/// <summary>
/// Mở file Excel chỉ với sheet đầu tiên, dùng cho các luồng import chỉ đọc Worksheet(1).
/// ClosedXML dựng object cho mọi cell của mọi sheet: file người dùng hay kèm sheet phụ lớn
/// (sheet rà soát hàng nghìn dòng...) làm tốn RAM gấp nhiều lần → backend UAT (512 MB) bị kill.
/// Chỉ cắt khi an toàn; mọi trường hợp khác (hoặc lỗi) mở nguyên file như cũ.
/// </summary>
public static class ExcelFirstSheetLoader
{
    public static XLWorkbook Open(MemoryStream source, ILogger? logger = null)
    {
        try
        {
            var trimmed = TryStripToFirstWorksheet(source);
            if (trimmed != null)
                return new XLWorkbook(trimmed);
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Không cắt được sheet phụ của file Excel, mở nguyên file");
        }

        source.Position = 0;
        return new XLWorkbook(source);
    }

    /// <returns>Bản copy chỉ còn sheet đầu, hoặc null nếu không cần/không nên cắt.</returns>
    private static MemoryStream? TryStripToFirstWorksheet(MemoryStream source)
    {
        var copy = new MemoryStream();
        source.Position = 0;
        source.CopyTo(copy);
        source.Position = 0;
        copy.Position = 0;

        using (var doc = SpreadsheetDocument.Open(copy, true))
        {
            var wbPart = doc.WorkbookPart;
            var workbook = wbPart?.Workbook;
            var sheets = workbook?.Sheets?.Elements<S.Sheet>().ToList();
            if (wbPart == null || workbook == null || sheets == null || sheets.Count <= 1)
                return null;

            // Pivot cache có thể trỏ tới sheet sẽ bị xóa → không cắt
            if (workbook.PivotCaches?.HasChildren == true)
                return null;

            if (sheets[0].Id?.Value is not { } firstId
                || wbPart.GetPartById(firstId) is not WorksheetPart firstPart)
                return null;

            // Sheet đầu có công thức → có thể tham chiếu sheet khác/defined name → giữ nguyên file
            using (var reader = OpenXmlReader.Create(firstPart))
            {
                while (reader.Read())
                {
                    if (reader.ElementType == typeof(S.CellFormula))
                        return null;
                }
            }

            var removedNames = new List<string>();
            foreach (var sheet in sheets.Skip(1))
            {
                if (!string.IsNullOrEmpty(sheet.Name?.Value))
                    removedNames.Add(sheet.Name!.Value!);
                var part = sheet.Id?.Value is { } id ? wbPart.GetPartById(id) : null;
                sheet.Remove();
                if (part != null)
                    wbPart.DeletePart(part);
            }

            var definedNames = workbook.DefinedNames;
            if (definedNames != null)
            {
                foreach (var dn in definedNames.Elements<S.DefinedName>().ToList())
                {
                    var text = dn.Text ?? "";
                    if ((dn.LocalSheetId?.Value ?? 0) > 0
                        || removedNames.Any(n => text.Contains(n, StringComparison.OrdinalIgnoreCase)))
                        dn.Remove();
                }
                if (!definedNames.HasChildren)
                    definedNames.Remove();
            }

            if (wbPart.CalculationChainPart != null)
                wbPart.DeletePart(wbPart.CalculationChainPart);

            foreach (var view in workbook.BookViews?.Elements<S.WorkbookView>() ?? Enumerable.Empty<S.WorkbookView>())
            {
                view.ActiveTab = null;
                view.FirstSheet = null;
            }

            workbook.Save();
        }

        copy.Position = 0;
        return copy;
    }
}
