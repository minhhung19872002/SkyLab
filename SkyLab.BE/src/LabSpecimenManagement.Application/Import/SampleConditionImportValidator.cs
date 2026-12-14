using System.Collections.Generic;
using System.Linq;
using LabSpecimenManagement.Common;

namespace LabSpecimenManagement.Import;

/// <summary>
/// Kiểm tra dữ liệu import Tình trạng mẫu (không đụng DB). Chỉ thêm mới:
/// tên trống / quá dài, mô tả quá dài, tên trùng dòng khác trong file, tên trùng tình trạng đã có
/// (không phân biệt hoa/thường, kể cả đang ngừng sử dụng) → dòng lỗi.
/// </summary>
public static class SampleConditionImportValidator
{
    public const string NameColumn = "Tình trạng mẫu";
    public const string DescriptionColumn = "Mô tả";

    /// <summary>Theo HasMaxLength trong DbContext.</summary>
    public const int NameMaxLength = 256;
    public const int DescriptionMaxLength = 500;

    /// <summary>Tiêu đề cột A chứa "tình trạng", cột B chứa "mô tả" → đúng template.</summary>
    public static bool IsTemplateHeader(string? headerA, string? headerB)
        => StringHelper.ToComparisonKey(headerA).Contains("tình trạng")
           && StringHelper.ToComparisonKey(headerB).Contains("mô tả");

    /// <param name="rows">Các dòng đọc từ file (đã bỏ dòng trống).</param>
    /// <param name="existing">Tình trạng mẫu đang có (chưa xóa) trong chi nhánh: tên + đang hoạt động hay không.</param>
    public static SampleConditionImportPreviewDto Validate(
        IReadOnlyList<SampleConditionImportRow> rows,
        IEnumerable<(string Name, bool IsActive)> existing)
    {
        var existingByKey = existing
            .GroupBy(x => StringHelper.ToComparisonKey(x.Name))
            .ToDictionary(g => g.Key, g => g.Any(x => x.IsActive));

        var result = new SampleConditionImportPreviewDto();
        var validation = new ImportValidationResult { TotalRows = rows.Count };
        var firstRowByKey = new Dictionary<string, int>();

        foreach (var row in rows)
        {
            var item = new SampleConditionImportPreviewItem
            {
                RowNumber = row.RowNumber,
                Name = row.Name,
                Description = row.Description,
                IsValid = true
            };
            result.Items.Add(item);

            void AddError(string column, string message, string? value = null)
            {
                item.IsValid = false;
                item.Errors.Add(message);
                validation.Errors.Add(new ImportRowError
                {
                    RowNumber = row.RowNumber,
                    ColumnName = column,
                    ErrorMessage = message,
                    Value = value
                });
            }

            var key = StringHelper.ToComparisonKey(row.Name);
            if (key.Length == 0)
            {
                AddError(NameColumn, "Tình trạng mẫu không được để trống");
            }
            else
            {
                if (row.Name.Length > NameMaxLength)
                    AddError(NameColumn, $"Tình trạng mẫu tối đa {NameMaxLength} ký tự (hiện {row.Name.Length})");

                if (firstRowByKey.TryGetValue(key, out var firstRow))
                    AddError(NameColumn, $"Tình trạng mẫu trùng với dòng {firstRow} trong file", row.Name);
                else
                    firstRowByKey[key] = row.RowNumber;

                if (existingByKey.TryGetValue(key, out var isActive))
                    AddError(NameColumn, isActive
                        ? "Tình trạng mẫu đã tồn tại"
                        : "Tình trạng mẫu đã tồn tại (đang ngừng sử dụng)", row.Name);
            }

            if ((row.Description?.Length ?? 0) > DescriptionMaxLength)
                AddError(DescriptionColumn, $"Mô tả tối đa {DescriptionMaxLength} ký tự (hiện {row.Description!.Length})");

            if (item.IsValid)
                validation.ValidRows++;
        }

        result.ValidationResult = validation;
        result.NewConditions = validation.ValidRows;
        return result;
    }
}
