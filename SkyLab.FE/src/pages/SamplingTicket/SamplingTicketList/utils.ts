import dayjs, { Dayjs } from "dayjs";

export type ListViewMode = "list" | "calendar";
export type CalendarMode = "month" | "week" | "day";

/** Thứ 2 là ngày đầu tuần */
export const startOfWeek = (d: Dayjs) => {
  const dow = (d.day() + 6) % 7; // 0 = Thứ 2
  return d.startOf("day").subtract(dow, "day");
};

/** Khoảng ngày cần tải cho chế độ lịch (tháng: đủ 6 tuần hiển thị) */
export const calendarRange = (mode: CalendarMode, anchor: Dayjs): [Dayjs, Dayjs] => {
  if (mode === "day") return [anchor.startOf("day"), anchor.startOf("day")];
  if (mode === "week") {
    const s = startOfWeek(anchor);
    return [s, s.add(6, "day")];
  }
  const s = startOfWeek(anchor.startOf("month"));
  return [s, s.add(41, "day")];
};

export const shiftAnchor = (mode: CalendarMode, anchor: Dayjs, dir: 1 | -1): Dayjs => {
  if (mode === "day") return anchor.add(dir, "day");
  if (mode === "week") return anchor.add(dir * 7, "day");
  return anchor.add(dir, "month").startOf("month");
};

export const WEEKDAY_LABELS = ["Thứ 2", "Thứ 3", "Thứ 4", "Thứ 5", "Thứ 6", "Thứ 7", "Chủ nhật"];

const WEEKDAY_FULL = ["Chủ nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy"];

export const weekdayName = (d: Dayjs) => WEEKDAY_FULL[d.day()];

export const rangeLabel = (mode: CalendarMode, anchor: Dayjs) => {
  if (mode === "day") return `${weekdayName(anchor)}, ${anchor.format("DD/MM/YYYY")}`;
  if (mode === "week") {
    const [s, e] = calendarRange("week", anchor);
    return `${s.format("DD/MM")} – ${e.format("DD/MM/YYYY")}`;
  }
  return `Tháng ${anchor.format("MM/YYYY")}`;
};

export const sameDay = (a: string | Dayjs, b: Dayjs) => dayjs(a).isSame(b, "day");

export const MOBILE_PAGE_SIZE = 20;
