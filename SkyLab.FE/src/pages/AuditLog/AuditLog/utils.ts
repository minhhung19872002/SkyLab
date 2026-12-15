import dayjs, { Dayjs } from "dayjs";
import type { AuditLogFilterParams } from "../../../services/auditLogService";

export type HttpMethodFilter = "all" | "GET" | "POST" | "PUT" | "DELETE" | "PATCH";
export type ResultFilter = "all" | "success" | "error";
export type AuditLogSortField = "executionTime" | "executionDuration";
export type AuditLogSortOrder = "ascend" | "descend";

/** Bộ lọc đã áp dụng — mọi thay đổi đều gọi lại server (tìm/lọc/sắp xếp/phân trang chạy ở DB). */
export interface AuditLogQuery {
  keyword: string;
  method: HttpMethodFilter;
  result: ResultFilter;
  dateRange: [Dayjs, Dayjs] | null;
  page: number;
  pageSize: number;
  sortField: AuditLogSortField;
  sortOrder: AuditLogSortOrder;
}

export const PAGE_SIZE_OPTIONS = [50, 100, 150];
export const SEARCH_DEBOUNCE_MS = 400;

export const DEFAULT_QUERY: AuditLogQuery = {
  keyword: "",
  method: "all",
  result: "all",
  dateRange: null,
  page: 1,
  pageSize: PAGE_SIZE_OPTIONS[0],
  sortField: "executionTime",
  sortOrder: "descend",
};

export const HTTP_METHOD_OPTIONS: { value: HttpMethodFilter; label: string }[] = [
  { value: "all", label: "Tất cả method" },
  { value: "GET", label: "GET" },
  { value: "POST", label: "POST" },
  { value: "PUT", label: "PUT" },
  { value: "DELETE", label: "DELETE" },
  { value: "PATCH", label: "PATCH" },
];

export const RESULT_OPTIONS: { value: ResultFilter; label: string }[] = [
  { value: "all", label: "Tất cả kết quả" },
  { value: "success", label: "Không lỗi" },
  { value: "error", label: "Có lỗi" },
];

export const hasActiveFilters = (query: AuditLogQuery): boolean =>
  query.keyword !== "" || query.method !== "all" || query.result !== "all" || query.dateRange !== null;

export const toListParams = (query: AuditLogQuery): AuditLogFilterParams => ({
  skipCount: (query.page - 1) * query.pageSize,
  maxResultCount: query.pageSize,
  sorting: `${query.sortField} ${query.sortOrder === "ascend" ? "asc" : "desc"}`,
  filter: query.keyword || undefined,
  httpMethod: query.method === "all" ? undefined : query.method,
  hasException: query.result === "all" ? undefined : query.result === "error",
  startTime: query.dateRange ? query.dateRange[0].startOf("day").toISOString() : undefined,
  endTime: query.dateRange ? query.dateRange[1].endOf("day").toISOString() : undefined,
});

export const HTTP_METHOD_COLORS: Record<string, string> = {
  GET: "#1890FF",
  POST: "#52C41A",
  PUT: "#FA8C16",
  DELETE: "#F5222D",
  PATCH: "#722ED1",
};

export const getHttpMethodColor = (method: string): string => HTTP_METHOD_COLORS[method] ?? "#8C8C8C";

export const getStatusCodeColor = (code: number): string => {
  if (code >= 500) return "#F5222D";
  if (code >= 400) return "#FA8C16";
  if (code >= 200 && code < 300) return "#52C41A";
  return "#8C8C8C";
};

export const formatIp = (ip?: string): string => {
  if (!ip) return "-";
  return ip === "::1" || ip === "127.0.0.1" ? "localhost" : ip;
};

export const formatDateTime = (value?: string, withSeconds = false): string =>
  value ? dayjs(value).format(withSeconds ? "DD/MM/YYYY HH:mm:ss" : "DD/MM/YYYY HH:mm") : "-";

export const formatUserName = (userName?: string): string => userName || "Ẩn danh";

/** "LabSpecimenManagement.Customers.Customer" → "Customer" */
export const shortTypeName = (fullName?: string): string => fullName?.split(".").pop() || "-";

export const CHANGE_TYPE_LABELS: Record<string, { label: string; color: string }> = {
  Created: { label: "Tạo mới", color: "green" },
  Updated: { label: "Cập nhật", color: "blue" },
  Deleted: { label: "Xoá", color: "red" },
  "0": { label: "Tạo mới", color: "green" },
  "1": { label: "Cập nhật", color: "blue" },
  "2": { label: "Xoá", color: "red" },
};

/** ABP lưu giá trị thuộc tính dạng JSON ("\"abc\"", "12", "null") → hiển thị giá trị thật. */
export const formatPropertyValue = (value?: string | null): string => {
  if (value === undefined || value === null || value === "" || value === "null") return "";
  if (value.startsWith("\"") && value.endsWith("\"")) {
    try {
      return String(JSON.parse(value));
    } catch {
      return value;
    }
  }
  return value;
};
