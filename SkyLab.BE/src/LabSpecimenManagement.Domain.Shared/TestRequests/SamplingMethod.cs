namespace LabSpecimenManagement.TestRequests;

/// <summary>
/// Hình thức lấy mẫu của phiếu yêu cầu thử nghiệm.
/// Phiếu "Lấy mẫu tại nhà" mới được tạo phiếu lấy mẫu hiện trường.
/// </summary>
public enum SamplingMethod
{
    /// <summary>
    /// Nhận mẫu trực tiếp (khách mang mẫu tới)
    /// </summary>
    DirectReceipt = 0,

    /// <summary>
    /// Lấy mẫu tại nhà (nhân viên đi lấy mẫu hiện trường)
    /// </summary>
    OnSite = 1
}
