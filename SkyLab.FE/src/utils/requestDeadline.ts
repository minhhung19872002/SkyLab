import dayjs from "dayjs";
import type { CSSProperties } from "react";
import { IndicatorApprovalStatus } from "../types/laboratoryTask";
import type { SampleAssignmentLogDto } from "../types/qualityManagement";
import { TestRequestStatus } from "../types/testRequest";

/** BA TIHE_3011: "Sổ nhận mẫu giao việc" cảnh báo khi còn ≤ 14 ngày tới "Ngày YC xong" (gồm cả đã quá hạn). */
export const SAMPLE_LOG_DEADLINE_WARNING_DAYS = 14;

/** Chữ đỏ đậm cho Số hợp đồng / Mã số mẫu sắp tới hạn hoặc trễ hạn. */
export const DEADLINE_TEXT_STYLE: CSSProperties = { color: "#cf1322", fontWeight: 700 };

/** Số ngày lịch từ hôm nay tới hạn (âm = đã quá hạn), null nếu không có hạn. */
export const daysUntilDeadline = (deadline?: string | null): number | null => {
  if (!deadline) return null;
  return dayjs(deadline).startOf("day").diff(dayjs().startOf("day"), "day");
};

export const describeDeadline = (days: number): string => {
  if (days < 0) return `Trễ hạn ${-days} ngày`;
  if (days === 0) return "Hết hạn hôm nay";
  return `Còn ${days} ngày tới hạn`;
};

const TERMINAL_INDICATOR_STATUSES = new Set<IndicatorApprovalStatus>([
  IndicatorApprovalStatus.CustomerCancelled,
  IndicatorApprovalStatus.TestingRejected,
  IndicatorApprovalStatus.CannotTest,
]);

/** Dòng sẽ không bao giờ phải trả kết quả nữa (đã xong / đã hủy) → không cảnh báo hạn. */
export const isSampleLogRowClosed = (row: SampleAssignmentLogDto): boolean =>
  row.isReportPublished ||
  row.testRequestStatus === TestRequestStatus.Completed ||
  row.testRequestStatus === TestRequestStatus.Cancelled ||
  TERMINAL_INDICATOR_STATUSES.has(row.indicatorApprovalStatus);

/**
 * Số ngày còn lại nếu dòng đang trong vùng cảnh báo (≤ 14 ngày hoặc quá hạn), ngược lại null.
 * `isDone` là điều kiện "đã xong" riêng của từng trang (vd /testings: QLKT đã duyệt).
 */
export const getSampleLogDeadlineDays = (
  row: SampleAssignmentLogDto,
  isDone = false,
): number | null => {
  if (isDone || isSampleLogRowClosed(row)) return null;
  const days = daysUntilDeadline(row.requestCompletionDate);
  return days !== null && days <= SAMPLE_LOG_DEADLINE_WARNING_DAYS ? days : null;
};

/** Hạn gần nhất (số ngày nhỏ nhất) của các dòng đang cảnh báo, gom theo khóa nhóm (Số HĐ / mẫu). */
export const nearestDeadlineByGroup = <T>(
  rows: T[],
  deadlineDaysOf: (row: T, index: number) => number | null,
  groupKeyOf: (row: T) => string,
): Map<string, number> => {
  const nearest = new Map<string, number>();
  for (const [index, row] of rows.entries()) {
    const days = deadlineDaysOf(row, index);
    if (days === null) continue;
    const key = groupKeyOf(row);
    const current = nearest.get(key);
    if (current === undefined || days < current) nearest.set(key, days);
  }
  return nearest;
};
