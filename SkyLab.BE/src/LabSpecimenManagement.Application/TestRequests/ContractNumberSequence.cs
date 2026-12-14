using System;
using System.Collections.Generic;
using System.Linq;
using LabSpecimenManagement.Common;

namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Số HĐ dạng YYMM-xxxx (vd 2612-0001): YY/MM theo ngày cấp số (giờ VN), xxxx chạy từ 0001, reset mỗi tháng.
/// Vượt 9999 thì số chạy tự dài thêm (2612-10000).
/// </summary>
public static class ContractNumberSequence
{
    /// <summary>Tiền tố tháng của thời điểm cấp số, vd "2612-".</summary>
    public static string GetPrefix(DateTimeOffset now)
    {
        return now.ToOffset(VietnamTime.Offset).ToString("yyMM") + "-";
    }

    /// <summary>
    /// Số kế tiếp = số chạy lớn nhất của tháng + 1. Bỏ qua số không đúng dạng (số cũ 26338, số nhập tay lạ,
    /// số tháng khác) để không làm lệch dãy.
    /// </summary>
    public static string Next(string prefix, IEnumerable<string?> existingNumbers)
    {
        var maxSequence = 0;
        foreach (var contractNumber in existingNumbers)
        {
            if (TryParseSequence(contractNumber, prefix, out var sequence) && sequence > maxSequence)
            {
                maxSequence = sequence;
            }
        }

        return prefix + (maxSequence + 1).ToString("D4");
    }

    private static bool TryParseSequence(string? contractNumber, string prefix, out int sequence)
    {
        sequence = 0;
        var value = contractNumber?.Trim();
        if (value == null || !value.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var suffix = value[prefix.Length..];
        return suffix.Length > 0
               && suffix.All(char.IsAsciiDigit)
               && int.TryParse(suffix, out sequence);
    }
}
