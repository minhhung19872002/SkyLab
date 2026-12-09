/**
 * Màu huy hiệu trạng thái theo Sky Lab DS (src/styles/tokens.css).
 * Nền nhạt + chữ đậm cùng tông, không bao giờ chữ trắng trên nền màu.
 * Tên màu antd cũ (blue, green, orange...) được gom về 5 tông của DS.
 */
export interface StatusColorConfig {
  bg: string;
  text: string;
  /** Ký hiệu đi kèm chữ để không phụ thuộc vào màu (✓ ! ✕). */
  mark?: string;
}

const neutral: StatusColorConfig = { bg: "var(--n-50)", text: "var(--n-600)" };
const info: StatusColorConfig = { bg: "var(--sky-100)", text: "var(--n-900)" };
const success: StatusColorConfig = { bg: "var(--success-bg)", text: "var(--success-fg)", mark: "✓" };
const warning: StatusColorConfig = { bg: "var(--warning-bg)", text: "var(--warning-fg)", mark: "!" };
const danger: StatusColorConfig = { bg: "var(--danger-bg)", text: "var(--danger-fg)", mark: "✕" };
const teal: StatusColorConfig = { bg: "var(--sky-50)", text: "var(--chart-teal)" };
/** Chờ duyệt / chờ cấp trên xử lý (antd "purple"). */
const pending: StatusColorConfig = { bg: "var(--pending-bg)", text: "var(--pending-fg)" };

const colorMap: Record<string, StatusColorConfig> = {
  default: neutral,
  processing: info,
  blue: info,
  geekblue: info,
  success,
  green: success,
  lime: success,
  warning,
  gold: warning,
  orange: warning,
  volcano: warning,
  error: danger,
  red: danger,
  magenta: danger,
  pink: danger,
  cyan: teal,
  purple: pending,
};

export const getStatusColorConfig = (color: string): StatusColorConfig =>
  colorMap[color] || colorMap.default;

/** Màu chữ của tông trạng thái — dùng cho chữ/số đặt trên nền thẻ. */
export const getStatusColor = (color: string): string =>
  getStatusColorConfig(color).text;
