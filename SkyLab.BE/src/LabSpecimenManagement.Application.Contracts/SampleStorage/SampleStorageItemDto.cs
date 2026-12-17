using System;
using System.Collections.Generic;
using LabSpecimenManagement.TestRequests;

namespace LabSpecimenManagement.SampleStorage;

/// <summary>
/// DTO cho từng mẫu trong chi tiết quản lý mẫu
/// </summary>
public class SampleStorageItemDto
{
    /// <summary>
    /// Sample ID
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Mã mẫu
    /// </summary>
    public string SampleCode { get; set; } = string.Empty;

    /// <summary>
    /// Tên mẫu
    /// </summary>
    public string SampleName { get; set; } = string.Empty;

    /// <summary>
    /// Loại mẫu (từ SpecimenType master data)
    /// </summary>
    public string? SpecimenTypeName { get; set; }

    /// <summary>
    /// Ngày lưu mẫu: lần đầu mẫu vào "Lưu kho" theo Lịch sử lưu mẫu (các bước sau như Chờ hủy không làm mất);
    /// chưa từng có dòng "Lưu kho" thì lấy TestRequest.SampleSentDate (dữ liệu cũ)
    /// </summary>
    public DateTime? StorageDate { get; set; }

    /// <summary>
    /// Lượng mẫu
    /// </summary>
    public string? SampleQuantity { get; set; }

    /// <summary>
    /// Tình trạng mẫu (từ StatusText)
    /// </summary>
    public string? StatusText { get; set; }

    /// <summary>
    /// Đã hủy mẫu
    /// </summary>
    public bool IsCancelled { get; set; }

    /// <summary>
    /// Ngày hủy
    /// </summary>
    public DateTime? CancelledDate { get; set; }

    /// <summary>
    /// Cần hủy mẫu (được set bởi cronjob khi HĐ hoàn thành + 5 ngày)
    /// </summary>
    public bool NeedDisposal { get; set; }

    /// <summary>
    /// Ngày được đánh dấu cần hủy
    /// </summary>
    public DateTime? NeedDisposalDate { get; set; }

    /// <summary>
    /// Đang lưu kho: dòng Lịch sử lưu mẫu mới nhất có trạng thái "Lưu kho"
    /// </summary>
    public bool IsStored { get; set; }

    /// <summary>
    /// Vị trí hiện tại (vị trí của dòng Lịch sử lưu mẫu mới nhất)
    /// </summary>
    public string? CurrentLocation { get; set; }

    /// <summary>
    /// Trạng thái mẫu theo dòng Lịch sử lưu mẫu mới nhất (null = chưa có lịch sử)
    /// </summary>
    public SpecimenStatus? HistoryStatus { get; set; }

    /// <summary>
    /// Lịch sử lưu mẫu, mới nhất trước
    /// </summary>
    public List<SampleStorageHistoryItemDto> Histories { get; set; } = new();
}
