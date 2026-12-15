namespace LabSpecimenManagement.TestRequests;

public static class TestRequestSampleConsts
{
    /// <summary>Độ dài tối đa của các mã vùng trồng / đóng gói / biển số / rơ-moóc / container.</summary>
    public const int ExtraCodeMaxLength = 100;

    /// <summary>Số mẫu lấy mặc định khi nguồn tạo mẫu không nhập (import, sync, duyệt thay đổi...).</summary>
    public const int DefaultTakenSampleCount = 1;
}

/// <summary>
/// Thông tin thêm của mẫu: số mẫu lấy + các mã phục vụ in kết quả QT.10.
/// Dùng chung cho entity và các DTO để chép qua lại 1 chỗ.
/// </summary>
public interface ISampleExtraInfo
{
    int? TakenSampleCount { get; set; }
    string? OrchardCode { get; set; }
    string? PackingHouseCode { get; set; }
    string? TruckPlateNumber { get; set; }
    string? TrailerNumber { get; set; }
    string? ContainerNumber { get; set; }
}

public static class SampleExtraInfoExtensions
{
    /// <summary>
    /// Chép thông tin thêm từ input sang mẫu.
    /// Số mẫu lấy: input không có → mẫu mới = 1, mẫu cũ giữ nguyên; giá trị &lt; 1 bị nâng lên 1.
    /// Các mã: trim, chuỗi rỗng = xoá.
    /// </summary>
    public static void ApplyExtraInfo(this ISampleExtraInfo target, ISampleExtraInfo source, bool isNew)
    {
        var count = source.TakenSampleCount
            ?? (isNew ? TestRequestSampleConsts.DefaultTakenSampleCount : target.TakenSampleCount);
        target.TakenSampleCount = count.HasValue && count.Value < 1
            ? TestRequestSampleConsts.DefaultTakenSampleCount
            : count;

        target.OrchardCode = Normalize(source.OrchardCode);
        target.PackingHouseCode = Normalize(source.PackingHouseCode);
        target.TruckPlateNumber = Normalize(source.TruckPlateNumber);
        target.TrailerNumber = Normalize(source.TrailerNumber);
        target.ContainerNumber = Normalize(source.ContainerNumber);
    }

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length > TestRequestSampleConsts.ExtraCodeMaxLength
            ? trimmed[..TestRequestSampleConsts.ExtraCodeMaxLength]
            : trimmed;
    }
}
