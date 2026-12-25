import type { MoneyBreakdownDto } from "../../../../services/dashboardService";

/** Màu lát bánh theo thứ tự tiền giảm dần (giống design BA); lát "Khác" luôn xám */
export const PIE_COLORS = [
  "#1f8bff",
  "#2f54eb",
  "#f5a623",
  "#fadb14",
  "#eb2f96",
  "#f5222d",
  "#52c41a",
  "#a0d911",
  "#a0522d",
  "#722ed1",
  "#0fcfcb",
];
export const OTHER_COLOR = "#8c8c8c";
export const OTHER_KEY = "__other__";
const NO_SPECIMEN_KEY = "__none__";

export const formatVnd = (v: number) => `${Math.round(v || 0).toLocaleString("vi-VN")} ₫`;

/** Khoá nền mẫu (specimenTypeId có thể null → gom vào 1 nhóm) */
export const specimenKey = (id?: string | null) => id || NO_SPECIMEN_KEY;

export interface PieSlice {
  key: string;
  name: string;
  amount: number;
  color: string;
  /** Lát "Khác" = phí dịch vụ khác, không gắn chỉ tiêu → không chọn được */
  selectable: boolean;
  path: string;
}

export interface MoneyBar {
  key: string;
  name: string;
  subName?: string;
  amount: number;
  /** % độ dài thanh so với dòng lớn nhất */
  widthPercent: number;
  /** Tổng tiền cả hợp đồng khi phần đang chọn nhỏ hơn (chỉ ở cột Hợp đồng) */
  contractTotal?: number;
}

export interface MoneyBreakdownView {
  slices: PieSlice[];
  total: number;
  indicatorBars: MoneyBar[];
  indicatorTotal: number;
  contractBars: MoneyBar[];
  contractTotal: number;
  specimenLabel: string;
  contractLabel: string;
}

const piePoint = (fraction: number) => {
  const a = (fraction - 0.25) * 2 * Math.PI;
  return `${(50 + 49 * Math.cos(a)).toFixed(3)} ${(50 + 49 * Math.sin(a)).toFixed(3)}`;
};

const piePath = (from: number, to: number) => {
  if (to - from >= 0.9999) return "M50 1A49 49 0 1 1 49.99 1Z";
  return `M50 50L${piePoint(from)}A49 49 0 ${to - from > 0.5 ? 1 : 0} 1 ${piePoint(to)}Z`;
};

const toBars = (
  groups: Map<string, number>,
  nameOf: (key: string) => { name: string; subName?: string },
  extra?: (key: string, amount: number) => Partial<MoneyBar>
): MoneyBar[] => {
  const rows = [...groups.entries()]
    .filter(([, amount]) => amount !== 0)
    .sort((a, b) => b[1] - a[1]);
  const max = Math.max(1, ...rows.map(([, v]) => v));
  return rows.map(([key, amount]) => ({
    key,
    ...nameOf(key),
    amount,
    widthPercent: (amount / max) * 100,
    ...extra?.(key, amount),
  }));
};

const addTo = (map: Map<string, number>, key: string, amount: number) =>
  map.set(key, (map.get(key) || 0) + amount);

/**
 * Tiền liên kết 3 cấp: nền mẫu → chỉ tiêu → hợp đồng.
 * Tổng của cột sau bằng đúng dòng đang chọn ở cột trước (giống design BA).
 * Lát "Khác" = Tổng tiền HĐ − tiền chỉ tiêu (dịch vụ khác, làm tròn...).
 */
export const buildMoneyBreakdownView = (
  data: MoneyBreakdownDto | null,
  selectedSpecimenKey: string | null,
  selectedIndicatorId: string | null
): MoneyBreakdownView => {
  const empty: MoneyBreakdownView = {
    slices: [],
    total: 0,
    indicatorBars: [],
    indicatorTotal: 0,
    contractBars: [],
    contractTotal: 0,
    specimenLabel: "Tất cả nền mẫu",
    contractLabel: "Tất cả nền mẫu",
  };
  if (!data) return empty;

  const specimenNames = new Map(data.specimenTypes.map((s) => [specimenKey(s.id), s.name]));
  const indicatorNames = new Map(data.indicators.map((i) => [i.id || "", i.name]));
  const requests = new Map(data.requests.map((r) => [r.id, r]));

  // 1. Nền mẫu
  const bySpecimen = new Map<string, number>();
  data.lines.forEach((l) => addTo(bySpecimen, specimenKey(l.specimenTypeId), l.amount));
  const specimenRows = [...bySpecimen.entries()].filter(([, v]) => v > 0).sort((a, b) => b[1] - a[1]);
  const indicatorSum = specimenRows.reduce((s, [, v]) => s + v, 0);
  const other = Math.max(0, data.totalCost - indicatorSum);
  const total = indicatorSum + other;

  let acc = 0;
  const slices: PieSlice[] = specimenRows.map(([key, amount], i) => {
    const from = total ? acc / total : 0;
    acc += amount;
    return {
      key,
      name: specimenNames.get(key) || "Chưa phân loại",
      amount,
      color: PIE_COLORS[i % PIE_COLORS.length],
      selectable: true,
      path: piePath(from, total ? acc / total : 0),
    };
  });
  if (other > 0) {
    slices.push({
      key: OTHER_KEY,
      name: "Khác",
      amount: other,
      color: OTHER_COLOR,
      selectable: false,
      path: piePath(total ? acc / total : 0, 1),
    });
  }

  const specimen = selectedSpecimenKey && bySpecimen.has(selectedSpecimenKey) ? selectedSpecimenKey : null;
  const lines2 = specimen ? data.lines.filter((l) => specimenKey(l.specimenTypeId) === specimen) : data.lines;

  // 2. Chỉ tiêu
  const byIndicator = new Map<string, number>();
  lines2.forEach((l) => addTo(byIndicator, l.indicatorId, l.amount));
  const indicatorBars = toBars(byIndicator, (key) => ({ name: indicatorNames.get(key) || "Không xác định" }));
  const indicator = selectedIndicatorId && byIndicator.has(selectedIndicatorId) ? selectedIndicatorId : null;
  const lines3 = indicator ? lines2.filter((l) => l.indicatorId === indicator) : lines2;

  // 3. Hợp đồng
  const byContract = new Map<string, number>();
  lines3.forEach((l) => addTo(byContract, l.requestId, l.amount));
  const contractBars = toBars(
    byContract,
    (key) => ({
      name: requests.get(key)?.contractNumber || "—",
      subName: requests.get(key)?.customerName,
    }),
    (key, amount) => {
      const totalCost = requests.get(key)?.totalCost ?? 0;
      return totalCost > amount ? { contractTotal: totalCost } : {};
    }
  );

  const specimenName = specimen ? specimenNames.get(specimen) || "Chưa phân loại" : null;
  const indicatorName = indicator ? indicatorNames.get(indicator) || "" : null;

  return {
    slices,
    total,
    indicatorBars,
    indicatorTotal: indicatorBars.reduce((s, b) => s + b.amount, 0),
    contractBars,
    contractTotal: contractBars.reduce((s, b) => s + b.amount, 0),
    specimenLabel: specimenName || "Tất cả nền mẫu",
    contractLabel: [specimenName || (indicatorName ? "" : "Tất cả nền mẫu"), indicatorName]
      .filter(Boolean)
      .join(", "),
  };
};
