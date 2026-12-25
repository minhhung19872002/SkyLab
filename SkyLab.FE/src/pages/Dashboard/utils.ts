import dayjs, { Dayjs } from "dayjs";
import type { FilterPeriod } from "./components/DashboardToolbar";

export type DashboardTab = "tongquan" | "xuhuong";
export const DASHBOARD_TABS: DashboardTab[] = ["tongquan", "xuhuong"];

/** id phần Tài chính (nằm dưới tab Tổng quan) → link "Xem …" ở thẻ KPI cuộn tới */
export const FINANCE_SECTION_ID = "dashboard-finance";

const MONTHS_PER_PERIOD: Record<FilterPeriod, number> = {
  month: 1,
  quarter: 3,
  half_year: 6,
  year: 12,
};

/** Tháng đầu (0-11) của kỳ chứa ngày `d` */
const periodStart = (period: FilterPeriod, d: Dayjs) => {
  const size = MONTHS_PER_PERIOD[period];
  return d.startOf("month").month(Math.floor(d.month() / size) * size);
};

/** Khoảng ngày của kỳ hiện tại (Tháng / Quý / Nửa năm / Năm, theo lịch) */
export const getDateRangeForPeriod = (period: FilterPeriod): [Dayjs, Dayjs] => {
  const size = MONTHS_PER_PERIOD[period];
  const start = periodStart(period, dayjs());
  return [start, start.add(size - 1, "month").endOf("month")];
};

/** Nhãn kỳ: "Tháng 12/2026", "Quý 4/2026", "6 tháng cuối năm 2026", "Năm 2026" */
export const getPeriodLabel = (period: FilterPeriod, range: [Dayjs, Dayjs], isCustom: boolean) => {
  const [from, to] = range;
  if (isCustom) return `${from.format("DD/MM/YYYY")} – ${to.format("DD/MM/YYYY")}`;
  switch (period) {
    case "month":
      return `Tháng ${from.format("M/YYYY")}`;
    case "quarter":
      return `Quý ${Math.floor(from.month() / 3) + 1}/${from.year()}`;
    case "half_year":
      return `6 tháng ${from.month() < 6 ? "đầu" : "cuối"} năm ${from.year()}`;
    default:
      return `Năm ${from.year()}`;
  }
};

/** Nhãn kỳ viết thường để ghép giữa câu: "tháng 12/2026" */
export const lowerFirst = (s: string) => s.charAt(0).toLowerCase() + s.slice(1);
