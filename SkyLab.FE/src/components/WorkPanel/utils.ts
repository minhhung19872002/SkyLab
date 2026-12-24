import dayjs from "dayjs";

/**
 * Hàm thuần cho khung "Việc cần làm": ưu tiên theo hạn, nhãn hạn, lọc, tìm kiếm, gom nhóm.
 */

export type WorkPriority = "urgent" | "high" | "normal";
export type WorkPriorityFilter = "all" | WorkPriority;
export type WorkPanelTab = "type" | "contract";

/** Loại việc — thứ tự khai báo = thứ tự nhóm trên tab "Theo loại việc" */
export const WORK_GROUPS = [
  { key: "redo", label: "Thực hiện lại" },
  { key: "approveResult", label: "Duyệt kết quả" },
  { key: "assign", label: "Phân công thử nghiệm" },
  { key: "sendResult", label: "Gửi kết quả" },
  { key: "doTest", label: "Thực hiện thử nghiệm" },
  { key: "methodSetup", label: "Cập nhật phương pháp" },
  { key: "transferSample", label: "Chuyển mẫu thử nghiệm" },
  { key: "returnResult", label: "Trả kết quả" },
  { key: "handover", label: "Bàn giao kết quả" },
  { key: "reportVersion", label: "Báo cáo kết quả" },
  { key: "dueSoon", label: "Sắp tới hạn trả kết quả" },
] as const;

export type WorkGroupKey = (typeof WORK_GROUPS)[number]["key"];

export interface WorkItem {
  /** Duy nhất trong toàn khung (gồm cả nguồn + id) */
  key: string;
  group: WorkGroupKey;
  title: string;
  /** null = việc không thuộc hợp đồng (vd. cập nhật phương pháp chỉ tiêu) */
  contractNumber: string | null;
  /** Dòng phụ cạnh số HĐ: tên khách hàng / phòng thử nghiệm / mã chỉ tiêu */
  subtitle?: string | null;
  /** Hạn trả kết quả (ISO), null = không có hạn */
  dueDate: string | null;
  link: string;
}

export interface WorkItemView extends WorkItem {
  priority: WorkPriority;
  /** Số ngày còn lại tới hạn theo ngày lịch (âm = quá hạn), null = không có hạn */
  daysLeft: number | null;
  dueLabel: string | null;
}

export interface WorkSection {
  key: string;
  label: string;
  items: WorkItemView[];
}

export const PRIORITY_LABELS: Record<WorkPriority, string> = {
  urgent: "Khẩn",
  high: "Cao",
  normal: "Thường",
};

const PRIORITY_ORDER: Record<WorkPriority, number> = { urgent: 0, high: 1, normal: 2 };

/** Số ngày lịch từ hôm nay tới hạn; hạn hỏng / không có → null */
export const getDaysLeft = (dueDate: string | null | undefined, now: dayjs.Dayjs): number | null => {
  if (!dueDate) return null;
  const due = dayjs(dueDate);
  // BE trả DateTime.MinValue (0001-01-01) khi phiếu chưa có hạn → coi như không có hạn
  if (!due.isValid() || due.year() < 1900) return null;
  return due.startOf("day").diff(now.startOf("day"), "day");
};

/** Quá hạn hoặc hạn hôm nay = Khẩn, còn ≤ 2 ngày = Cao, còn lại / không có hạn = Thường */
export const getPriority = (daysLeft: number | null): WorkPriority => {
  if (daysLeft === null) return "normal";
  if (daysLeft <= 0) return "urgent";
  if (daysLeft <= 2) return "high";
  return "normal";
};

export const getDueLabel = (
  dueDate: string | null | undefined,
  daysLeft: number | null,
  now: dayjs.Dayjs
): string | null => {
  if (daysLeft === null || !dueDate) return null;
  if (daysLeft < 0) return `Quá hạn ${-daysLeft} ngày`;
  if (daysLeft === 0) return "Hôm nay";
  if (daysLeft === 1) return "Ngày mai";
  const due = dayjs(dueDate);
  return due.year() === now.year() ? due.format("DD/MM") : due.format("DD/MM/YYYY");
};

export const toWorkItemView = (item: WorkItem, now: dayjs.Dayjs): WorkItemView => {
  const daysLeft = getDaysLeft(item.dueDate, now);
  return {
    ...item,
    daysLeft,
    priority: getPriority(daysLeft),
    dueLabel: getDueLabel(item.dueDate, daysLeft, now),
  };
};

/** Khẩn trước, rồi hạn gần trước, không có hạn xếp cuối */
export const compareWorkItems = (a: WorkItemView, b: WorkItemView): number => {
  const byPriority = PRIORITY_ORDER[a.priority] - PRIORITY_ORDER[b.priority];
  if (byPriority !== 0) return byPriority;
  if (a.daysLeft !== b.daysLeft) {
    if (a.daysLeft === null) return 1;
    if (b.daysLeft === null) return -1;
    return a.daysLeft - b.daysLeft;
  }
  return (a.contractNumber ?? "").localeCompare(b.contractNumber ?? "", "vi");
};

/** Bỏ dấu + chữ thường để tìm "duyet ket qua" ra "Duyệt kết quả" */
export const normalizeSearchText = (text: string | null | undefined): string =>
  (text ?? "")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .toLowerCase()
    .replace(/\s+/g, " ")
    .trim();

export const matchesSearch = (item: WorkItemView, normalizedQuery: string): boolean => {
  if (!normalizedQuery) return true;
  const groupLabel = WORK_GROUPS.find((g) => g.key === item.group)?.label;
  const haystack = normalizeSearchText(
    [item.title, item.contractNumber, item.subtitle, groupLabel].filter(Boolean).join(" ")
  );
  return haystack.includes(normalizedQuery);
};

export type PriorityCounts = Record<WorkPriorityFilter, number>;

export const countByPriority = (items: WorkItemView[]): PriorityCounts => {
  const counts: PriorityCounts = { all: items.length, urgent: 0, high: 0, normal: 0 };
  items.forEach((item) => {
    counts[item.priority]++;
  });
  return counts;
};

const NO_CONTRACT_KEY = "__no_contract__";

/** Gom theo loại việc (thứ tự WORK_GROUPS) hoặc theo hợp đồng (HĐ có việc khẩn nhất / hạn gần nhất lên đầu) */
export const buildSections = (items: WorkItemView[], tab: WorkPanelTab): WorkSection[] => {
  const sorted = [...items].sort(compareWorkItems);

  if (tab === "type") {
    return WORK_GROUPS.map((group) => ({
      key: group.key,
      label: group.label,
      items: sorted.filter((item) => item.group === group.key),
    })).filter((section) => section.items.length > 0);
  }

  const byContract = new Map<string, WorkItemView[]>();
  sorted.forEach((item) => {
    const key = item.contractNumber?.trim() || NO_CONTRACT_KEY;
    const list = byContract.get(key);
    if (list) list.push(item);
    else byContract.set(key, [item]);
  });

  return [...byContract.entries()]
    .map(([key, sectionItems]) => ({
      key: `contract:${key}`,
      label: key === NO_CONTRACT_KEY ? "Không thuộc hợp đồng" : key,
      items: sectionItems,
      isNoContract: key === NO_CONTRACT_KEY,
    }))
    .sort((a, b) => {
      // "Không thuộc hợp đồng" luôn cuối; còn lại theo việc đứng đầu mỗi HĐ (đã sắp xếp sẵn)
      if (a.isNoContract !== b.isNoContract) return a.isNoContract ? 1 : -1;
      return compareWorkItems(a.items[0], b.items[0]);
    })
    .map(({ key, label, items: sectionItems }) => ({ key, label, items: sectionItems }));
};

export const formatUpdatedTime = (timestamp: number | null): string =>
  timestamp ? dayjs(timestamp).format("HH:mm:ss") : "--:--:--";

export const hasCount = (count: number | null | undefined): count is number =>
  typeof count === "number" && count > 0;

/** "Duyệt kết quả 3 mẫu" / "Duyệt kết quả" khi không biết số mẫu */
export const withCount = (prefix: string, count: number | null | undefined, unit: string): string =>
  hasCount(count) ? `${prefix} ${count} ${unit}` : prefix;

// ===== Vị trí khung nổi (kéo thả) =====

/**
 * Vị trí khung = khoảng cách tới 2 mép gần nhất của màn hình (lúc thả).
 * Neo theo mép gần → khung mở rộng về phía giữa màn hình, đổi cỡ cửa sổ vẫn bám đúng góc.
 */
export interface WorkPanelPosition {
  horizontal: "left" | "right";
  vertical: "top" | "bottom";
  /** px tới mép trái/phải */
  x: number;
  /** px tới mép trên/dưới */
  y: number;
}

export interface Rect {
  left: number;
  top: number;
  width: number;
  height: number;
}

export interface ViewportSize {
  width: number;
  height: number;
}

/** Khoảng chừa tối thiểu tới mép màn hình */
export const WORK_PANEL_EDGE_MARGIN = 8;

const clampNumber = (value: number, min: number, max: number) => Math.min(Math.max(value, min), Math.max(min, max));

/** Lúc thả: chọn mép neo theo nửa màn hình chứa tâm khung */
export const toAnchoredPosition = (rect: Rect, viewport: ViewportSize): WorkPanelPosition => {
  const right = viewport.width - (rect.left + rect.width);
  const bottom = viewport.height - (rect.top + rect.height);
  const horizontal = rect.left + rect.width / 2 < viewport.width / 2 ? "left" : "right";
  const vertical = rect.top + rect.height / 2 < viewport.height / 2 ? "top" : "bottom";
  return {
    horizontal,
    vertical,
    x: Math.round(Math.max(WORK_PANEL_EDGE_MARGIN, horizontal === "left" ? rect.left : right)),
    y: Math.round(Math.max(WORK_PANEL_EDGE_MARGIN, vertical === "top" ? rect.top : bottom)),
  };
};

/** Kẹp vị trí để khung (cỡ hiện tại) luôn nằm trọn trong màn hình — không sửa vị trí đã lưu */
export const clampPosition = (
  position: WorkPanelPosition,
  size: ViewportSize,
  viewport: ViewportSize
): WorkPanelPosition => ({
  ...position,
  x: clampNumber(position.x, WORK_PANEL_EDGE_MARGIN, viewport.width - size.width - WORK_PANEL_EDGE_MARGIN),
  y: clampNumber(position.y, WORK_PANEL_EDGE_MARGIN, viewport.height - size.height - WORK_PANEL_EDGE_MARGIN),
});

/** Đọc vị trí đã lưu, sai định dạng → null (về góc mặc định) */
export const parseStoredPosition = (raw: string | null): WorkPanelPosition | null => {
  if (!raw) return null;
  try {
    const value = JSON.parse(raw);
    if (
      (value?.horizontal === "left" || value?.horizontal === "right") &&
      (value?.vertical === "top" || value?.vertical === "bottom") &&
      Number.isFinite(value?.x) &&
      Number.isFinite(value?.y)
    ) {
      return { horizontal: value.horizontal, vertical: value.vertical, x: value.x, y: value.y };
    }
  } catch {
    // dữ liệu hỏng → bỏ qua
  }
  return null;
};

/**
 * Thiết bị có rê chuột được không (máy tính). Màn cảm ứng (điện thoại, tablet) không có hover →
 * chạm nút là tooltip antd bật lên rồi kẹt lại, che nút bên cạnh → chỉ dùng tooltip khi rê được.
 */
export const CAN_HOVER =
  typeof window !== "undefined" && typeof window.matchMedia === "function"
    ? window.matchMedia("(hover: hover)").matches
    : true;
