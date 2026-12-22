using System;
using System.Security.Cryptography;
using System.Text;
using LabSpecimenManagement.LaboratoryTasks;
using Microsoft.Extensions.Configuration;
using Volo.Abp.DependencyInjection;

namespace LabSpecimenManagement.Testing.BlindCodes;

/// <summary>
/// Sinh mã che (thử nghiệm mù) cho Số HĐ / Mã mẫu, để Thử nghiệm viên không biết mẫu của khách nào.
/// Cố định: cùng 1 giá trị luôn ra cùng 1 mã (HMAC-SHA256 theo khoá server), không suy ngược được.
/// Dạng "XXXX-XXXX" (Crockford base32: không có I, L, O, U); Mã mẫu chỉ che phần Số HĐ phía trước "/".
/// </summary>
public class BlindCodeGenerator : ISingletonDependency
{
    /// <summary>Khoá cấu hình (appsettings / biến môi trường BlindCode__Secret). Đổi khoá = đổi toàn bộ mã che.</summary>
    public const string SecretConfigKey = "BlindCode:Secret";

    private const string FallbackSecret = "skylab-blind-code-v1:7f3c9a2e5b1d4e8f";
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const string ContractPrefix = "HD:";
    private const string SamplePrefix = "MS:";

    private readonly byte[] _key;

    public BlindCodeGenerator(IConfiguration configuration)
    {
        var secret = configuration[SecretConfigKey];
        _key = Encoding.UTF8.GetBytes(string.IsNullOrWhiteSpace(secret) ? FallbackSecret : secret);
    }

    /// <summary>Mã che của Số HĐ; null / rỗng giữ nguyên.</summary>
    public string? Contract(string? contractNumber) => Mask(ContractPrefix, contractNumber);

    /// <summary>
    /// Mã che của Mã mẫu "&lt;Số HĐ&gt;/01": chỉ che phần trước dấu "/" cuối (bằng đúng mã che Số HĐ),
    /// giữ số thứ tự mẫu để TNV biết mẫu số mấy → "XXXX-XXXX/01".
    /// Không có "/" (mã cũ / gõ tay) → che cả chuỗi. null / rỗng giữ nguyên.
    /// </summary>
    public string? Sample(string? sampleCode)
    {
        if (string.IsNullOrWhiteSpace(sampleCode))
        {
            return sampleCode;
        }

        var code = sampleCode.Trim();
        var slash = code.LastIndexOf('/');
        if (slash <= 0)
        {
            return Mask(SamplePrefix, code);
        }

        return $"{Contract(code[..slash])}/{code[(slash + 1)..]}";
    }

    /// <summary>Mã mẫu thử dựng trên mã mẫu đã che ("XXXX-XXXX/01-01").</summary>
    public string Trial(string? sampleCode, int trialNo) =>
        LaboratoryTaskIndicatorTrial.BuildCode(Sample(sampleCode), trialNo);

    private string? Mask(string prefix, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(prefix + value.Trim()));

        // 40 bit đầu → 8 ký tự base32
        ulong bits = 0;
        for (var i = 0; i < 5; i++)
        {
            bits = (bits << 8) | hash[i];
        }

        var chars = new char[8];
        for (var i = 7; i >= 0; i--)
        {
            chars[i] = Alphabet[(int)(bits & 31)];
            bits >>= 5;
        }

        return $"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}";
    }
}
