import type { Rule } from "antd/es/form";

/** Cột int (Int32) phía BE */
const INT32_MAX = 2_147_483_647;

/** Giá trị Form giữ: số nguyên hợp lệ, null khi trống, hoặc nguyên chữ đã gõ khi sai (để rule báo lỗi) */
export type NonNegativeIntegerFormValue = number | string | null | undefined;

/** Chữ gõ → số nếu là số nguyên không âm trong Int32, trống → null, còn lại giữ nguyên chữ */
export const toNonNegativeIntegerFormValue = (text: string): NonNegativeIntegerFormValue => {
  const trimmed = text.trim();
  if (!trimmed) return null;
  if (/^\d+$/.test(trimmed) && Number(trimmed) <= INT32_MAX) return Number(trimmed);
  return text;
};

export const validateNonNegativeInteger = (label: string, value: NonNegativeIntegerFormValue): Promise<void> => {
  if (value === null || value === undefined || value === "") return Promise.resolve();
  if (typeof value === "number" && Number.isInteger(value) && value >= 0 && value <= INT32_MAX) {
    return Promise.resolve();
  }
  return Promise.reject(new Error(`${label} phải là số nguyên không âm`));
};

/**
 * Rule cho Form.Item: chỉ nhận trống hoặc số nguyên 0..Int32.
 * Chặn cả giá trị âm cũ trong DB khi mở sửa.
 */
export const nonNegativeIntegerRules = (label: string): Rule[] => [
  { validator: (_, value: NonNegativeIntegerFormValue) => validateNonNegativeInteger(label, value) },
];
