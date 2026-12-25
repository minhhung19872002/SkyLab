export const PIE_COLORS = [
  "#5B8FF9", "#5AD8A6", "#5D7092", "#F6BD16", "#6F5EF9", "#6DC8EC", "#945FB9", "#FF9845",
  "#1E9493", "#FF99C3", "#61DDAA", "#7262FD", "#78D3F8", "#9661BC", "#F6903D",
];

export const BUBBLE_COLORS = [
  "#5B8FF9", "#5AD8A6", "#F6903D", "#6DC8EC", "#9270CA", "#FF6B6B", "#FFCA28", "#26C6DA",
  "#E040FB", "#FF8A65", "#66BB6A", "#42A5F5", "#AB47BC", "#EF5350", "#29B6F6",
];

export const AVATAR_COLORS = [
  "#1890ff", "#52c41a", "#722ed1", "#eb2f96", "#faad14", "#13c2c2", "#2f54eb", "#fa541c",
];

export const STATUS_CONFIG = [
  { key: "testingCount" as const, label: "Làm", fullLabel: "Đang thử nghiệm", color: "#1890ff" },
  { key: "notTestedCount" as const, label: "Chờ", fullLabel: "Chưa thử nghiệm", color: "#faad14" },
  { key: "waitingApprovalCount" as const, label: "Duyệt", fullLabel: "Chờ duyệt KQ", color: "#722ed1" },
  { key: "rejectedCount" as const, label: "Trễ", fullLabel: "Từ chối", color: "#cf1322" },
  { key: "approvedCount" as const, label: "Xong", fullLabel: "Đã duyệt", color: "#52c41a" },
];

export type DeptWorkView = "table" | "chart";
export type StatisticsDetailTab = "monthly" | "department" | "tat";

export const getInitials = (name: string) => {
  const parts = name.split(/[\s.]+/).filter(Boolean);
  return parts.length >= 2
    ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
    : name.substring(0, 2).toUpperCase();
};

export const EMPTY_STYLE = (height: number | string) => ({
  height,
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
});
