import { QualityManagementIndicatorDto } from "../../../types/qualityManagement";
import { IndicatorApprovalStatus } from "../../../types/laboratoryTask";
import { buildSubParentIndex } from "../../../utils/subIndicatorParent";

/**
 * Trạng thái báo cáo của chỉ tiêu ở trang Chi tiết QLCL.
 * BA: bảng chỉ hiện chỉ tiêu đã tới bước "Chờ duyệt KQ" (bên QLCV) trở đi;
 * chỉ tiêu chưa có KQ / đang TN / bị từ chối KQ / huỷ → ẩn.
 */
export enum ReportStatus {
  WaitingApproval = "waitingApproval", // KTV đã gửi KQ, QLKT chưa duyệt
  NotIssued = "notIssued", // QLKT đã duyệt (tự gửi QLCL), chưa in
  Issued = "issued", // Đã in
}

export const ReportStatusLabels: Record<ReportStatus, string> = {
  [ReportStatus.WaitingApproval]: "Chờ duyệt KQ",
  [ReportStatus.NotIssued]: "Chưa phát hành",
  [ReportStatus.Issued]: "Đã phát hành",
};

export const ReportStatusColors: Record<ReportStatus, string> = {
  [ReportStatus.WaitingApproval]: "warning",
  [ReportStatus.NotIssued]: "default",
  [ReportStatus.Issued]: "success",
};

/** null = chưa tới bước chờ duyệt KQ → không hiện trong bảng. */
export const getReportStatus = (
  indicator: QualityManagementIndicatorDto,
): ReportStatus | null => {
  // Ưu tiên trạng thái QLCV hiện tại: chỉ tiêu mở lại sau khi in, KTV gửi lại KQ → đang chờ QLKT duyệt
  if (indicator.indicatorApprovalStatus === IndicatorApprovalStatus.Entered) {
    return ReportStatus.WaitingApproval;
  }
  if (indicator.isPrinted) return ReportStatus.Issued;
  if (indicator.indicatorApprovalStatus === IndicatorApprovalStatus.Approved) {
    return ReportStatus.NotIssued;
  }
  return null;
};

/**
 * Lọc chỉ tiêu hiện trong bảng. Dòng cha có chỉ tiêu phụ chỉ là dòng nhóm →
 * hiện khi còn ít nhất 1 chỉ tiêu phụ được hiện.
 */
export const filterReportVisibleIndicators = (
  indicators: QualityManagementIndicatorDto[],
): QualityManagementIndicatorDto[] => {
  const index = buildSubParentIndex(indicators);
  const isGroupRow = (ind: QualityManagementIndicatorDto) =>
    !ind.parentIndicatorId && index.hasSubs(ind.id);
  const visibleIds = new Set(
    indicators
      .filter((ind) => !isGroupRow(ind) && getReportStatus(ind) !== null)
      .map((ind) => ind.id),
  );
  return indicators.filter((ind) =>
    isGroupRow(ind)
      ? index.subsOf(ind.id).some((sub) => visibleIds.has(sub.id))
      : visibleIds.has(ind.id),
  );
};

export interface ReportStatusCounts {
  waitingApprovalCount: number;
  notIssuedCount: number;
  issuedCount: number;
}

/** Đếm theo chỉ tiêu phụ: bỏ dòng cha có con (chỉ là dòng nhóm). */
export const countReportStatuses = (
  indicators: QualityManagementIndicatorDto[],
): ReportStatusCounts => {
  const index = buildSubParentIndex(indicators);
  const counts: ReportStatusCounts = {
    waitingApprovalCount: 0,
    notIssuedCount: 0,
    issuedCount: 0,
  };
  indicators.forEach((ind) => {
    if (!ind.parentIndicatorId && index.hasSubs(ind.id)) return;
    const status = getReportStatus(ind);
    if (status === ReportStatus.WaitingApproval) counts.waitingApprovalCount++;
    else if (status === ReportStatus.NotIssued) counts.notIssuedCount++;
    else if (status === ReportStatus.Issued) counts.issuedCount++;
  });
  return counts;
};
