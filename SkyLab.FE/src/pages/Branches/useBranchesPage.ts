import { useCallback, useEffect, useRef, useState } from "react";
import { Modal, message } from "antd";
import { useForm, type Resolver } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { authService } from "../../services/authService";
import branchService, { type BranchDto } from "../../services/branchService";
import { PERMISSIONS } from "../../constants/permissionMapping";
import { getApiErrorMessage } from "../../utils/errorHandler";
import { applyServerFieldErrors } from "../../utils/formServerErrors";
import type { BranchesViewProps } from "./Branches/BranchesView";
import {
  BRANCH_FORM_FIELDS,
  BranchFormValues,
  BranchStatusFilter,
  DEFAULT_PAGE_SIZE,
  EMPTY_BRANCH_FORM,
  branchFormSchema,
  branchToFormValues,
  formValuesToDto,
  statusFilterToParam,
} from "./Branches/utils";

/** Toàn bộ state + API của trang chi nhánh; trả về props cho BranchesView */
export function useBranchesPage(): BranchesViewProps {
  const canCreate = authService.hasPermission(PERMISSIONS.Branches.Create);
  const canEdit = authService.hasPermission(PERMISSIONS.Branches.Edit);
  const canDelete = authService.hasPermission(PERMISSIONS.Branches.Delete);

  const [items, setItems] = useState<BranchDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(false);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(DEFAULT_PAGE_SIZE);
  const [searchText, setSearchText] = useState("");
  const [filter, setFilter] = useState("");
  const [status, setStatus] = useState<BranchStatusFilter>("all");
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<BranchDto | null>(null);
  const requestIdRef = useRef(0);

  const {
    control,
    handleSubmit,
    reset,
    setError,
    formState: { errors },
  } = useForm<BranchFormValues>({
    resolver: yupResolver(branchFormSchema) as unknown as Resolver<BranchFormValues>,
    defaultValues: EMPTY_BRANCH_FORM,
  });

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

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const handleSearch = useCallback((value: string) => {
    setPage(1);
    setFilter(value.trim());
  }, []);

  const handleStatusChange = useCallback((value: BranchStatusFilter) => {
    setPage(1);
    setStatus(value);
  }, []);

  const handlePageChange = useCallback((nextPage: number, nextPageSize: number) => {
    setPage(nextPageSize !== pageSize ? 1 : nextPage);
    setPageSize(nextPageSize);
  }, [pageSize]);

  const openCreate = useCallback(() => {
    setEditing(null);
    reset(EMPTY_BRANCH_FORM);
    setModalOpen(true);
  }, [reset]);

  const openEdit = useCallback(
    (branch: BranchDto) => {
      setEditing(branch);
      reset(branchToFormValues(branch));
      setModalOpen(true);
    },
    [reset]
  );

  const closeModal = useCallback(() => setModalOpen(false), []);

  const save = useCallback(
    async (values: BranchFormValues) => {
      const dto = formValuesToDto(values);
      try {
        if (editing) {
          await branchService.update(editing.id, dto);
          message.success("Đã cập nhật chi nhánh");
        } else {
          await branchService.create(dto);
          message.success("Đã thêm chi nhánh");
        }
        setModalOpen(false);
        void loadData();
        // Tên/trạng thái chi nhánh có thể đang hiện trên header
        void authService.refreshUserInfo();
      } catch (error) {
        const { fieldCount, unmatched } = applyServerFieldErrors(error, setError, BRANCH_FORM_FIELDS);
        if (unmatched.length > 0) {
          message.error(unmatched[0]);
        } else if (fieldCount === 0) {
          message.error(getApiErrorMessage(error, "Không lưu được chi nhánh"));
        }
      }
    },
    [editing, loadData, setError]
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
            void loadData();
            void authService.refreshUserInfo();
          } catch (error) {
            message.error(getApiErrorMessage(error, "Không xoá được chi nhánh"));
          }
        },
      });
    },
    [loadData]
  );

  return {
    toolbar: {
      searchText,
      status,
      loading,
      canCreate,
      onSearchTextChange: setSearchText,
      onSearch: handleSearch,
      onStatusChange: handleStatusChange,
      onReload: loadData,
      onAdd: openCreate,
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
      onCancel: closeModal,
      onSubmit: submit,
    },
  };
}
