import dayjs, { type Dayjs } from "dayjs";
import type { EmployeeDto } from "../../../services/employeeService";
import type {
  CompetencyCatalogItemDto,
  CompetencyItemKeyDto,
} from "../../../services/technicianCompetencyService";

/** Chức vụ (theo chi nhánh) mới có tab Năng lực thử nghiệm — khớp TechnicianCompetencyConsts.TechnicianPosition */
export const TECHNICIAN_POSITION = "Thử nghiệm viên";

export const DATE_FORMAT = "DD/MM/YYYY";
export const API_DATE_FORMAT = "YYYY-MM-DD";
export const NO_EXPIRY_TEXT = "Không thời hạn";

export const EVIDENCE_ACCEPT = ".pdf,.doc,.docx,.xls,.xlsx";
export const EVIDENCE_EXTENSIONS = [".pdf", ".doc", ".docx", ".xls", ".xlsx"];
export const MAX_EVIDENCE_SIZE = 10 * 1024 * 1024;
export const MAX_REASON_LENGTH = 500;

// ---------- Hồ sơ năng lực chung (rich text, lưu HTML, không giới hạn độ dài) ----------

/** HTML không có chữ nào (vd "<p></p>" khi xoá hết nội dung editor) → coi là rỗng */
export const isBlankHtml = (html: string | null | undefined): boolean =>
  !html || !html.replace(/<[^>]*>/g, "").replace(/&nbsp;/gi, " ").trim();

const escapeHtml = (text: string) => text.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");

/** Dữ liệu cũ nhập dạng text thường → HTML (mỗi dòng 1 đoạn) để editor giữ xuống dòng */
export const toEditorHtml = (value: string | null): string | null => {
  if (isBlankHtml(value)) return null;
  if (/<[a-z][^>]*>/i.test(value!)) return value;
  return value!
    .split(/\r?\n/)
    .map((line) => `<p>${escapeHtml(line)}</p>`)
    .join("");
};

/** Thời hạn tính từ ngày đánh giá: 0 = Không thời hạn; null = người dùng tự chọn ngày hết hạn */
export type ExpiryPreset = 0 | 12 | 24 | null;

export const EXPIRY_PRESET_OPTIONS: { value: Exclude<ExpiryPreset, null>; label: string }[] = [
  { value: 0, label: NO_EXPIRY_TEXT },
  { value: 12, label: "12 tháng" },
  { value: 24, label: "24 tháng" },
];

export type CompetencyGroupBy = "specimenType" | "indicator" | "method";

export const GROUP_BY_OPTIONS: { value: CompetencyGroupBy; label: string }[] = [
  { value: "specimenType", label: "Nền mẫu" },
  { value: "indicator", label: "Chỉ tiêu" },
  { value: "method", label: "Phương pháp" },
];

/** Khoá 1 bộ Nền mẫu – Chỉ tiêu – PP (nền mẫu null = "none") */
export const itemKeyOf = (x: CompetencyItemKeyDto): string =>
  `${x.specimenTypeId ?? "none"}|${x.indicatorId}|${x.testMethodId}`;

export const itemNameOf = (x: {
  specimenTypeName: string;
  indicatorName: string;
  testMethodName: string;
}): string => `${x.specimenTypeName} · ${x.indicatorName} · ${x.testMethodName}`;

/** Ngày từ API ("2026-12-20T00:00:00+07:00") → dayjs theo đúng ngày ghi trên chuỗi (không đổi múi giờ) */
export const parseApiDate = (value: string | null | undefined): Dayjs | null => {
  if (!value) return null;
  const d = dayjs(value.slice(0, 10));
  return d.isValid() ? d : null;
};

export const formatApiDate = (value: string | null | undefined): string => {
  const d = parseApiDate(value);
  return d ? d.format(DATE_FORMAT) : "";
};

export const formatDateTime = (value: string | null | undefined): string => {
  if (!value) return "";
  const d = dayjs(value);
  return d.isValid() ? d.format("DD/MM/YYYY HH:mm") : "";
};

export const toApiDate = (value: Dayjs | null): string | null =>
  value ? value.format(API_DATE_FORMAT) : null;

/** Cộng tháng (dayjs tự lùi về cuối tháng: 29/02 + 12 tháng = 28/02) */
export const addMonths = (date: Dayjs, months: number): Dayjs => date.add(months, "month");

/** Ngày hết hạn theo thời hạn đã chọn (0 = Không thời hạn → để trống) */
export const expiryFromPreset = (evaluated: Dayjs | null, preset: ExpiryPreset, current: Dayjs | null): Dayjs | null => {
  if (preset === 0) return null;
  if (preset === null) return current;
  return evaluated ? addMonths(evaluated, preset) : current;
};

/** Lỗi ngày (null = hợp lệ). Ngày hết hạn trống = Không thời hạn. */
export const validateDates = (evaluated: Dayjs | null, expiry: Dayjs | null): string | null => {
  if (!evaluated) return "Vui lòng chọn ngày đánh giá.";
  if (expiry && !expiry.isAfter(evaluated, "day")) return "Ngày hết hạn phải sau ngày đánh giá.";
  return null;
};

export const validateEvidenceFile = (file: File): string | null => {
  const name = file.name.toLowerCase();
  if (!EVIDENCE_EXTENSIONS.some((ext) => name.endsWith(ext))) {
    return "Chỉ nhận tệp PDF, Word (.doc, .docx) hoặc Excel (.xls, .xlsx).";
  }
  if (file.size === 0) return "Tệp minh chứng trống.";
  if (file.size > MAX_EVIDENCE_SIZE) return "Tệp minh chứng tối đa 10 MB.";
  return null;
};

/** Nhân viên có chức vụ Thử nghiệm viên tại chi nhánh đang chọn (dòng của chi nhánh, nếu không có thì dòng "Tất cả chi nhánh") */
export const isTechnicianAtBranch = (employee: EmployeeDto, branchId: string | null): boolean => {
  if (!branchId) return false;
  const rows = employee.branchAssignments ?? [];
  const row = rows.find((a) => a.branchId === branchId) ?? rows.find((a) => a.isAllBranches || a.branchId === null);
  return row?.position?.trim().toLowerCase() === TECHNICIAN_POSITION.toLowerCase();
};

// ---------- Gom nhóm danh mục trong modal Thêm ủy quyền ----------

export interface CatalogLeaf {
  key: string;
  label: string;
  checked: boolean;
  authorized: boolean;
}

export interface CatalogSubGroup {
  id: string;
  name: string;
  leaves: CatalogLeaf[];
}

export interface CatalogGroup {
  id: string;
  name: string;
  /** Số mục đang chọn trong nhóm */
  selectedCount: number;
}

export interface CatalogPanel {
  groups: CatalogGroup[];
  current: CatalogGroup | null;
  subGroups: CatalogSubGroup[];
  /** Có mục chưa ủy quyền trong nhóm và tất cả đều đang được chọn */
  allFreeSelected: boolean;
  /** Khoá các mục chưa ủy quyền trong nhóm đang xem (cho Chọn / Bỏ chọn tất cả) */
  freeKeys: string[];
}

const groupFieldsOf = (by: CompetencyGroupBy) => {
  switch (by) {
    case "indicator":
      return {
        group: (x: CompetencyCatalogItemDto) => ({ id: x.indicatorId, name: x.indicatorName }),
        sub: (x: CompetencyCatalogItemDto) => ({ id: x.specimenTypeId ?? "none", name: x.specimenTypeName }),
        leaf: (x: CompetencyCatalogItemDto) => x.testMethodName,
      };
    case "method":
      return {
        group: (x: CompetencyCatalogItemDto) => ({ id: x.testMethodId, name: x.testMethodName }),
        sub: (x: CompetencyCatalogItemDto) => ({ id: x.specimenTypeId ?? "none", name: x.specimenTypeName }),
        leaf: (x: CompetencyCatalogItemDto) => x.indicatorName,
      };
    default:
      return {
        group: (x: CompetencyCatalogItemDto) => ({ id: x.specimenTypeId ?? "none", name: x.specimenTypeName }),
        sub: (x: CompetencyCatalogItemDto) => ({ id: x.indicatorId, name: x.indicatorName }),
        leaf: (x: CompetencyCatalogItemDto) => x.testMethodName,
      };
  }
};

const byName = (a: { name: string }, b: { name: string }) => a.name.localeCompare(b.name, "vi");

export const buildCatalogPanel = (
  catalog: CompetencyCatalogItemDto[],
  by: CompetencyGroupBy,
  activeGroupId: string | null,
  selected: ReadonlySet<string>
): CatalogPanel => {
  const fields = groupFieldsOf(by);

  const groupMap = new Map<string, CatalogGroup>();
  for (const item of catalog) {
    const g = fields.group(item);
    const group = groupMap.get(g.id) ?? { id: g.id, name: g.name, selectedCount: 0 };
    if (selected.has(itemKeyOf(item))) group.selectedCount += 1;
    groupMap.set(g.id, group);
  }
  const groups = [...groupMap.values()].sort(byName);
  const current = groups.find((g) => g.id === activeGroupId) ?? groups[0] ?? null;

  const subMap = new Map<string, CatalogSubGroup>();
  const freeKeys: string[] = [];
  if (current) {
    for (const item of catalog) {
      if (fields.group(item).id !== current.id) continue;
      const s = fields.sub(item);
      const sub = subMap.get(s.id) ?? { id: s.id, name: s.name, leaves: [] };
      const key = itemKeyOf(item);
      sub.leaves.push({ key, label: fields.leaf(item), checked: selected.has(key), authorized: item.isAuthorized });
      subMap.set(s.id, sub);
      if (!item.isAuthorized) freeKeys.push(key);
    }
  }
  const subGroups = [...subMap.values()].sort(byName);
  subGroups.forEach((s) => s.leaves.sort((a, b) => a.label.localeCompare(b.label, "vi")));

  return {
    groups,
    current,
    subGroups,
    freeKeys,
    allFreeSelected: freeKeys.length > 0 && freeKeys.every((k) => selected.has(k)),
  };
};

export const downloadBlob = (blob: Blob, fileName: string): void => {
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
};
