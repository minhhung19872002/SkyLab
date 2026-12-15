import type { ColumnType } from "antd/es/table";
import { EllipsisTooltip } from "../../../components/common";
import type { SampleAssignmentLogDto } from "../../../types/qualityManagement";

/**
 * Cột "Tên chỉ tiêu" 2 ô của bảng "Sổ nhận mẫu giao việc" (dùng chung Thử nghiệm / QLCV / QLCL):
 * - chỉ tiêu thường: 1 ô gộp ngang cả 2 cột;
 * - chỉ tiêu phụ: ô trái = tên chỉ tiêu cha (gộp dọc qua các chỉ tiêu phụ liên tiếp), ô phải = tên chỉ tiêu phụ.
 * BE đã ẩn dòng riêng của chỉ tiêu cha và xếp các chỉ tiêu phụ liền nhau.
 */

export const SUB_INDICATOR_COLUMN_KEY = "subIndicatorName";

export interface ParentIndicatorSpanFields {
  /** rowSpan ô chỉ tiêu cha (chỉ có nghĩa với dòng chỉ tiêu phụ; 0 = nằm trong ô gộp phía trên) */
  _parentIndicatorRowSpan: number;
}

const isSubIndicator = (item: SampleAssignmentLogDto): boolean => !!item.parentIndicatorId;

/** BE đã ghép từng dòng con với đúng dòng cha (subIndicatorGroup), kể cả khi mẫu có cùng cha + PP nhiều lần. */
const parentGroupKey = (item: SampleAssignmentLogDto): string | null =>
  isSubIndicator(item)
    ? `${item.sampleId}|${item.subIndicatorGroup ?? `${item.parentIndicatorId}|${item.methodId ?? ""}`}`
    : null;

/** rowSpan ô chỉ tiêu cha: gộp các dòng chỉ tiêu phụ liên tiếp cùng nhóm. */
export const calcParentIndicatorSpans = (data: SampleAssignmentLogDto[]): number[] => {
  const spans: number[] = new Array(data.length).fill(1);
  let start = 0;
  while (start < data.length) {
    const key = parentGroupKey(data[start]);
    let end = start;
    if (key !== null) {
      while (end + 1 < data.length && parentGroupKey(data[end + 1]) === key) end++;
      spans[start] = end - start + 1;
      for (let k = start + 1; k <= end; k++) spans[k] = 0;
    }
    start = end + 1;
  }
  return spans;
};

const HtmlName = ({ name, formattedName }: { name?: string; formattedName?: string }) => (
  <EllipsisTooltip title={name || "-"} html={formattedName || name || "-"} />
);

export interface BuildIndicatorColumnsOptions<T> {
  /** Thuộc tính ô gộp của trang (rowSpan + class/attr hover) */
  mergedCellProps: (record: T, rowSpan: number) => Record<string, unknown>;
  indicatorWidth?: number;
  subIndicatorWidth?: number;
  /** Bọc thêm cho từng cột (vd. withResize của trang Thử nghiệm) */
  decorate?: (key: string, column: ColumnType<T>) => ColumnType<T>;
}

/** 2 cột: "Tên chỉ tiêu" (tiêu đề trải 2 cột) và cột chỉ tiêu phụ (tiêu đề bị gộp). */
export const buildIndicatorColumns = <T extends SampleAssignmentLogDto & ParentIndicatorSpanFields>({
  mergedCellProps,
  indicatorWidth = 180,
  subIndicatorWidth = 140,
  decorate = (_key, column) => column,
}: BuildIndicatorColumnsOptions<T>): ColumnType<T>[] => [
  decorate("indicatorName", {
    title: "Tên chỉ tiêu",
    dataIndex: "indicatorName",
    key: "indicatorName",
    colSpan: 2,
    width: indicatorWidth,
    onCell: (record) =>
      isSubIndicator(record)
        ? mergedCellProps(record, record._parentIndicatorRowSpan)
        : { ...mergedCellProps(record, 1), colSpan: 2 },
    render: (_: unknown, record) =>
      isSubIndicator(record) ? (
        <HtmlName name={record.parentIndicatorName} formattedName={record.parentIndicatorFormattedName} />
      ) : (
        <HtmlName name={record.indicatorName} formattedName={record.indicatorFormattedName} />
      ),
  }),
  decorate(SUB_INDICATOR_COLUMN_KEY, {
    title: "Chỉ tiêu phụ",
    key: SUB_INDICATOR_COLUMN_KEY,
    colSpan: 0,
    width: subIndicatorWidth,
    onCell: (record) => (isSubIndicator(record) ? {} : { colSpan: 0 }),
    render: (_: unknown, record) =>
      isSubIndicator(record) ? (
        <HtmlName name={record.indicatorName} formattedName={record.indicatorFormattedName} />
      ) : null,
  }),
];
