namespace LabSpecimenManagement.Testing;

/// <summary>Loại tệp trong drawer "Tài liệu thử nghiệm".</summary>
public enum TestingFileKind
{
    Document = 1,
    Image = 2
}

/// <summary>Hành động ghi vào lịch sử thay đổi của "Tài liệu thử nghiệm".</summary>
public enum TestingFileAction
{
    Upload = 1,
    Delete = 2
}

public static class TestingFileConsts
{
    /// <summary>Tối đa số hình mỗi loại (trước / sau) cho mỗi nhóm (Chung / từng mẫu).</summary>
    public const int MaxImagesPerType = 5;

    /// <summary>Dung lượng tối đa 1 tài liệu (PDF / Word / Excel).</summary>
    public const long MaxDocumentFileSize = 20 * 1024 * 1024;

    public const int MaxFileNameLength = 255;

    public const int MaxTitleLength = 300;

    public const int MaxDetailLength = 500;

    public static readonly string[] AllowedDocumentExtensions = { ".pdf", ".doc", ".docx", ".xls", ".xlsx" };

    public static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
}
