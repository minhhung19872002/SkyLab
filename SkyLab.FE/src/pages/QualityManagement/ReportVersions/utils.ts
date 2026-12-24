import {
  ReportVersionChangeType,
  ReportVersionDto,
  ReportVersionFileDto,
  ReportVersionLogAction,
  ReportVersionStatus,
} from "../../../types/reportVersion";

export type ReportVersionFilter = "all" | ReportVersionStatus;

export const REPORT_VERSION_STATUS_LABELS: Record<ReportVersionStatus, string> = {
  [ReportVersionStatus.Active]: "Đang hiệu lực",
  [ReportVersionStatus.PendingDestruction]: "Chờ tiêu hủy",
  [ReportVersionStatus.Destroyed]: "Đã tiêu hủy",
};

/** Màu cho StatusTag */
export const REPORT_VERSION_STATUS_COLORS: Record<ReportVersionStatus, string> = {
  [ReportVersionStatus.Active]: "success",
  [ReportVersionStatus.PendingDestruction]: "error",
  [ReportVersionStatus.Destroyed]: "default",
};

export const REPORT_VERSION_LOG_LABELS: Record<ReportVersionLogAction, string> = {
  [ReportVersionLogAction.Created]: "In kết quả (tạo phiên bản)",
  [ReportVersionLogAction.LegacyCreated]: "Ghi nhận bản in cũ",
  [ReportVersionLogAction.Reprinted]: "In lại",
  [ReportVersionLogAction.MarkedPendingDestruction]: "Chuyển Chờ tiêu hủy",
  [ReportVersionLogAction.Destroyed]: "Tiêu hủy",
  [ReportVersionLogAction.Edited]: "Chỉnh sửa file",
};

export const REPORT_VERSION_LOG_COLORS: Record<ReportVersionLogAction, string> = {
  [ReportVersionLogAction.Created]: "blue",
  [ReportVersionLogAction.LegacyCreated]: "gray",
  [ReportVersionLogAction.Reprinted]: "green",
  [ReportVersionLogAction.MarkedPendingDestruction]: "orange",
  [ReportVersionLogAction.Destroyed]: "red",
  [ReportVersionLogAction.Edited]: "purple",
};

export const REPORT_VERSION_CHANGE_LABELS: Record<ReportVersionChangeType, string> = {
  SampleAdded: "Thêm mẫu",
  SampleRemoved: "Không có trong bản này",
  IndicatorAdded: "Thêm chỉ tiêu",
  IndicatorRemoved: "Bỏ chỉ tiêu",
  FieldChanged: "Thay đổi",
  SettingChanged: "Cấu hình in",
};

export const REPORT_VERSION_CHANGE_COLORS: Record<ReportVersionChangeType, string> = {
  SampleAdded: "success",
  SampleRemoved: "default",
  IndicatorAdded: "success",
  IndicatorRemoved: "error",
  FieldChanged: "processing",
  SettingChanged: "warning",
};

/** Màu tag phiên bản trong nhật ký — xoay vòng theo số phiên bản, các phiên bản liền nhau luôn khác màu. */
const VERSION_TAG_COLORS = ["blue", "green", "purple", "gold", "cyan", "magenta", "geekblue", "volcano", "lime", "orange"];

export const getVersionTagColor = (versionNumber: number): string =>
  VERSION_TAG_COLORS[(Math.max(versionNumber, 1) - 1) % VERSION_TAG_COLORS.length];

/** Mã báo cáo (số phiếu) = mã phiên bản bỏ hậu tố "-Vn". */
export const getReportCode = (versionCode?: string): string => (versionCode ?? "").replace(/-V\d+$/, "");

export const filterReportVersions = (
  items: ReportVersionDto[],
  filter: ReportVersionFilter,
): ReportVersionDto[] => (filter === "all" ? items : items.filter((v) => v.status === filter));

/** Lý do không In lại được — null = in được */
export const getReprintDisabledReason = (version: ReportVersionDto): string | null => {
  if (version.status !== ReportVersionStatus.Active) return "Chỉ In lại được phiên bản đang hiệu lực";
  if (version.isLegacy) {
    return "Bản in trước khi có quản lý phiên bản, không có file lưu để In lại. Bấm \"In kết quả\" để tạo phiên bản mới.";
  }
  if (!version.canReprint) return "Phiên bản không có file lưu để In lại";
  return null;
};

export const formatVersionSamples = (version: ReportVersionDto): string =>
  version.samples.map((s) => s.sampleCode).filter(Boolean).join(", ");

/** File sẽ được trả về khi In lại với các mẫu đã chọn (cùng quy tắc với BE: file có ít nhất 1 mẫu được chọn). */
export const getReprintFiles = (
  version: ReportVersionDto,
  selectedSampleIds: string[],
): ReportVersionFileDto[] => {
  if (selectedSampleIds.length === version.samples.length) return version.files;
  const selected = new Set(selectedSampleIds);
  return version.files.filter((f) => f.sampleIds.some((id) => selected.has(id)));
};
