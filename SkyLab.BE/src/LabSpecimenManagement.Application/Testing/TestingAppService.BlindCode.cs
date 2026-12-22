using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Testing.BlindCodes;

namespace LabSpecimenManagement.Testing;

/// <summary>
/// Thử nghiệm mù: Thử nghiệm viên chỉ thấy mã che của Số HĐ / Mã mẫu / Mã mẫu thử và không thấy tên khách hàng.
/// Ai được thấy mã thật: xem <see cref="BlindCodeScope"/>.
/// </summary>
public partial class TestingAppService
{
    private BlindCodeScopeProvider BlindCodes => LazyServiceProvider.LazyGetRequiredService<BlindCodeScopeProvider>();

    /// <summary>
    /// Mã mẫu thử đúng như người dùng đang thấy (TNV → mã che), dùng cho thông báo lỗi khi lưu / gửi KQ mẫu thử
    /// để không lộ mã thật qua message.
    /// </summary>
    private async Task<Func<LaboratoryTaskIndicatorTrial, string>> BuildTrialDisplayCodeAsync(LaboratoryTask task, SampleTrialContext ctx)
    {
        var blindCodes = await BlindCodes.GetAsync();
        return trial => blindCodes.Trial(
            task.Id,
            task.LaboratoryId,
            ctx.SampleByTaskIndicatorId.GetValueOrDefault(trial.LaboratoryTaskIndicatorId)?.SampleCode,
            trial.TrialNo);
    }

    /// <summary>Mã mẫu thử dựng từ mã mẫu → che theo mã mẫu đã che</summary>
    private static void MaskTrialCodes(
        Dictionary<Guid, List<SampleTrialDto>> trialDtos,
        SampleTrialContext ctx,
        LaboratoryTask task,
        BlindCodeScope blindCodes)
    {
        if (blindCodes.CanSeeRealCodes(task.Id, task.LaboratoryId))
        {
            return;
        }

        foreach (var (taskIndicatorId, trials) in trialDtos)
        {
            var sampleCode = ctx.SampleByTaskIndicatorId.GetValueOrDefault(taskIndicatorId)?.SampleCode;
            foreach (var trial in trials)
            {
                trial.Code = blindCodes.Trial(task.Id, task.LaboratoryId, sampleCode, trial.TrialNo);
            }
        }
    }
}
