import dayjs from "dayjs";
import {
  IndicatorApprovalStatus,
  LaboratoryTaskIndicatorDto,
  SampleTrialDto,
  SampleTrialProgress,
  SampleTrialStatus,
  UserLookupDto,
} from "../../../../types/laboratoryTask";

/** Màu + nhãn trạng thái thực hiện mẫu thử (cột "Thực hiện" ở QLCV) */
export const TRIAL_PROGRESS_META: Record<
  SampleTrialProgress,
  { label: string; color: string; bg: string }
> = {
  [SampleTrialProgress.Submitted]: { label: "Gửi KQ", color: "#389e0d", bg: "#f6ffed" },
  [SampleTrialProgress.InProgress]: { label: "Đang TN", color: "#096dd9", bg: "#e6f7ff" },
  [SampleTrialProgress.NotStarted]: { label: "Chưa TN", color: "#595959", bg: "#fafafa" },
  [SampleTrialProgress.NotAssigned]: { label: "Chưa phân công", color: "#ad4e00", bg: "#fff7e6" },
};

/** Thứ tự hiển thị: Gửi KQ → Đang TN → Chưa TN → Chưa phân công */
export const TRIAL_PROGRESS_ORDER: SampleTrialProgress[] = [
  SampleTrialProgress.Submitted,
  SampleTrialProgress.InProgress,
  SampleTrialProgress.NotStarted,
  SampleTrialProgress.NotAssigned,
];

export const countTrialProgress = (trials: SampleTrialDto[] | undefined) => {
  const counts: Record<SampleTrialProgress, number> = {
    [SampleTrialProgress.NotAssigned]: 0,
    [SampleTrialProgress.NotStarted]: 0,
    [SampleTrialProgress.InProgress]: 0,
    [SampleTrialProgress.Submitted]: 0,
  };
  (trials ?? []).forEach((t) => {
    counts[t.progress] = (counts[t.progress] ?? 0) + 1;
  });
  return counts;
};

/** Trạng thái chỉ tiêu còn cho phép phân công mẫu thử (khớp BE IsIndicatorOpen + trạng thái giao việc) */
const ASSIGNABLE_INDICATOR_STATUSES = new Set<IndicatorApprovalStatus>([
  IndicatorApprovalStatus.AcceptedForTesting,
  IndicatorApprovalStatus.Entered,
  IndicatorApprovalStatus.Rejected,
  IndicatorApprovalStatus.MethodChanged,
]);

export const isIndicatorTrialAssignable = (ind: LaboratoryTaskIndicatorDto) =>
  ASSIGNABLE_INDICATOR_STATUSES.has(ind.approvalStatus) && !ind.isSentToQuality;

/** Mẫu thử còn phân công được (khớp BE): chưa gửi KQ, hoặc bị từ chối (QLKT hoặc QLCL trả về) */
export const isTrialAssignable = (ind: LaboratoryTaskIndicatorDto, trial: SampleTrialDto) =>
  isIndicatorTrialAssignable(ind) &&
  (trial.status === SampleTrialStatus.Pending || trial.status === SampleTrialStatus.Rejected);

export interface TrialSelectionPermissions {
  canAssign: boolean;
  canApprove: boolean;
}

/** Mẫu thử có checkbox: phân công được, hoặc duyệt / từ chối được */
export const isTrialSelectable = (
  ind: LaboratoryTaskIndicatorDto,
  trial: SampleTrialDto,
  perms: TrialSelectionPermissions,
) =>
  (perms.canAssign && isTrialAssignable(ind, trial)) ||
  (perms.canApprove &&
    (trial.canApprove || (trial.canReject && trial.status !== SampleTrialStatus.Approved)));

/** Mẫu thử đã có dữ liệu thử nghiệm → bỏ người thực hiện phải ghi lý do */
export const trialHasTestingData = (trial: SampleTrialDto) =>
  !!trial.result?.trim() || !!trial.testDate || trial.status !== SampleTrialStatus.Pending;

/** Có thể duyệt (TNV đã gửi KQ, không phải mẫu QLCL trả về) */
export const isTrialApprovable = (trial: SampleTrialDto) =>
  trial.canApprove && !trial.isRejectedByQuality;

/** QLCL trả về → QLKT sửa PP/ĐVT rồi "Gửi QLCL" lại */
export const isTrialResendable = (trial: SampleTrialDto) =>
  trial.canApprove && trial.isRejectedByQuality;

export const isTrialRejectable = (trial: SampleTrialDto) =>
  trial.canReject && trial.status !== SampleTrialStatus.Approved;

/** Ngày duyệt của dòng chỉ tiêu = ngày duyệt mẫu thử mới nhất */
export const getLatestTrialApprovalDate = (ind: LaboratoryTaskIndicatorDto): string | undefined => {
  const dates = (ind.trials ?? [])
    .map((t) => t.approvalDate)
    .filter((d): d is string => !!d);
  if (dates.length === 0) return ind.approvalDate;
  return dates.reduce((a, b) => (dayjs(a).isAfter(dayjs(b)) ? a : b));
};

/**
 * DTO chỉ tiêu trả về lẻ (đổi PP, chọn KQ...) không kèm danh sách mẫu thử →
 * giữ lại mẫu thử đang có khi merge vào state.
 */
export const mergeIndicatorKeepTrials = (
  prev: LaboratoryTaskIndicatorDto,
  next: LaboratoryTaskIndicatorDto | undefined,
): LaboratoryTaskIndicatorDto => {
  if (!next) return prev;
  if (next.trials && next.trials.length > 0) return next;
  return {
    ...next,
    trials: prev.trials,
    maxResultTrialId: next.maxResultTrialId ?? prev.maxResultTrialId,
    takenSampleCount: next.takenSampleCount ?? prev.takenSampleCount,
  };
};

export const stripDiacritics = (s: string) =>
  s
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .toLowerCase();

export const userLabel = (u: UserLookupDto) => u.displayName || u.userName;

export const trialLabel = (trial: SampleTrialDto) => `Mẫu thử ${trial.trialNo}`;

/** Tên người thực hiện: ưu tiên tên trong danh sách KTV, fallback tên BE trả về */
export const assigneeName = (
  userId: string,
  fallback: string | undefined,
  technicians: UserLookupDto[],
) => {
  const t = technicians.find((x) => x.id === userId);
  return t ? userLabel(t) : fallback || "—";
};

export const formatDateTime = (d?: string) => (d ? dayjs(d).format("DD/MM/YYYY HH:mm") : "");
export const formatDateOnly = (d?: string) => (d ? dayjs(d).format("DD/MM/YYYY") : "");
