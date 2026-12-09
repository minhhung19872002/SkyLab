import { chartOther, chartPalette } from "../theme";

export const OTHER_CATEGORY_LABEL = "Khác";

export interface CategorySlice {
  type: string;
  value: number;
  color: string;
}

/**
 * Gom dữ liệu phân loại cho biểu đồ tròn / cột theo Sky Lab DS:
 * - Xếp theo giá trị giảm dần, 7 loại lớn nhất nhận màu `chartPalette` theo đúng thứ tự.
 * - Từ loại thứ 8 trở đi cộng dồn vào một lát "Khác" màu `chartOther`.
 * Màu gắn với loại (tính trên toàn bộ dữ liệu), nên ẩn bớt lát ở chú giải
 * không làm đổi màu các lát còn lại.
 */
export const groupTopCategories = (
  items: ReadonlyArray<{ type: string; value: number }>,
): CategorySlice[] => {
  const sorted = [...items].sort((a, b) => b.value - a.value);
  const top = sorted.slice(0, chartPalette.length).map((item, i) => ({
    ...item,
    color: chartPalette[i],
  }));
  const rest = sorted.slice(chartPalette.length);
  if (rest.length === 0) return top;
  return [
    ...top,
    {
      type: OTHER_CATEGORY_LABEL,
      value: rest.reduce((sum, item) => sum + item.value, 0),
      color: chartOther,
    },
  ];
};
