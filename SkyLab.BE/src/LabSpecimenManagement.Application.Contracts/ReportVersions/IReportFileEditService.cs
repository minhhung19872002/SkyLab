using System;
using System.Threading.Tasks;

namespace LabSpecimenManagement.ReportVersions;

/// <summary>Người mở file trong trình soạn thảo (lấy từ access_token WOPI).</summary>
public class ReportFileEditUser
{
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
}

/// <summary>
/// Sửa file kết quả trong trình soạn thảo (Collabora) rồi Save → ghi đè file đã lưu của phiên bản báo cáo Đang hiệu lực.
/// WopiController (HttpApi) gọi qua interface này. Không phải IApplicationService → không sinh API.
/// </summary>
public interface IReportFileEditService
{
    /// <summary>
    /// Tạo access_token cho 1 lượt mở file (gọi trong request đã đăng nhập). Token mang người mở + file phiên bản
    /// (nếu file thuộc phiên bản Đang hiệu lực và người mở có quyền In báo cáo) để Save ghi ngược được.
    /// </summary>
    Task<WopiAccessToken> CreateAccessTokenAsync(string fileName);

    /// <summary>Người mở file theo access_token. Null nếu token sai/hết hạn/không đúng file.</summary>
    ReportFileEditUser? GetUser(string? accessToken, string fileName);

    /// <summary>
    /// Sau khi Collabora lưu file tạm: nếu token cho phép thì ghi đè file của phiên bản + ghi nhật ký "Chỉnh sửa file".
    /// </summary>
    Task SaveToReportVersionAsync(string? accessToken, string fileName, string tempFilePath, bool isAutosave);
}

public class WopiAccessToken
{
    public string Token { get; set; } = string.Empty;

    /// <summary>Hết hạn (ms từ epoch) — truyền cho Collabora qua access_token_ttl.</summary>
    public long ExpiresAtUnixMs { get; set; }
}
