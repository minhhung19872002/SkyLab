import type { FieldValues, Path, UseFormSetError } from "react-hook-form";

export interface ServerFieldErrorsResult {
  /** Số ô đã gắn được lỗi */
  fieldCount: number;
  /** Thông báo không gắn được vào ô nào (để hiện bằng message) */
  unmatched: string[];
}

/**
 * Gắn lỗi validation từ BE (`error.response.data = { field: [msg] }`, interceptor đã bóc lớp `errors`) vào từng ô của form.
 * Tên field so khớp không phân biệt hoa thường; `fieldAliases` dùng khi tên BE khác tên form.
 */
export function applyServerFieldErrors<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
  fields: readonly Path<T>[],
  fieldAliases: Record<string, Path<T>> = {}
): ServerFieldErrorsResult {
  const result: ServerFieldErrorsResult = { fieldCount: 0, unmatched: [] };
  const data = (error as { response?: { data?: Record<string, unknown> } })?.response?.data;
  if (!data || typeof data !== "object") return result;

  const errors: Record<string, unknown> =
    data.errors && typeof data.errors === "object" ? (data.errors as Record<string, unknown>) : data;

  const lookup = new Map<string, Path<T>>();
  fields.forEach((field) => lookup.set(String(field).toLowerCase(), field));
  Object.entries(fieldAliases).forEach(([alias, field]) => lookup.set(alias.toLowerCase(), field));

  Object.entries(errors).forEach(([key, value]) => {
    const messages = Array.isArray(value)
      ? value.filter((m): m is string => typeof m === "string")
      : typeof value === "string"
        ? [value]
        : [];
    if (messages.length === 0) return;
    const normalized = key.toLowerCase();
    const field = lookup.get(normalized) ?? lookup.get(normalized.split(".").pop() ?? normalized);
    if (field) {
      setError(field, { type: "server", message: messages[0] });
      result.fieldCount++;
    } else {
      result.unmatched.push(...messages);
    }
  });
  return result;
}
