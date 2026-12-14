import type {
  TestRequestComparisonStandardDto,
  TestRequestOtherServiceDto,
} from "../../../../types/testRequest";

/** 1234567 → "1.234.567 đ" */
export const formatVnd = (value: number): string =>
  `${(Number(value) || 0).toLocaleString("vi-VN")} đ`;

interface OtherServiceFormRow {
  name?: string | null;
  price?: number | null;
}

/** Tổng tiền dịch vụ khác (bỏ qua dòng rỗng / giá không hợp lệ) */
export const sumOtherServices = (rows?: (OtherServiceFormRow | null | undefined)[] | null): number =>
  (rows || []).reduce((sum, r) => {
    const price = Number(r?.price);
    return sum + (Number.isFinite(price) && price > 0 ? price : 0);
  }, 0);

/**
 * Chuẩn hóa dịch vụ khác trước khi gửi BE (khớp NormalizeAndValidateCustomerRequirements):
 * trim tên, bỏ dòng không tên và không giá.
 */
export const normalizeOtherServices = (
  rows?: (OtherServiceFormRow | null | undefined)[] | null,
): TestRequestOtherServiceDto[] =>
  (rows || [])
    .map((r) => ({
      name: (r?.name || "").trim(),
      price: Number(r?.price) > 0 ? Number(r?.price) : 0,
    }))
    .filter((r) => r.name || r.price > 0);

/** Chuẩn hóa tiêu chuẩn so sánh: bỏ tên rỗng */
export const normalizeComparisonStandards = (
  rows?: (TestRequestComparisonStandardDto | null | undefined)[] | null,
): TestRequestComparisonStandardDto[] =>
  (rows || [])
    .map((r) => ({ standardId: r?.standardId || null, name: (r?.name || "").trim() }))
    .filter((r) => r.name);
