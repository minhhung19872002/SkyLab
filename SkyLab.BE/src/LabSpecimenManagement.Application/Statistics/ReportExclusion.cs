using System.Collections.Generic;
using LabSpecimenManagement.LaboratoryTasks;

namespace LabSpecimenManagement.Statistics;

/// <summary>
/// Quy tắc loại dữ liệu khỏi báo cáo thống kê (Thống kê + Báo cáo phòng Lab):
/// bỏ phiếu thử nghiệm đã hủy (<see cref="LabSpecimenManagement.TestRequests.TestRequestStatus.Cancelled"/>)
/// và chỉ tiêu bị hủy = KH hủy + mọi chỉ tiêu "Từ chối TN" (kể cả KH chưa xác nhận).
/// Khác <see cref="LaboratoryTaskIndicator.IsExcludedFromCost()"/> (tính tiền chỉ bỏ Từ chối TN đã được KH xác nhận).
/// </summary>
public static class ReportExclusion
{
    /// <summary>
    /// Trạng thái chỉ tiêu bị hủy. List (không dùng array) để EF Core dịch được <c>Contains</c> sang SQL.
    /// </summary>
    public static readonly List<IndicatorApprovalStatus> CancelledIndicatorStatuses = new()
    {
        IndicatorApprovalStatus.CustomerCancelled,
        IndicatorApprovalStatus.TestingRejected,
    };

    public static bool IsCancelledIndicator(IndicatorApprovalStatus approvalStatus)
    {
        return approvalStatus == IndicatorApprovalStatus.CustomerCancelled ||
               approvalStatus == IndicatorApprovalStatus.TestingRejected;
    }
}
