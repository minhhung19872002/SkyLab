using System.Collections.Generic;
using System.Linq;
using LabSpecimenManagement.MasterData;

namespace LabSpecimenManagement.Import;

/// <summary>
/// Kiểm tra dữ liệu import Đơn vị tính (không đụng DB). Chỉ thêm mới:
/// tên trống / quá dài, tên trùng dòng khác trong file, tên trùng ĐVT đã có
/// (không phân biệt hoa/thường, kể cả đang ngừng sử dụng) → dòng lỗi.
/// So trùng bằng <see cref="MeasureUnitText.Key"/> của chữ thường (bỏ qua định dạng chỉ số trên / dưới: m3 = m³)
/// — đúng khoá NormalizedName khi thêm tay. Giới hạn 50 ký tự tính trên chữ, không tính định dạng.
/// </summary>
public static class MeasureUnitImportValidator
{
    public const string NameColumn = "Tên đơn vị tính";

    public const int NameMaxLength = MeasureUnitText.MaxNameLength;

    /// <summary>Tiêu đề cột A chứa "đơn vị tính" hoặc "đvt" → đúng template.</summary>
    public static bool IsTemplateHeader(string? headerA)
    {
        var key = MeasureUnitText.Key(headerA);
        return key.Contains("đơn vị tính") || key.Contains("đvt");
    }

    /// <param name="rows">Các dòng đọc từ file (đã bỏ dòng trống, tên đã qua <see cref="MeasureUnitText.Clean"/>).</param>
    /// <param name="existing">ĐVT đang có (chưa xóa) trong chi nhánh: tên + đang hoạt động hay không.</param>
    public static MeasureUnitImportPreviewDto Validate(
        IReadOnlyList<MeasureUnitImportRow> rows,
        IEnumerable<(string Name, bool IsActive)> existing)
    {
        var existingByKey = existing
            .GroupBy(x => MeasureUnitText.Key(x.Name))
            .ToDictionary(g => g.Key, g => g.Any(x => x.IsActive));

        var result = new MeasureUnitImportPreviewDto();
        var validation = new ImportValidationResult { TotalRows = rows.Count };
        var firstRowByKey = new Dictionary<string, int>();

        foreach (var row in rows)
        {
            var item = new MeasureUnitImportPreviewItem
            {
                RowNumber = row.RowNumber,
                Name = row.Name,
                FormattedName = string.IsNullOrEmpty(row.FormattedName)
                    ? MeasureUnitText.ToHtml(row.Name)
                    : row.FormattedName,
                IsValid = true
            };
            result.Items.Add(item);

            void AddError(string message, string? value = null)
            {
                item.IsValid = false;
                item.Errors.Add(message);
                validation.Errors.Add(new ImportRowError
                {
                    RowNumber = row.RowNumber,
                    ColumnName = NameColumn,
                    ErrorMessage = message,
                    Value = value
                });
            }

            var key = MeasureUnitText.Key(row.Name);
            if (key.Length == 0)
            {
                AddError("Tên đơn vị tính không được để trống");
            }
            else
            {
                if (row.Name.Length > NameMaxLength)
                    AddError($"Tên đơn vị tính tối đa {NameMaxLength} ký tự (hiện {row.Name.Length})", row.Name);
                else if (item.FormattedName.Length > MeasureUnitText.MaxFormattedNameLength)
                    AddError("Tên đơn vị tính có quá nhiều đoạn chỉ số trên / dưới. Vui lòng gộp bớt định dạng.", row.Name);

                if (firstRowByKey.TryGetValue(key, out var firstRow))
                    AddError($"Đơn vị tính trùng với dòng {firstRow} trong file", row.Name);
                else
                    firstRowByKey[key] = row.RowNumber;

                if (existingByKey.TryGetValue(key, out var isActive))
                    AddError(isActive
                        ? "Đơn vị tính đã tồn tại"
                        : "Đơn vị tính đã tồn tại (đang ngừng sử dụng)", row.Name);
            }

            if (item.IsValid)
                validation.ValidRows++;
        }

        result.ValidationResult = validation;
        result.NewUnits = validation.ValidRows;
        return result;
    }
}
