import * as yup from "yup";
import type {
  BranchDirectorDto,
  BranchDto,
  CreateUpdateBranchDto,
} from "../../../services/branchService";
import type { CreateEmployeeDto } from "../../../services/employeeService";
import { normalizeSearchText } from "../../Employees/Employees/utils";

export type BranchStatusFilter = "all" | "active" | "inactive";

export const STATUS_FILTER_OPTIONS: { value: BranchStatusFilter; label: string }[] = [
  { value: "all", label: "Mọi trạng thái" },
  { value: "active", label: "Đang hoạt động" },
  { value: "inactive", label: "Ngừng hoạt động" },
];

export const PAGE_SIZE_OPTIONS = [20, 50, 100];
export const DEFAULT_PAGE_SIZE = 20;

/** Trùng BranchConsts.DirectorPosition ở BE */
export const DIRECTOR_POSITION = "Giám đốc chi nhánh";
/** Số dòng phân công hiện sẵn trong thẻ giám đốc trước khi bấm "Xem thêm" */
export const DIRECTOR_ASSIGNMENT_PREVIEW = 2;

export const statusFilterToParam = (status: BranchStatusFilter): boolean | undefined =>
  status === "all" ? undefined : status === "active";

export interface BranchFormValues {
  code: string;
  name: string;
  address: string;
  province: string | null;
  phone: string;
  email: string;
  taxCode: string;
  /** Ẩn trên form, giữ nguyên giá trị cũ khi lưu */
  description: string;
  /** Ẩn trên form, giữ nguyên giá trị cũ khi lưu */
  sortOrder: number | null;
  isActive: boolean;
  /** Giám đốc là nhân viên có sẵn; null khi chưa chọn hoặc đang tạo nhân viên mới */
  directorUserId: string | null;
}

export const BRANCH_FORM_FIELDS = [
  "code",
  "name",
  "address",
  "province",
  "phone",
  "email",
  "taxCode",
  "isActive",
  "directorUserId",
] as const;

export const EMPTY_BRANCH_FORM: BranchFormValues = {
  code: "",
  name: "",
  address: "",
  province: null,
  phone: "",
  email: "",
  taxCode: "",
  description: "",
  sortOrder: 0,
  isActive: true,
  directorUserId: null,
};

export const branchFormSchema = yup.object({
  code: yup
    .string()
    .trim()
    .required("Vui lòng nhập mã chi nhánh")
    .max(50, "Mã chi nhánh tối đa 50 ký tự")
    .matches(/^[A-Za-z0-9_.-]+$/, "Mã chỉ gồm chữ không dấu, số và các ký tự _ . -"),
  name: yup.string().trim().required("Vui lòng nhập tên chi nhánh").max(256, "Tên tối đa 256 ký tự"),
  address: yup.string().trim().required("Vui lòng nhập địa chỉ").max(512, "Địa chỉ tối đa 512 ký tự"),
  province: yup.string().nullable().default(null).max(100, "Tỉnh/thành phố tối đa 100 ký tự"),
  phone: yup
    .string()
    .default("")
    .max(20, "Số điện thoại tối đa 20 ký tự")
    .matches(/^[0-9+\-\s().]*$/, "Số điện thoại không hợp lệ"),
  email: yup.string().default("").email("Email không hợp lệ").max(256, "Email tối đa 256 ký tự"),
  taxCode: yup
    .string()
    .default("")
    .max(20, "Mã số thuế tối đa 20 ký tự")
    .matches(/^[0-9-]*$/, "Mã số thuế chỉ gồm số và dấu -"),
  description: yup.string().default(""),
  sortOrder: yup.number().nullable().default(0),
  isActive: yup.boolean().required(),
  directorUserId: yup.string().nullable().default(null),
});

export const branchToFormValues = (branch: BranchDto): BranchFormValues => ({
  code: branch.code ?? "",
  name: branch.name ?? "",
  address: branch.address ?? "",
  province: branch.province || null,
  phone: branch.phone ?? "",
  email: branch.email ?? "",
  taxCode: branch.taxCode ?? "",
  description: branch.description ?? "",
  sortOrder: branch.sortOrder ?? 0,
  isActive: branch.isActive,
  // Tài khoản giám đốc đã bị xoá → coi như chưa có
  directorUserId: branch.director ? branch.directorUserId ?? null : null,
});

const emptyToNull = (value: string | null | undefined): string | null => {
  const trimmed = (value ?? "").trim();
  return trimmed ? trimmed : null;
};

export const formValuesToDto = (
  values: BranchFormValues,
  newDirector: CreateEmployeeDto | null
): CreateUpdateBranchDto => ({
  code: values.code.trim(),
  name: values.name.trim(),
  address: values.address.trim(),
  province: emptyToNull(values.province),
  phone: emptyToNull(values.phone),
  email: emptyToNull(values.email),
  taxCode: emptyToNull(values.taxCode),
  description: emptyToNull(values.description),
  isActive: values.isActive,
  sortOrder: values.sortOrder ?? 0,
  directorUserId: newDirector ? null : values.directorUserId,
  newDirector,
});

/** Các mục bắt buộc còn trống (theo thứ tự trên form) — hiện ở chân modal */
export const getMissingRequiredFields = (
  values: Pick<BranchFormValues, "code" | "name" | "address">,
  hasDirector: boolean
): string[] => {
  const missing: string[] = [];
  if (!values.code?.trim()) missing.push("mã chi nhánh");
  if (!values.name?.trim()) missing.push("tên chi nhánh");
  if (!values.address?.trim()) missing.push("địa chỉ");
  if (!hasDirector) missing.push("người đại diện pháp luật");
  return missing;
};

/** Giám đốc mới (chưa lưu) hiển thị trong thẻ giám đốc */
export const draftToDirector = (draft: CreateEmployeeDto): BranchDirectorDto => ({
  id: "",
  fullName: draft.fullName,
  userName: draft.username,
  email: draft.email,
  phone: draft.phone || null,
  isActive: draft.isActive ?? true,
  isAllBranches: false,
  assignments: [],
});

/** Lọc ứng viên theo tên / tài khoản, không phân biệt dấu */
export const filterDirectorCandidates = (
  candidates: BranchDirectorDto[],
  query: string
): BranchDirectorDto[] => {
  const q = normalizeSearchText(query);
  if (!q) return candidates;
  return candidates.filter(
    (c) => normalizeSearchText(c.fullName).includes(q) || normalizeSearchText(c.userName).includes(q)
  );
};

/** Chữ cái đầu của tên cuối (VD "Nguyễn Văn An" → "A") cho avatar */
export const getInitials = (fullName: string | null | undefined): string => {
  const parts = (fullName ?? "").trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return "?";
  const last = parts[parts.length - 1];
  const first = parts.length > 1 ? parts[0] : "";
  return ((first ? first[0] : "") + last[0]).toUpperCase().slice(-2);
};

/** Chức vụ hiển thị ở danh sách ứng viên: chức vụ ở phân công đầu tiên có chức vụ */
export const getPrimaryPosition = (person: BranchDirectorDto): string | null =>
  person.assignments.find((a) => a.position)?.position ?? null;
