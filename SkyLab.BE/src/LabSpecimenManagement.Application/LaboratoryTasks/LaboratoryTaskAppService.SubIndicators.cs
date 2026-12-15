using System;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.TestRequests;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Xoá chỉ tiêu phụ khỏi 1 phiếu (không đụng danh mục).
/// </summary>
public partial class LaboratoryTaskAppService
{
    private IRepository<CostChangeHistory, Guid> CostChangeHistoryRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<CostChangeHistory, Guid>>();

    /// <summary>
    /// Xoá 1 chỉ tiêu phụ khỏi phiếu: xoá dòng của phiếu (TestRequestSampleIndicator) + dòng công việc
    /// (LaboratoryTaskIndicator); ảnh, ghi chú, lịch sử đi kèm bị xoá theo (cascade).
    /// Chỉ tiêu cha giữ nguyên — hết chỉ tiêu phụ thì cha thành chỉ tiêu thường.
    /// Đã Chấp nhận TN vẫn cho xoá; chặn khi đã nhập kết quả (kể cả lưu nháp) hoặc đã chuyển QLCL.
    /// </summary>
    [Authorize]
    public async Task DeleteSubIndicatorAsync(Guid indicatorId)
    {
        var taskIndicator = await _laboratoryTaskIndicatorRepository.GetAsync(indicatorId);
        var task = await _laboratoryTaskRepository.GetAsync(taskIndicator.LaboratoryTaskId);

        if (!await CanManageTaskAsync(task))
        {
            throw new ForbiddenAccessException("Bạn không có quyền xoá chỉ tiêu phụ");
        }

        var sampleIndicator = await _sampleIndicatorRepository.GetAsync(taskIndicator.TestRequestSampleIndicatorId);
        var indicator = await Snapshot.FindIncludingDeletedAsync<Indicator>(sampleIndicator.IndicatorId);
        if (indicator?.ParentIndicatorId == null)
        {
            throw new Common.Exceptions.InvalidOperationException("Chỉ được xoá chỉ tiêu phụ", "indicator");
        }

        var testRequest = await _testRequestRepository.GetAsync(task.TestRequestId);
        if (testRequest.Status == TestRequestStatus.Cancelled)
        {
            throw new Common.Exceptions.InvalidOperationException("Phiếu đã huỷ, không thể xoá chỉ tiêu phụ", "indicator");
        }

        var isSentToQuality = taskIndicator.IsSentToQuality ||
            await _qualityIndicatorRepository.AnyAsync(q => q.LaboratoryTaskIndicatorId == taskIndicator.Id);
        // BA: đã Chấp nhận TN vẫn cho xoá; đã nhập kết quả (kể cả lưu nháp) thì không
        var hasResult = !string.IsNullOrWhiteSpace(taskIndicator.Result) ||
            taskIndicator.ApprovalStatus == IndicatorApprovalStatus.Entered ||
            taskIndicator.ApprovalStatus == IndicatorApprovalStatus.Approved;
        if (hasResult || isSentToQuality)
        {
            throw new Common.Exceptions.InvalidOperationException(
                "Chỉ tiêu phụ đã nhập kết quả, không thể xoá", "indicator");
        }

        var indicatorName = sampleIndicator.IndicatorName ?? indicator.Name;
        var unitPrice = sampleIndicator.UnitPrice;
        var wasCounted = !taskIndicator.IsExcludedFromCost();

        await _laboratoryTaskIndicatorRepository.DeleteAsync(taskIndicator, autoSave: true);
        await _sampleIndicatorRepository.DeleteAsync(sampleIndicator, autoSave: true);

        // Phiếu cũ có thể còn giá trên chỉ tiêu phụ → trừ tiền tương ứng (giá mới chỉ tính theo cha nên thường = 0)
        if (unitPrice != 0 && wasCounted)
        {
            await DeductSubIndicatorCostAsync(testRequest, sampleIndicator.TestRequestSampleId, taskIndicator.Id, indicatorName, unitPrice);
        }

        await UpdateTaskStatusAsync(task);
    }

    private async Task DeductSubIndicatorCostAsync(
        TestRequest testRequest, Guid sampleId, Guid taskIndicatorId, string indicatorName, decimal unitPrice)
    {
        var sample = await _sampleRepository.FindAsync(sampleId);
        if (sample == null)
        {
            return;
        }

        sample.TotalIndicatorCost -= unitPrice;
        await _sampleRepository.UpdateAsync(sample, autoSave: true);

        // Mẫu nhiệm vụ không tính tiền; mẫu KH huỷ đã bị loại khỏi tổng tiền từ trước
        if (testRequest.SampleTypeTask || sample.IsCustomerCancelled)
        {
            return;
        }

        var oldTotalCost = testRequest.TotalCost;
        testRequest.TotalCost -= unitPrice;
        await _testRequestRepository.UpdateAsync(testRequest, autoSave: true);

        await CostChangeHistoryRepository.InsertAsync(new CostChangeHistory(
            GuidGenerator.Create(),
            testRequest.Id,
            CostChangeType.ManualAdjustment,
            oldTotalCost,
            testRequest.TotalCost,
            taskIndicatorId,
            indicatorName,
            unitPrice,
            reason: "Xoá chỉ tiêu phụ khỏi phiếu"), autoSave: true);
    }
}
