using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Permissions;
using LabSpecimenManagement.TestRequests;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.Testing;

/// <summary>
/// Thử nghiệm viên nhập / gửi KQ theo mẫu thử. Các API cũ theo chỉ tiêu (lưu KQ, gửi KQ, thực hiện)
/// cũng ghi qua mẫu thử để KQ / trạng thái chỉ tiêu luôn được tính lại từ mẫu thử.
/// </summary>
public partial class TestingAppService
{
    private SampleTrialManager TrialManager => LazyServiceProvider.LazyGetRequiredService<SampleTrialManager>();

    private SampleTrialAssigneeLookup TrialAssigneeLookup => LazyServiceProvider.LazyGetRequiredService<SampleTrialAssigneeLookup>();
    private IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> TrialAssigneeRepository =>
        LazyServiceProvider.LazyGetRequiredService<IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid>>();

    #region API theo mẫu thử

    /// <summary>
    /// Lưu KQ / ngày TN / ghi chú của mẫu thử (ghi đè đủ 3 giá trị của từng dòng).
    /// Sửa KQ / ngày TN của mẫu thử đã gửi (chưa duyệt) → mẫu thử quay về chưa gửi, phải gửi lại.
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public async Task<List<TestingIndicatorDto>> SaveTrialResultsAsync(Guid laboratoryTaskId, SaveSampleTrialResultsDto input)
    {
        if (input.Items == null || input.Items.Count == 0)
        {
            throw new ValidationException("items", "Vui lòng chọn mẫu thử cần lưu");
        }

        var task = await _laboratoryTaskRepository.GetAsync(laboratoryTaskId);
        var ctx = await TrialManager.LoadAsync(task.Id);
        var canManage = await IsTrialManagerAsync(task);
        var competencyGate = await BuildCompetencyGateAsync(ctx, canManage);
        var trialById = ctx.Trials.ToDictionary(t => t.Id);
        var codeOf = await BuildTrialDisplayCodeAsync(task, ctx);

        var changed = new List<LaboratoryTaskIndicatorTrial>();
        foreach (var item in input.Items)
        {
            if (!trialById.TryGetValue(item.TrialId, out var trial))
            {
                throw new ValidationException("items", "Không tìm thấy mẫu thử, vui lòng tải lại trang");
            }

            EnsureCanEditTrial(ctx, trial, canManage, competencyGate, codeOf);
            ApplyTrialValues(trial, item.Result, item.TestDate, item.Note, keepNullDateAndNote: false);
            changed.Add(trial);
        }

        await SaveTrialChangesAsync(task, ctx, changed);
        return await MapTrialIndicatorsAsync(task, ctx, changed.Select(t => t.LaboratoryTaskIndicatorId), canManage);
    }

    /// <summary>
    /// Gửi KQ (hoặc gửi lại KQ) các mẫu thử cho QLKT duyệt. Mẫu thử phải có KQ và ngày TN.
    /// </summary>
    [Authorize(LabSpecimenManagementPermissions.LaboratoryTasks.Edit)]
    public async Task<List<TestingIndicatorDto>> SubmitTrialResultsAsync(Guid laboratoryTaskId, SubmitSampleTrialsDto input)
    {
        if (input.TrialIds == null || input.TrialIds.Count == 0)
        {
            throw new ValidationException("trialIds", "Vui lòng chọn mẫu thử cần gửi KQ");
        }

        var task = await _laboratoryTaskRepository.GetAsync(laboratoryTaskId);
        var ctx = await TrialManager.LoadAsync(task.Id);
        var canManage = await IsTrialManagerAsync(task);
        var competencyGate = await BuildCompetencyGateAsync(ctx, canManage);
        var selectedIds = input.TrialIds.ToHashSet();
        var selected = ctx.Trials
            .Where(t => selectedIds.Contains(t.Id))
            .OrderBy(t => ctx.BuildCode(t))
            .ToList();
        if (selected.Count == 0)
        {
            throw new ValidationException("trialIds", "Không tìm thấy mẫu thử, vui lòng tải lại trang");
        }

        var codeOf = await BuildTrialDisplayCodeAsync(task, ctx);
        var errors = new List<string>();
        foreach (var trial in selected)
        {
            EnsureCanEditTrial(ctx, trial, canManage, competencyGate, codeOf);
            errors.AddRange(GetSubmitErrors(trial, codeOf));
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("trialIds", string.Join("; ", errors));
        }

        await SubmitTrialsCoreAsync(task, ctx, selected);
        return await MapTrialIndicatorsAsync(task, ctx, selected.Select(t => t.LaboratoryTaskIndicatorId), canManage);
    }

    #endregion

    #region Luồng cũ theo chỉ tiêu → mẫu thử

    /// <summary>
    /// Mẫu thử của chỉ tiêu mà người dùng hiện tại được nhập (được giao + có ủy quyền năng lực / QLKT / hỗ trợ) và còn sửa được.
    /// </summary>
    private List<LaboratoryTaskIndicatorTrial> GetEditableTrialsOf(
        SampleTrialContext ctx, Guid indicatorId, bool canManage, Func<Guid, bool>? competencyGate)
    {
        if (!ctx.IndicatorById.TryGetValue(indicatorId, out var indicator))
        {
            return new List<LaboratoryTaskIndicatorTrial>();
        }

        return ctx.TrialsOf(indicatorId)
            .Where(t => (canManage || IsTrialAssignee(ctx, t)) &&
                        (competencyGate == null || competencyGate(indicatorId)) &&
                        SampleTrialManager.IsEditable(indicator, t))
            .ToList();
    }

    /// <summary>
    /// Lưu KQ theo chỉ tiêu (API cũ): chỉ áp được khi người dùng chỉ còn đúng 1 mẫu thử sửa được của chỉ tiêu,
    /// nhiều mẫu thử thì phải nhập theo từng mẫu thử. Ngày TN / ghi chú null = giữ nguyên (như cũ).
    /// </summary>
    private async Task SaveLegacyResultsViaTrialsAsync(LaboratoryTask task, SaveResultsInput input)
    {
        var ctx = await TrialManager.LoadAsync(task.Id);
        var canManage = await IsTrialManagerAsync(task);
        var competencyGate = await BuildCompetencyGateAsync(ctx, canManage);
        var currentUserId = CurrentUser.Id;

        var changedTrials = new List<LaboratoryTaskIndicatorTrial>();
        var noteOnlyIndicators = new List<LaboratoryTaskIndicator>();
        foreach (var result in input.Results)
        {
            if (!ctx.IndicatorById.TryGetValue(result.IndicatorId, out var indicator))
            {
                throw new ValidationException("results", "Không tìm thấy chỉ tiêu, vui lòng tải lại trang");
            }

            await EnsureCanEditIndicatorAsync(indicator, task);

            if (indicator.ApprovalStatus == IndicatorApprovalStatus.Approved)
            {
                throw new Common.Exceptions.InvalidOperationException("Không thể chỉnh sửa chỉ tiêu đã được phê duyệt", "indicator");
            }

            if (indicator.ApprovalStatus == IndicatorApprovalStatus.CustomerCancelled)
            {
                throw new Common.Exceptions.InvalidOperationException("Không thể chỉnh sửa chỉ tiêu đã bị hủy", "indicator");
            }

            if (result.Note != null)
            {
                indicator.FreeTextNote = result.Note;
            }

            if (ctx.TrialsOf(indicator.Id).Count == 0)
            {
                // Dòng cha combo (không có mẫu thử): chỉ ghi chú, KQ đi theo chỉ tiêu phụ
                noteOnlyIndicators.Add(indicator);
                continue;
            }

            var targets = GetEditableTrialsOf(ctx, indicator.Id, canManage, competencyGate);
            if (targets.Count == 0)
            {
                throw new Common.Exceptions.InvalidOperationException(
                    "Kết quả của chỉ tiêu đã được duyệt hoặc đang chờ QLKT xử lý, không thể chỉnh sửa", "indicator");
            }

            if (targets.Count > 1)
            {
                throw new ValidationException("results", "Chỉ tiêu có nhiều mẫu thử, vui lòng nhập kết quả theo từng mẫu thử");
            }

            ApplyTrialValues(targets[0], result.Result, result.TestDate, null, keepNullDateAndNote: true);
            changedTrials.Add(targets[0]);
        }

        if (noteOnlyIndicators.Count > 0)
        {
            await _laboratoryTaskIndicatorRepository.UpdateManyAsync(noteOnlyIndicators.Distinct(), autoSave: true);
        }

        await SaveTrialChangesAsync(task, ctx, changedTrials);
    }

    /// <summary>"Thực hiện" theo chỉ tiêu (API cũ): đặt ngày TN = hôm nay cho mẫu thử của người dùng chưa có ngày TN</summary>
    private async Task CheckInLegacyViaTrialsAsync(LaboratoryTask task, CheckInIndicatorsInput input)
    {
        var ctx = await TrialManager.LoadAsync(task.Id);
        var canManage = await IsTrialManagerAsync(task);
        var competencyGate = await BuildCompetencyGateAsync(ctx, canManage);
        var now = Clock.Now;

        var changedTrials = new List<LaboratoryTaskIndicatorTrial>();
        foreach (var indicatorId in input.IndicatorIds.Distinct())
        {
            if (!ctx.IndicatorById.TryGetValue(indicatorId, out var indicator)) continue;
            if (!await CanEditIndicatorAsync(indicator, task, CurrentUser.Id)) continue;

            var targets = GetEditableTrialsOf(ctx, indicatorId, canManage, competencyGate).Where(t => !t.TestDate.HasValue).ToList();
            if (targets.Count == 0) continue;

            foreach (var trial in targets)
            {
                trial.TestDate = now;
            }

            // KH đã đồng ý đổi PP / QLKT đã chấp nhận TN → bắt đầu thử nghiệm (như cũ)
            if (indicator.ApprovalStatus is IndicatorApprovalStatus.MethodChanged or IndicatorApprovalStatus.AcceptedForTesting)
            {
                indicator.ApprovalStatus = IndicatorApprovalStatus.Pending;
            }

            changedTrials.AddRange(targets);
        }

        await SaveTrialChangesAsync(task, ctx, changedTrials);
    }

    /// <summary>
    /// Gửi KQ theo chỉ tiêu (API cũ): gửi mọi mẫu thử của người dùng còn sửa được.
    /// testDateByIndicator: ngày TN gửi kèm (null = giữ ngày đã nhập, chưa có thì lấy hôm nay).
    /// </summary>
    private async Task SubmitLegacyViaTrialsAsync(
        LaboratoryTask task,
        IEnumerable<Guid> indicatorIds,
        Func<Guid, DateTime?> testDateOf,
        bool requireTestDate)
    {
        var ctx = await TrialManager.LoadAsync(task.Id);
        var canManage = await IsTrialManagerAsync(task);
        var competencyGate = await BuildCompetencyGateAsync(ctx, canManage);
        var codeOf = await BuildTrialDisplayCodeAsync(task, ctx);

        var toSubmit = new List<LaboratoryTaskIndicatorTrial>();
        var errors = new List<string>();
        foreach (var indicatorId in indicatorIds.Distinct())
        {
            if (!ctx.IndicatorById.TryGetValue(indicatorId, out var indicator)) continue;
            if (!await CanEditIndicatorAsync(indicator, task, CurrentUser.Id)) continue;

            foreach (var trial in GetEditableTrialsOf(ctx, indicatorId, canManage, competencyGate))
            {
                var testDate = testDateOf(indicatorId);
                if (testDate.HasValue && testDate.Value != default)
                {
                    trial.TestDate = testDate.Value;
                }
                else if (!requireTestDate && !trial.TestDate.HasValue)
                {
                    trial.TestDate = Clock.Now;
                }

                var trialErrors = GetSubmitErrors(trial, codeOf);
                if (trialErrors.Count > 0)
                {
                    errors.AddRange(trialErrors);
                    continue;
                }

                toSubmit.Add(trial);
            }
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("indicators", string.Join("; ", errors.Distinct()));
        }

        if (toSubmit.Count == 0)
        {
            throw new ValidationException("indicators", "Không có chỉ tiêu nào được gửi duyệt");
        }

        await SubmitTrialsCoreAsync(task, ctx, toSubmit);
    }

    #endregion

    #region Lõi xử lý

    /// <summary>QLKT của task / người hỗ trợ: được nhập / gửi mọi mẫu thử (như CanEditIndicatorAsync)</summary>
    private async Task<bool> IsTrialManagerAsync(LaboratoryTask task)
    {
        var userId = CurrentUser.Id;
        if (!userId.HasValue) return false;
        if (task.TechnicalManagerIds.Contains(userId.Value)) return true;
        if (_isSupporterByTaskId.TryGetValue(task.Id, out var cached)) return cached;

        var isSupporter = await _supporterRepository.AnyAsync(s => s.LaboratoryTaskId == task.Id && s.UserId == userId.Value);
        _isSupporterByTaskId[task.Id] = isSupporter;
        return isSupporter;
    }

    private readonly Dictionary<Guid, bool> _isSupporterByTaskId = new();

    /// <summary>
    /// Chỉ tiêu của 1 TNV: được giao chỉ tiêu (dữ liệu cũ) hoặc ≥1 mẫu thử; kèm dòng cha combo có con thuộc TNV
    /// (dòng cha không có mẫu thử nên không tự lọt vào).
    /// </summary>
    private static HashSet<Guid> GetMyIndicatorIds(SampleTrialContext ctx, Guid userId)
    {
        var result = ctx.Indicators
            .Where(i => i.TechnicianId == userId)
            .Select(i => i.Id)
            .ToHashSet();
        result.UnionWith(ctx.Assignees.Where(a => a.UserId == userId).Select(a => a.LaboratoryTaskIndicatorId));

        foreach (var parentId in ctx.ParentRowIds)
        {
            if (result.Contains(parentId)) continue;
            if (SubIndicatorParentMatcher.FindSubRowIdsOfParent(parentId, ctx.Rows).Any(result.Contains))
            {
                result.Add(parentId);
            }
        }

        return result;
    }

    private bool IsTrialAssignee(SampleTrialContext ctx, LaboratoryTaskIndicatorTrial trial) =>
        CurrentUser.Id.HasValue && ctx.Assignees.Any(a => a.TrialId == trial.Id && a.UserId == CurrentUser.Id.Value);

    /// <param name="codeOf">Mã mẫu thử hiển thị trong message (mã che với TNV), xem BuildTrialDisplayCodeAsync</param>
    private void EnsureCanEditTrial(
        SampleTrialContext ctx,
        LaboratoryTaskIndicatorTrial trial,
        bool canManage,
        Func<Guid, bool>? competencyGate,
        Func<LaboratoryTaskIndicatorTrial, string> codeOf)
    {
        var code = codeOf(trial);
        if (!canManage && !IsTrialAssignee(ctx, trial))
        {
            throw new ForbiddenAccessException($"Bạn không được giao mẫu thử {code}");
        }

        if (competencyGate != null && !competencyGate(trial.LaboratoryTaskIndicatorId))
        {
            throw new ForbiddenAccessException(
                $"Bạn chưa được ủy quyền năng lực thử nghiệm (nền mẫu – chỉ tiêu – phương pháp) cho mẫu thử {code} nên chỉ được xem");
        }

        var indicator = ctx.IndicatorById[trial.LaboratoryTaskIndicatorId];
        if (!SampleTrialManager.IsEditable(indicator, trial))
        {
            throw new Common.Exceptions.InvalidOperationException(
                $"Mẫu thử {code} đã được duyệt, đang chờ QLKT xử lý hoặc chỉ tiêu đã chốt, không thể chỉnh sửa", "trialIds");
        }
    }

    private static List<string> GetSubmitErrors(LaboratoryTaskIndicatorTrial trial, Func<LaboratoryTaskIndicatorTrial, string> codeOf)
    {
        var errors = new List<string>();
        var code = codeOf(trial);
        if (string.IsNullOrWhiteSpace(trial.Result))
        {
            errors.Add($"Mẫu thử {code} chưa có kết quả");
        }

        if (!trial.TestDate.HasValue)
        {
            errors.Add($"Mẫu thử {code} chưa chọn ngày thử nghiệm");
        }

        return errors;
    }

    /// <summary>
    /// Ghi giá trị nhập vào mẫu thử. keepNullDateAndNote = API cũ (ngày TN / ghi chú null = giữ nguyên).
    /// Đổi KQ / ngày TN của mẫu thử đã gửi → về chưa gửi để QLKT duyệt đúng KQ đã gửi lại.
    /// </summary>
    private void ApplyTrialValues(
        LaboratoryTaskIndicatorTrial trial,
        string? result,
        DateTime? testDate,
        string? note,
        bool keepNullDateAndNote)
    {
        var newResult = string.IsNullOrWhiteSpace(result) ? null : result.Trim();
        var newTestDate = keepNullDateAndNote ? testDate ?? trial.TestDate : testDate;

        var resultChanged = !string.Equals(newResult, trial.Result, StringComparison.Ordinal);
        var testDateChanged = newTestDate != trial.TestDate;

        if (trial.Status == SampleTrialStatus.Entered && (resultChanged || testDateChanged))
        {
            trial.Status = SampleTrialStatus.Pending;
            trial.SubmitDate = null;
            trial.SubmittedById = null;
        }

        if (resultChanged)
        {
            trial.Result = newResult;
            trial.EntryDate = newResult == null ? null : Clock.Now;
            trial.EnteredById = newResult == null ? null : CurrentUser.Id;
        }

        trial.TestDate = newTestDate;

        if (!keepNullDateAndNote || note != null)
        {
            trial.Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        }
    }

    /// <summary>Tính lại chỉ tiêu từ mẫu thử, lưu, cập nhật trạng thái task / phiếu</summary>
    private async Task SaveTrialChangesAsync(LaboratoryTask task, SampleTrialContext ctx, List<LaboratoryTaskIndicatorTrial> trials)
    {
        if (trials.Count == 0)
        {
            await UpdateTaskStatusAsync(task);
            return;
        }

        var indicators = trials
            .Select(t => ctx.IndicatorById[t.LaboratoryTaskIndicatorId])
            .Distinct()
            .ToList();
        foreach (var indicator in indicators)
        {
            TrialManager.Recalculate(ctx, indicator);
        }

        await TrialManager.SaveAsync(trials, indicators);
        await UpdateTaskStatusAsync(task);
        await TryUpdateTestRequestToInProgressAsync(task.TestRequestId);
    }

    private async Task SubmitTrialsCoreAsync(LaboratoryTask task, SampleTrialContext ctx, List<LaboratoryTaskIndicatorTrial> trials)
    {
        // Tạo trước các giá trị KQ dạng chữ vào danh mục (như luồng cũ, tránh tạo trùng khi gửi nhiều)
        var textValues = trials
            .Where(t => !string.IsNullOrWhiteSpace(t.Result) && !IsNumericOrFormulaValue(t.Result!))
            .Select(t => t.Result!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var textValue in textValues)
        {
            await _testResultValueAppService.GetOrCreateByNameAsync(textValue);
        }

        var now = Clock.Now;
        var events = new List<LaboratoryTaskIndicatorTrialEvent>();
        foreach (var trial in trials)
        {
            trial.Status = SampleTrialStatus.Entered;
            trial.SubmitDate = now;
            trial.SubmittedById = CurrentUser.Id;
            trial.EntryDate ??= now;
            trial.EnteredById ??= CurrentUser.Id;
            trial.RejectionReason = null;
            trial.RejectedById = null;
            trial.RejectedDate = null;
            trial.IsRejectedByQuality = false;
            events.Add(TrialManager.NewEvent(trial, SampleTrialEventType.Submitted, string.IsNullOrWhiteSpace(trial.Note) ? null : trial.Note));
        }

        var indicators = trials
            .Select(t => ctx.IndicatorById[t.LaboratoryTaskIndicatorId])
            .Distinct()
            .ToList();
        foreach (var indicator in indicators)
        {
            TrialManager.Recalculate(ctx, indicator);
        }

        await TrialManager.SaveAsync(trials, indicators);
        await TrialManager.InsertEventsAsync(events);

        // TODO: EXTERNAL-CONSUMPTION — remove after BA confirms
        await NotifyExternalConsumptionAsync(indicators, task.Id);

        await UpdateTaskStatusAsync(task);
        await TryUpdateTestRequestToInProgressAsync(task.TestRequestId);

        if (task.TechnicalManagerIds.Count > 0)
        {
            await NotifyTechnicalManagerOnSubmitAsync(task, indicators);
        }
    }

    #endregion

    #region DTO

    /// <summary>Gắn mẫu thử vào DTO chỉ tiêu; cờ sửa / gửi / thực hiện của dòng tính theo mẫu thử của người dùng</summary>
    private static void ApplyTrialsToIndicatorDto(
        TestingIndicatorDto dto,
        LaboratoryTaskIndicator indicator,
        Dictionary<Guid, List<SampleTrialDto>> trialDtos)
    {
        var trials = trialDtos.GetValueOrDefault(indicator.Id) ?? new List<SampleTrialDto>();
        dto.Trials = trials;
        dto.SelectedResultTrialId = indicator.SelectedResultTrialId;
        dto.MaxResultTrialId = trials.FirstOrDefault(t => t.IsMaxResult)?.Id;
        if (trials.Count == 0)
        {
            return;
        }

        var technicianNames = trials
            .SelectMany(t => t.Assignees)
            .Select(a => a.UserName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct()
            .ToList();
        if (technicianNames.Count > 0)
        {
            dto.TechnicianName = string.Join(", ", technicianNames);
        }

        dto.CanEdit = trials.Any(t => t.CanEdit);
        dto.CanSubmit = trials.Any(t => t.CanSubmit);
        dto.CanCheckIn = trials.Any(t => t.CanEdit && !t.TestDate.HasValue);
    }

    private async Task<List<TestingIndicatorDto>> MapTrialIndicatorsAsync(
        LaboratoryTask task,
        SampleTrialContext ctx,
        IEnumerable<Guid> indicatorIds,
        bool canManage)
    {
        var ids = indicatorIds.Distinct().ToList();
        var indicators = ids.Where(ctx.IndicatorById.ContainsKey).Select(id => ctx.IndicatorById[id]).ToList();
        var trialDtos = await TrialManager.BuildDtosAsync(ctx, canManage, await BuildCompetencyGateAsync(ctx, canManage));
        MaskTrialCodes(trialDtos, ctx, task, await BlindCodes.GetAsync());
        var userNames = await _userNameProvider.GetUserNamesAsync(indicators.Select(i => i.TechnicianId));

        var result = new List<TestingIndicatorDto>();
        foreach (var indicator in indicators)
        {
            if (!ctx.SampleIndicatorByTaskIndicatorId.TryGetValue(indicator.Id, out var sampleIndicator)) continue;
            var dto = await MapIndicatorToDtoAsync(indicator, sampleIndicator, task, userNames);
            ApplyTrialsToIndicatorDto(dto, indicator, trialDtos);
            result.Add(dto);
        }

        return result;
    }

    #endregion
}
