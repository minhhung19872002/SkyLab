using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Snapshots;
using LabSpecimenManagement.TestRequests;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace LabSpecimenManagement.LaboratoryTasks;

/// <summary>
/// Dữ liệu mẫu thử của 1 công việc phòng (task) đã nạp sẵn để xử lý / hiển thị.
/// </summary>
public class SampleTrialContext
{
    public Guid TaskId { get; init; }

    public List<LaboratoryTaskIndicator> Indicators { get; init; } = new();

    public Dictionary<Guid, LaboratoryTaskIndicator> IndicatorById { get; init; } = new();

    public List<LaboratoryTaskIndicatorTrial> Trials { get; init; } = new();

    public List<LaboratoryTaskIndicatorTrialAssignee> Assignees { get; init; } = new();

    /// <summary>Dòng cha combo có chỉ tiêu phụ: không có mẫu thử</summary>
    public HashSet<Guid> ParentRowIds { get; init; } = new();

    /// <summary>Dòng ghép chỉ tiêu phụ ↔ cha (để tìm con của 1 dòng cha)</summary>
    public List<SubIndicatorParentMatcher.Row> Rows { get; init; } = new();

    /// <summary>TaskIndicatorId → dòng chỉ tiêu của phiếu</summary>
    public Dictionary<Guid, TestRequestSampleIndicator> SampleIndicatorByTaskIndicatorId { get; init; } = new();

    /// <summary>TaskIndicatorId → mẫu</summary>
    public Dictionary<Guid, TestRequestSample> SampleByTaskIndicatorId { get; init; } = new();

    public List<LaboratoryTaskIndicatorTrial> TrialsOf(Guid taskIndicatorId) =>
        Trials.Where(t => t.LaboratoryTaskIndicatorId == taskIndicatorId).OrderBy(t => t.TrialNo).ToList();

    public List<LaboratoryTaskIndicatorTrialAssignee> AssigneesOf(Guid trialId) =>
        Assignees.Where(a => a.TrialId == trialId).OrderBy(a => a.AssignedDate).ThenBy(a => a.CreationTime).ToList();

    public string BuildCode(LaboratoryTaskIndicatorTrial trial) =>
        LaboratoryTaskIndicatorTrial.BuildCode(SampleByTaskIndicatorId.GetValueOrDefault(trial.LaboratoryTaskIndicatorId)?.SampleCode, trial.TrialNo);
}

/// <summary>
/// Quản lý mẫu thử: đồng bộ số mẫu thử theo Số mẫu lấy, suy ra trạng thái / KQ / ngày của chỉ tiêu từ các mẫu thử.
/// Mẫu thử là nguồn dữ liệu gốc; các trường TechnicianId / TestDate / Result / ApprovalStatus... của
/// LaboratoryTaskIndicator được tính lại từ mẫu thử để các màn hình / báo cáo cũ vẫn đọc đúng.
/// </summary>
public class SampleTrialManager : ITransientDependency
{
    /// <summary>Mã mẫu thử 2 chữ số → tối đa 99</summary>
    public const int MaxTrialCount = 99;

    /// <summary>
    /// Trạng thái chỉ tiêu do luồng khác quyết định (KH huỷ, đánh giá TN, không TN được...):
    /// không suy ra trạng thái / KQ từ mẫu thử, không cho nhập / duyệt mẫu thử.
    /// </summary>
    public static readonly IReadOnlySet<IndicatorApprovalStatus> ProtectedStatuses = new HashSet<IndicatorApprovalStatus>
    {
        IndicatorApprovalStatus.CustomerCancelled,
        IndicatorApprovalStatus.MethodChangeRequested,
        IndicatorApprovalStatus.TestingRejected,
        IndicatorApprovalStatus.CannotTest,
        IndicatorApprovalStatus.SupplementaryRequested,
    };

    private readonly IRepository<LaboratoryTaskIndicator, Guid> _taskIndicatorRepository;
    private readonly IRepository<LaboratoryTaskIndicatorTrial, Guid> _trialRepository;
    private readonly IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> _assigneeRepository;
    private readonly IRepository<LaboratoryTaskIndicatorTrialEvent, Guid> _eventRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _sampleIndicatorRepository;
    private readonly IRepository<TestRequestSample, Guid> _sampleRepository;
    private readonly MasterDataSnapshotService _snapshot;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IUserNameProvider _userNameProvider;

    public SampleTrialManager(
        IRepository<LaboratoryTaskIndicator, Guid> taskIndicatorRepository,
        IRepository<LaboratoryTaskIndicatorTrial, Guid> trialRepository,
        IRepository<LaboratoryTaskIndicatorTrialAssignee, Guid> assigneeRepository,
        IRepository<LaboratoryTaskIndicatorTrialEvent, Guid> eventRepository,
        IRepository<TestRequestSampleIndicator, Guid> sampleIndicatorRepository,
        IRepository<TestRequestSample, Guid> sampleRepository,
        MasterDataSnapshotService snapshot,
        IGuidGenerator guidGenerator,
        IClock clock,
        ICurrentUser currentUser,
        IUserNameProvider userNameProvider)
    {
        _taskIndicatorRepository = taskIndicatorRepository;
        _trialRepository = trialRepository;
        _assigneeRepository = assigneeRepository;
        _eventRepository = eventRepository;
        _sampleIndicatorRepository = sampleIndicatorRepository;
        _sampleRepository = sampleRepository;
        _snapshot = snapshot;
        _guidGenerator = guidGenerator;
        _clock = clock;
        _currentUser = currentUser;
        _userNameProvider = userNameProvider;
    }

    public static bool IsProtected(LaboratoryTaskIndicator indicator) => ProtectedStatuses.Contains(indicator.ApprovalStatus);

    #region Load + đồng bộ số mẫu thử

    /// <summary>
    /// Nạp mẫu thử của task và đồng bộ số mẫu thử theo Số mẫu lấy:
    /// - Thiếu → tạo thêm (chỉ tiêu chưa có mẫu thử nào → mẫu thử 01 mang dữ liệu hiện có của chỉ tiêu).
    /// - Thừa (giảm Số mẫu lấy) → xoá mẫu thử chưa có dữ liệu TN; mẫu thử đã có dữ liệu giữ lại.
    /// - Dòng cha combo có chỉ tiêu phụ → không có mẫu thử.
    /// Chỉ tiêu đã duyệt / đã gửi QLCL không tạo thêm mẫu thử (tránh kéo lùi trạng thái đã chốt).
    /// </summary>
    public async Task<SampleTrialContext> LoadAsync(Guid taskId)
    {
        var indicators = await _taskIndicatorRepository.GetListAsync(x => x.LaboratoryTaskId == taskId);

        var sampleIndicatorIds = indicators.Select(x => x.TestRequestSampleIndicatorId).Distinct().ToList();
        var sampleIndicatorById = sampleIndicatorIds.Count == 0
            ? new Dictionary<Guid, TestRequestSampleIndicator>()
            : (await _sampleIndicatorRepository.GetListAsync(si => sampleIndicatorIds.Contains(si.Id))).ToDictionary(si => si.Id);

        var sampleIds = sampleIndicatorById.Values.Select(si => si.TestRequestSampleId).Distinct().ToList();
        var sampleById = sampleIds.Count == 0
            ? new Dictionary<Guid, TestRequestSample>()
            : (await _sampleRepository.GetListAsync(s => sampleIds.Contains(s.Id))).ToDictionary(s => s.Id);

        var masterIndicatorIds = sampleIndicatorById.Values.Select(si => si.IndicatorId).Distinct().ToList();
        var masterIndicatorById = await _snapshot.GetDictionaryIncludingDeletedAsync<Indicator>(masterIndicatorIds);

        var rows = new List<SubIndicatorParentMatcher.Row>();
        var sampleIndicatorByTaskIndicatorId = new Dictionary<Guid, TestRequestSampleIndicator>();
        var sampleByTaskIndicatorId = new Dictionary<Guid, TestRequestSample>();
        foreach (var ti in indicators)
        {
            if (!sampleIndicatorById.TryGetValue(ti.TestRequestSampleIndicatorId, out var si)) continue;
            sampleIndicatorByTaskIndicatorId[ti.Id] = si;
            if (sampleById.TryGetValue(si.TestRequestSampleId, out var sample))
            {
                sampleByTaskIndicatorId[ti.Id] = sample;
            }

            rows.Add(new SubIndicatorParentMatcher.Row(
                ti.Id,
                si.TestRequestSampleId,
                si.IndicatorId,
                masterIndicatorById.GetValueOrDefault(si.IndicatorId)?.ParentIndicatorId,
                ti.MethodId,
                si.SpecimenTypeId));
        }

        var ctx = new SampleTrialContext
        {
            TaskId = taskId,
            Indicators = indicators,
            IndicatorById = indicators.ToDictionary(x => x.Id),
            Trials = await _trialRepository.GetListAsync(x => x.LaboratoryTaskId == taskId),
            Assignees = await _assigneeRepository.GetListAsync(x => x.LaboratoryTaskId == taskId),
            Rows = rows,
            ParentRowIds = SubIndicatorParentMatcher.FindParentRowIdsWithSubs(rows),
            SampleIndicatorByTaskIndicatorId = sampleIndicatorByTaskIndicatorId,
            SampleByTaskIndicatorId = sampleByTaskIndicatorId,
        };

        await SyncTrialCountAsync(ctx);
        return ctx;
    }

    private async Task SyncTrialCountAsync(SampleTrialContext ctx)
    {
        var trialsToInsert = new List<LaboratoryTaskIndicatorTrial>();
        var assigneesToInsert = new List<LaboratoryTaskIndicatorTrialAssignee>();
        var trialsToDelete = new List<LaboratoryTaskIndicatorTrial>();
        var changedIndicators = new List<LaboratoryTaskIndicator>();

        foreach (var indicator in ctx.Indicators)
        {
            var existing = ctx.TrialsOf(indicator.Id);

            if (ctx.ParentRowIds.Contains(indicator.Id))
            {
                // Dòng cha combo: trạng thái đi theo chỉ tiêu phụ (AutoApproveParent), không có mẫu thử
                trialsToDelete.AddRange(existing);
                continue;
            }

            var targetCount = GetTargetTrialCount(ctx.SampleByTaskIndicatorId.GetValueOrDefault(indicator.Id));
            var changed = false;

            if (existing.Count == 0)
            {
                // Chỉ tiêu mới (hoặc dòng cha vừa hết chỉ tiêu phụ): mẫu thử 01 mang dữ liệu hiện có của chỉ tiêu
                var first = CreateTrialFromIndicator(indicator);
                trialsToInsert.Add(first);
                existing.Add(first);
                if (indicator.TechnicianId.HasValue)
                {
                    assigneesToInsert.Add(new LaboratoryTaskIndicatorTrialAssignee(
                        _guidGenerator.Create(), indicator.LaboratoryTaskId, indicator.Id, first.Id,
                        indicator.TechnicianId.Value, indicator.AssignedById, indicator.AssignedDate ?? _clock.Now)
                    {
                        BranchId = indicator.BranchId
                    });
                }

                changed = true;
            }

            var canAddTrials = indicator.ApprovalStatus != IndicatorApprovalStatus.Approved && !indicator.IsSentToQuality;
            if (canAddTrials)
            {
                var existingNos = existing.Select(t => t.TrialNo).ToHashSet();
                for (var no = 1; no <= targetCount; no++)
                {
                    if (existingNos.Contains(no)) continue;
                    var trial = new LaboratoryTaskIndicatorTrial(_guidGenerator.Create(), indicator.LaboratoryTaskId, indicator.Id, no)
                    {
                        BranchId = indicator.BranchId
                    };
                    trialsToInsert.Add(trial);
                    changed = true;
                }
            }

            // Giảm Số mẫu lấy: bỏ mẫu thử thừa chưa có dữ liệu TN (mẫu thử 01 luôn giữ)
            foreach (var extra in existing.Where(t => t.TrialNo > targetCount && t.TrialNo > 1 && !t.HasTestingData))
            {
                trialsToDelete.Add(extra);
                changed = true;
            }

            if (changed)
            {
                changedIndicators.Add(indicator);
            }
        }

        if (trialsToInsert.Count == 0 && trialsToDelete.Count == 0)
        {
            return;
        }

        if (trialsToDelete.Count > 0)
        {
            var deleteIds = trialsToDelete.Select(t => t.Id).ToHashSet();
            var assigneesToDelete = ctx.Assignees.Where(a => deleteIds.Contains(a.TrialId)).ToList();
            if (assigneesToDelete.Count > 0)
            {
                await _assigneeRepository.DeleteManyAsync(assigneesToDelete, autoSave: true);
            }

            await _eventRepository.DeleteAsync(e => deleteIds.Contains(e.TrialId), autoSave: true);
            await _trialRepository.DeleteManyAsync(trialsToDelete, autoSave: true);
            ctx.Trials.RemoveAll(t => deleteIds.Contains(t.Id));
            ctx.Assignees.RemoveAll(a => deleteIds.Contains(a.TrialId));
        }

        if (trialsToInsert.Count > 0)
        {
            await _trialRepository.InsertManyAsync(trialsToInsert, autoSave: true);
            ctx.Trials.AddRange(trialsToInsert);
        }

        if (assigneesToInsert.Count > 0)
        {
            await _assigneeRepository.InsertManyAsync(assigneesToInsert, autoSave: true);
            ctx.Assignees.AddRange(assigneesToInsert);
        }

        foreach (var indicator in changedIndicators)
        {
            Recalculate(ctx, indicator);
        }

        await _taskIndicatorRepository.UpdateManyAsync(changedIndicators, autoSave: true);
    }

    public static int GetTargetTrialCount(TestRequestSample? sample)
    {
        var count = sample?.TakenSampleCount ?? 1;
        return Math.Clamp(count, 1, MaxTrialCount);
    }

    private LaboratoryTaskIndicatorTrial CreateTrialFromIndicator(LaboratoryTaskIndicator indicator)
    {
        var status = indicator.ApprovalStatus switch
        {
            IndicatorApprovalStatus.Entered => SampleTrialStatus.Entered,
            IndicatorApprovalStatus.Approved => SampleTrialStatus.Approved,
            IndicatorApprovalStatus.Rejected => SampleTrialStatus.Rejected,
            _ => SampleTrialStatus.Pending
        };
        var submitted = status != SampleTrialStatus.Pending;

        return new LaboratoryTaskIndicatorTrial(_guidGenerator.Create(), indicator.LaboratoryTaskId, indicator.Id, 1)
        {
            BranchId = indicator.BranchId,
            Result = indicator.Result,
            TestDate = indicator.TestDate,
            EntryDate = indicator.EntryDate,
            EnteredById = indicator.EnteredById,
            SubmitDate = submitted ? indicator.SubmitDate : null,
            SubmittedById = submitted && indicator.SubmitDate.HasValue ? indicator.EnteredById : null,
            Status = status,
            ApprovalDate = status == SampleTrialStatus.Approved ? indicator.ApprovalDate : null,
            ApprovedById = status == SampleTrialStatus.Approved ? indicator.ApprovedById : null,
            RejectionReason = status == SampleTrialStatus.Rejected ? indicator.RejectionReason : null,
            RejectedById = status == SampleTrialStatus.Rejected ? indicator.ApprovedById : null,
            IsRejectedByQuality = status == SampleTrialStatus.Rejected && indicator.IsRejectedByQuality,
        };
    }

    #endregion

    #region Suy ra chỉ tiêu từ mẫu thử

    /// <summary>
    /// Tính lại các trường của chỉ tiêu từ mẫu thử. Trả về trạng thái trước khi tính để caller xử lý chuyển trạng thái
    /// (vd: vừa thành Approved → gửi QLCL).
    /// </summary>
    public IndicatorApprovalStatus Recalculate(SampleTrialContext ctx, LaboratoryTaskIndicator indicator)
    {
        var before = indicator.ApprovalStatus;
        var trials = ctx.TrialsOf(indicator.Id);
        if (trials.Count == 0)
        {
            return before;
        }

        // Phân công: TechnicianId = người đầu tiên khi MỌI mẫu thử đã có người (để "Cần phân công" tính đúng),
        // AssignedById / AssignedDate = lần giao gần nhất (cột QL kỹ thuật ở sổ nhận mẫu).
        var assignees = trials.SelectMany(t => ctx.AssigneesOf(t.Id)).ToList();
        var allAssigned = trials.All(t => ctx.Assignees.Any(a => a.TrialId == t.Id));
        indicator.TechnicianId = allAssigned ? assignees.FirstOrDefault()?.UserId : null;
        var latestAssignment = assignees.OrderByDescending(a => a.AssignedDate).FirstOrDefault();
        if (latestAssignment != null)
        {
            indicator.AssignedDate = latestAssignment.AssignedDate;
            indicator.AssignedById = latestAssignment.AssignedById ?? indicator.AssignedById;
        }

        if (IsProtected(indicator))
        {
            return before;
        }

        indicator.TestDate = trials.Where(t => t.TestDate.HasValue).Select(t => t.TestDate).Min();
        indicator.EntryDate = trials.Where(t => t.EntryDate.HasValue).Select(t => t.EntryDate).Max();
        indicator.SubmitDate = trials.Where(t => t.SubmitDate.HasValue).Select(t => t.SubmitDate).Max();
        var latestSubmitted = trials.Where(t => t.SubmitDate.HasValue).OrderByDescending(t => t.SubmitDate).FirstOrDefault();
        var latestEntered = trials.Where(t => t.EntryDate.HasValue).OrderByDescending(t => t.EntryDate).FirstOrDefault();
        indicator.EnteredById = latestSubmitted?.SubmittedById ?? latestEntered?.EnteredById ?? indicator.EnteredById;

        indicator.Result = ResolveResult(trials, indicator.SelectedResultTrialId);

        if (trials.All(t => t.Status == SampleTrialStatus.Approved))
        {
            var latestApproved = trials.OrderByDescending(t => t.ApprovalDate).First();
            indicator.ApprovalStatus = IndicatorApprovalStatus.Approved;
            indicator.ApprovalDate = latestApproved.ApprovalDate ?? _clock.Now;
            indicator.ApprovedById = latestApproved.ApprovedById ?? indicator.ApprovedById;
            indicator.RejectionReason = null;
            indicator.IsRejectedByQuality = false;
        }
        else if (trials.Any(t => t.Status == SampleTrialStatus.Rejected))
        {
            var latestRejected = trials
                .Where(t => t.Status == SampleTrialStatus.Rejected)
                .OrderByDescending(t => t.RejectedDate)
                .First();
            indicator.ApprovalStatus = IndicatorApprovalStatus.Rejected;
            indicator.RejectionReason = latestRejected.RejectionReason ?? indicator.RejectionReason;
            indicator.ApprovedById = latestRejected.RejectedById ?? indicator.ApprovedById;
            indicator.IsRejectedByQuality = trials.Any(t => t.Status == SampleTrialStatus.Rejected && t.IsRejectedByQuality);
        }
        else if (trials.All(t => t.Status is SampleTrialStatus.Entered or SampleTrialStatus.Approved))
        {
            indicator.ApprovalStatus = IndicatorApprovalStatus.Entered;
            indicator.IsRejectedByQuality = false;
        }
        else
        {
            // Còn mẫu thử chưa gửi KQ: chỉ tiêu quay về "đang thử nghiệm"
            if (before is IndicatorApprovalStatus.Entered or IndicatorApprovalStatus.Approved or IndicatorApprovalStatus.Rejected)
            {
                indicator.ApprovalStatus = IndicatorApprovalStatus.AcceptedForTesting;
            }

            indicator.IsRejectedByQuality = false;
        }

        return before;
    }

    /// <summary>
    /// KQ chỉ tiêu (BA): còn mẫu thử chưa có KQ → null (không hiển thị); đủ KQ → mẫu thử QLKT chọn, không chọn thì MAX.
    /// </summary>
    public static string? ResolveResult(IReadOnlyCollection<LaboratoryTaskIndicatorTrial> trials, Guid? selectedTrialId)
    {
        if (trials.Count == 0 || trials.Any(t => string.IsNullOrWhiteSpace(t.Result)))
        {
            return null;
        }

        if (selectedTrialId.HasValue)
        {
            var selected = trials.FirstOrDefault(t => t.Id == selectedTrialId.Value);
            if (selected != null && !string.IsNullOrWhiteSpace(selected.Result))
            {
                return selected.Result;
            }
        }

        var maxTrialId = FindMaxResultTrialId(trials);
        return maxTrialId.HasValue ? trials.First(t => t.Id == maxTrialId.Value).Result : null;
    }

    /// <summary>
    /// Mẫu thử có KQ MAX (chỉ khi MỌI mẫu thử đã có KQ) — mẫu thử có số thứ tự nhỏ nhất trong các mẫu thử bằng MAX.
    /// </summary>
    public static Guid? FindMaxResultTrialId(IReadOnlyCollection<LaboratoryTaskIndicatorTrial> trials) =>
        FindMaxResultTrialIds(trials).Select(id => (Guid?)id).FirstOrDefault();

    /// <summary>
    /// Mọi mẫu thử có KQ bằng MAX (chỉ khi MỌI mẫu thử đã có KQ), theo thứ tự mẫu thử.
    /// KQ số → lớn nhất (so theo giá trị: 0,05 = 0,050); không có KQ số → KQ chữ nhỏ nhất (không phân biệt hoa thường).
    /// BA (bug #11): nhiều mẫu thử cùng KQ lớn nhất → đánh dấu tất cả.
    /// </summary>
    public static List<Guid> FindMaxResultTrialIds(IReadOnlyCollection<LaboratoryTaskIndicatorTrial> trials)
    {
        if (trials.Count == 0 || trials.Any(t => string.IsNullOrWhiteSpace(t.Result)))
        {
            return new List<Guid>();
        }

        var ordered = trials.OrderBy(t => t.TrialNo).ToList();
        var numeric = ordered
            .Select(t => (Trial: t, Value: TryParseNumber(t.Result!)))
            .Where(x => x.Value.HasValue)
            .ToList();
        if (numeric.Count > 0)
        {
            var max = numeric.Max(x => x.Value!.Value);
            return numeric.Where(x => x.Value!.Value == max).Select(x => x.Trial.Id).ToList();
        }

        var comparer = StringComparer.Create(new CultureInfo("vi-VN"), ignoreCase: true);
        var min = ordered.Select(t => t.Result!.Trim()).OrderBy(r => r, comparer).First();
        return ordered.Where(t => comparer.Equals(t.Result!.Trim(), min)).Select(t => t.Id).ToList();
    }

    /// <summary>Đọc số theo cả kiểu vi-VN (1.234,5) và kiểu chấm thập phân (1234.5)</summary>
    public static decimal? TryParseNumber(string value)
    {
        var s = value.Trim().Replace(" ", string.Empty);
        if (s.Length == 0) return null;

        var hasComma = s.Contains(',');
        var dotCount = s.Count(c => c == '.');
        if (hasComma)
        {
            // vi-VN: '.' nghìn, ',' thập phân
            s = s.Replace(".", string.Empty).Replace(',', '.');
        }
        else if (dotCount > 1)
        {
            // 1.234.567 → nghìn
            s = s.Replace(".", string.Empty);
        }

        return decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    /// <summary>Trạng thái thực hiện (cột "Thực hiện" QLCV)</summary>
    public static SampleTrialProgress GetProgress(LaboratoryTaskIndicatorTrial trial, bool hasAssignee)
    {
        if (trial.Status is SampleTrialStatus.Entered or SampleTrialStatus.Approved ||
            (trial.Status == SampleTrialStatus.Rejected && trial.IsRejectedByQuality))
        {
            return SampleTrialProgress.Submitted;
        }

        if (!hasAssignee)
        {
            return SampleTrialProgress.NotAssigned;
        }

        return trial.TestDate.HasValue || !string.IsNullOrWhiteSpace(trial.Result) || trial.Status == SampleTrialStatus.Rejected
            ? SampleTrialProgress.InProgress
            : SampleTrialProgress.NotStarted;
    }

    #endregion

    #region Quyền thao tác trên mẫu thử

    /// <summary>Chỉ tiêu còn cho thao tác mẫu thử (chưa chốt bởi luồng khác, chưa duyệt / gửi QLCL)</summary>
    public static bool IsIndicatorOpen(LaboratoryTaskIndicator indicator) =>
        !IsProtected(indicator) &&
        indicator.ApprovalStatus != IndicatorApprovalStatus.Approved &&
        !indicator.IsSentToQuality;

    /// <summary>
    /// Được nhập KQ / ngày TN / ghi chú + gửi (lại) KQ: chưa gửi, đã gửi nhưng QLKT chưa duyệt (như hệ thống cũ:
    /// TNV sửa + gửi lại khi đang chờ duyệt), hoặc QLKT đã từ chối về TNV
    /// </summary>
    public static bool IsEditable(LaboratoryTaskIndicator indicator, LaboratoryTaskIndicatorTrial trial) =>
        IsIndicatorOpen(indicator) &&
        (trial.Status is SampleTrialStatus.Pending or SampleTrialStatus.Entered ||
         (trial.Status == SampleTrialStatus.Rejected && !trial.IsRejectedByQuality));

    /// <summary>QLKT duyệt được: đã gửi KQ, hoặc QLCL trả lại (duyệt = Gửi QLCL lại)</summary>
    public static bool IsApprovable(LaboratoryTaskIndicator indicator, LaboratoryTaskIndicatorTrial trial) =>
        IsIndicatorOpen(indicator) &&
        (trial.Status == SampleTrialStatus.Entered ||
         (trial.Status == SampleTrialStatus.Rejected && trial.IsRejectedByQuality));

    /// <summary>QLKT từ chối về TNV được: đã gửi KQ, QLCL trả lại, hoặc đã duyệt nhưng chỉ tiêu chưa duyệt xong</summary>
    public static bool IsRejectable(LaboratoryTaskIndicator indicator, LaboratoryTaskIndicatorTrial trial) =>
        IsIndicatorOpen(indicator) &&
        (trial.Status is SampleTrialStatus.Entered or SampleTrialStatus.Approved ||
         (trial.Status == SampleTrialStatus.Rejected && trial.IsRejectedByQuality));

    #endregion

    #region DTO

    /// <summary>
    /// Dựng DTO mẫu thử theo chỉ tiêu. canManage = QLKT / hỗ trợ của task (được duyệt / từ chối / sửa mọi mẫu thử).
    /// editGate (màn Chi tiết thử nghiệm): dòng chỉ tiêu (LaboratoryTaskIndicatorId) TNV được sửa theo năng lực; null = không giới hạn.
    /// </summary>
    public async Task<Dictionary<Guid, List<SampleTrialDto>>> BuildDtosAsync(
        SampleTrialContext ctx, bool canManage, Func<Guid, bool>? editGate = null)
    {
        var currentUserId = _currentUser.Id;
        var userIds = ctx.Assignees.Select(a => (Guid?)a.UserId)
            .Concat(ctx.Trials.Select(t => t.SubmittedById))
            .Concat(ctx.Trials.Select(t => t.ApprovedById))
            .Concat(ctx.Trials.Select(t => t.RejectedById))
            .Where(id => id.HasValue)
            .Distinct()
            .ToList();
        var userNames = await _userNameProvider.GetUserNamesAsync(userIds);

        var result = new Dictionary<Guid, List<SampleTrialDto>>();
        foreach (var group in ctx.Trials.GroupBy(t => t.LaboratoryTaskIndicatorId))
        {
            if (!ctx.IndicatorById.TryGetValue(group.Key, out var indicator)) continue;

            var trials = group.OrderBy(t => t.TrialNo).ToList();
            var maxTrialIds = FindMaxResultTrialIds(trials).ToHashSet();
            result[group.Key] = trials.Select(trial =>
            {
                var assignees = ctx.AssigneesOf(trial.Id);
                var isMine = currentUserId.HasValue && assignees.Any(a => a.UserId == currentUserId.Value);
                var canEdit = (isMine || canManage) && IsEditable(indicator, trial) &&
                              (editGate == null || editGate(trial.LaboratoryTaskIndicatorId));
                return new SampleTrialDto
                {
                    Id = trial.Id,
                    LaboratoryTaskIndicatorId = trial.LaboratoryTaskIndicatorId,
                    TrialNo = trial.TrialNo,
                    Code = ctx.BuildCode(trial),
                    Status = trial.Status,
                    Progress = GetProgress(trial, assignees.Count > 0),
                    Result = trial.Result,
                    Note = trial.Note,
                    TestDate = trial.TestDate,
                    EntryDate = trial.EntryDate,
                    SubmitDate = trial.SubmitDate,
                    SubmittedById = trial.SubmittedById,
                    SubmittedByName = NameOf(userNames, trial.SubmittedById),
                    ApprovalDate = trial.ApprovalDate,
                    ApprovedById = trial.ApprovedById,
                    ApprovedByName = NameOf(userNames, trial.ApprovedById),
                    RejectionReason = trial.RejectionReason,
                    RejectedDate = trial.RejectedDate,
                    RejectedByName = NameOf(userNames, trial.RejectedById),
                    IsRejectedByQuality = trial.IsRejectedByQuality,
                    IsMaxResult = maxTrialIds.Contains(trial.Id),
                    Assignees = assignees.Select(a => new SampleTrialAssigneeDto
                    {
                        UserId = a.UserId,
                        UserName = NameOf(userNames, a.UserId),
                        AssignedDate = a.AssignedDate
                    }).ToList(),
                    IsMine = isMine,
                    CanEdit = canEdit,
                    CanSubmit = canEdit && !string.IsNullOrWhiteSpace(trial.Result) && trial.TestDate.HasValue,
                    CanApprove = canManage && IsApprovable(indicator, trial),
                    CanReject = canManage && IsRejectable(indicator, trial),
                };
            }).ToList();
        }

        return result;
    }

    /// <summary>Lịch sử thử nghiệm của 1 chỉ tiêu × mẫu (mẫu thử + sự kiện, mới nhất trước)</summary>
    public async Task<List<SampleTrialHistoryItemDto>> BuildHistoryAsync(SampleTrialContext ctx, Guid taskIndicatorId)
    {
        var trials = ctx.TrialsOf(taskIndicatorId);
        var trialIds = trials.Select(t => t.Id).ToList();
        var events = trialIds.Count == 0
            ? new List<LaboratoryTaskIndicatorTrialEvent>()
            : await _eventRepository.GetListAsync(e => trialIds.Contains(e.TrialId));

        var eventUserIds = events
            .SelectMany(e => ParseUserIds(e.UserIds))
            .Select(id => (Guid?)id);
        var userIds = events.Select(e => e.ActorId)
            .Concat(eventUserIds)
            .Concat(ctx.Assignees.Where(a => trialIds.Contains(a.TrialId)).Select(a => (Guid?)a.UserId))
            .Where(id => id.HasValue)
            .Distinct()
            .ToList();
        var userNames = await _userNameProvider.GetUserNamesAsync(userIds);

        return trials.Select(trial => new SampleTrialHistoryItemDto
        {
            TrialId = trial.Id,
            TrialNo = trial.TrialNo,
            Code = ctx.BuildCode(trial),
            Status = trial.Status,
            IsRejectedByQuality = trial.IsRejectedByQuality,
            Assignees = ctx.AssigneesOf(trial.Id).Select(a => new SampleTrialAssigneeDto
            {
                UserId = a.UserId,
                UserName = NameOf(userNames, a.UserId),
                AssignedDate = a.AssignedDate
            }).ToList(),
            Events = events
                .Where(e => e.TrialId == trial.Id)
                .OrderByDescending(e => e.EventDate)
                .ThenByDescending(e => e.CreationTime)
                .Select(e =>
                {
                    var ids = ParseUserIds(e.UserIds);
                    return new SampleTrialEventDto
                    {
                        Id = e.Id,
                        EventType = e.EventType,
                        EventDate = e.EventDate,
                        ActorId = e.ActorId,
                        ActorName = NameOf(userNames, e.ActorId),
                        Result = e.Result,
                        Comment = e.Comment,
                        UserIds = ids,
                        UserNames = ids.Select(id => NameOf(userNames, id) ?? string.Empty).ToList()
                    };
                }).ToList()
        }).ToList();
    }

    public static List<Guid> ParseUserIds(string? userIds) =>
        string.IsNullOrWhiteSpace(userIds)
            ? new List<Guid>()
            : userIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Guid.TryParse(s, out var id) ? id : (Guid?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();

    private static string? NameOf(Dictionary<Guid, string> names, Guid? id) =>
        id.HasValue && names.TryGetValue(id.Value, out var name) ? name : null;

    #endregion

    #region Ghi dữ liệu

    public LaboratoryTaskIndicatorTrialEvent NewEvent(
        LaboratoryTaskIndicatorTrial trial,
        SampleTrialEventType type,
        string? comment = null,
        IEnumerable<Guid>? userIds = null)
    {
        return new LaboratoryTaskIndicatorTrialEvent(
            _guidGenerator.Create(),
            trial,
            type,
            _currentUser.Id,
            _clock.Now,
            comment,
            userIds == null ? null : string.Join(",", userIds))
        {
            BranchId = trial.BranchId
        };
    }

    /// <summary>
    /// QLCL từ chối KQ chỉ tiêu → mọi mẫu thử của chỉ tiêu bị từ chối (cờ QLCL), chờ QLKT sửa PP / ĐVT rồi duyệt lại
    /// hoặc từ chối từng mẫu thử về TNV. Trạng thái chỉ tiêu do luồng QLCL tự ghi (Rejected + IsRejectedByQuality).
    /// </summary>
    public async Task RejectByQualityAsync(Guid taskIndicatorId, string reason)
    {
        var trials = await _trialRepository.GetListAsync(t => t.LaboratoryTaskIndicatorId == taskIndicatorId);
        if (trials.Count == 0)
        {
            return;
        }

        var now = _clock.Now;
        var events = new List<LaboratoryTaskIndicatorTrialEvent>();
        foreach (var trial in trials)
        {
            trial.Status = SampleTrialStatus.Rejected;
            trial.IsRejectedByQuality = true;
            trial.RejectionReason = reason;
            trial.RejectedById = _currentUser.Id;
            trial.RejectedDate = now;
            events.Add(NewEvent(trial, SampleTrialEventType.QualityRejected, reason));
        }

        await _trialRepository.UpdateManyAsync(trials, autoSave: true);
        await InsertEventsAsync(events);
    }

    public async Task InsertEventsAsync(IEnumerable<LaboratoryTaskIndicatorTrialEvent> events)
    {
        var list = events.ToList();
        if (list.Count > 0)
        {
            await _eventRepository.InsertManyAsync(list, autoSave: true);
        }
    }

    /// <summary>Lưu mẫu thử + chỉ tiêu đã đổi (autoSave để các truy vấn trạng thái phía sau đọc đúng)</summary>
    public async Task SaveAsync(IEnumerable<LaboratoryTaskIndicatorTrial> trials, IEnumerable<LaboratoryTaskIndicator> indicators)
    {
        var trialList = trials.Distinct().ToList();
        if (trialList.Count > 0)
        {
            await _trialRepository.UpdateManyAsync(trialList, autoSave: true);
        }

        var indicatorList = indicators.Distinct().ToList();
        if (indicatorList.Count > 0)
        {
            await _taskIndicatorRepository.UpdateManyAsync(indicatorList, autoSave: true);
        }
    }

    public async Task InsertAssigneesAsync(SampleTrialContext ctx, IEnumerable<LaboratoryTaskIndicatorTrialAssignee> assignees)
    {
        var list = assignees.ToList();
        if (list.Count == 0) return;
        await _assigneeRepository.InsertManyAsync(list, autoSave: true);
        ctx.Assignees.AddRange(list);
    }

    public async Task DeleteAssigneesAsync(SampleTrialContext ctx, IEnumerable<LaboratoryTaskIndicatorTrialAssignee> assignees)
    {
        var list = assignees.ToList();
        if (list.Count == 0) return;
        await _assigneeRepository.DeleteManyAsync(list, autoSave: true);
        var ids = list.Select(a => a.Id).ToHashSet();
        ctx.Assignees.RemoveAll(a => ids.Contains(a.Id));
    }

    public LaboratoryTaskIndicatorTrialAssignee NewAssignee(LaboratoryTaskIndicatorTrial trial, Guid userId) =>
        new(_guidGenerator.Create(), trial.LaboratoryTaskId, trial.LaboratoryTaskIndicatorId, trial.Id, userId, _currentUser.Id, _clock.Now)
        {
            BranchId = trial.BranchId
        };

    #endregion
}
