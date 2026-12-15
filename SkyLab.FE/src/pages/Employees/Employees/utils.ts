import dayjs from "dayjs";
import type {
  AssignmentBranchOption,
  AssignmentDepartmentOption,
  AssignmentRoleOption,
  CreateEmployeeDto,
  EmployeeAssignmentOptionsDto,
  EmployeeBranchAssignmentDto,
  EmployeeBranchAssignmentInput,
  EmployeeBranchMemberDto,
  EmployeeDto,
  EmployeeStatsDto,
  UpdateEmployeeDto,
} from "../../../services/employeeService";
import { OTHER_ROLE_GROUP_TITLE, ROLE_GROUPS, ROLE_OPTIONS } from "../constants";
import {
  ALL_BRANCHES_VALUE,
  type BranchAssignmentFormRow,
  type EmployeeFormData,
} from "../schemas/employeeSchema";

// ---------------------------------------------------------------------------
// Danh sách / bộ lọc
// ---------------------------------------------------------------------------

export type EmployeeViewMode = "employee" | "branch";
export type EmployeePageTab = "employees" | "schedules";
export type EmployeeStatusFilter = "all" | "active" | "inactive";

export const STATUS_FILTER_OPTIONS: { value: EmployeeStatusFilter; label: string }[] = [
  { value: "all", label: "Tất cả trạng thái" },
  { value: "active", label: "Hoạt động" },
  { value: "inactive", label: "Vô hiệu" },
];

export const VIEW_MODE_OPTIONS: { value: EmployeeViewMode; label: string }[] = [
  { value: "employee", label: "Theo nhân viên" },
  { value: "branch", label: "Theo chi nhánh" },
];

export const PAGE_SIZE_OPTIONS = [50, 100, 150];
export const DEFAULT_PAGE_SIZE = 50;

export const statusFilterToParam = (status: EmployeeStatusFilter): boolean | undefined =>
  status === "all" ? undefined : status === "active";

export const EMPTY_EMPLOYEE_STATS: EmployeeStatsDto = {
  total: 0,
  active: 0,
  inactive: 0,
  multiBranch: 0,
  temporary: 0,
};

export const UNSYNCED_TOOLTIP = "Nhân viên chưa đồng bộ lên máy chủ";
export const SYSTEM_GROUP_LABEL = "Toàn hệ thống (quản trị viên)";
export const ALL_BRANCHES_LABEL = "Tất cả chi nhánh";

// ---------------------------------------------------------------------------
// Nhóm quyền
// ---------------------------------------------------------------------------

const ADMIN_ROLE_NAME = "admin";
const DEFAULT_ROLE_COLOR = "#8C8C8C";

export const isAdminRole = (roleName: string): boolean =>
  roleName.trim().toLowerCase() === ADMIN_ROLE_NAME;

const findRoleConfig = (roleName: string) =>
  ROLE_OPTIONS.find((r) => r.value.toLowerCase() === roleName.toLowerCase());

export const getRoleLabel = (roleName: string): string => findRoleConfig(roleName)?.label ?? roleName;

export const getRoleColor = (roleName: string): string =>
  findRoleConfig(roleName)?.color ?? DEFAULT_ROLE_COLOR;

/**
 * Lấy id nhóm quyền từ tên (để mở trang chi tiết nhóm quyền).
 * Nhóm quyền thuộc từng chi nhánh nên ở chế độ "Tất cả chi nhánh" 1 tên có thể khớp nhiều nhóm → không đoán, trả undefined.
 */
export const findRoleId = (
  roles: { id: string; name: string; normalizedName?: string }[],
  roleName: string
): string | undefined => {
  const matches = roles.filter(
    (r) => r.name.toLowerCase() === roleName.toLowerCase() || r.normalizedName === roleName.toUpperCase()
  );
  return matches.length === 1 ? matches[0].id : undefined;
};

export interface SelectOption {
  value: string;
  label: string;
  disabled?: boolean;
  title?: string;
}

/** Nhóm quyền chọn được ở dòng chi nhánh `branchValue`: dòng "Tất cả chi nhánh" chỉ nhóm hệ thống, dòng chi nhánh X chỉ nhóm của X. */
export const getRolesForBranch = (
  roles: AssignmentRoleOption[],
  branchValue: string | null | undefined
): AssignmentRoleOption[] => {
  if (!branchValue) return [];
  if (branchValue === ALL_BRANCHES_VALUE) return roles.filter((r) => !r.branchId);
  return roles.filter((r) => r.branchId === branchValue);
};

/** Đổi chi nhánh của dòng → chỉ giữ các nhóm quyền cùng tên còn có ở chi nhánh mới */
export const keepRolesForBranch = (
  roleNames: string[],
  roles: AssignmentRoleOption[],
  branchValue: string | null | undefined
): string[] => {
  const available = new Set(getRolesForBranch(roles, branchValue).map((r) => r.name.toLowerCase()));
  return roleNames.filter((name) => available.has(name.toLowerCase()));
};

/**
 * Lựa chọn nhóm quyền cho 1 dòng (chỉ nhóm của chi nhánh trên dòng đó).
 * Ẩn "admin" nếu người sửa không phải quản trị toàn hệ thống; nhóm quyền đang gán nhưng không còn trong danh sách
 * (vd admin) vẫn hiện để không bị mất, ở dạng khóa.
 */
export const buildRoleOptions = (
  roles: AssignmentRoleOption[],
  currentValues: string[],
  isSystemAdmin: boolean,
  branchValue: string | null | undefined
): SelectOption[] => {
  const options: SelectOption[] = getRolesForBranch(roles, branchValue)
    .filter((r) => isSystemAdmin || !isAdminRole(r.name))
    .map((r) => ({ value: r.name, label: getRoleLabel(r.name) }));
  const known = new Set(options.map((o) => o.value.toLowerCase()));
  currentValues
    .filter((value) => !known.has(value.toLowerCase()))
    .forEach((value) =>
      options.push({
        value,
        label: getRoleLabel(value),
        disabled: true,
        title: "Bạn không có quyền thay đổi nhóm quyền này",
      })
    );
  return options;
};

export interface RoleOptionGroup {
  title: string;
  options: SelectOption[];
}

/** Bỏ dấu + chữ thường để tìm không phân biệt dấu ("ke toan" khớp "Kế toán") */
export const normalizeSearchText = (text: string): string =>
  text.normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/đ/gi, "d").toLowerCase().trim();

/** Chia nhóm quyền theo ROLE_GROUPS (sau khi lọc theo từ khóa), bỏ nhóm rỗng; nhóm quyền tự tạo vào "Khác" */
export const groupRoleOptions = (options: SelectOption[], query: string): RoleOptionGroup[] => {
  const q = normalizeSearchText(query);
  const matched = q
    ? options.filter((o) => normalizeSearchText(o.label).includes(q) || normalizeSearchText(o.value).includes(q))
    : options;
  const belongsTo = (o: SelectOption, roles: string[]) => roles.some((r) => r.toLowerCase() === o.value.toLowerCase());
  const groups = ROLE_GROUPS.map((g) => ({ title: g.title, options: matched.filter((o) => belongsTo(o, g.roles)) }));
  const grouped = ROLE_GROUPS.flatMap((g) => g.roles);
  groups.push({ title: OTHER_ROLE_GROUP_TITLE, options: matched.filter((o) => !belongsTo(o, grouped)) });
  return groups.filter((g) => g.options.length > 0);
};

// ---------------------------------------------------------------------------
// Phân công chi nhánh
// ---------------------------------------------------------------------------

export const createEmptyAssignmentRow = (branchValue: string | null = null): BranchAssignmentFormRow => ({
  branchValue,
  departmentId: null,
  position: null,
  roleNames: [],
  readOnly: false,
  branchLabel: null,
  departmentLabel: null,
  isDirector: false,
});

export const isAllBranchesRow = (row: Pick<BranchAssignmentFormRow, "branchValue">): boolean =>
  row.branchValue === ALL_BRANCHES_VALUE;

/** Dòng nằm ngoài phạm vi người sửa → chỉ xem */
const isOutOfScope = (branchId: string | null, options: EmployeeAssignmentOptionsDto): boolean =>
  branchId === null
    ? !options.canAssignAllBranches
    : !options.branches.some((b) => b.id === branchId);

export const assignmentDtoToFormRow = (
  dto: EmployeeBranchAssignmentDto,
  options: EmployeeAssignmentOptionsDto
): BranchAssignmentFormRow => {
  const isAll = dto.isAllBranches || dto.branchId === null;
  const branchId = isAll ? null : dto.branchId;
  return {
    branchValue: isAll ? ALL_BRANCHES_VALUE : branchId,
    departmentId: dto.departmentId ?? null,
    position: dto.position ?? null,
    roleNames: [...(dto.roleNames ?? [])],
    readOnly: isOutOfScope(branchId, options),
    branchLabel: isAll ? ALL_BRANCHES_LABEL : formatBranchName(dto.branchName, dto.branchCode),
    departmentLabel: dto.departmentName ?? null,
    isDirector: !isAll && !!dto.isBranchDirector,
  };
};

export const formatBranchName = (name?: string | null, code?: string | null): string =>
  name || code || "Chi nhánh không xác định";

export const formRowToAssignmentInput = (row: BranchAssignmentFormRow): EmployeeBranchAssignmentInput => ({
  branchId: isAllBranchesRow(row) ? null : row.branchValue,
  departmentId: row.departmentId || null,
  position: row.position?.trim() || null,
  roleNames: [...row.roleNames],
});

export type AssignmentIssueField = "branchValue" | "departmentId" | "roleNames";

export interface AssignmentIssue {
  /** null = lỗi chung cho cả danh sách */
  index: number | null;
  field?: AssignmentIssueField;
  message: string;
}

export interface AssignmentValidationContext {
  canAssignAllBranches: boolean;
  departments: AssignmentDepartmentOption[];
}

/** Kiểm tra phân công chi nhánh — cùng luật với BE */
export const validateAssignments = (
  rows: BranchAssignmentFormRow[],
  ctx: AssignmentValidationContext
): AssignmentIssue[] => {
  const issues: AssignmentIssue[] = [];
  if (rows.length === 0) {
    issues.push({ index: null, message: "Cần ít nhất 1 dòng phân công chi nhánh." });
    return issues;
  }

  const seen = new Set<string>();
  rows.forEach((row, index) => {
    const branchValue = row.branchValue;
    if (branchValue) {
      if (seen.has(branchValue)) {
        issues.push({ index, field: "branchValue", message: "Chi nhánh đã được gán ở dòng khác" });
      }
      seen.add(branchValue);
    }

    // Dòng ngoài phạm vi: không sửa được, gửi lại nguyên trạng
    if (row.readOnly) return;

    if (!branchValue) {
      issues.push({ index, field: "branchValue", message: "Vui lòng chọn chi nhánh" });
    } else if (branchValue === ALL_BRANCHES_VALUE) {
      if (!ctx.canAssignAllBranches) {
        issues.push({ index, field: "branchValue", message: "Bạn không có quyền gán tất cả chi nhánh" });
      }
      if (row.departmentId && !ctx.departments.some((d) => d.id === row.departmentId)) {
        issues.push({ index, field: "departmentId", message: "Phòng ban không hợp lệ" });
      }
    } else if (!row.departmentId) {
      issues.push({ index, field: "departmentId", message: "Vui lòng chọn phòng ban" });
    } else if (!ctx.departments.some((d) => d.id === row.departmentId && d.branchId === branchValue)) {
      issues.push({ index, field: "departmentId", message: "Phòng ban không thuộc chi nhánh đã chọn" });
    }

    // Dòng giám đốc chi nhánh được tạo ở Quản lý chi nhánh, có thể chưa có nhóm quyền
    if (row.roleNames.length === 0 && !row.isDirector) {
      issues.push({ index, field: "roleNames", message: "Chọn ít nhất 1 nhóm quyền" });
    }
  });

  if (rows.length > 1 && rows.some(isAllBranchesRow)) {
    issues.push({ index: null, message: 'Dòng "Tất cả chi nhánh" phải là dòng phân công duy nhất.' });
  }
  return issues;
};

/** "<N> chi nhánh · <M> nhóm quyền" hoặc "Tất cả chi nhánh · M nhóm quyền" */
export const getAssignmentSummary = (rows: BranchAssignmentFormRow[]): string => {
  // Nhóm quyền thuộc từng chi nhánh → cùng tên ở 2 chi nhánh là 2 nhóm khác nhau
  const roleCount = new Set(rows.flatMap((r) => r.roleNames.map((n) => `${r.branchValue ?? ""}|${n.toLowerCase()}`))).size;
  if (rows.some(isAllBranchesRow)) {
    return `${ALL_BRANCHES_LABEL} · ${roleCount} nhóm quyền`;
  }
  const branchCount = new Set(rows.map((r) => r.branchValue).filter(Boolean)).size;
  return `${branchCount} chi nhánh · ${roleCount} nhóm quyền`;
};

/** Lựa chọn chi nhánh cho dòng `index`: chi nhánh đã gán ở dòng khác bị khóa "(đã gán)" */
export const buildBranchOptions = (
  rows: BranchAssignmentFormRow[],
  index: number,
  branches: AssignmentBranchOption[],
  canAssignAllBranches: boolean
): SelectOption[] => {
  const takenElsewhere = new Set(
    rows.filter((_, i) => i !== index).map((r) => r.branchValue).filter((v): v is string => !!v)
  );
  const hasReadOnlyElsewhere = rows.some((r, i) => i !== index && r.readOnly);
  const options: SelectOption[] = [];
  if (canAssignAllBranches) {
    options.push({
      value: ALL_BRANCHES_VALUE,
      label: ALL_BRANCHES_LABEL,
      disabled: hasReadOnlyElsewhere,
      title: hasReadOnlyElsewhere
        ? "Nhân viên còn phân công ở chi nhánh ngoài phạm vi của bạn"
        : undefined,
    });
  }
  branches.forEach((b) => {
    const taken = takenElsewhere.has(b.id);
    options.push({
      value: b.id,
      label: taken ? `${b.name} (đã gán)` : b.name,
      disabled: taken,
    });
  });
  return options;
};

/** Phòng ban theo chi nhánh của dòng; dòng "Tất cả chi nhánh" thấy mọi phòng ban, kèm tên chi nhánh */
export const buildDepartmentOptions = (
  branchValue: string | null,
  departments: AssignmentDepartmentOption[],
  branches: AssignmentBranchOption[]
): SelectOption[] => {
  if (!branchValue) return [];
  if (branchValue === ALL_BRANCHES_VALUE) {
    const branchNames = new Map(branches.map((b) => [b.id, b.name]));
    return departments.map((d) => {
      const branchName = d.branchId ? branchNames.get(d.branchId) : null;
      return { value: d.id, label: branchName ? `${d.name} · ${branchName}` : d.name };
    });
  }
  return departments.filter((d) => d.branchId === branchValue).map((d) => ({ value: d.id, label: d.name }));
};

/** Phòng ban còn hợp lệ khi đổi chi nhánh của dòng? */
export const isDepartmentValidForBranch = (
  departmentId: string | null,
  branchValue: string | null,
  departments: AssignmentDepartmentOption[]
): boolean => {
  if (!departmentId || !branchValue) return false;
  if (branchValue === ALL_BRANCHES_VALUE) return departments.some((d) => d.id === departmentId);
  return departments.some((d) => d.id === departmentId && d.branchId === branchValue);
};

export const canAddAssignmentRow = (
  rows: BranchAssignmentFormRow[],
  branches: AssignmentBranchOption[]
): boolean => {
  if (rows.some(isAllBranchesRow)) return false;
  const taken = new Set(rows.map((r) => r.branchValue));
  return branches.some((b) => !taken.has(b.id));
};

/** Chi nhánh mặc định cho dòng mới: chi nhánh đang chọn ở header nếu được phép và chưa gán */
export const pickDefaultBranch = (
  rows: BranchAssignmentFormRow[],
  branches: AssignmentBranchOption[],
  preferredBranchId: string | null
): string | null => {
  const taken = new Set(rows.map((r) => r.branchValue));
  if (preferredBranchId && branches.some((b) => b.id === preferredBranchId) && !taken.has(preferredBranchId)) {
    return preferredBranchId;
  }
  const free = branches.filter((b) => !taken.has(b.id));
  return free.length === 1 && rows.length === 0 ? free[0].id : null;
};

// ---------------------------------------------------------------------------
// Form nhân viên
// ---------------------------------------------------------------------------

export const EMPLOYEE_FORM_FIELDS = [
  "username",
  "fullName",
  "email",
  "phone",
  "isActive",
  "isTemporaryAccount",
  "accountExpirationDate",
  "passwordMode",
  "password",
  "confirmPassword",
] as const;

export const createEmptyEmployeeForm = (rows: BranchAssignmentFormRow[]): EmployeeFormData => ({
  username: "",
  fullName: "",
  email: "",
  phone: null,
  isActive: true,
  isTemporaryAccount: false,
  accountExpirationDate: null,
  passwordMode: "auto",
  password: "",
  confirmPassword: "",
  branchAssignments: rows,
});

export const employeeToFormValues = (
  employee: EmployeeDto,
  options: EmployeeAssignmentOptionsDto
): EmployeeFormData => {
  const rows = (employee.branchAssignments ?? []).map((a) => assignmentDtoToFormRow(a, options));
  return {
    username: employee.username,
    fullName: employee.fullName,
    email: employee.email,
    phone: employee.phone || null,
    isActive: employee.isActive,
    isTemporaryAccount: employee.isTemporaryAccount || false,
    accountExpirationDate: employee.accountExpirationDate ? new Date(employee.accountExpirationDate) : null,
    passwordMode: "auto",
    password: "",
    confirmPassword: "",
    branchAssignments: rows.length > 0 ? rows : [createEmptyAssignmentRow()],
  };
};

const formatExpiration = (data: EmployeeFormData): string | null =>
  data.isTemporaryAccount && data.accountExpirationDate
    ? dayjs(data.accountExpirationDate).format("YYYY-MM-DD")
    : null;

export const buildCreatePayload = (data: EmployeeFormData): CreateEmployeeDto => {
  const isManualPassword = data.passwordMode === "manual";
  return {
    username: data.username.trim(),
    fullName: data.fullName.trim(),
    email: data.email.trim(),
    phone: data.phone?.trim() || "",
    isActive: data.isActive ?? true,
    isTemporaryAccount: data.isTemporaryAccount,
    accountExpirationDate: formatExpiration(data) ?? undefined,
    useManualPassword: isManualPassword,
    password: isManualPassword ? data.password || undefined : undefined,
    confirmPassword: isManualPassword ? data.confirmPassword || undefined : undefined,
    branchAssignments: data.branchAssignments.map(formRowToAssignmentInput),
  };
};

/** Ngược lại của buildCreatePayload — mở lại form nháp đã nhập (chưa gửi lên server) */
export const createPayloadToFormValues = (dto: CreateEmployeeDto): EmployeeFormData => ({
  ...createEmptyEmployeeForm([createEmptyAssignmentRow()]),
  username: dto.username,
  fullName: dto.fullName,
  email: dto.email,
  phone: dto.phone || null,
  isActive: dto.isActive ?? true,
  isTemporaryAccount: !!dto.isTemporaryAccount,
  accountExpirationDate: dto.accountExpirationDate ? dayjs(dto.accountExpirationDate).toDate() : null,
  passwordMode: dto.useManualPassword ? "manual" : "auto",
  password: dto.password ?? "",
  confirmPassword: dto.confirmPassword ?? "",
});

export const buildUpdatePayload = (data: EmployeeFormData): UpdateEmployeeDto => ({
  // Tên đăng nhập & email không cho đổi khi sửa → không gửi lên
  fullName: data.fullName.trim(),
  phone: data.phone?.trim() || "",
  isActive: data.isActive ?? true,
  isTemporaryAccount: data.isTemporaryAccount,
  accountExpirationDate: formatExpiration(data),
  branchAssignments: data.branchAssignments.map(formRowToAssignmentInput),
});

/** Gửi lại nguyên trạng phân công hiện có (dùng ở chỗ chỉ sửa thông tin chung) */
export const assignmentDtosToInputs = (
  assignments: EmployeeBranchAssignmentDto[] | undefined
): EmployeeBranchAssignmentInput[] =>
  (assignments ?? []).map((a) => ({
    branchId: a.isAllBranches ? null : a.branchId,
    departmentId: a.departmentId ?? null,
    position: a.position ?? null,
    roleNames: [...(a.roleNames ?? [])],
  }));

// ---------------------------------------------------------------------------
// Hiển thị
// ---------------------------------------------------------------------------

export interface BranchTagInfo {
  key: string;
  label: string;
  isAll: boolean;
}

export const getEmployeeBranchTags = (employee: Pick<EmployeeDto, "branchAssignments">): BranchTagInfo[] =>
  (employee.branchAssignments ?? []).map((a, i) => ({
    key: a.branchId ?? `all-${i}`,
    label: a.isAllBranches || a.branchId === null ? ALL_BRANCHES_LABEL : formatBranchName(a.branchName, a.branchCode),
    isAll: a.isAllBranches || a.branchId === null,
  }));

export interface AccountTypeInfo {
  label: string;
  color: string;
  tooltip: string | null;
  temporary: boolean;
}

export const getAccountTypeInfo = (
  record: Pick<EmployeeDto, "isTemporaryAccount" | "isExpired" | "accountExpirationDate">
): AccountTypeInfo => {
  if (!record.isTemporaryAccount) {
    return { label: "Vĩnh viễn", color: "#1890FF", tooltip: null, temporary: false };
  }
  const expirationDate = record.accountExpirationDate ? dayjs(record.accountExpirationDate) : null;
  const daysLeft = expirationDate ? expirationDate.diff(dayjs(), "day") : 0;
  const label = record.isExpired ? "Đã hết hạn" : daysLeft <= 0 ? "Hết hạn hôm nay" : `Còn ${daysLeft} ngày`;
  const color = record.isExpired ? "#F5222D" : daysLeft <= 3 ? "#FA8C16" : "#FAAD14";
  return {
    label,
    color,
    tooltip: expirationDate ? `Hết hạn: ${expirationDate.format("DD/MM/YYYY")}` : "Không có ngày hết hạn",
    temporary: true,
  };
};

/**
 * Dựng EmployeeDto tối thiểu từ dòng "Theo chi nhánh" — đủ cho đặt lại mật khẩu, cấp quyền tạm thời
 * và modal nhóm quyền (các modal này chỉ dùng id, họ tên, email, nhóm quyền).
 */
export const memberToEmployee = (member: EmployeeBranchMemberDto): EmployeeDto => ({
  id: member.id,
  username: member.username,
  fullName: member.fullName,
  email: member.email,
  phone: member.phone ?? "",
  roles: member.roleNames ?? [],
  department: member.departmentName ?? "",
  departmentId: member.departmentId ?? "",
  position: member.position ?? "",
  isActive: member.isActive,
  createdAt: "",
  lastLogin: null,
  accountExpirationDate: member.accountExpirationDate,
  isTemporaryAccount: !!member.accountExpirationDate,
  isExpired: member.isExpired,
  isMultiBranch: member.isMultiBranch,
});

export const getBranchGroupKey = (group: { branchId: string | null; isAllBranches: boolean }): string =>
  group.isAllBranches || group.branchId === null ? "__system__" : group.branchId;
