using System.Collections.Generic;

namespace LabSpecimenManagement.MasterData;

/// <summary>
/// Mã Đơn vị tính tự sinh theo chi nhánh: DVT-0001, DVT-0002...
/// Dùng chung cho thêm tay và import Excel để 2 đường cấp mã giống nhau.
/// </summary>
public static class MeasureUnitCode
{
    public const string Prefix = "DVT-";

    /// <summary>Số lớn nhất trong các mã dạng DVT-xxxx (mã không đúng dạng bị bỏ qua). Chưa có mã nào → 0.</summary>
    public static int MaxNumber(IEnumerable<string> codes)
    {
        var max = 0;
        foreach (var code in codes)
        {
            if (code != null
                && code.StartsWith(Prefix)
                && int.TryParse(code.Substring(Prefix.Length), out var number)
                && number > max)
            {
                max = number;
            }
        }

        return max;
    }

    public static string Format(int number) => $"{Prefix}{number:D4}";
}
