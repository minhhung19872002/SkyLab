import dayjs from "dayjs";
import type { ColumnOption } from "../../../../components/common/ColumnVisibilitySelector";
import { SampleTrialDto, SampleTrialStatus } from "../../../../types/laboratoryTask";
import {
  IndicatorTestingStatus,
  TestingDetailDto,
  TestingIndicatorDto,
  TestingSampleDto,
} from "../../../../types/testing";
import { buildSubParentIndex } from "../../../../utils/subIndicatorParent";

// ===== Cột bảng chỉ tiêu (ẩn/hiện qua ColumnVisibilitySelector ở phần tổng quan) =====

export const INDICATOR_COLUMN_OPTIONS: ColumnOption[] = [
  { key: "indicatorName", label: "Tên chỉ tiêu", disabled: true },
  { key: "method", label: "Phương pháp", disabled: true },
  { key: "unit", label: "ĐVT", disabled: true },
  { key: "standardName", label: "So với" },
  { key: "allowedLimit", label: "Giới hạn" },
  { key: "result", label: "Kết quả", disabled: true },
  { key: "progress", label: "Thực hiện", disabled: true },
  { key: "approvalDate", label: "Ngày duyệt", disabled: true },
  { key: "testingStatus", label: "Trạng thái", disabled: true },
];

export const DEFAULT_INDICATOR_VISIBLE_COLUMNS = INDICATOR_COLUMN_OPTIONS
  .filter((o) => o.disabled)
  .map((o) => o.key);

/** Cột bắt buộc luôn hiện; cột tuỳ chọn theo lựa chọn đã lưu (key cũ trong localStorage bị bỏ qua) */
export const isIndicatorColumnVisible = (key: string, visibleColumns: string[]) => {
  const option = INDICATOR_COLUMN_OPTIONS.find((o) => o.key === key);
  return !option || !!option.disabled || visibleColumns.includes(key);
};

// ===== Trạng thái mẫu thử theo góc nhìn TNV =====

export type TrialTnvState = "wait" | "todo" | "run" | "sent" | "ok" | "rej";

export const TNV_STATE_ORDER: TrialTnvState[] = ["wait", "todo", "run", "sent", "ok", "rej"];

export const TNV_STATE_META: Record<
  TrialTnvState,
  { label: string; bg: string; color: string; border: string }
> = {
  wait: { label: "Chờ phân công", bg: "#f9f0ff", color: "#531dab", border: "#d3adf7" },
  todo: { label: "Cần làm", bg: "#f5f5f5", color: "#595959", border: "#d9d9d9" },
  run: { label: "Đang TN", bg: "#e6f4ff", color: "#0958d9", border: "#91caff" },
  sent: { label: "Đã gửi KQ", bg: "#fff7e6", color: "#ad4e00", border: "#ffd591" },
  ok: { label: "Đã duyệt", bg: "#f6ffed", color: "#237804", border: "#b7eb8f" },
  rej: { label: "Bị từ chối", bg: "#fff1f0", color: "#cf1322", border: "#ffa39e" },
};

/** Chỉ tiêu chờ KH đồng ý đổi PP → mẫu thử "Chờ phân công" (không phải "Cần làm") */
export const getTrialTnvState = (
  trial: SampleTrialDto,
  indicator: Pick<TestingIndicatorDto, "testingStatus">,
): TrialTnvState => {
  if (indicator.testingStatus === IndicatorTestingStatus.AwaitingAssignment) return "wait";
  switch (trial.status) {
    case SampleTrialStatus.Approved:
      return "ok";
    case SampleTrialStatus.Rejected:
      return "rej";
    case SampleTrialStatus.Entered:
      return "sent";
    default:
      return trial.result?.trim() || trial.testDate ? "run" : "todo";
  }
};

// ===== Quyền thao tác trên mẫu thử =====

/** Có checkbox: BE cho sửa (gồm cả mẫu thử đã gửi KQ chờ duyệt → để "Gửi lại KQ") */
export const isTrialSelectable = (trial: SampleTrialDto, canPerformActions: boolean) =>
  canPerformActions && trial.canEdit;

/** Mở ô nhập: mẫu thử đã gửi KQ chỉ mở khi TNV bấm "Gửi lại KQ" */
export const isTrialInputEditable = (
  trial: SampleTrialDto,
  canPerformActions: boolean,
  reopened: boolean,
) =>
  isTrialSelectable(trial, canPerformActions) &&
  (trial.status !== SampleTrialStatus.Entered || reopened);

export const hasTrialValues = (trial: Pick<SampleTrialDto, "result" | "testDate">) =>
  !!trial.result?.trim() && !!trial.testDate;

export const isTrialSendable = (
  trial: SampleTrialDto,
  canPerformActions: boolean,
  reopened: boolean,
) => isTrialInputEditable(trial, canPerformActions, reopened) && hasTrialValues(trial);

/** Đã gửi KQ, chưa mở sửa → nút "Gửi lại KQ" */
export const isTrialReopenable = (
  trial: SampleTrialDto,
  canPerformActions: boolean,
  reopened: boolean,
) =>
  isTrialSelectable(trial, canPerformActions) &&
  trial.status === SampleTrialStatus.Entered &&
  !reopened;

/** QLCL trả lại → TNV không sửa được, chờ QLKT xử lý */
export const isTrialLockedByQuality = (trial: SampleTrialDto) =>
  trial.status === SampleTrialStatus.Rejected && trial.isRejectedByQuality;

// ===== Chỉ tiêu =====

/** Chỉ tiêu đổi được phương pháp — khớp guard của BE (Approved/CustomerCancelled) */
export const canBulkEditMethod = (ind: TestingIndicatorDto) =>
  ind.canEdit &&
  ind.testingStatus !== IndicatorTestingStatus.Done &&
  ind.testingStatus !== IndicatorTestingStatus.Cancelled;

/** KQ hiển thị ở dòng chỉ tiêu (BA): còn mẫu thử chưa có KQ → không hiển thị; đủ KQ → mẫu thử QLKT chọn, không chọn thì MAX */
export const getIndicatorResultTrial = (ind: TestingIndicatorDto): SampleTrialDto | undefined => {
  const trials = ind.trials ?? [];
  if (trials.length === 0 || trials.some((t) => !t.result?.trim())) return undefined;
  const trialId = ind.selectedResultTrialId ?? ind.maxResultTrialId;
  return trialId ? ind.trials?.find((t) => t.id === trialId) : undefined;
};

/** Ngày duyệt của dòng chỉ tiêu = ngày duyệt mẫu thử mới nhất */
export const getIndicatorApprovalDate = (ind: TestingIndicatorDto): string | undefined => {
  const dates = (ind.trials ?? []).map((t) => t.approvalDate).filter((d): d is string => !!d);
  if (dates.length === 0) return ind.completionDate;
  return dates.reduce((a, b) => (dayjs(a).isAfter(dayjs(b)) ? a : b));
};

/**
 * DTO chỉ tiêu trả về lẻ (đổi PP / ĐVT / không TN được) không kèm mẫu thử và canEdit
 * tính theo chỉ tiêu → giữ lại mẫu thử + quyền theo mẫu thử đang có.
 */
export const mergeIndicatorKeepTrials = (
  prev: TestingIndicatorDto,
  next: TestingIndicatorDto,
): TestingIndicatorDto => {
  if ((next.trials?.length ?? 0) > 0 || (prev.trials?.length ?? 0) === 0) return next;
  return {
    ...next,
    trials: prev.trials,
    selectedResultTrialId: next.selectedResultTrialId ?? prev.selectedResultTrialId,
    maxResultTrialId: next.maxResultTrialId ?? prev.maxResultTrialId,
    canEdit: prev.canEdit,
    canSubmit: prev.canSubmit,
    canCheckIn: prev.canCheckIn,
    technicianName: prev.technicianName,
  };
};

/** Thay các chỉ tiêu theo id; mẫu không đổi giữ nguyên reference để React.memo không render lại */
export const replaceIndicators = (
  detail: TestingDetailDto,
  updates: Map<string, TestingIndicatorDto>,
): TestingDetailDto => {
  if (updates.size === 0) return detail;
  let changed = false;
  const samples = detail.samples.map((sample) => {
    if (!sample.indicators.some((ind) => updates.has(ind.id))) return sample;
    changed = true;
    return {
      ...sample,
      indicators: sample.indicators.map((ind) => {
        const next = updates.get(ind.id);
        return next ? mergeIndicatorKeepTrials(ind, next) : ind;
      }),
    };
  });
  return changed ? { ...detail, samples } : detail;
};

export type TrialValues = Pick<SampleTrialDto, "result" | "testDate" | "note">;

/** Ghi đè giá trị mẫu thử (lạc quan, trước khi server trả về) */
export const applyTrialValues = (
  detail: TestingDetailDto,
  values: Map<string, TrialValues>,
): TestingDetailDto => {
  if (values.size === 0) return detail;
  let changed = false;
  const samples = detail.samples.map((sample) => {
    const hit = sample.indicators.some((ind) => ind.trials?.some((t) => values.has(t.id)));
    if (!hit) return sample;
    changed = true;
    return {
      ...sample,
      indicators: sample.indicators.map((ind) =>
        ind.trials?.some((t) => values.has(t.id))
          ? {
              ...ind,
              trials: ind.trials.map((t) => {
                const v = values.get(t.id);
                return v ? { ...t, ...v } : t;
              }),
            }
          : ind,
      ),
    };
  });
  return changed ? { ...detail, samples } : detail;
};

export interface TrialLocation {
  sample: TestingSampleDto;
  indicator: TestingIndicatorDto;
  trial: SampleTrialDto;
}

/** trialId → (mẫu, chỉ tiêu, mẫu thử) */
export const indexTrials = (detail: TestingDetailDto | null) => {
  const map = new Map<string, TrialLocation>();
  detail?.samples.forEach((sample) =>
    sample.indicators.forEach((indicator) =>
      indicator.trials?.forEach((trial) => map.set(trial.id, { sample, indicator, trial })),
    ),
  );
  return map;
};

/** Tất cả mẫu thử của 1 mẫu (bỏ qua dòng cha combo — không có mẫu thử) */
export const sampleTrials = (sample: TestingSampleDto) =>
  sample.indicators.flatMap((ind) => ind.trials ?? []);

// ===== Nhóm cha – con để hiển thị dạng cây =====

export interface ProcessedIndicator extends TestingIndicatorDto {
  /** Dòng cha có chỉ tiêu phụ → chỉ hiển thị tên + PP, không có mẫu thử */
  _isParentWithChildren: boolean;
  _isSubIndicator: boolean;
  _isLastSubIndicator: boolean;
  /** Chỉ tiêu phụ nằm trong nhóm của dòng cha (không phải mồ côi) */
  _parentRowId?: string;
  /** Chỉ tiêu phụ của dòng cha (chỉ có ở dòng cha) */
  _subs?: TestingIndicatorDto[];
}

const STATUS_PRIORITY: Record<IndicatorTestingStatus, number> = {
  [IndicatorTestingStatus.Rejected]: 0,
  [IndicatorTestingStatus.CannotTest]: 1,
  [IndicatorTestingStatus.PendingApproval]: 2,
  [IndicatorTestingStatus.Testing]: 3,
  [IndicatorTestingStatus.Todo]: 4,
  [IndicatorTestingStatus.AwaitingAssignment]: 5,
  [IndicatorTestingStatus.Done]: 6,
  [IndicatorTestingStatus.Cancelled]: 7,
};

/**
 * Dòng cha + chỉ tiêu phụ ngay bên dưới (sub mồ côi để cuối).
 * Nhóm sắp theo trạng thái cần xử lý trước (bị từ chối → … → chờ phân công → đã duyệt → huỷ).
 */
export const processIndicatorsForDisplay = (indicators: TestingIndicatorDto[]): ProcessedIndicator[] => {
  const parents = indicators.filter((ind) => !ind.parentIndicatorId);
  const subs = indicators.filter((ind) => ind.parentIndicatorId);
  const parentBySubId = buildSubParentIndex(indicators, { matchSample: false }).displayParentBySubId;

  const groups: ProcessedIndicator[][] = parents.map((parent) => {
    const children = subs.filter((sub) => parentBySubId[sub.id] === parent.id);
    const group: ProcessedIndicator[] = [
      {
        ...parent,
        _isParentWithChildren: children.length > 0,
        _isSubIndicator: false,
        _isLastSubIndicator: false,
        _subs: children.length > 0 ? children : undefined,
      },
    ];
    children.forEach((child, idx) =>
      group.push({
        ...child,
        _isParentWithChildren: false,
        _isSubIndicator: true,
        _isLastSubIndicator: idx === children.length - 1,
        _parentRowId: parent.id,
      }),
    );
    return group;
  });

  // Nhóm cha combo: lấy trạng thái ưu tiên cao nhất trong các con
  const groupPriority = (group: ProcessedIndicator[]) =>
    Math.min(
      ...(group.length > 1 ? group.slice(1) : group).map(
        (ind) => STATUS_PRIORITY[ind.testingStatus] ?? 99,
      ),
    );
  const sorted = groups
    .map((group, idx) => ({ group, idx, priority: groupPriority(group) }))
    .sort((a, b) => a.priority - b.priority || a.idx - b.idx)
    .flatMap((g) => g.group);

  subs
    .filter((sub) => !parentBySubId[sub.id])
    .forEach((sub) =>
      sorted.push({
        ...sub,
        _isParentWithChildren: false,
        _isSubIndicator: true,
        _isLastSubIndicator: true,
      }),
    );
  return sorted;
};

/** Dòng cha combo (có chỉ tiêu phụ hiển thị bên dưới) + sub → dòng cha — cùng logic processIndicatorsForDisplay */
export const getDisplayParents = (indicators: TestingIndicatorDto[]) => {
  const parentBySubId = buildSubParentIndex(indicators, { matchSample: false }).displayParentBySubId;
  const parentIds = new Set(Object.values(parentBySubId).filter(Boolean));
  return { parentBySubId, parentIds };
};

/** Số chỉ tiêu (không tính dòng cha combo) */
export const countLeafIndicators = (samples: TestingSampleDto[]) =>
  samples.reduce((acc, sample) => {
    const { parentIds } = getDisplayParents(sample.indicators);
    return acc + sample.indicators.filter((ind) => !parentIds.has(ind.id)).length;
  }, 0);

/** Mẫu thử của 1 dòng (dòng cha combo = mẫu thử của các con) */
export const rowTrials = (row: ProcessedIndicator): SampleTrialDto[] =>
  row._isParentWithChildren
    ? (row._subs ?? []).flatMap((sub) => sub.trials ?? [])
    : row.trials ?? [];

export const formatDateTime = (d?: string) => (d ? dayjs(d).format("DD/MM/YYYY HH:mm") : "");
/**
 * Ngày TN là ngày thuần (không giờ): BE trả kèm offset (vd 2026-12-16T00:00:00+07:00) → cắt lấy YYYY-MM-DD,
 * tránh lệch ngày khi trình duyệt / server khác múi giờ.
 */
export const toDateOnly = (d?: string | null): string | undefined =>
  d ? (/^\d{4}-\d{2}-\d{2}/.test(d) ? d.slice(0, 10) : d) : undefined;

export const formatDateOnly = (d?: string) => (d ? dayjs(toDateOnly(d)).format("DD/MM/YYYY") : "");
