import dayjs from "dayjs";
import { PERMISSIONS } from "../../../constants/permissionMapping";
import { authService } from "../../../services/authService";
import { fileService } from "../../../services/fileService";
import {
  SamplingTicketDisplayStatus,
  SamplingTicketLogAction,
  SamplingTicketLogDto,
  SamplingTicketStatsDto,
  SamplingTicketStatus,
} from "../../../types/samplingTicket";

export interface StatusMeta {
  label: string;
  /** Nền / viền / chữ nhạt — dùng cho sự kiện trên lịch */
  background: string;
  border: string;
  color: string;
  /** Màu StatusTag của hệ thống (components/common/statusColors) */
  tagColor: string;
  /** Màu số trên thẻ thống kê */
  statColor: string;
  /** Icon (bootstrap-icons) + lớp màu nền icon trong Dashboard.css */
  icon: string;
  iconTone: string;
}

/** Chờ duyệt vàng, trễ hạn đỏ, chưa lấy xanh dương, đã lấy xanh lá, từ chối cam đỏ */
export const DISPLAY_STATUS_META: Record<SamplingTicketDisplayStatus, StatusMeta> = {
  [SamplingTicketDisplayStatus.PendingApproval]: {
    label: "Chờ duyệt",
    background: "#fffbe6",
    border: "#ffe58f",
    color: "#d46b08",
    tagColor: "warning",
    statColor: "#FAAD14",
    icon: "hourglass-split",
    iconTone: "late",
  },
  [SamplingTicketDisplayStatus.Rejected]: {
    label: "Từ chối",
    background: "#fff2e8",
    border: "#ffbb96",
    color: "#d4380d",
    tagColor: "volcano",
    statColor: "#FA541C",
    icon: "x-circle",
    iconTone: "orange",
  },
  [SamplingTicketDisplayStatus.NotSampled]: {
    label: "Chưa lấy mẫu",
    background: "#e6f4ff",
    border: "#91caff",
    color: "#0958d9",
    tagColor: "blue",
    statColor: "#096DD9",
    icon: "clipboard",
    iconTone: "blue",
  },
  [SamplingTicketDisplayStatus.Overdue]: {
    label: "Trễ hạn",
    background: "#fff1f0",
    border: "#ffa39e",
    color: "#cf1322",
    tagColor: "error",
    statColor: "#F5222D",
    icon: "exclamation-triangle",
    iconTone: "red",
  },
  [SamplingTicketDisplayStatus.Sampled]: {
    label: "Đã lấy mẫu",
    background: "#f6ffed",
    border: "#b7eb8f",
    color: "#389e0d",
    tagColor: "success",
    statColor: "#52C41A",
    icon: "clipboard-check",
    iconTone: "green",
  },
};

/** Thứ tự các thẻ thống kê / bộ lọc */
export const STATUS_FILTERS: { key: string; label: string; status?: SamplingTicketDisplayStatus }[] = [
  { key: "all", label: "Tất cả" },
  { key: "cho", label: "Chờ duyệt", status: SamplingTicketDisplayStatus.PendingApproval },
  { key: "tre", label: "Trễ hạn", status: SamplingTicketDisplayStatus.Overdue },
  { key: "chua", label: "Chưa lấy mẫu", status: SamplingTicketDisplayStatus.NotSampled },
  { key: "xong", label: "Đã lấy mẫu", status: SamplingTicketDisplayStatus.Sampled },
  { key: "tuchoi", label: "Từ chối", status: SamplingTicketDisplayStatus.Rejected },
];

export const STATUS_OPTIONS = STATUS_FILTERS.filter((f) => f.status !== undefined).map((f) => ({
  value: f.status as SamplingTicketDisplayStatus,
  label: f.label,
}));

export const SORT_OPTIONS = [
  { value: "", label: "Ngày hẹn gần nhất" },
  { value: "appointmentDate desc", label: "Ngày hẹn xa nhất" },
  { value: "creationTime desc", label: "Mới tạo gần đây" },
  { value: "ticketNumber asc", label: "Số phiếu A → Z" },
];

export const toDisplayStatus = (
  status: SamplingTicketStatus,
  appointmentDate?: string
): SamplingTicketDisplayStatus => {
  if (status === SamplingTicketStatus.NotSampled && appointmentDate) {
    if (dayjs(appointmentDate).startOf("day").isBefore(dayjs().startOf("day"))) {
      return SamplingTicketDisplayStatus.Overdue;
    }
  }
  return status as unknown as SamplingTicketDisplayStatus;
};

export const isOverdue = (s: SamplingTicketDisplayStatus) => s === SamplingTicketDisplayStatus.Overdue;

/** iPad (màn cảm ứng 768–1366px, cả dọc lẫn ngang) dùng giao diện cảm ứng như mobile */
export const TOUCH_TABLET_QUERY = "(pointer: coarse) and (min-width: 768px) and (max-width: 1366px)";

export const fmtDate = (v?: string | null) => (v ? dayjs(v).format("DD/MM/YYYY") : "—");
export const fmtDateTime = (v?: string | null) => (v ? dayjs(v).format("DD/MM/YYYY HH:mm") : "—");

/** Ngày gửi lên API dạng yyyy-MM-dd (không kèm múi giờ) */
export const toApiDate = (d: dayjs.Dayjs) => d.format("YYYY-MM-DD");
/** Thời điểm gửi lên API theo giờ địa phương (server dùng Clock Local) */
export const toApiDateTime = (d: dayjs.Dayjs) => d.format("YYYY-MM-DDTHH:mm:ss");

export const imageUrl = (fileId: string) => fileService.getFileUrl(fileId);

const ACTION_TEXT: Record<SamplingTicketLogAction, string> = {
  [SamplingTicketLogAction.Created]: "Tạo phiếu lấy mẫu và gửi duyệt",
  [SamplingTicketLogAction.Updated]: "Cập nhật phiếu lấy mẫu",
  [SamplingTicketLogAction.Resubmitted]: "Chỉnh sửa và gửi duyệt lại",
  [SamplingTicketLogAction.Approved]: "Phê duyệt phiếu lấy mẫu",
  [SamplingTicketLogAction.Rejected]: "Từ chối phiếu lấy mẫu",
  [SamplingTicketLogAction.SampleTaken]: "Xác nhận lấy mẫu",
  [SamplingTicketLogAction.SampleReverted]: "Sửa lại mẫu đã lấy",
  [SamplingTicketLogAction.Completed]: "Hoàn tất lấy mẫu",
};

/** Nội dung 1 dòng lịch sử: ưu tiên ghi chú chi tiết server ghi (vd "Lấy mẫu 261001/01, tải 2 hình ảnh") */
export const logText = (log: SamplingTicketLogDto) => {
  const base = ACTION_TEXT[log.action] ?? "Cập nhật";
  if (!log.note) return base;
  if (log.action === SamplingTicketLogAction.Rejected) return `${base}. Lý do: ${log.note}`;
  return log.note;
};

export const LOG_DOT_COLOR: Record<SamplingTicketLogAction, string> = {
  [SamplingTicketLogAction.Created]: "#096dd9",
  [SamplingTicketLogAction.Updated]: "#096dd9",
  [SamplingTicketLogAction.Resubmitted]: "#096dd9",
  [SamplingTicketLogAction.Approved]: "#52c41a",
  [SamplingTicketLogAction.Rejected]: "#cf1322",
  [SamplingTicketLogAction.SampleTaken]: "#52c41a",
  [SamplingTicketLogAction.SampleReverted]: "#faad14",
  [SamplingTicketLogAction.Completed]: "#389e0d",
};

/** Lấy message lỗi từ response ABP */
export const apiErrorMessage = (err: unknown, fallback: string) => {
  const e = err as { response?: { data?: { error?: { message?: string; details?: string } } } };
  return e?.response?.data?.error?.message || fallback;
};

export interface SamplingTicketPermissions {
  canCreate: boolean;
  canEdit: boolean;
  canDelete: boolean;
  canApprove: boolean;
  canSample: boolean;
  canExport: boolean;
}

/** Quyền thao tác phiếu lấy mẫu của user hiện tại */
export const getSamplingPermissions = (): SamplingTicketPermissions => ({
  canCreate: authService.hasPermission(PERMISSIONS.SamplingTickets.Create),
  canEdit: authService.hasPermission(PERMISSIONS.SamplingTickets.Edit),
  canDelete: authService.hasPermission(PERMISSIONS.SamplingTickets.Delete),
  canApprove: authService.hasPermission(PERMISSIONS.SamplingTickets.Approve),
  canSample: authService.hasPermission(PERMISSIONS.SamplingTickets.Sample),
  canExport: authService.hasPermission(PERMISSIONS.SamplingTickets.Export),
});

/** Số phiếu theo khoá bộ lọc (thẻ thống kê / chip mobile) */
export const countOf = (stats: SamplingTicketStatsDto | null, key: string) => {
  if (!stats) return 0;
  switch (key) {
    case "cho": return stats.pendingApproval;
    case "tre": return stats.overdue;
    case "chua": return stats.notSampled;
    case "xong": return stats.sampled;
    case "tuchoi": return stats.rejected;
    default: return stats.total;
  }
};
