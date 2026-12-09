import * as yup from "yup";
import type { BranchDto, CreateUpdateBranchDto } from "../../../services/branchService";

export type BranchStatusFilter = "all" | "active" | "inactive";

export const STATUS_FILTER_OPTIONS: { value: BranchStatusFilter; label: string }[] = [
  { value: "all", label: "Tất cả trạng thái" },
  { value: "active", label: "Đang hoạt động" },
  { value: "inactive", label: "Ngừng hoạt động" },
];

export const PAGE_SIZE_OPTIONS = [20, 50, 100];
export const DEFAULT_PAGE_SIZE = 20;

export const statusFilterToParam = (status: BranchStatusFilter): boolean | undefined =>
  status === "all" ? undefined : status === "active";

export interface BranchFormValues {
  code: string;
  name: string;
  address: string;
  phone: string;
  email: string;
  description: string;
  isActive: boolean;
  sortOrder: number | null;
}

export const BRANCH_FORM_FIELDS = [
  "code",
  "name",
  "address",
  "phone",
  "email",
  "description",
  "isActive",
  "sortOrder",
] as const;

export const EMPTY_BRANCH_FORM: BranchFormValues = {
  code: "",
  name: "",
  address: "",
  phone: "",
  email: "",
  description: "",
  isActive: true,
  sortOrder: 0,
};

export const branchFormSchema = yup.object({
  code: yup
    .string()
    .trim()
    .required("Vui lòng nhập mã chi nhánh")
    .max(50, "Mã chi nhánh tối đa 50 ký tự")
    .matches(/^[A-Za-z0-9_.-]+$/, "Mã chỉ gồm chữ không dấu, số và các ký tự _ . -"),
  name: yup.string().trim().required("Vui lòng nhập tên chi nhánh").max(256, "Tên tối đa 256 ký tự"),
  address: yup.string().default("").max(512, "Địa chỉ tối đa 512 ký tự"),
  phone: yup
    .string()
    .default("")
    .max(20, "Số điện thoại tối đa 20 ký tự")
    .matches(/^[0-9+\-\s().]*$/, "Số điện thoại không hợp lệ"),
  email: yup.string().default("").email("Email không hợp lệ").max(256, "Email tối đa 256 ký tự"),
  description: yup.string().default("").max(1000, "Mô tả tối đa 1000 ký tự"),
  isActive: yup.boolean().required(),
  sortOrder: yup
    .number()
    .nullable()
    .default(0)
    .min(0, "Thứ tự không được âm")
    .max(100000, "Thứ tự quá lớn"),
});

export const branchToFormValues = (branch: BranchDto): BranchFormValues => ({
  code: branch.code ?? "",
  name: branch.name ?? "",
  address: branch.address ?? "",
  phone: branch.phone ?? "",
  email: branch.email ?? "",
  description: branch.description ?? "",
  isActive: branch.isActive,
  sortOrder: branch.sortOrder ?? 0,
});

const emptyToNull = (value: string): string | null => {
  const trimmed = value.trim();
  return trimmed ? trimmed : null;
};

export const formValuesToDto = (values: BranchFormValues): CreateUpdateBranchDto => ({
  code: values.code.trim(),
  name: values.name.trim(),
  address: emptyToNull(values.address),
  phone: emptyToNull(values.phone),
  email: emptyToNull(values.email),
  description: emptyToNull(values.description),
  isActive: values.isActive,
  sortOrder: values.sortOrder ?? 0,
});
