import dayjs from "dayjs";
import {
  IndicatorApprovalStatus,
  LaboratoryTaskDto,
  LaboratoryTaskIndicatorDto,
  LaboratoryTaskStatus,
  SampleStatus,
} from "../../types/laboratoryTask";
import { TestRequestStatus } from "../../types/testRequest";

/** Số ngày trước "Ngày YC xong" bắt đầu cảnh báo trễ (BA) */
export const DEADLINE_WARNING_DAYS = 7;

/**
 * Các trạng thái còn đang xử lý cần cảnh báo trễ hạn (BA):
 * Đánh giá thử nghiệm | Cần phân công công việc | Đang thử nghiệm | Chờ duyệt
 */
const DEADLINE_WARNING_STATUSES = new Set<LaboratoryTaskStatus>([
  LaboratoryTaskStatus.UnderEvaluation,
  LaboratoryTaskStatus.PartialAccepted, // label "Cần phân công công việc"
  LaboratoryTaskStatus.FullyAccepted, // label "Cần phân công công việc"
  LaboratoryTaskStatus.InProgress,
  LaboratoryTaskStatus.WaitingApproval,
]);

/**
 * Task sắp/đã trễ hạn: trạng thái thuộc 4 trạng thái BA và hôm nay cách "Ngày YC xong" ≤ 7 ngày
 * (tính theo ngày lịch, gồm cả đã quá hạn). Phiếu YC đã hủy không cảnh báo.
 */
export const isTaskNearDeadline = (
  record: Pick<LaboratoryTaskDto, "status" | "requestCompletionDate" | "testRequestStatus">,
): boolean => {
  if (!record.requestCompletionDate) return false;
  if (record.testRequestStatus === TestRequestStatus.Cancelled) return false;
  if (!DEADLINE_WARNING_STATUSES.has(record.status)) return false;

  const daysRemaining = dayjs(record.requestCompletionDate)
    .startOf("day")
    .diff(dayjs().startOf("day"), "day");
  return daysRemaining <= DEADLINE_WARNING_DAYS;
};

export type IndicatorSelectionMode = "approval" | "assignment";

/**
 * notStarted/assigned/pendingApproval → chọn để giao việc (cho phép giao chỉ tiêu chưa assign
 * ngay cả khi mẫu có chỉ tiêu đang chờ duyệt); còn lại → chọn để duyệt/từ chối.
 */
export const getIndicatorSelectionMode = (
  sampleStatus?: SampleStatus,
): IndicatorSelectionMode =>
  sampleStatus === "notStarted" ||
  sampleStatus === "assigned" ||
  sampleStatus === "pendingApproval"
    ? "assignment"
    : "approval";

/** Chỉ tiêu có được tick chọn cho thao tác hàng loạt không (theo trạng thái) */
export const isIndicatorSelectable = (
  indicator: Pick<LaboratoryTaskIndicatorDto, "approvalStatus">,
  mode: IndicatorSelectionMode,
): boolean => {
  const status = indicator.approvalStatus;
  if (mode === "assignment") {
    // AcceptedForTesting, Entered, MethodChanged (đã đổi PP, cần giao lại KTV)
    return (
      status === IndicatorApprovalStatus.AcceptedForTesting ||
      status === IndicatorApprovalStatus.Entered ||
      status === IndicatorApprovalStatus.MethodChanged
    );
  }
  return (
    status !== IndicatorApprovalStatus.Approved &&
    status !== IndicatorApprovalStatus.CustomerCancelled &&
    status !== IndicatorApprovalStatus.Pending
  );
};
