using System;
using System.Collections.Generic;
using LabSpecimenManagement.TestRequests;
using Shouldly;
using Xunit;

namespace LabSpecimenManagement.SampleStorage;

/// <summary>
/// Bug #62: Quản lý mẫu tính trạng thái / vị trí / ngày lưu từ Lịch sử lưu mẫu
/// (kể cả lần reopen 17/12: thêm "Chuẩn bị hủy mẫu" không được làm mất ngày lưu kho).
/// </summary>
public class SampleStorageHistoryEvaluator_Tests
{
    private static readonly Guid SampleId = Guid.NewGuid();
    private static readonly DateTime D1 = new(2026, 12, 16, 9, 0, 0);
    private static readonly DateTime D2 = new(2026, 12, 17, 10, 0, 0);
    private static readonly DateTime D3 = new(2026, 12, 18, 11, 0, 0);
    private static readonly DateTime SentDate = new(2026, 12, 10, 8, 0, 0);

    private static SpecimenHistory History(SpecimenStatus status, string location, DateTime? timestamp, DateTime? createdAt = null)
    {
        var history = new SpecimenHistory(Guid.NewGuid(), SampleId, "Hành động", location, status) { Timestamp = timestamp };
        typeof(SpecimenHistory).GetProperty(nameof(SpecimenHistory.CreationTime))!
            .SetValue(history, createdAt ?? timestamp ?? D1);
        return history;
    }

    private static SampleHistoryState Evaluate(params SpecimenHistory[] histories) =>
        SampleStorageHistoryEvaluator.Evaluate(SampleStorageHistoryEvaluator.OrderNewestFirst(histories));

    private static SampleStorageStatus Resolve(bool completedOverdue, params (bool IsCancelled, bool NeedDisposal, SpecimenStatus? HistoryStatus)[] samples) =>
        SampleStorageHistoryEvaluator.ResolveRequestStatus(samples, completedOverdue);

    [Fact]
    public void Reopen_Case_Storage_Then_Prepare_Disposal_Keeps_Storage_Date()
    {
        var state = Evaluate(
            History(SpecimenStatus.Storage, "TEST_Tủ lưu mẫu RT", D1),
            History(SpecimenStatus.Disposal, "TEST_Tủ lưu mẫu RT", D2));

        state.HistoryStatus.ShouldBe(SpecimenStatus.Disposal);
        state.CurrentLocation.ShouldBe("TEST_Tủ lưu mẫu RT");
        state.IsStored.ShouldBeFalse();
        SampleStorageHistoryEvaluator.SampleStorageDate(state, SentDate).ShouldBe(D1);

        Resolve(false, (false, false, state.HistoryStatus)).ShouldBe(SampleStorageStatus.AwaitingDisposal);
        // Cronjob đã đánh dấu cần hủy cũng không kéo lùi trạng thái "Chờ hủy"
        Resolve(true, (false, true, state.HistoryStatus)).ShouldBe(SampleStorageStatus.AwaitingDisposal);
    }

    [Fact]
    public void No_History_Falls_Back_To_Sent_Date_And_Received()
    {
        var state = Evaluate();

        state.ShouldBe(SampleHistoryState.Empty);
        SampleStorageHistoryEvaluator.SampleStorageDate(state, SentDate).ShouldBe(SentDate);
        Resolve(false, (false, false, state.HistoryStatus)).ShouldBe(SampleStorageStatus.Received);
    }

    [Fact]
    public void History_Without_Storage_Row_Keeps_Sent_Date()
    {
        var state = Evaluate(History(SpecimenStatus.Testing, "Phòng Hóa", D1));

        state.HistoryStatus.ShouldBe(SpecimenStatus.Testing);
        SampleStorageHistoryEvaluator.SampleStorageDate(state, SentDate).ShouldBe(SentDate);
        Resolve(false, (false, false, state.HistoryStatus)).ShouldBe(SampleStorageStatus.Testing);
    }

    [Fact]
    public void Moving_Between_Storage_Locations_Updates_Location_But_Keeps_First_Date()
    {
        var state = Evaluate(
            History(SpecimenStatus.Storage, "Tủ A", D1),
            History(SpecimenStatus.Storage, "Tủ B", D2));

        state.IsStored.ShouldBeTrue();
        state.CurrentLocation.ShouldBe("Tủ B");
        state.FirstStorageDate.ShouldBe(D1);
        Resolve(false, (false, false, state.HistoryStatus)).ShouldBe(SampleStorageStatus.Storage);
    }

    [Fact]
    public void Taken_Out_For_Testing_Then_Stored_Again_Keeps_First_Date()
    {
        var state = Evaluate(
            History(SpecimenStatus.Storage, "Tủ A", D1),
            History(SpecimenStatus.Testing, "Phòng Hóa", D2),
            History(SpecimenStatus.Storage, "Tủ A", D3));

        state.IsStored.ShouldBeTrue();
        state.FirstStorageDate.ShouldBe(D1);
    }

    [Fact]
    public void Row_Without_Timestamp_Uses_Creation_Time()
    {
        var state = Evaluate(
            History(SpecimenStatus.Storage, "Tủ A", D1),
            History(SpecimenStatus.Disposal, "Tủ A", timestamp: null, createdAt: D2));

        state.HistoryStatus.ShouldBe(SpecimenStatus.Disposal);
        state.FirstStorageDate.ShouldBe(D1);
    }

    [Fact]
    public void Same_Time_Latest_Created_Row_Wins()
    {
        var state = Evaluate(
            History(SpecimenStatus.Storage, "Tủ A", D1, createdAt: D1),
            History(SpecimenStatus.Disposal, "Tủ A", D1, createdAt: D2));

        state.HistoryStatus.ShouldBe(SpecimenStatus.Disposal);
    }

    [Fact]
    public void Request_Status_Follows_Slowest_Active_Sample()
    {
        Resolve(false,
                (false, false, SpecimenStatus.Disposal),
                (false, false, SpecimenStatus.Storage))
            .ShouldBe(SampleStorageStatus.Storage);

        Resolve(false,
                (false, false, SpecimenStatus.Disposal),
                (false, false, SpecimenStatus.Disposal))
            .ShouldBe(SampleStorageStatus.AwaitingDisposal);

        // Mẫu đã hủy (Xác nhận hủy mẫu) không kéo trạng thái HĐ
        Resolve(false,
                (false, false, SpecimenStatus.Disposal),
                (true, false, SpecimenStatus.Received))
            .ShouldBe(SampleStorageStatus.AwaitingDisposal);
    }

    [Fact]
    public void Due_For_Disposal_Overrides_Only_Before_Disposal_Step()
    {
        Resolve(true, (false, false, SpecimenStatus.Storage)).ShouldBe(SampleStorageStatus.PendingDisposal);
        Resolve(false, (false, true, null)).ShouldBe(SampleStorageStatus.PendingDisposal);
        Resolve(true, (false, false, SpecimenStatus.ReturnedToCustomer)).ShouldBe(SampleStorageStatus.ReturnedToCustomer);
        Resolve(true, (false, false, SpecimenStatus.Destroyed)).ShouldBe(SampleStorageStatus.Disposed);
    }

    [Fact]
    public void All_Cancelled_Or_No_Samples_Is_Disposed()
    {
        Resolve(false, (true, false, SpecimenStatus.Storage), (true, false, null)).ShouldBe(SampleStorageStatus.Disposed);
        Resolve(false).ShouldBe(SampleStorageStatus.Disposed);
    }

    [Fact]
    public void Request_Storage_Date_Is_Earliest_Active_Sample()
    {
        SampleStorageHistoryEvaluator.RequestStorageDate(new List<(bool, DateTime?)>
        {
            (true, D1),
            (false, D3),
            (false, D2),
            (false, null)
        }).ShouldBe(D2);

        // HĐ đã hủy hết mẫu vẫn giữ ngày lưu kho
        SampleStorageHistoryEvaluator.RequestStorageDate(new List<(bool, DateTime?)>
        {
            (true, D2),
            (true, D1)
        }).ShouldBe(D1);
    }

    /// <summary>
    /// Bug #18: lưu kho 20/12 15:00, Thời gian lưu mẫu = 1 ngày → hết hạn 21/12 15:00, ngày 22/12 phải "Cần hủy mẫu".
    /// </summary>
    [Fact]
    public void Bug18_Stored_Sample_Expires_After_Storage_Days()
    {
        var storedAt = new DateTime(2026, 12, 20, 15, 0, 0);
        var state = Evaluate(History(SpecimenStatus.Storage, "TEST_Kho lưu mẫu 1", storedAt));

        SampleStorageHistoryEvaluator.StorageExpiryDate(state, 1).ShouldBe(new DateTime(2026, 12, 21, 15, 0, 0));
        SampleStorageHistoryEvaluator.IsStorageExpired(state, 1, new DateTime(2026, 12, 21, 14, 59, 0)).ShouldBeFalse();
        SampleStorageHistoryEvaluator.IsStorageExpired(state, 1, new DateTime(2026, 12, 21, 15, 0, 0)).ShouldBeTrue();

        var now = new DateTime(2026, 12, 22, 8, 0, 0);
        var due = SampleStorageHistoryEvaluator.IsSampleDueForDisposal(state, 1, completedOverdue: false, now);
        due.ShouldBeTrue();
        SampleStorageHistoryEvaluator.IsAwaitingDisposalAction(state).ShouldBeTrue();
        Resolve(false, (false, due, state.HistoryStatus)).ShouldBe(SampleStorageStatus.PendingDisposal);
    }

    [Fact]
    public void Storage_Expiry_Only_For_Samples_Still_In_Storage()
    {
        var now = new DateTime(2027, 1, 30);

        // Không nhập thời gian lưu → không có hạn lưu
        SampleStorageHistoryEvaluator.StorageExpiryDate(Evaluate(History(SpecimenStatus.Storage, "Kho", D1)), null).ShouldBeNull();
        SampleStorageHistoryEvaluator.StorageExpiryDate(Evaluate(History(SpecimenStatus.Storage, "Kho", D1)), 0).ShouldBeNull();

        // Chưa vào kho / đã chuẩn bị hủy / đã trả khách → không báo quá hạn lưu
        SampleStorageHistoryEvaluator.IsStorageExpired(Evaluate(), 1, now).ShouldBeFalse();
        SampleStorageHistoryEvaluator.IsStorageExpired(Evaluate(History(SpecimenStatus.Testing, "Lab", D1)), 1, now).ShouldBeFalse();
        var preparing = Evaluate(History(SpecimenStatus.Storage, "Kho", D1), History(SpecimenStatus.Disposal, "Kho", D2));
        SampleStorageHistoryEvaluator.IsStorageExpired(preparing, 1, now).ShouldBeFalse();
        SampleStorageHistoryEvaluator.IsAwaitingDisposalAction(preparing).ShouldBeFalse();
        var returned = Evaluate(History(SpecimenStatus.Storage, "Kho", D1), History(SpecimenStatus.ReturnedToCustomer, "KH", D2));
        SampleStorageHistoryEvaluator.IsAwaitingDisposalAction(returned).ShouldBeFalse();

        // Hạn lưu tính từ lần đầu vào kho, chuyển vị trí kho sau đó không làm dời hạn
        var moved = Evaluate(History(SpecimenStatus.Storage, "Kho 1", D1), History(SpecimenStatus.Storage, "Kho 2", D3));
        SampleStorageHistoryEvaluator.StorageExpiryDate(moved, 3).ShouldBe(D1.AddDays(3));
    }

    [Fact]
    public void Completed_Overdue_Only_When_No_Storage_Days()
    {
        var completed = new DateTime(2026, 12, 10, 9, 0, 0);
        var now = completed.AddDays(SampleStorageHistoryEvaluator.DaysAfterCompletionForDisposal);

        SampleStorageHistoryEvaluator.IsCompletedOverdue(TestRequestStatus.Completed, completed, null, now).ShouldBeTrue();
        SampleStorageHistoryEvaluator.IsCompletedOverdue(TestRequestStatus.Completed, completed, null, now.AddMinutes(-1)).ShouldBeFalse();
        SampleStorageHistoryEvaluator.IsCompletedOverdue(TestRequestStatus.ReportPublished, completed, null, now).ShouldBeFalse();
        // KH yêu cầu lưu N ngày → không hủy sớm theo "hoàn thành + 5 ngày"
        SampleStorageHistoryEvaluator.IsCompletedOverdue(TestRequestStatus.Completed, completed, 30, now).ShouldBeFalse();
    }

    [Theory]
    [InlineData(SampleStorageStatus.PendingDisposal, true)]
    [InlineData(SampleStorageStatus.AwaitingDisposal, true)]
    [InlineData(SampleStorageStatus.Storage, false)]
    [InlineData(SampleStorageStatus.Disposed, false)]
    [InlineData(SampleStorageStatus.ReturnedToCustomer, false)]
    public void Disposal_Confirmation_Allowed(SampleStorageStatus status, bool expected)
    {
        SampleStorageHistoryEvaluator.AllowsDisposalConfirmation(status).ShouldBe(expected);
    }
}
