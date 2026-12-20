/** Nhóm danh mục trên sidebar master data (theo mockup BA "Sidebar Danh mục", 01/12/2026) */
export interface CategoryGroupColor {
  /** Màu icon / vạch / viền */
  c: string;
  /** Nền nhạt (chip icon, mục đang chọn) */
  bg: string;
  /** Màu chữ khi đang chọn */
  t: string;
}

export interface CategoryGroup {
  id: string;
  name: string;
  /** SVG path (viewBox 24, stroke) */
  icon: string;
  color: CategoryGroupColor;
  /** Key danh mục trong categoryLabels, đúng thứ tự hiển thị */
  keys: string[];
}

export const CATEGORY_GROUPS: CategoryGroup[] = [
  {
    id: "th",
    name: "Thử nghiệm",
    icon: "M10 2v7.527a2 2 0 0 1-.211.896L4.72 20.55a1 1 0 0 0 .9 1.45h12.76a1 1 0 0 0 .9-1.45l-5.069-10.127A2 2 0 0 1 14 9.527V2M8.5 2h7M7 16h10",
    color: { c: "#0a84d0", bg: "#cfe7f5", t: "#005a96" },
    keys: ["indicators", "indicatorGroups", "testMethods", "standards"],
  },
  {
    id: "mau",
    name: "Mẫu",
    icon: "M12 22a7 7 0 0 0 7-7c0-2-1-3.9-3-5.5s-3.5-4-4-6.5c-.5 2.5-2 4.9-4 6.5C6 11.1 5 13 5 15a7 7 0 0 0 7 7z",
    color: { c: "#722ed1", bg: "#f3ebff", t: "#531dab" },
    keys: ["specimenTypes", "sampleTypeCategories", "formTemplates", "measureUnits", "sampleConditions"],
  },
  {
    id: "kho",
    name: "Kho & Vật tư",
    icon: "M11 21.73a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73zM12 22V12M3.3 7 12 12l8.7-5M7.5 4.27l9 5.15",
    color: { c: "#d97706", bg: "#f6e6c4", t: "#7a4e00" },
    keys: ["storageLocations"],
  },
  {
    id: "dv",
    name: "Dịch vụ & Bảng giá",
    icon: "M15 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7zM14 2v4a2 2 0 0 0 2 2h4M10 9H8M16 13H8M16 17H8",
    color: { c: "#389e0d", bg: "#e3f4d7", t: "#237804" },
    keys: ["services"],
  },
  {
    id: "tc",
    name: "Tổ chức",
    icon: "M3 21h18M5 21V7l8-4v18M19 21V11l-6-4M9 9v.01M9 12v.01M9 15v.01M9 18v.01",
    color: { c: "#0f766e", bg: "#dcf3f0", t: "#0b5c56" },
    keys: ["laboratories", "departments"],
  },
  {
    id: "kq",
    name: "Kết quả & Ghi chú",
    icon: "M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2M9 2h6a1 1 0 0 1 1 1v2a1 1 0 0 1-1 1H9a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1zM9 14l2 2 4-4",
    color: { c: "#c41d7f", bg: "#fde8f3", t: "#9e1068" },
    keys: ["testResultValues", "notes"],
  },
];

/** Danh mục mới chưa gán nhóm rơi vào đây để không bị mất khỏi sidebar */
export const OTHER_CATEGORY_GROUP: CategoryGroup = {
  id: "khac",
  name: "Khác",
  icon: "M20 20a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.9a2 2 0 0 1-1.69-.9L9.6 3.9A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2z",
  color: { c: "#3b5568", bg: "#e0e9f0", t: "#0b2233" },
  keys: [],
};

export const ALL_CATEGORY_GROUP_IDS = [...CATEGORY_GROUPS.map((g) => g.id), OTHER_CATEGORY_GROUP.id];

export const getCategoryGroupId = (key: string): string =>
  CATEGORY_GROUPS.find((g) => g.keys.includes(key))?.id ?? OTHER_CATEGORY_GROUP.id;

const SIDEBAR_ORDER = CATEGORY_GROUPS.flatMap((g) => g.keys);

/** Thứ tự danh mục đúng như sidebar hiển thị (nhóm "Khác" xếp cuối) */
export const compareBySidebarOrder = (a: string, b: string): number => {
  const ia = SIDEBAR_ORDER.indexOf(a);
  const ib = SIDEBAR_ORDER.indexOf(b);
  return (ia === -1 ? SIDEBAR_ORDER.length : ia) - (ib === -1 ? SIDEBAR_ORDER.length : ib);
};
