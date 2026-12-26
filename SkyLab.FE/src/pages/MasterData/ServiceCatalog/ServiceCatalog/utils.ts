import dayjs from "dayjs";
import * as XLSX from "xlsx";
import {
  ServiceImportRowResult,
  type ServiceCatalogItemDto,
  type ServiceGroupDto,
  type ServiceImportRowDto,
  type ServiceImportRowInput,
} from "../../../../services/serviceCatalogService";

/** Nền mẫu "Mọi nền mẫu" (dịch vụ không gắn nền mẫu) */
export const ALL_SPECIMEN_KEY = "__all__";
export const ALL_SPECIMEN_NAME = "Mọi nền mẫu";

/** Giá trị "Chưa thuộc dịch vụ" (serviceGroupId null) — dùng làm khoá thẻ và option trong Select */
export const NO_GROUP_KEY = "__none__";
export const NO_GROUP_NAME = "Chưa thuộc dịch vụ";

export const specimenKeyOf = (specimenTypeId?: string | null): string => specimenTypeId || ALL_SPECIMEN_KEY;

export const formatPrice = (value?: number | null): string =>
  value == null ? "—" : new Intl.NumberFormat("vi-VN").format(value);

/** Dịch vụ chưa nhập giá (UnitPrice null) */
export const PENDING_PRICE_LABEL = "Chờ định giá";

export const formatShortDate = (value?: string | null): string => (value ? dayjs(value).format("DD/MM/YYYY") : "—");

export const serviceDisplayName = (s: ServiceCatalogItemDto): string =>
  `${s.indicatorName} · ${s.specimenTypeName || ALL_SPECIMEN_NAME} · ${s.testMethodName}`;

const compareVi = (a?: string | null, b?: string | null) => (a ?? "").localeCompare(b ?? "", "vi");

/** "Mọi nền mẫu" luôn đứng đầu */
const compareSpecimenKey = (a: string, b: string) =>
  a === b ? 0 : a === ALL_SPECIMEN_KEY ? -1 : b === ALL_SPECIMEN_KEY ? 1 : 0;

// ===================== Danh sách Dịch vụ → Nền mẫu → Chỉ tiêu =====================

/** "Mở đến": cấp sâu nhất được mở mặc định */
export type ServiceOpenLevel = "service" | "specimen" | "indicator";

/** Lọc nhanh */
export type ServiceQuickFilter = "all" | "pending" | "subcontract";

/** Giá sửa chưa lưu: serviceId → giá mới */
export type PriceEdits = ReadonlyMap<string, number>;

/** Giá đang hiển thị (ưu tiên giá vừa sửa chưa lưu) */
export const effectivePriceOf = (s: ServiceCatalogItemDto, edits: PriceEdits): number | null =>
  edits.get(s.id) ?? s.priceAtDate ?? null;

/**
 * Chờ định giá = dịch vụ đang dùng mà chưa có giá.
 * BA (19/11): "Mọi nền mẫu" chỉ là 1 nền mẫu bình thường (khai báo giá chọn "Mọi nền mẫu" thì dịch vụ rơi vào đó),
 * KHÔNG kế thừa giá sang nền mẫu khác.
 */
export const isPendingPrice = (s: ServiceCatalogItemDto, edits: PriceEdits): boolean =>
  !isSubRow(s) && s.isActive && effectivePriceOf(s, edits) == null;

export const hasSubcontract = (s: ServiceCatalogItemDto): boolean => !isSubRow(s) && s.isSubcontract;

// ===================== Chỉ tiêu phụ đi theo chỉ tiêu cha =====================

/** Dòng chỉ tiêu phụ đi theo dòng cha (giá chỉ ở cha) — xem `markSubRows` */
export const isSubRow = (s: ServiceCatalogItemDto): boolean => s.parentRowId != null;

const rowKeyOf = (indicatorId: string, testMethodId: string, specimenTypeId?: string | null) =>
  `${indicatorId}|${testMethodId}|${specimenTypeId ?? ""}`;

/**
 * BA 15/12: giá chỉ ở chỉ tiêu cha, chỉ tiêu phụ đi kèm cha. "Khai báo dịch vụ" / Nhập Excel vẫn tạo dòng cho con
 * → dòng con có dòng cha cùng phương pháp + nền mẫu được gắn `parentRowId` (giống BE bỏ dòng con khi tạo phiếu).
 * Dòng con không có dòng cha cùng phương pháp + nền mẫu → vẫn là dịch vụ thường (nhập giá riêng).
 * Chỉ tạo object mới khi giá trị đổi → React.memo của các dòng khác không bị phá.
 */
export const markSubRows = (services: ServiceCatalogItemDto[]): ServiceCatalogItemDto[] => {
  const rowIdByKey = new Map<string, string>();
  for (const s of services) {
    const key = rowKeyOf(s.indicatorId, s.testMethodId, s.specimenTypeId);
    if (!rowIdByKey.has(key)) rowIdByKey.set(key, s.id);
  }
  return services.map((s) => {
    const parentRowId = s.parentIndicatorId
      ? rowIdByKey.get(rowKeyOf(s.parentIndicatorId, s.testMethodId, s.specimenTypeId))
      : undefined;
    if (s.parentRowId === parentRowId) return s;
    if (parentRowId === undefined) {
      const { parentRowId: _parentRowId, ...rest } = s;
      return rest;
    }
    return { ...s, parentRowId };
  });
};

/**
 * Dòng con đi theo dòng cha khi lọc: lọc trên dòng cha (dòng con khớp ô tìm → hiện dòng cha của nó),
 * rồi gắn lại mọi dòng con của các dòng cha đang hiện. Giữ thứ tự của `all`.
 */
export const followParentRows = (
  filtered: ServiceCatalogItemDto[],
  all: ServiceCatalogItemDto[]
): ServiceCatalogItemDto[] => {
  if (!all.some(isSubRow)) return filtered;
  const shown = new Set<string>();
  for (const s of filtered) shown.add(s.parentRowId ?? s.id);
  const result = all.filter((s) => shown.has(s.parentRowId ?? s.id));
  // Không đổi gì → giữ reference cũ (useMemo phía sau khỏi tính lại)
  return result.length === filtered.length && result.every((s, i) => s === filtered[i]) ? filtered : result;
};

/** Dòng chỉ tiêu phụ của dòng cha cùng thẻ tên dịch vụ — đổi dịch vụ / xóa dòng cha thì con đi theo */
export const subRowIdsInCard = (
  parent: ServiceCatalogItemDto,
  services: readonly ServiceCatalogItemDto[],
  cardGroupId: string | null
): string[] =>
  services
    .filter((s) => {
      if (s.parentRowId !== parent.id) return false;
      const memberIds = groupIdsOf(s);
      return cardGroupId ? memberIds.includes(cardGroupId) : memberIds.length === 0;
    })
    .map((s) => s.id);

// ===================== Chọn nhiều dòng → áp cùng giá =====================

/** Dòng tích chọn được để áp giá: dịch vụ đang dùng (dòng "Ngừng" không sửa giá), không phải dòng chỉ tiêu phụ */
export const isSelectableService = (s: ServiceCatalogItemDto): boolean => s.isActive && !isSubRow(s);

/** Ghi cùng 1 giá vào bản nháp cho các dịch vụ; trùng giá gốc = bỏ sửa (như sửa tay từng ô) */
export const applyPriceToEdits = (
  edits: PriceEdits,
  services: readonly ServiceCatalogItemDto[],
  price: number
): PriceEdits => {
  const next = new Map(edits);
  for (const s of services) {
    if (price === (s.priceAtDate ?? null)) next.delete(s.id);
    else next.set(s.id, price);
  }
  return next;
};

/** Trạng thái ô tích của 1 nhóm dòng: chưa chọn / chọn 1 phần / chọn hết */
export const selectionStateOf = (
  ids: readonly string[],
  selected: ReadonlySet<string>
): { checked: boolean; indeterminate: boolean } => {
  const count = ids.reduce((n, id) => (selected.has(id) ? n + 1 : n), 0);
  return { checked: count > 0 && count === ids.length, indeterminate: count > 0 && count < ids.length };
};

/** Số request lưu giá chạy song song (chọn tất cả vài trăm dòng → không bắn cùng lúc) */
export const SAVE_PRICE_CONCURRENCY = 10;

/** Như Promise.allSettled nhưng chỉ chạy tối đa `limit` việc cùng lúc; kết quả giữ đúng thứ tự `items` */
export const settleWithConcurrency = async <T, R>(
  items: readonly T[],
  limit: number,
  run: (item: T) => Promise<R>
): Promise<PromiseSettledResult<R>[]> => {
  const results = new Array<PromiseSettledResult<R>>(items.length);
  let nextIndex = 0;
  const worker = async () => {
    while (nextIndex < items.length) {
      const i = nextIndex++;
      try {
        results[i] = { status: "fulfilled", value: await run(items[i]) };
      } catch (reason) {
        results[i] = { status: "rejected", reason };
      }
    }
  };
  await Promise.all(Array.from({ length: Math.min(limit, items.length) }, worker));
  return results;
};

/** So khớp không dấu: "dinh duong" khớp "dinh dưỡng" */
export const foldText = (value?: string | null): string =>
  (value ?? "")
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .toLowerCase();

export interface ServiceBaseFilter {
  keyword: string;
  testMethodId?: string;
  specimenKey?: string;
}

/** Lọc theo ô tìm + phương pháp + nền mẫu (chưa áp lọc nhanh — để đếm số trên nút lọc nhanh) */
export const filterServices = (services: ServiceCatalogItemDto[], f: ServiceBaseFilter): ServiceCatalogItemDto[] => {
  const kw = foldText(f.keyword.trim());
  return services.filter(
    (s) =>
      (!f.testMethodId || s.testMethodId === f.testMethodId) &&
      (!f.specimenKey || specimenKeyOf(s.specimenTypeId) === f.specimenKey) &&
      (!kw ||
        foldText(
          [
            s.indicatorName,
            s.specimenTypeName || ALL_SPECIMEN_NAME,
            s.serviceCode,
            s.serviceGroupName,
            s.serviceGroupCode,
            ...(s.extraServiceGroups ?? []).map((g) => `${g.name} ${g.code}`),
            s.indicatorGroupName,
            s.testMethodName,
          ].join(" ")
        ).includes(kw))
  );
};

export const applyQuickFilter = (
  services: ServiceCatalogItemDto[],
  quick: ServiceQuickFilter,
  edits: PriceEdits
): ServiceCatalogItemDto[] => {
  if (quick === "pending") return services.filter((s) => isPendingPrice(s, edits));
  if (quick === "subcontract") return services.filter(hasSubcontract);
  return services;
};

export interface FilterOption {
  value: string;
  label: string;
}

const buildCountOptions = (
  services: ServiceCatalogItemDto[],
  keyOf: (s: ServiceCatalogItemDto) => string,
  labelOf: (s: ServiceCatalogItemDto) => string,
  compareKey: (a: string, b: string) => number = () => 0
): FilterOption[] => {
  const map = new Map<string, { label: string; count: number }>();
  for (const s of services) {
    const key = keyOf(s);
    const cur = map.get(key);
    if (cur) cur.count += 1;
    else map.set(key, { label: labelOf(s), count: 1 });
  }
  return [...map.entries()]
    .sort((a, b) => compareKey(a[0], b[0]) || compareVi(a[1].label, b[1].label))
    .map(([value, v]) => ({ value, label: `${v.label} (${v.count})` }));
};

/** Lựa chọn lọc phương pháp: "Tên (số dịch vụ)" */
export const buildMethodOptions = (services: ServiceCatalogItemDto[]): FilterOption[] =>
  buildCountOptions(services, (s) => s.testMethodId, (s) => s.testMethodName);

/** Lựa chọn lọc nền mẫu ("Mọi nền mẫu" đứng đầu) */
export const buildSpecimenOptions = (services: ServiceCatalogItemDto[]): FilterOption[] =>
  buildCountOptions(
    services,
    (s) => specimenKeyOf(s.specimenTypeId),
    (s) => s.specimenTypeName || ALL_SPECIMEN_NAME,
    compareSpecimenKey
  );

export interface ServiceSpecimenBlock {
  /** Khoá gập/mở: "N:<nhóm>|<nền mẫu>" */
  foldKey: string;
  specimenKey: string;
  specimenTypeId: string | null;
  name: string;
  isAll: boolean;
  /** Theo thứ tự hiển thị: dòng chỉ tiêu phụ nằm ngay dưới dòng cha */
  services: ServiceCatalogItemDto[];
  /** Số dòng chỉ tiêu (không đếm dòng chỉ tiêu phụ đi theo cha) */
  indicatorCount: number;
  pendingCount: number;
}

/** 1 thẻ "Dịch vụ" = 1 ServiceGroup (NDVxxxx); groupId null = "Chưa thuộc dịch vụ" */
export interface ServiceGroupCard {
  /** Khoá gập/mở: "S:<nhóm>" */
  foldKey: string;
  groupId: string | null;
  /** Mã dịch vụ NDVxxxx (null với thẻ "Chưa thuộc dịch vụ") */
  code: string | null;
  name: string;
  initials: string;
  specimenCount: number;
  indicatorCount: number;
  methodCount: number;
  pendingCount: number;
  subcontractCount: number;
  priceRangeText: string;
  specimens: ServiceSpecimenBlock[];
}

const NO_GROUP_FOLD_KEY = `S:${NO_GROUP_KEY}`;

export const initialsOf = (name: string): string =>
  name
    .split(/\s+/)
    .filter(Boolean)
    .map((t) => t[0])
    .join("")
    .slice(0, 2)
    .toUpperCase();

export const formatPriceRange = (prices: number[]): string => {
  if (prices.length === 0) return "Chưa có giá";
  const min = Math.min(...prices);
  const max = Math.max(...prices);
  return min === max ? `${formatPrice(min)} đ` : `${formatPrice(min)} – ${formatPrice(max)} đ`;
};

const buildSpecimenBlocks = (groupKey: string, items: ServiceCatalogItemDto[], edits: PriceEdits) => {
  const blocks = new Map<string, ServiceSpecimenBlock>();
  for (const s of items) {
    const specimenKey = specimenKeyOf(s.specimenTypeId);
    let b = blocks.get(specimenKey);
    if (!b) {
      b = {
        foldKey: `N:${groupKey}|${specimenKey}`,
        specimenKey,
        specimenTypeId: s.specimenTypeId ?? null,
        name: s.specimenTypeName || ALL_SPECIMEN_NAME,
        isAll: specimenKey === ALL_SPECIMEN_KEY,
        services: [],
        indicatorCount: 0,
        pendingCount: 0,
      };
      blocks.set(specimenKey, b);
    }
    b.services.push(s);
    if (!isSubRow(s)) b.indicatorCount += 1;
    if (isPendingPrice(s, edits)) b.pendingCount += 1;
  }
  const result = [...blocks.values()].sort(
    (a, b) => compareSpecimenKey(a.specimenKey, b.specimenKey) || compareVi(a.name, b.name)
  );
  for (const b of result) b.services = orderWithSubRows(b.services);
  return result;
};

const compareServiceRow = (x: ServiceCatalogItemDto, y: ServiceCatalogItemDto) =>
  compareVi(x.indicatorName, y.indicatorName) || compareVi(x.testMethodName, y.testMethodName);

/** Xếp theo tên chỉ tiêu; dòng chỉ tiêu phụ ngay dưới dòng cha (cha không cùng khối → xếp như dòng thường) */
const orderWithSubRows = (services: ServiceCatalogItemDto[]): ServiceCatalogItemDto[] => {
  const ids = new Set(services.map((s) => s.id));
  const childrenOf = new Map<string, ServiceCatalogItemDto[]>();
  const top: ServiceCatalogItemDto[] = [];
  for (const s of services) {
    if (s.parentRowId && ids.has(s.parentRowId)) {
      const list = childrenOf.get(s.parentRowId);
      if (list) list.push(s);
      else childrenOf.set(s.parentRowId, [s]);
    } else {
      top.push(s);
    }
  }
  if (childrenOf.size === 0) return top.sort(compareServiceRow);
  return top
    .sort(compareServiceRow)
    .flatMap((s) => [s, ...(childrenOf.get(s.id)?.sort(compareServiceRow) ?? [])]);
};

/**
 * Gom dịch vụ: Dịch vụ (ServiceGroup, khai báo ở phiếu) ▸ Nền mẫu ▸ Chỉ tiêu (mỗi dòng 1 phương pháp). Dòng cũ chưa gắn → "Chưa thuộc dịch vụ" (cuối).
 * `emptyGroups`: tên dịch vụ chưa có dòng nào → vẫn hiện thẻ rỗng để đổi tên / xóa / thêm chỉ tiêu.
 */
export const buildServiceGroups = (
  services: ServiceCatalogItemDto[],
  edits: PriceEdits,
  emptyGroups: readonly ServiceGroupDto[] = []
): ServiceGroupCard[] => {
  const groups = new Map<string, { id: string | null; code: string | null; name: string; items: ServiceCatalogItemDto[] }>();
  for (const g of emptyGroups) {
    groups.set(g.id, { id: g.id, code: g.code, name: g.name, items: [] });
  }
  // BA 07/12: 1 bộ thuộc nhiều tên dịch vụ → hiện ở mọi thẻ; bản ở thẻ khác tên chính mang cardGroupId của thẻ đó
  for (const s of services) {
    for (const m of memberGroupsOf(s)) {
      const key = m.id ?? NO_GROUP_KEY;
      let g = groups.get(key);
      if (!g) {
        g = { id: m.id, code: m.code, name: m.name, items: [] };
        groups.set(key, g);
      }
      const isPrimary = m.id === (s.serviceGroupId ?? null);
      g.items.push(isPrimary && s.cardGroupId === undefined ? s : { ...s, cardGroupId: m.id });
    }
  }

  const cards: ServiceGroupCard[] = [];
  for (const [groupKey, g] of groups) {
    const specimens = buildSpecimenBlocks(groupKey, g.items, edits);
    // Dòng chỉ tiêu phụ đi theo cha: không tính số chỉ tiêu / khoảng giá
    const mainItems = g.items.filter((s) => !isSubRow(s));
    const prices = mainItems.map((s) => effectivePriceOf(s, edits)).filter((p): p is number => p != null && p > 0);
    cards.push({
      foldKey: `S:${groupKey}`,
      groupId: g.id,
      code: g.code,
      name: g.name,
      initials: initialsOf(g.name),
      specimenCount: specimens.length,
      indicatorCount: new Set(mainItems.map((s) => s.indicatorId)).size,
      methodCount: new Set(g.items.map((s) => s.testMethodId)).size,
      pendingCount: specimens.reduce((n, b) => n + b.pendingCount, 0),
      subcontractCount: g.items.filter(hasSubcontract).length,
      priceRangeText: formatPriceRange(prices),
      specimens,
    });
  }
  return cards.sort((a, b) =>
    a.foldKey === NO_GROUP_FOLD_KEY ? 1 : b.foldKey === NO_GROUP_FOLD_KEY ? -1 : compareVi(a.name, b.name)
  );
};

export type FoldState = Readonly<Record<string, boolean>>;

/**
 * Tên dịch vụ chưa có dòng nào (kể cả dòng bị lọc ẩn). Đang lọc phương pháp / nền mẫu / lọc nhanh → không hiện;
 * đang gõ tìm → chỉ hiện nhóm khớp tên / mã.
 */
export const findEmptyGroups = (
  groups: readonly ServiceGroupDto[],
  services: readonly ServiceCatalogItemDto[],
  f: ServiceBaseFilter & { quickFilter: ServiceQuickFilter }
): ServiceGroupDto[] => {
  if (f.testMethodId || f.specimenKey || f.quickFilter !== "all") return [];
  const used = new Set(services.flatMap((s) => groupIdsOf(s)));
  const kw = foldText(f.keyword.trim());
  return groups.filter((g) => !used.has(g.id) && (!kw || foldText(`${g.name} ${g.code}`).includes(kw)));
};

/** Thẻ dịch vụ mở? Người dùng đã bấm thì theo đó, chưa thì theo "Mở đến" */
export const isServiceOpen = (fold: FoldState, key: string, level: ServiceOpenLevel): boolean =>
  fold[key] ?? level !== "service";

/** Khối nền mẫu mở? */
export const isSpecimenOpen = (fold: FoldState, key: string, level: ServiceOpenLevel): boolean =>
  fold[key] ?? level === "indicator";

// ===================== Nhập / xuất Excel Template_BangGiaDichVu (mẫu BA) =====================

/** Sheet dữ liệu: mẫu BA "Data"; file mẫu cũ "Dich_vu_bang_gia" vẫn đọc được */
const SERVICE_IMPORT_SHEETS = ["Data", "Dich_vu_bang_gia"] as const;
export const SERVICE_IMPORT_TEMPLATE_NAME = "Template_BangGiaDichVu.xlsx";
export const serviceExportFileName = (): string => `BangGiaDichVu_${dayjs().format("YYYY-MM-DD")}.xlsx`;

type ServiceImportField = Exclude<keyof ServiceImportRowInput, "line">;

/**
 * Nhận cột theo tiêu đề (không dấu, không phân biệt hoa thường) — không phụ thuộc thứ tự cột.
 * Lấy cột khớp đầu tiên cho mỗi trường → "Chỉ tiêu phụ" phải đứng trước "Chỉ tiêu".
 */
const SERVICE_IMPORT_HEADERS: ReadonlyArray<[ServiceImportField, RegExp]> = [
  ["serviceGroupName", /^ten dich vu/],
  ["testMethodName", /^(ten )?phuong phap/],
  ["specimenTypeName", /^nen mau/],
  ["subIndicatorName", /^chi tieu phu/],
  ["indicatorName", /^chi tieu/],
  ["unit", /^(dvt|don vi tinh)/],
  ["unitPrice", /^don gia/],
  ["subcontract", /^(hop dong phu|hd phu)/],
  ["action", /^thao tac/],
];

const REQUIRED_IMPORT_COLUMNS: ReadonlyArray<[ServiceImportField, string]> = [
  ["serviceGroupName", "Tên dịch vụ"],
  ["testMethodName", "Tên phương pháp"],
  ["specimenTypeName", "Nền mẫu"],
  ["indicatorName", "Chỉ tiêu"],
  ["action", "Thao tác"],
];

const headerKey = (value: unknown): string => foldText(String(value ?? "")).replace(/\s+/g, " ").trim();

/**
 * Ô → chuỗi gửi BE. Ô số gửi dạng invariant; số có đúng 3 chữ số thập phân ("1.234") thêm "0"
 * để BE không hiểu nhầm thành 1.234 nghìn kiểu vi-VN.
 */
const cellText = (value: unknown): string => {
  if (typeof value === "number") {
    const text = String(value);
    return /\.\d{3}$/.test(text) ? `${text}0` : text;
  }
  return String(value ?? "").trim();
};

/**
 * Đọc sheet "Data" (file cũ: "Dich_vu_bang_gia"; không có thì sheet đầu): tìm dòng tiêu đề trong 10 dòng đầu, map cột theo tên.
 * line = số dòng Excel; bỏ dòng trống hoàn toàn. Sai cấu trúc → throw Error (message hiển thị cho người dùng).
 */
export const parseServiceImportFile = async (file: File): Promise<ServiceImportRowInput[]> => {
  const wb = XLSX.read(await file.arrayBuffer(), { type: "array" });
  const sheetName = SERVICE_IMPORT_SHEETS.find((name) => wb.Sheets[name]) ?? wb.SheetNames[0];
  const ws = wb.Sheets[sheetName];
  const ref = ws?.["!ref"];
  if (!ref) throw new Error("File không có dữ liệu");
  const end = XLSX.utils.decode_range(ref).e;
  // Đọc cố định từ A1 để chỉ số mảng = số dòng Excel − 1
  const matrix = XLSX.utils.sheet_to_json<unknown[]>(ws, {
    header: 1,
    defval: "",
    blankrows: true,
    range: { s: { r: 0, c: 0 }, e: end },
  });

  const headerIdx = matrix
    .slice(0, 10)
    .findIndex((row) => row.some((c) => /^ten dich vu/.test(headerKey(c))) && row.some((c) => /^chi tieu/.test(headerKey(c))));
  if (headerIdx < 0) {
    throw new Error(`Không tìm thấy dòng tiêu đề (Tên dịch vụ, Nền mẫu, Chỉ tiêu, Tên phương pháp…) — hãy dùng file mẫu`);
  }

  const columns = new Map<ServiceImportField, number>();
  matrix[headerIdx].forEach((cell, idx) => {
    const key = headerKey(cell);
    const match = SERVICE_IMPORT_HEADERS.find(([field, re]) => !columns.has(field) && re.test(key));
    if (match) columns.set(match[0], idx);
  });
  const missing = REQUIRED_IMPORT_COLUMNS.filter(([field]) => !columns.has(field)).map(([, label]) => label);
  if (missing.length > 0) {
    const hint = missing.includes("Thao tác") ? " (A = thêm, U = cập nhật, D = xóa)" : "";
    throw new Error(`File thiếu cột: ${missing.join(", ")}${hint} — tải file mẫu mới hoặc bổ sung cột`);
  }

  const rows: ServiceImportRowInput[] = [];
  for (let r = headerIdx + 1; r < matrix.length; r += 1) {
    const raw = matrix[r] ?? [];
    const row: ServiceImportRowInput = { line: r + 1 };
    let blank = true;
    columns.forEach((idx, field) => {
      const text = cellText(raw[idx]);
      if (text) blank = false;
      row[field] = text || null;
    });
    if (!blank) rows.push(row);
  }
  if (rows.length === 0) throw new Error("File không có dòng dữ liệu");
  return rows;
};

/** Dòng không ghi thao tác (dịch vụ điền sẵn trong file mẫu) — không hiện trong bảng kiểm tra */
export const isUntouchedImportRow = (r: ServiceImportRowDto): boolean =>
  r.result === ServiceImportRowResult.Skip && !r.action;

// ===================== Chuyển dịch vụ / HĐ phụ =====================

/** HĐ phụ khi chuyển nhiều dòng: giữ nguyên / có / không */
export type SubcontractChoice = "keep" | "yes" | "no";

export interface AssignServiceFormData {
  /** NO_GROUP_KEY = "Chưa thuộc dịch vụ" */
  serviceGroupKey: string;
  subcontract: SubcontractChoice;
}

/** Đối tượng đang chuyển: 1 dòng (đổi cả HĐ phụ) hoặc cả nền mẫu trong 1 thẻ */
export interface AssignTarget {
  title: string;
  serviceIds: string[];
  /** Nhóm hiện tại (để mặc định + báo "không đổi") */
  currentGroupKey: string;
  single: boolean;
}

export interface GroupOption {
  value: string;
  label: string;
  /** Chuỗi không dấu để tìm */
  search: string;
}

export const buildGroupOptions = (groups: readonly ServiceGroupDto[]): GroupOption[] => [
  ...[...groups]
    .sort((a, b) => compareVi(a.name, b.name))
    .map((g) => ({ value: g.id, label: `${g.code} · ${g.name}`, search: foldText(`${g.code} ${g.name}`) })),
  { value: NO_GROUP_KEY, label: NO_GROUP_NAME, search: foldText(NO_GROUP_NAME) },
];

export const groupKeyOf = (serviceGroupId?: string | null): string => serviceGroupId || NO_GROUP_KEY;

/** Mọi tên dịch vụ của bộ (tên chính trước). Rỗng = "Chưa thuộc dịch vụ" */
export const groupIdsOf = (s: ServiceCatalogItemDto): string[] =>
  s.serviceGroupId ? [s.serviceGroupId, ...(s.extraServiceGroups ?? []).map((g) => g.id)] : [];

/** Thẻ tên dịch vụ của bộ: [{ id: null }] = "Chưa thuộc dịch vụ" */
export const memberGroupsOf = (
  s: ServiceCatalogItemDto
): { id: string | null; code: string | null; name: string }[] =>
  s.serviceGroupId
    ? [
        { id: s.serviceGroupId, code: s.serviceGroupCode ?? null, name: s.serviceGroupName || NO_GROUP_NAME },
        ...(s.extraServiceGroups ?? [])
          .filter((g) => g.id !== s.serviceGroupId)
          .map((g) => ({ id: g.id, code: g.code ?? null, name: g.name })),
      ]
    : [{ id: null, code: null, name: NO_GROUP_NAME }];

/** Thẻ tên dịch vụ đang chứa dòng (dòng nằm ở thẻ tên phụ có cardGroupId) */
export const cardGroupIdOf = (s: ServiceCatalogItemDto): string | null =>
  s.cardGroupId !== undefined ? s.cardGroupId : (s.serviceGroupId ?? null);

export const cardGroupNameOf = (s: ServiceCatalogItemDto): string => {
  const id = cardGroupIdOf(s);
  return memberGroupsOf(s).find((g) => g.id === id)?.name ?? NO_GROUP_NAME;
};

/** Các tên dịch vụ khác (ngoài thẻ đang xem) cũng chứa bộ này */
export const otherGroupNamesOf = (s: ServiceCatalogItemDto): string[] => {
  const id = cardGroupIdOf(s);
  return id ? memberGroupsOf(s).filter((g) => g.id !== id).map((g) => g.name) : [];
};

/** Bỏ trường chỉ dùng hiển thị trước khi đưa dòng về state */
export const stripCardGroup = (s: ServiceCatalogItemDto): ServiceCatalogItemDto => {
  if (s.cardGroupId === undefined && s.parentRowId === undefined) return s;
  const { cardGroupId: _cardGroupId, parentRowId: _parentRowId, ...rest } = s;
  return rest;
};

/** Áp kết quả chuyển lên danh sách đang hiển thị (không tải lại) */
export const applyAssign = (
  services: ServiceCatalogItemDto[],
  ids: ReadonlySet<string>,
  group: ServiceGroupDto | null | undefined,
  isSubcontract: boolean | null
): ServiceCatalogItemDto[] =>
  services.map((s) => {
    if (!ids.has(s.id)) return s;
    const next = { ...s };
    if (group !== undefined) {
      next.serviceGroupId = group?.id ?? null;
      next.serviceGroupCode = group?.code ?? null;
      next.serviceGroupName = group?.name ?? null;
    }
    if (isSubcontract != null) {
      next.isSubcontract = isSubcontract;
      if (!isSubcontract) {
        next.subcontractorId = null;
        next.subcontractorName = null;
      }
    }
    return next;
  });
