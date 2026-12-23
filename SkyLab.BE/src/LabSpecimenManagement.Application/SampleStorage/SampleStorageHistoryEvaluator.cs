using System;
using System.Collections.Generic;
using System.Linq;
using LabSpecimenManagement.TestRequests;

namespace LabSpecimenManagement.SampleStorage;

/// <summary>
/// Tình trạng 1 mẫu suy ra từ Lịch sử lưu mẫu (bug #62).
/// </summary>
/// <param name="HasHistory">Mẫu đã có ít nhất 1 dòng lịch sử</param>
/// <param name="HistoryStatus">Trạng thái của dòng mới nhất (null = chưa có lịch sử)</param>
/// <param name="CurrentLocation">Vị trí của dòng mới nhất</param>
/// <param name="FirstStorageDate">Lần đầu mẫu vào "Lưu kho" (null = chưa từng lưu kho)</param>
public sealed record SampleHistoryState(
    bool HasHistory,
    SpecimenStatus? HistoryStatus,
    string? CurrentLocation,
    DateTime? FirstStorageDate)
{
    public static readonly SampleHistoryState Empty = new(false, null, null, null);

    public bool IsStored => HistoryStatus == SpecimenStatus.Storage;
}

/// <summary>
/// Hàm thuần: tính Quản lý mẫu từ Lịch sử lưu mẫu khi đọc, không ghi ngược dữ liệu
/// (sửa/xóa dòng lịch sử thì Quản lý mẫu tự đúng theo).
/// <list type="bullet">
/// <item>Trạng thái = theo dòng lịch sử mới nhất.</item>
/// <item>Ngày lưu = lần đầu vào "Lưu kho": mẫu đã vào kho ngày đó, các bước sau (Chờ hủy, Trả khách…)
/// không làm mất ngày lưu (bug #62 reopen 17/12).</item>
/// </list>
/// </summary>
public static class SampleStorageHistoryEvaluator
{
    /// <summary>Thời gian thực hiện; dòng không nhập thời gian thì lấy lúc tạo dòng.</summary>
    public static DateTime EffectiveTime(SpecimenHistory history) => history.Timestamp ?? history.CreationTime;

    /// <summary>
    /// Mới nhất trước. Cùng thời gian thực hiện thì dòng tạo sau đứng trước, rồi tới Id để thứ tự luôn cố định.
    /// </summary>
    public static List<SpecimenHistory> OrderNewestFirst(IEnumerable<SpecimenHistory> histories) =>
        histories
            .OrderByDescending(EffectiveTime)
            .ThenByDescending(h => h.CreationTime)
            .ThenByDescending(h => h.Id)
            .ToList();

    /// <param name="newestFirst">Lịch sử của 1 mẫu, đã sắp bằng <see cref="OrderNewestFirst"/></param>
    public static SampleHistoryState Evaluate(IReadOnlyList<SpecimenHistory> newestFirst)
    {
        if (newestFirst.Count == 0)
        {
            return SampleHistoryState.Empty;
        }

        var latest = newestFirst[0];
        var firstStorageDate = newestFirst
            .Where(h => h.Status == SpecimenStatus.Storage)
            .Select(h => (DateTime?)EffectiveTime(h))
            .Min();

        return new SampleHistoryState(true, latest.Status, latest.Location, firstStorageDate);
    }

    /// <summary>
    /// Ngày lưu của 1 mẫu: lần đầu vào "Lưu kho" theo lịch sử; chưa từng lưu kho thì giữ ngày gửi mẫu cũ
    /// (phiếu migrate / nút Gửi mẫu cũ).
    /// </summary>
    public static DateTime? SampleStorageDate(SampleHistoryState state, DateTime? sampleSentDate) =>
        state.FirstStorageDate ?? sampleSentDate;

    /// <summary>
    /// Thứ tự tiến trình của mẫu. HĐ nhiều mẫu hiện trạng thái của mẫu đi chậm nhất
    /// (vd 1 mẫu Chờ hủy + 1 mẫu Lưu kho → HĐ "Lưu kho"; mọi mẫu Chờ hủy → HĐ "Chờ hủy").
    /// </summary>
    private static int ProgressRank(SpecimenStatus status) => status switch
    {
        SpecimenStatus.Received => 0,
        SpecimenStatus.Testing => 1,
        SpecimenStatus.Storage => 2,
        SpecimenStatus.Disposal => 3,
        _ => 4 // Destroyed, ReturnedToCustomer: đã rời kho
    };

    private static SampleStorageStatus ToRequestStatus(SpecimenStatus status) => status switch
    {
        SpecimenStatus.Testing => SampleStorageStatus.Testing,
        SpecimenStatus.Storage => SampleStorageStatus.Storage,
        SpecimenStatus.Disposal => SampleStorageStatus.AwaitingDisposal,
        SpecimenStatus.Destroyed => SampleStorageStatus.Disposed,
        SpecimenStatus.ReturnedToCustomer => SampleStorageStatus.ReturnedToCustomer,
        _ => SampleStorageStatus.Received
    };

    /// <summary>
    /// Trạng thái Quản lý mẫu của HĐ:
    /// <list type="number">
    /// <item>Hủy hết mẫu (Xác nhận hủy mẫu) → Đã hủy.</item>
    /// <item>Lấy trạng thái lịch sử mới nhất của từng mẫu chưa hủy (chưa có lịch sử = Đã nhận),
    /// HĐ theo mẫu đi chậm nhất.</item>
    /// <item>Nếu mẫu chậm nhất chưa tới bước hủy/trả (Đã nhận / Đang TN / Lưu kho) mà HĐ đã tới hạn hủy
    /// (cờ NeedDisposal của cronjob, hoặc hoàn thành quá hạn) → Cần hủy mẫu.</item>
    /// </list>
    /// </summary>
    public static SampleStorageStatus ResolveRequestStatus(
        IReadOnlyCollection<(bool IsCancelled, bool NeedDisposal, SpecimenStatus? HistoryStatus)> samples,
        bool completedOverdue)
    {
        // Giữ hành vi cũ: HĐ không có mẫu nào cũng rơi vào nhánh này (All trên tập rỗng = true)
        if (samples.All(s => s.IsCancelled))
        {
            return SampleStorageStatus.Disposed;
        }

        var active = samples.Where(s => !s.IsCancelled).ToList();
        var slowest = active
            .Select(s => s.HistoryStatus ?? SpecimenStatus.Received)
            .OrderBy(ProgressRank)
            .ThenBy(s => (int)s)
            .First();

        var dueForDisposal = completedOverdue || active.Any(s => s.NeedDisposal);
        if (dueForDisposal && ProgressRank(slowest) < ProgressRank(SpecimenStatus.Disposal))
        {
            return SampleStorageStatus.PendingDisposal;
        }

        return ToRequestStatus(slowest);
    }

    /// <summary>
    /// Ngày lưu kho của HĐ = sớm nhất trong các mẫu chưa hủy; HĐ đã hủy hết mẫu thì xét mọi mẫu.
    /// </summary>
    public static DateTime? RequestStorageDate(IReadOnlyCollection<(bool IsCancelled, DateTime? StorageDate)> samples)
    {
        var considered = samples.Any(s => !s.IsCancelled)
            ? samples.Where(s => !s.IsCancelled)
            : samples;
        return considered.Where(s => s.StorageDate.HasValue).Select(s => s.StorageDate).Min();
    }

    /// <summary>Số HĐ hiển thị ở Quản lý mẫu / thông báo: chưa có số HĐ (null hoặc rỗng) thì dùng số phiếu yêu cầu.</summary>
    public static string DisplayContractNumber(string? contractNumber, string requestNumber) =>
        string.IsNullOrWhiteSpace(contractNumber) ? requestNumber : contractNumber;

    /// <summary>Phiếu không nhập Thời gian lưu mẫu: tới hạn hủy sau khi hoàn thành bấy nhiêu ngày.</summary>
    public const int DaysAfterCompletionForDisposal = 5;

    private static bool HasStorageDays(int? storageDays) => storageDays is > 0;

    /// <summary>
    /// Phiếu không nhập Thời gian lưu mẫu: tới hạn hủy khi đã hoàn thành đủ <see cref="DaysAfterCompletionForDisposal"/> ngày
    /// (áp cho mọi mẫu chưa hủy). Phiếu có Thời gian lưu mẫu thì xét theo hạn lưu của từng mẫu (<see cref="IsStorageExpired"/>).
    /// </summary>
    public static bool IsCompletedOverdue(TestRequestStatus status, DateTime? completedDate, int? storageDays, DateTime now) =>
        !HasStorageDays(storageDays)
        && status == TestRequestStatus.Completed
        && completedDate.HasValue
        && completedDate.Value.AddDays(DaysAfterCompletionForDisposal) <= now;

    /// <summary>
    /// Hạn lưu kho của 1 mẫu (bug #18) = lần đầu vào "Lưu kho" + Thời gian lưu mẫu (ngày) của phiếu.
    /// null khi phiếu không nhập thời gian lưu, hoặc mẫu không còn nằm trong kho (chưa lưu / đã chờ hủy, hủy, trả khách, lấy ra thử nghiệm).
    /// </summary>
    public static DateTime? StorageExpiryDate(SampleHistoryState state, int? storageDays) =>
        HasStorageDays(storageDays) && state.IsStored && state.FirstStorageDate.HasValue
            ? state.FirstStorageDate.Value.AddDays(storageDays!.Value)
            : null;

    /// <summary>Mẫu đang lưu kho đã quá hạn lưu → cần hủy.</summary>
    public static bool IsStorageExpired(SampleHistoryState state, int? storageDays, DateTime now) =>
        StorageExpiryDate(state, storageDays) is { } expiry && expiry <= now;

    /// <summary>Mẫu tới hạn hủy: quá hạn lưu kho, hoặc phiếu (không nhập thời gian lưu) đã hoàn thành quá hạn.</summary>
    public static bool IsSampleDueForDisposal(SampleHistoryState state, int? storageDays, bool completedOverdue, DateTime now) =>
        completedOverdue || IsStorageExpired(state, storageDays, now);

    /// <summary>
    /// Mẫu còn chờ người dùng xử lý hủy: chưa tới bước Chờ hủy / Đã hủy / Trả khách (chưa có lịch sử = Đã nhận).
    /// </summary>
    public static bool IsAwaitingDisposalAction(SampleHistoryState state) =>
        ProgressRank(state.HistoryStatus ?? SpecimenStatus.Received) < ProgressRank(SpecimenStatus.Disposal);

    /// <summary>
    /// Trạng thái cho phép "Xác nhận hủy mẫu" / "Hủy tất cả mẫu" trên popup.
    /// </summary>
    public static bool AllowsDisposalConfirmation(SampleStorageStatus status) =>
        status == SampleStorageStatus.PendingDisposal || status == SampleStorageStatus.AwaitingDisposal;
}
