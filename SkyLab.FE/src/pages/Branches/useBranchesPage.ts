import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Modal, message } from "antd";
import { useForm, useWatch, type Resolver } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { authService } from "../../services/authService";
import branchService, {
  type BranchDirectorDto,
  type BranchDto,
  type BranchStatsDto,
} from "../../services/branchService";
import type { CreateEmployeeDto } from "../../services/employeeService";
import { PERMISSIONS } from "../../constants/permissionMapping";
import { getApiErrorMessage } from "../../utils/errorHandler";
import { applyServerFieldErrors } from "../../utils/formServerErrors";
import { getAllProvinces } from "../../utils/vietnamLocations";
import { normalizeSearchText } from "../Employees/Employees/utils";
import { useEmployeeForm } from "../Employees/hooks/useEmployeeForm";
import type { BranchesViewProps } from "./Branches/BranchesView";
import {
  BRANCH_FORM_FIELDS,
  BranchFormValues,
  BranchStatusFilter,
  DEFAULT_PAGE_SIZE,
  EMPTY_BRANCH_FORM,
  branchFormSchema,
  branchToFormValues,
  draftToDirector,
  filterDirectorCandidates,
  formValuesToDto,
  getMissingRequiredFields,
  statusFilterToParam,
} from "./Branches/utils";

const SEARCH_DEBOUNCE_MS = 300;

const EMPTY_STATS: BranchStatsDto = { total: 0, active: 0, inactive: 0, withoutDirector: 0 };

/** Lỗi BE của phần tạo nhân viên mới (newDirector.*, "user") → gắn vào ô giám đốc, không lẫn với ô của chi nhánh */
const NEW_DIRECTOR_FIELDS = [
  "username",
  "userName",
  "fullName",
  "email",
  "phone",
  "phoneNumber",
  "password",
  "confirmPassword",
  "accountExpirationDate",
  "isActive",
];
const SERVER_FIELD_ALIASES: Record<string, "directorUserId"> = Object.fromEntries(
  ["user", "newDirector", ...NEW_DIRECTOR_FIELDS.map((field) => `newDirector.${field}`)].map((key) => [
    key,
    "directorUserId",
  ])
);

const DRAFT_ASSIGNMENT_NOTE =
  'Nhân viên được gán tại chi nhánh này với chức vụ "Giám đốc chi nhánh", phòng ban "Ban Giám đốc". Cấp nhóm quyền sau ở màn Nhân viên.';

const noop = () => undefined;

/** Toàn bộ state + API của trang chi nhánh; trả về props cho BranchesView */
export function useBranchesPage(): BranchesViewProps {
  // Thêm / xoá chi nhánh là việc cấp hệ thống (admin hoặc phân công "Tất cả chi nhánh"); BE cũng chặn.
  // Người chỉ thuộc chi nhánh cụ thể chỉ thấy và sửa được chi nhánh của mình.
  const canManageAllBranches = !!authService.getUserInfo()?.canViewAllBranches;
  const canCreate = canManageAllBranches && authService.hasPermission(PERMISSIONS.Branches.Create);
  const canEdit = authService.hasPermission(PERMISSIONS.Branches.Edit);
  const canDelete = canManageAllBranches && authService.hasPermission(PERMISSIONS.Branches.Delete);
  const canCreateEmployee = authService.hasPermission(PERMISSIONS.Users.Create);

  // ---- Danh sách ----
  const [items, setItems] = useState<BranchDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(false);
  const [stats, setStats] = useState<BranchStatsDto>(EMPTY_STATS);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(DEFAULT_PAGE_SIZE);
  const [searchText, setSearchText] = useState("");
  const [filter, setFilter] = useState("");
  const [status, setStatus] = useState<BranchStatusFilter>("all");
  const requestIdRef = useRef(0);

  // ---- Form ----
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<BranchDto | null>(null);
  const [provinces, setProvinces] = useState<string[]>([]);
  const [provincesLoading, setProvincesLoading] = useState(false);
  const [candidates, setCandidates] = useState<BranchDirectorDto[]>([]);
  const [candidatesLoading, setCandidatesLoading] = useState(false);
  const [candidateSearch, setCandidateSearch] = useState("");
  /** Giám đốc đã chọn từ danh sách nhân viên */
  const [director, setDirector] = useState<BranchDirectorDto | null>(null);
  /** Giám đốc là nhân viên mới — chỉ tạo khi lưu chi nhánh */
  const [newDirector, setNewDirector] = useState<CreateEmployeeDto | null>(null);
  const [showAllAssignments, setShowAllAssignments] = useState(false);
  const candidatesRequestId = useRef(0);

  const {
    control,
    handleSubmit,
    reset,
    setValue,
    setError,
    clearErrors,
    formState: { errors },
  } = useForm<BranchFormValues>({
    resolver: yupResolver(branchFormSchema) as unknown as Resolver<BranchFormValues>,
    defaultValues: EMPTY_BRANCH_FORM,
  });
  const [code, name, address] = useWatch({ control, name: ["code", "name", "address"] });

  const loadData = useCallback(async () => {
    const requestId = ++requestIdRef.current;
    setLoading(true);
    try {
      const result = await branchService.getList({
        page,
        limit: pageSize,
        filter: filter || undefined,
        isActive: statusFilterToParam(status),
      });
      if (requestId !== requestIdRef.current) return;
      // Xoá hết dòng của trang cuối → lùi về trang trước
      if (result.items.length === 0 && result.totalCount > 0 && page > 1) {
        setPage(Math.max(1, Math.ceil(result.totalCount / pageSize)));
        return;
      }
      setItems(result.items);
      setTotalCount(result.totalCount);
    } catch (error) {
      if (requestId !== requestIdRef.current) return;
      message.error(getApiErrorMessage(error, "Không tải được danh sách chi nhánh"));
    } finally {
      if (requestId === requestIdRef.current) setLoading(false);
    }
  }, [page, pageSize, filter, status]);

  const loadStats = useCallback(async () => {
    try {
      setStats(await branchService.getStats());
    } catch (error) {
      console.error("Error loading branch stats:", error);
    }
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  useEffect(() => {
    void loadStats();
  }, [loadStats]);

  // Gõ tới đâu lọc tới đó (chờ người dùng ngừng gõ)
  useEffect(() => {
    const next = searchText.trim();
    if (next === filter) return;
    const timer = window.setTimeout(() => {
      setPage(1);
      setFilter(next);
    }, SEARCH_DEBOUNCE_MS);
    return () => window.clearTimeout(timer);
  }, [searchText, filter]);

  const reloadAll = useCallback(() => {
    void loadData();
    void loadStats();
  }, [loadData, loadStats]);

  const handleStatusChange = useCallback((value: BranchStatusFilter) => {
    setPage(1);
    setStatus(value);
  }, []);

  const handlePageChange = useCallback(
    (nextPage: number, nextPageSize: number) => {
      setPage(nextPageSize !== pageSize ? 1 : nextPage);
      setPageSize(nextPageSize);
    },
    [pageSize]
  );

  // ---- Danh mục cho form ----
  const loadProvinces = useCallback(async () => {
    if (provinces.length > 0) return;
    setProvincesLoading(true);
    try {
      const list = await getAllProvinces();
      setProvinces(list.map((p) => p.name).sort((a, b) => a.localeCompare(b, "vi")));
    } catch (error) {
      console.error("Error loading provinces:", error);
    } finally {
      setProvincesLoading(false);
    }
  }, [provinces.length]);

  const loadCandidates = useCallback(async () => {
    const requestId = ++candidatesRequestId.current;
    setCandidatesLoading(true);
    try {
      const list = await branchService.getDirectorCandidates();
      if (requestId === candidatesRequestId.current) setCandidates(list);
    } catch (error) {
      if (requestId === candidatesRequestId.current) {
        message.error(getApiErrorMessage(error, "Không tải được danh sách nhân viên"));
      }
    } finally {
      if (requestId === candidatesRequestId.current) setCandidatesLoading(false);
    }
  }, []);

  const openForm = useCallback(
    (branch: BranchDto | null) => {
      setEditing(branch);
      reset(branch ? branchToFormValues(branch) : EMPTY_BRANCH_FORM);
      setDirector(branch?.director ?? null);
      setNewDirector(null);
      setCandidateSearch("");
      setShowAllAssignments(false);
      setModalOpen(true);
      void loadProvinces();
      void loadCandidates();
    },
    [reset, loadProvinces, loadCandidates]
  );

  const openCreate = useCallback(() => openForm(null), [openForm]);
  const openEdit = useCallback((branch: BranchDto) => openForm(branch), [openForm]);
  const closeModal = useCallback(() => setModalOpen(false), []);

  // ---- Giám đốc ----
  const applyDirector = useCallback(
    (existing: BranchDirectorDto | null, created: CreateEmployeeDto | null) => {
      setDirector(existing);
      setNewDirector(created);
      setShowAllAssignments(false);
      setValue("directorUserId", existing?.id ?? null);
      clearErrors("directorUserId");
    },
    [setValue, clearErrors]
  );

  const selectCandidate = useCallback(
    (candidate: BranchDirectorDto) => applyDirector(candidate, null),
    [applyDirector]
  );
  const changeDirector = useCallback(() => applyDirector(null, null), [applyDirector]);
  const toggleAssignments = useCallback(() => setShowAllAssignments((v) => !v), []);

  const handleDraftSubmit = useCallback(
    (payload: CreateEmployeeDto): boolean => {
      if (payload.isActive === false) {
        message.error("Giám đốc chi nhánh phải là tài khoản đang hoạt động.");
        return false;
      }
      // Báo sớm nếu trùng nhân viên đang hoạt động; BE vẫn kiểm tra đầy đủ khi lưu chi nhánh
      const userName = normalizeSearchText(payload.username);
      const email = normalizeSearchText(payload.email);
      const duplicate = candidates.find(
        (c) =>
          normalizeSearchText(c.userName) === userName || (!!c.email && normalizeSearchText(c.email) === email)
      );
      if (duplicate) {
        message.error(
          `Đã có nhân viên ${duplicate.fullName} (@${duplicate.userName}) trùng tên đăng nhập hoặc email. Hãy chọn người này trong danh sách.`
        );
        return false;
      }
      applyDirector(null, payload);
      return true;
    },
    [candidates, applyDirector]
  );

  const employeeForm = useEmployeeForm({
    isSystemAdmin: false,
    preferredBranchId: null,
    currentUserId: null,
    onSaved: noop,
    onAutoPasswordSent: noop,
    onDraftSubmit: handleDraftSubmit,
    draftAssignmentNote: DRAFT_ASSIGNMENT_NOTE,
  });
  const { openDraft } = employeeForm;
  const createEmployee = useCallback(() => openDraft(null), [openDraft]);
  const editNewDirector = useCallback(() => openDraft(newDirector), [openDraft, newDirector]);

  // ---- Lưu ----
  const missingFields = getMissingRequiredFields({ code, name, address }, !!director || !!newDirector);

  const save = useCallback(
    async (values: BranchFormValues) => {
      const dto = formValuesToDto(values, newDirector);
      try {
        if (editing) {
          await branchService.update(editing.id, dto);
          message.success("Đã cập nhật chi nhánh");
        } else {
          await branchService.create(dto);
          message.success("Đã thêm chi nhánh");
        }
        if (newDirector && !newDirector.useManualPassword) {
          message.info(`Mật khẩu của ${newDirector.fullName} đã được gửi tới ${newDirector.email}`);
        }
        setModalOpen(false);
        reloadAll();
        // Tên/trạng thái chi nhánh có thể đang hiện trên header
        void authService.refreshUserInfo();
      } catch (error) {
        const { fieldCount, unmatched } = applyServerFieldErrors(
          error,
          setError,
          BRANCH_FORM_FIELDS,
          SERVER_FIELD_ALIASES
        );
        if (unmatched.length > 0) {
          message.error(unmatched[0]);
        } else if (fieldCount === 0) {
          message.error(getApiErrorMessage(error, "Không lưu được chi nhánh"));
        }
      }
    },
    [editing, newDirector, reloadAll, setError]
  );

  const submit = useCallback(() => handleSubmit(save)(), [handleSubmit, save]);

  const confirmDelete = useCallback(
    (branch: BranchDto) => {
      Modal.confirm({
        title: `Xoá chi nhánh "${branch.name}"?`,
        content:
          "Dữ liệu của chi nhánh vẫn được giữ nguyên, nhưng sau khi xoá sẽ không ai vào xem được nữa (kể cả ở chế độ Tất cả chi nhánh). Nhân viên chỉ thuộc chi nhánh này sẽ không còn chi nhánh để làm việc.",
        okText: "Xoá",
        okButtonProps: { danger: true },
        cancelText: "Hủy",
        onOk: async () => {
          try {
            await branchService.delete(branch.id);
            message.success("Đã xoá chi nhánh");
            reloadAll();
            void authService.refreshUserInfo();
          } catch (error) {
            message.error(getApiErrorMessage(error, "Không xoá được chi nhánh"));
          }
        },
      });
    },
    [reloadAll]
  );

  const filteredCandidates = useMemo(
    () => filterDirectorCandidates(candidates, candidateSearch),
    [candidates, candidateSearch]
  );
  const shownDirector = useMemo(
    () => (newDirector ? draftToDirector(newDirector) : director),
    [newDirector, director]
  );
  const previousDirector = editing?.director ?? null;
  const replacedDirectorName =
    previousDirector && shownDirector && (newDirector || shownDirector.id !== previousDirector.id)
      ? previousDirector.fullName
      : null;

  return {
    stats,
    canCreate,
    onAdd: openCreate,
    toolbar: {
      searchText,
      status,
      loading,
      onSearchTextChange: setSearchText,
      onStatusChange: handleStatusChange,
      onReload: reloadAll,
    },
    table: {
      items,
      loading,
      page,
      pageSize,
      totalCount,
      canEdit,
      canDelete,
      onPageChange: handlePageChange,
      onEdit: openEdit,
      onDelete: confirmDelete,
    },
    form: {
      open: modalOpen,
      isEdit: !!editing,
      control,
      errors,
      provinceOptions: provinces,
      provincesLoading,
      missingFields,
      onCancel: closeModal,
      onSubmit: submit,
      director: {
        director: shownDirector,
        isNew: !!newDirector,
        error: errors.directorUserId?.message,
        replacedDirectorName,
        canCreateEmployee,
        candidates: filteredCandidates,
        candidatesLoading,
        candidateSearch,
        showAllAssignments,
        onCandidateSearchChange: setCandidateSearch,
        onSelectCandidate: selectCandidate,
        onChangeDirector: changeDirector,
        onCreateEmployee: createEmployee,
        onEditNewDirector: editNewDirector,
        onToggleAssignments: toggleAssignments,
      },
    },
    employeeForm,
  };
}
