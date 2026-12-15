import { useCallback, useRef, useState } from "react";
import { message } from "antd";
import { useFieldArray, useForm, useWatch, type Resolver } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import employeeService, {
  type CreateEmployeeDto,
  type EmployeeAssignmentOptionsDto,
  type EmployeeDto,
} from "../../../services/employeeService";
import { isQueuedOffline } from "../../../services/offline/createOfflineService";
import { authService } from "../../../services/authService";
import { getApiErrorMessage } from "../../../utils/errorHandler";
import { applyServerFieldErrors } from "../../../utils/formServerErrors";
import {
  ALL_BRANCHES_VALUE,
  employeeSchema,
  type BranchAssignmentFormRow,
  type EmployeeFormData,
} from "../schemas/employeeSchema";
import { POSITION_OPTIONS } from "../constants";
import {
  EMPLOYEE_FORM_FIELDS,
  buildBranchOptions,
  buildCreatePayload,
  buildDepartmentOptions,
  buildRoleOptions,
  keepRolesForBranch,
  buildUpdatePayload,
  canAddAssignmentRow,
  createEmptyAssignmentRow,
  createPayloadToFormValues,
  createEmptyEmployeeForm,
  employeeToFormValues,
  getAssignmentSummary,
  isAllBranchesRow,
  isDepartmentValidForBranch,
  pickDefaultBranch,
  validateAssignments,
} from "../Employees/utils";
import type {
  AssignmentRowView,
  EmployeeFormModalProps,
} from "../Employees/EmployeeFormModal";

const EMPTY_OPTIONS: EmployeeAssignmentOptionsDto = {
  canAssignAllBranches: false,
  branches: [],
  departments: [],
  roles: [],
};

/** Tên field BE (PascalCase / tên khác) → tên field trong form */
const SERVER_FIELD_ALIASES = {
  userName: "username",
  phoneNumber: "phone",
  surname: "fullName",
  name: "fullName",
  expirationDate: "accountExpirationDate",
} as const;

export interface UseEmployeeFormOptions {
  isSystemAdmin: boolean;
  /** Chi nhánh đang chọn ở header (gợi ý cho dòng phân công đầu tiên khi tạo mới) */
  preferredBranchId: string | null;
  currentUserId: string | null;
  onSaved: () => void;
  onAutoPasswordSent: (email: string) => void;
  /**
   * Chế độ nháp (openDraft): bấm lưu không gọi API mà trả thông tin nhân viên mới về đây,
   * nơi gọi tự gửi lên sau (VD tạo giám đốc cùng lúc với lưu chi nhánh). Không có phân công chi nhánh.
   * Trả về false để giữ form mở (nơi gọi tự báo lỗi).
   */
  onDraftSubmit?: (payload: CreateEmployeeDto) => boolean | void;
  /** Ghi chú thay cho phần phân công chi nhánh ở chế độ nháp */
  draftAssignmentNote?: string;
}

export const useEmployeeForm = ({
  isSystemAdmin,
  preferredBranchId,
  currentUserId,
  onSaved,
  onAutoPasswordSent,
  onDraftSubmit,
  draftAssignmentNote,
}: UseEmployeeFormOptions): EmployeeFormModalProps & {
  openCreate: () => void;
  openEdit: (employeeId: string, fallback?: EmployeeDto) => void;
  openDraft: (initial?: CreateEmployeeDto | null) => void;
} => {
  const [open, setOpen] = useState(false);
  const [draftMode, setDraftMode] = useState(false);
  const [editingEmployee, setEditingEmployee] = useState<EmployeeDto | null>(null);
  const [preparing, setPreparing] = useState(false);
  const [options, setOptions] = useState<EmployeeAssignmentOptionsDto>(EMPTY_OPTIONS);
  const [optionsError, setOptionsError] = useState<string | null>(null);
  const [showCollapsedNotice, setShowCollapsedNotice] = useState(false);
  const [assignmentListError, setAssignmentListError] = useState<string | null>(null);
  /** Hủy kết quả chuẩn bị form của lần mở trước (đóng/mở nhanh) */
  const openRequestId = useRef(0);
  /** Lần tải danh mục phân công thành công gần nhất (dùng lại khi mất mạng) */
  const lastOptions = useRef<EmployeeAssignmentOptionsDto | null>(null);

  const form = useForm<EmployeeFormData>({
    resolver: yupResolver(employeeSchema) as unknown as Resolver<EmployeeFormData>,
    defaultValues: createEmptyEmployeeForm([createEmptyAssignmentRow()]),
  });
  const {
    control,
    reset,
    getValues,
    setValue,
    setError,
    clearErrors,
    handleSubmit,
    formState: { errors },
  } = form;
  const { fields, append, remove, replace } = useFieldArray({ control, name: "branchAssignments" });
  const watchedRows = useWatch({ control, name: "branchAssignments" });
  const isTemporaryAccount = !!useWatch({ control, name: "isTemporaryAccount" });
  const passwordMode = useWatch({ control, name: "passwordMode" }) ?? "auto";

  const loadOptions = useCallback(async (): Promise<EmployeeAssignmentOptionsDto | null> => {
    try {
      const result = await employeeService.getAssignmentOptions();
      const normalized: EmployeeAssignmentOptionsDto = {
        canAssignAllBranches: !!result?.canAssignAllBranches,
        branches: result?.branches ?? [],
        departments: result?.departments ?? [],
        roles: result?.roles ?? [],
      };
      lastOptions.current = normalized;
      setOptions(normalized);
      setOptionsError(null);
      return normalized;
    } catch (error) {
      console.error("Error loading assignment options:", error);
      if (lastOptions.current) {
        setOptions(lastOptions.current);
        setOptionsError(null);
        return lastOptions.current;
      }
      setOptions(EMPTY_OPTIONS);
      setOptionsError(
        getApiErrorMessage(error, "Không tải được danh sách chi nhánh, phòng ban, nhóm quyền. Vui lòng thử lại.")
      );
      return null;
    }
  }, []);

  const resetUiState = useCallback(() => {
    setShowCollapsedNotice(false);
    setAssignmentListError(null);
  }, []);

  const openCreate = useCallback(async () => {
    const requestId = ++openRequestId.current;
    resetUiState();
    setDraftMode(false);
    setEditingEmployee(null);
    reset(createEmptyEmployeeForm([createEmptyAssignmentRow()]));
    setOpen(true);
    setPreparing(true);
    const loaded = await loadOptions();
    if (requestId !== openRequestId.current) return;
    const defaultBranch = loaded ? pickDefaultBranch([], loaded.branches, preferredBranchId) : null;
    reset(createEmptyEmployeeForm([createEmptyAssignmentRow(defaultBranch)]));
    setPreparing(false);
  }, [loadOptions, preferredBranchId, reset, resetUiState]);

  const openEdit = useCallback(
    async (employeeId: string, fallback?: EmployeeDto) => {
      const requestId = ++openRequestId.current;
      resetUiState();
      setDraftMode(false);
      setEditingEmployee(fallback ?? null);
      setOpen(true);
      setPreparing(true);
      const [loaded, detail] = await Promise.all([
        loadOptions(),
        employeeService.get(employeeId).catch((error: unknown) => {
          console.warn("Error loading employee detail, using list data:", error);
          return fallback ?? null;
        }),
      ]);
      if (requestId !== openRequestId.current) return;
      if (!detail) {
        message.error("Không thể tải thông tin nhân viên");
        setOpen(false);
        setPreparing(false);
        return;
      }
      setEditingEmployee(detail);
      reset(employeeToFormValues(detail, loaded ?? EMPTY_OPTIONS));
      setPreparing(false);
    },
    [loadOptions, reset, resetUiState]
  );

  /** Mở form nháp (không cần danh mục phân công); initial = nháp đã nhập trước đó để sửa tiếp */
  const openDraft = useCallback(
    (initial?: CreateEmployeeDto | null) => {
      openRequestId.current++;
      resetUiState();
      setDraftMode(true);
      setEditingEmployee(null);
      setOptionsError(null);
      reset(initial ? createPayloadToFormValues(initial) : createEmptyEmployeeForm([createEmptyAssignmentRow()]));
      setOpen(true);
      setPreparing(false);
    },
    [reset, resetUiState]
  );

  const close = useCallback(() => {
    openRequestId.current++;
    setOpen(false);
    setPreparing(false);
  }, []);

  const handleBranchChange = useCallback(
    (index: number, value: string | null) => {
      const current = getValues("branchAssignments");
      const row = current[index];
      if (!row || row.readOnly || row.isDirector) return;
      setAssignmentListError(null);

      if (value === ALL_BRANCHES_VALUE) {
        // "Tất cả chi nhánh" bao trùm mọi chi nhánh → chỉ giữ lại dòng này
        const keepDepartment = isDepartmentValidForBranch(row.departmentId, value, options.departments);
        const nextRow: BranchAssignmentFormRow = {
          ...row,
          branchValue: value,
          departmentId: keepDepartment ? row.departmentId : null,
          roleNames: keepRolesForBranch(row.roleNames ?? [], options.roles, value),
        };
        const removedCount = current.length - 1;
        replace([nextRow]);
        setShowCollapsedNotice(removedCount > 0);
        clearErrors("branchAssignments");
        return;
      }

      setShowCollapsedNotice(false);
      setValue(`branchAssignments.${index}.branchValue`, value, { shouldDirty: true });
      setValue(`branchAssignments.${index}.roleNames`, keepRolesForBranch(row.roleNames ?? [], options.roles, value), {
        shouldDirty: true,
      });
      if (!isDepartmentValidForBranch(row.departmentId, value, options.departments)) {
        setValue(`branchAssignments.${index}.departmentId`, null, { shouldDirty: true });
      }
      clearErrors([`branchAssignments.${index}.branchValue`, `branchAssignments.${index}.departmentId`]);
    },
    [getValues, options.departments, options.roles, replace, setValue, clearErrors]
  );

  const handleAddRow = useCallback(() => {
    const current = getValues("branchAssignments");
    if (!canAddAssignmentRow(current, options.branches)) return;
    setAssignmentListError(null);
    append(createEmptyAssignmentRow(pickDefaultBranch(current, options.branches, null)));
  }, [append, getValues, options.branches]);

  const handleRemoveRow = useCallback(
    (index: number) => {
      const current = getValues("branchAssignments");
      if (current.length <= 1 || current[index]?.readOnly || current[index]?.isDirector) return;
      setAssignmentListError(null);
      remove(index);
    },
    [getValues, remove]
  );

  /** Gắn lỗi phân công; trả về số lỗi */
  const applyAssignmentIssues = useCallback(
    (rows: BranchAssignmentFormRow[]): number => {
      const issues = validateAssignments(rows, {
        canAssignAllBranches: options.canAssignAllBranches,
        departments: options.departments,
      });
      const listIssue = issues.find((issue) => issue.index === null);
      setAssignmentListError(listIssue?.message ?? null);
      issues.forEach((issue) => {
        if (issue.index !== null && issue.field) {
          setError(`branchAssignments.${issue.index}.${issue.field}`, { type: "manual", message: issue.message });
        }
      });
      return issues.length;
    },
    [options.canAssignAllBranches, options.departments, setError]
  );

  const save = useCallback(
    async (values: EmployeeFormData) => {
      try {
        if (editingEmployee) {
          const updated = await employeeService.update(editingEmployee.id, buildUpdatePayload(values));
          message.success(
            isQueuedOffline(updated)
              ? "Đã lưu thay đổi nhân viên trên máy, sẽ đồng bộ lên máy chủ khi có mạng"
              : "Đã cập nhật thông tin nhân viên"
          );
          close();
          onSaved();
          // Tự sửa phân công của chính mình → cập nhật danh sách chi nhánh / quyền ở header
          if (currentUserId && editingEmployee.id === currentUserId && !isQueuedOffline(updated)) {
            authService.refreshUserInfo();
          }
          return;
        }

        const isManualPassword = values.passwordMode === "manual";
        const created = await employeeService.create(buildCreatePayload(values));
        close();
        onSaved();
        if (isQueuedOffline(created)) {
          // Chưa có tài khoản thật trên server → chưa gửi mật khẩu
          message.success("Đã lưu nhân viên trên máy, sẽ tạo tài khoản trên máy chủ khi có mạng");
        } else if (!isManualPassword) {
          onAutoPasswordSent(values.email);
        } else {
          message.success("Đã tạo nhân viên thành công");
        }
      } catch (error) {
        console.error("Error saving employee:", error);
        const { fieldCount, unmatched } = applyServerFieldErrors(
          error,
          setError,
          EMPLOYEE_FORM_FIELDS,
          SERVER_FIELD_ALIASES
        );
        if (unmatched.length > 0) {
          message.error(unmatched.join(". "));
        } else if (fieldCount === 0) {
          message.error(getApiErrorMessage(error, "Không thể lưu thông tin nhân viên. Vui lòng thử lại."));
        }
      }
    },
    [editingEmployee, close, onSaved, currentUserId, onAutoPasswordSent, setError]
  );

  const submit = useCallback(async () => {
    if (draftMode) {
      await handleSubmit((values) => {
        if (onDraftSubmit?.({ ...buildCreatePayload(values), branchAssignments: [] }) === false) return;
        close();
      })();
      return;
    }
    await handleSubmit(
      async (values) => {
        if (applyAssignmentIssues(values.branchAssignments) > 0) return;
        await save(values);
      },
      () => {
        // Thông tin chung lỗi → vẫn hiện luôn lỗi phân công trong cùng 1 lần bấm
        applyAssignmentIssues(getValues("branchAssignments"));
      }
    )();
  }, [draftMode, handleSubmit, onDraftSubmit, close, applyAssignmentIssues, save, getValues]);

  const rows: BranchAssignmentFormRow[] = watchedRows ?? [];
  const assignments: AssignmentRowView[] = fields.map((field, index) => {
    const row = rows[index] ?? field;
    const rowErrors = errors.branchAssignments?.[index];
    return {
      key: field.id,
      index,
      readOnly: row.readOnly,
      isDirector: !!row.isDirector,
      isAllBranches: isAllBranchesRow(row),
      branchValue: row.branchValue,
      branchLabel: row.branchLabel,
      departmentLabel: row.departmentLabel,
      position: row.position,
      roleNames: row.roleNames ?? [],
      branchOptions: buildBranchOptions(rows, index, options.branches, options.canAssignAllBranches),
      departmentOptions: buildDepartmentOptions(row.branchValue, options.departments, options.branches),
      roleOptions: buildRoleOptions(options.roles, row.roleNames ?? [], isSystemAdmin, row.branchValue),
      canRemove: !row.readOnly && !row.isDirector && fields.length > 1,
      branchError: rowErrors?.branchValue?.message,
      departmentError: rowErrors?.departmentId?.message,
      rolesError: rowErrors?.roleNames?.message,
    };
  });
  const hasAllBranchesRow = rows.some(isAllBranchesRow);

  return {
    open,
    mode: draftMode ? "draft" : editingEmployee ? "edit" : "create",
    assignmentNote: draftMode ? draftAssignmentNote ?? null : null,
    preparing,
    optionsError,
    employeeName: editingEmployee?.fullName ?? null,
    employeeUsername: editingEmployee?.username ?? null,
    control,
    errors,
    isTemporaryAccount,
    passwordMode,
    assignments,
    assignmentSummary: getAssignmentSummary(rows),
    hasAllBranchesRow,
    canAddRow: !preparing && canAddAssignmentRow(rows, options.branches),
    showCollapsedNotice: showCollapsedNotice && hasAllBranchesRow,
    assignmentListError,
    positionOptions: POSITION_OPTIONS,
    onBranchChange: handleBranchChange,
    onAddRow: handleAddRow,
    onRemoveRow: handleRemoveRow,
    onCancel: close,
    onSubmit: submit,
    openCreate,
    openEdit,
    openDraft,
  };
};
