using System;
using LabSpecimenManagement.TestRequests;

namespace LabSpecimenManagement.SampleStorage;

/// <summary>
/// Một dòng Lịch sử lưu mẫu hiển thị trong popup chi tiết Quản lý mẫu (bug #62)
/// </summary>
public class SampleStorageHistoryItemDto
{
    public Guid Id { get; set; }

    /// <summary>
    /// Thời gian thực hiện (Timestamp, không có thì lấy thời điểm tạo dòng)
    /// </summary>
    public DateTime Time { get; set; }

    public string Action { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public SpecimenStatus Status { get; set; }

    public decimal? Temperature { get; set; }

    public decimal? Humidity { get; set; }

    public string? Notes { get; set; }

    public string? PerformedByName { get; set; }
}
