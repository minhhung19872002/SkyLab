import type React from "react";
import type { IndicatorDto, IndicatorGroupDto, SpecimenTypeDto } from "../../../../services/masterDataService";
import type { ServiceCatalogItemDto } from "../../../../services/serviceCatalogService";
import { ALL_SPECIMEN_KEY, specimenKeyOf } from "../../ServiceCatalog/ServiceCatalog/utils";

/** Trang Dịch vụ & Bảng giá (tab services của Ngân hàng dữ liệu) */
export const SERVICE_CATALOG_URL = "/master-data?tab=services";
export const SERVICE_DECLARE_PATH = "/master-data/services/declare";

const ALL_SPECIMEN_PARAM = "all";
const NO_GROUP_ID = "__none__";
const NO_GROUP_NAME = "Chưa phân nhóm";
const NO_CATEGORY_NAME = "Khác";

export interface ServiceDeclarePrefill {
  /** Dịch vụ cấp 1 (nút "+ Thêm" trên thẻ dịch vụ của L2) */
  serviceGroupId?: string;
  testMethodId?: string;
  indicatorId?: string;
  /** null = Mọi nền mẫu */
  specimenTypeId?: string | null;
}

/** Link mở Phiếu khai báo có điền sẵn (nút "Tạo dịch vụ hàng loạt" / nhấp đúp ô trống ma trận) */
export const buildServiceDeclareUrl = (prefill?: ServiceDeclarePrefill | null): string => {
  const params = new URLSearchParams();
  if (prefill?.serviceGroupId) params.set("service", prefill.serviceGroupId);
  if (prefill?.testMethodId) params.set("method", prefill.testMethodId);
  if (prefill?.indicatorId) params.set("indicator", prefill.indicatorId);
  if (prefill && prefill.specimenTypeId !== undefined) {
    params.set("specimen", prefill.specimenTypeId ?? ALL_SPECIMEN_PARAM);
  }
  const qs = params.toString();
  return qs ? `${SERVICE_DECLARE_PATH}?${qs}` : SERVICE_DECLARE_PATH;
};

export const parseServiceDeclarePrefill = (params: URLSearchParams): ServiceDeclarePrefill => {
  const specimen = params.get("specimen");
  return {
    serviceGroupId: params.get("service") ?? undefined,
    testMethodId: params.get("method") ?? undefined,
    indicatorId: params.get("indicator") ?? undefined,
    specimenTypeId: specimen == null ? undefined : specimen === ALL_SPECIMEN_PARAM ? null : specimen,
  };
};

/** Bỏ dấu tiếng Việt + chữ thường — tìm kiếm không phân biệt dấu */
export const normalizeSearch = (value: string): string =>
  value
    .toLowerCase()
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/đ/g, "d");

/** Khóa chỉ tiêu × nền mẫu (danh sách phương pháp đã chọn) */
export const pickKeyOf = (indicatorId: string, specimenKey: string): string => `${indicatorId}|${specimenKey}`;

/** Khóa 1 dòng giá = chỉ tiêu × nền mẫu × phương pháp */
export const rowKeyOf = (indicatorId: string, specimenKey: string, methodId: string): string =>
  `${indicatorId}|${specimenKey}|${methodId}`;

export const rowKeyOfService = (s: Pick<ServiceCatalogItemDto, "indicatorId" | "specimenTypeId" | "testMethodId">): string =>
  rowKeyOf(s.indicatorId, specimenKeyOf(s.specimenTypeId), s.testMethodId);

/** 1 khối nền mẫu của phiếu. legacy = "Mọi nền mẫu" của dòng cũ (chỉ còn khi sửa dịch vụ, không thêm mới được) */
export interface DeclareColumn {
  key: string;
  specimenTypeId: string | null;
  name: string;
  legacy: boolean;
}

export const LEGACY_ALL_SPECIMEN_COLUMN: DeclareColumn = {
  key: ALL_SPECIMEN_KEY,
  specimenTypeId: null,
  name: "Mọi nền mẫu (dòng cũ)",
  legacy: true,
};

/**
 * Trạng thái 1 dòng giá:
 * new = tạo mới · own = dòng có sẵn của dịch vụ đang sửa ·
 * taken = bộ đã có ở dịch vụ khác / chưa thuộc dịch vụ → BA 07/12: thêm tên dịch vụ này, dùng chung ĐVT / giá / HĐ phụ (không sửa ở đây)
 */
export type DeclareRowState = "new" | "own" | "taken";

/** Bộ PP + Nền mẫu + Chỉ tiêu có thuộc tên dịch vụ `groupId` không (tên chính hoặc tên thêm) */
export const isServiceInGroup = (s: ServiceCatalogItemDto, groupId: string): boolean =>
  s.serviceGroupId === groupId || (s.extraServiceGroups ?? []).some((g) => g.id === groupId);

/** Các tên dịch vụ của bộ (tên chính trước), bỏ `exceptGroupId` */
export const serviceGroupNamesOf = (s: ServiceCatalogItemDto, exceptGroupId?: string | null): string[] =>
  s.serviceGroupId
    ? [
        ...(s.serviceGroupId !== exceptGroupId ? [s.serviceGroupName || "?"] : []),
        ...(s.extraServiceGroups ?? []).filter((g) => g.id !== exceptGroupId).map((g) => g.name),
      ]
    : [];

/** Bộ đang thuộc dịch vụ nào — để báo trên dòng "đã có" */
export const serviceOwnerName = (s: ServiceCatalogItemDto): string => {
  const names = serviceGroupNamesOf(s);
  return names.length > 0 ? names.map((n) => `“${n}”`).join(", ") : "";
};

export interface IndicatorTreeGroup {
  id: string;
  name: string;
  /** Chỉ tiêu đang hoạt động của nhóm (thứ tự master) */
  indicators: IndicatorDto[];
}

/** Chỉ tiêu phụ có chỉ tiêu cha trong danh sách → đi theo cha, không chọn riêng */
export const isFollowingSub = (ind: IndicatorDto, ids: Set<string>): boolean =>
  !!ind.parentIndicatorId && ids.has(ind.parentIndicatorId);

/** Cây chỉ tiêu: mọi chỉ tiêu đang hoạt động (trừ chỉ tiêu phụ — hiện dưới cha), gom theo danh mục Nhóm chỉ tiêu */
export const buildIndicatorTree = (indicators: IndicatorDto[], groups: IndicatorGroupDto[]): IndicatorTreeGroup[] => {
  const byGroup = new Map<string, IndicatorDto[]>();
  const ids = new Set(indicators.map((i) => i.id));
  for (const ind of indicators) {
    if (!ind.isActive || isFollowingSub(ind, ids)) continue;
    const gid = ind.indicatorGroupId || NO_GROUP_ID;
    const list = byGroup.get(gid);
    if (list) list.push(ind);
    else byGroup.set(gid, [ind]);
  }
  const tree: IndicatorTreeGroup[] = groups
    .filter((g) => byGroup.has(g.id))
    .map((g) => ({ id: g.id, name: g.name, indicators: byGroup.get(g.id) ?? [] }));
  const known = new Set(tree.map((g) => g.id));
  // Nhóm đã ngừng / không có trong danh mục → vẫn cho chọn chỉ tiêu, gom vào "Chưa phân nhóm"
  const orphans = [...byGroup.entries()].filter(([gid]) => !known.has(gid)).flatMap(([, list]) => list);
  if (orphans.length > 0) tree.push({ id: NO_GROUP_ID, name: NO_GROUP_NAME, indicators: orphans });
  return tree;
};

export interface SpecimenCategoryGroup {
  name: string;
  items: SpecimenTypeDto[];
}

export const groupSpecimensByCategory = (specimens: SpecimenTypeDto[], query: string): SpecimenCategoryGroup[] => {
  const q = normalizeSearch(query.trim());
  const groups = new Map<string, SpecimenTypeDto[]>();
  for (const s of specimens) {
    const cat = s.sampleTypeCategoryName || NO_CATEGORY_NAME;
    if (q && !normalizeSearch(`${s.name} ${cat}`).includes(q)) continue;
    const list = groups.get(cat);
    if (list) list.push(s);
    else groups.set(cat, [s]);
  }
  return [...groups.entries()]
    .sort((a, b) => a[0].localeCompare(b[0], "vi"))
    .map(([name, items]) => ({ name, items }));
};

/** ① Tên dịch vụ: tìm dịch vụ trùng tên (bỏ qua dịch vụ đang sửa) — so chữ thường, giữ dấu (giống BE) */
export const findServiceGroupByName = <T extends { id: string; name: string }>(
  groups: T[],
  name: string,
  excludeId?: string
): T | undefined => {
  const lower = name.trim().toLowerCase();
  if (!lower) return undefined;
  return groups.find((g) => g.id !== excludeId && g.name.trim().toLowerCase() === lower);
};

/** Thêm các phần tử chưa có vào cuối (giữ thứ tự) */
export const mergeUnique = (base: string[], extra: string[]): string[] => {
  const seen = new Set(base);
  return [...base, ...extra.filter((x) => !seen.has(x) && (seen.add(x), true))];
};

/** ĐVT tối đa trên phiếu (theo mẫu BA) */
export const UNIT_MAX_LENGTH = 30;

export type QuickFillScope = "empty" | "all";

/** Ô số bước ①②③④: xong = xanh lá, đang làm = xanh dương, chưa tới = xám */
export const stepBadgeStyle = (done: boolean, active: boolean): React.CSSProperties => ({
  flex: "none",
  width: 22,
  height: 22,
  borderRadius: 11,
  display: "inline-flex",
  alignItems: "center",
  justifyContent: "center",
  fontSize: 12,
  fontWeight: 500,
  ...(done
    ? { background: "#389e0d", color: "#fff" }
    : active
      ? { background: "#096dd9", color: "#fff", boxShadow: "0 0 0 3px #bae0ff" }
      : { background: "#f0f2f5", color: "#595959", border: "1px solid #d9d9d9" }),
});

export const PILL_STYLE: React.CSSProperties = {
  fontSize: 13,
  lineHeight: "22px",
  padding: "0 10px",
  borderRadius: 11,
  border: "1px solid",
  whiteSpace: "nowrap",
};
