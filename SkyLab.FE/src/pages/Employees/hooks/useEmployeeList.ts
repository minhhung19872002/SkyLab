import { useState, useEffect, useCallback, useRef } from "react";
import { message } from "antd";
import {
  employeeService,
  EmployeeDto,
  EmployeeBranchGroupDto,
  EmployeeStatsDto,
} from "../../../services/employeeService";
import { OfflineSyncInfo } from "../../../services/offline/createOfflineService";
import { useReloadOnSync } from "../../../hooks/useReloadOnSync";
import {
  DEFAULT_PAGE_SIZE,
  EMPTY_EMPLOYEE_STATS,
  statusFilterToParam,
  type EmployeeStatusFilter,
  type EmployeeViewMode,
} from "../Employees/utils";
import { getApiErrorMessage } from "../../../utils/errorHandler";

export { ROLE_OPTIONS, POSITION_OPTIONS, type Department } from "../constants";

/** Dòng danh sách nhân viên, có thể là bản ghi tạo offline chưa đồng bộ */
export type EmployeeRow = EmployeeDto & OfflineSyncInfo;

/**
 * Danh sách nhân viên: chế độ "Theo nhân viên" (phân trang, gồm bản ghi offline chờ đồng bộ)
 * và "Theo chi nhánh" (nhóm theo chi nhánh), cùng thống kê.
 */
export const useEmployeeList = () => {
  const [viewMode, setViewMode] = useState<EmployeeViewMode>("employee");

  // Search & filter
  const [searchInput, setSearchInput] = useState("");
  const [searchText, setSearchText] = useState("");
  const [statusFilter, setStatusFilter] = useState<EmployeeStatusFilter>("all");

  // "Theo nhân viên"
  const [employees, setEmployees] = useState<EmployeeRow[]>([]);
  const [loading, setLoading] = useState(false);
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(DEFAULT_PAGE_SIZE);
  const [totalCount, setTotalCount] = useState(0);

  // "Theo chi nhánh"
  const [groups, setGroups] = useState<EmployeeBranchGroupDto[]>([]);
  const [groupsLoading, setGroupsLoading] = useState(false);

  // Stats
  const [stats, setStats] = useState<EmployeeStatsDto>(EMPTY_EMPLOYEE_STATS);

  // Bỏ kết quả của request cũ khi filter đổi nhanh
  const listRequestId = useRef(0);
  const groupsRequestId = useRef(0);
  const statsRequestId = useRef(0);

  const loadStats = useCallback(async () => {
    const requestId = ++statsRequestId.current;
    try {
      const result = await employeeService.getStats(searchText ? { filter: searchText } : undefined);
      if (requestId === statsRequestId.current) setStats({ ...EMPTY_EMPLOYEE_STATS, ...result });
    } catch (error) {
      // Offline / lỗi mạng: giữ số liệu cũ
      console.warn("Error loading employee stats:", error);
    }
  }, [searchText]);

  const loadEmployees = useCallback(async () => {
    const requestId = ++listRequestId.current;
    setLoading(true);
    try {
      const result = await employeeService.getListWithPending({
        skipCount: (currentPage - 1) * pageSize,
        maxResultCount: pageSize,
        sorting: "CreationTime DESC",
        filter: searchText || undefined,
        isActive: statusFilterToParam(statusFilter),
      });
      if (requestId !== listRequestId.current) return;
      const items = result.items || [];
      // Trang hiện tại trống (vd vừa đổi filter / dữ liệu giảm) → lùi về trang trước
      if (items.length === 0 && currentPage > 1 && result.totalCount > 0) {
        setCurrentPage((p) => Math.max(1, p - 1));
        return;
      }
      setEmployees(items);
      setTotalCount(result.totalCount);
    } catch (error) {
      if (requestId !== listRequestId.current) return;
      console.error("Error loading employees:", error);
      message.error(getApiErrorMessage(error, "Không thể tải danh sách nhân viên. Vui lòng kiểm tra kết nối server."));
      setEmployees([]);
      setTotalCount(0);
    } finally {
      if (requestId === listRequestId.current) setLoading(false);
    }
  }, [currentPage, pageSize, searchText, statusFilter]);

  const loadGroups = useCallback(async () => {
    const requestId = ++groupsRequestId.current;
    setGroupsLoading(true);
    try {
      const result = await employeeService.getByBranch({
        filter: searchText || undefined,
        isActive: statusFilterToParam(statusFilter),
      });
      if (requestId === groupsRequestId.current) setGroups(Array.isArray(result) ? result : []);
    } catch (error) {
      if (requestId !== groupsRequestId.current) return;
      console.error("Error loading employees by branch:", error);
      message.error(getApiErrorMessage(error, "Không thể tải danh sách nhân viên theo chi nhánh."));
      setGroups([]);
    } finally {
      if (requestId === groupsRequestId.current) setGroupsLoading(false);
    }
  }, [searchText, statusFilter]);

  const loadCurrentView = useCallback(
    () => (viewMode === "employee" ? loadEmployees() : loadGroups()),
    [viewMode, loadEmployees, loadGroups]
  );

  useEffect(() => {
    loadCurrentView();
  }, [loadCurrentView]);

  useEffect(() => {
    loadStats();
  }, [loadStats]);

  const reload = useCallback(() => {
    loadCurrentView();
    loadStats();
  }, [loadCurrentView, loadStats]);

  useReloadOnSync(reload);

  // Search
  const handleSearchInputChange = useCallback((value: string) => {
    setSearchInput(value);
    // Bấm nút xóa (allowClear) → tìm lại ngay
    if (!value) {
      setSearchText("");
      setCurrentPage(1);
    }
  }, []);

  const handleSearch = useCallback((value: string) => {
    setSearchInput(value);
    setSearchText(value.trim());
    setCurrentPage(1);
  }, []);

  const handleStatusFilterChange = useCallback((value: EmployeeStatusFilter) => {
    setStatusFilter(value);
    setCurrentPage(1);
  }, []);

  const handleViewModeChange = useCallback((value: EmployeeViewMode) => {
    setViewMode(value);
  }, []);

  const handlePageChange = useCallback((page: number, size: number) => {
    setCurrentPage(size !== pageSize ? 1 : page);
    setPageSize(size);
  }, [pageSize]);

  /** Nút "Làm mới": xóa bộ lọc rồi tải lại */
  const handleRefresh = useCallback(() => {
    const filtersAlreadyClear = !searchText && statusFilter === "all" && currentPage === 1;
    setSearchInput("");
    setSearchText("");
    setStatusFilter("all");
    setCurrentPage(1);
    // Nếu bộ lọc đã trống thì state không đổi → effect không chạy → tự tải lại
    if (filtersAlreadyClear) reload();
  }, [searchText, statusFilter, currentPage, reload]);

  /** Bật/tắt tài khoản — luôn resolve (lỗi đã được thông báo) để nút tự quản loading */
  const handleToggleActive = useCallback(
    async (id: string, checked: boolean): Promise<void> => {
      try {
        await employeeService.toggleActive(id, checked);
        setEmployees((prev) => prev.map((item) => (item.id === id ? { ...item, isActive: checked } : item)));
        setGroups((prev) =>
          prev.map((group) => ({
            ...group,
            employees: group.employees.map((m) => (m.id === id ? { ...m, isActive: checked } : m)),
          }))
        );
        message.success(checked ? "Đã kích hoạt tài khoản" : "Đã vô hiệu hóa tài khoản");
        loadStats();
        // Đang lọc theo trạng thái → dòng vừa đổi không còn khớp, tải lại
        if (statusFilter !== "all") loadCurrentView();
      } catch (error) {
        console.error("Error toggling employee status:", error);
        message.error(getApiErrorMessage(error, "Không thể thay đổi trạng thái. Vui lòng thử lại."));
      }
    },
    [loadStats, loadCurrentView, statusFilter]
  );

  return {
    viewMode,
    searchInput,
    statusFilter,
    employees,
    loading,
    currentPage,
    pageSize,
    totalCount,
    groups,
    groupsLoading,
    stats,
    reload,
    handleSearchInputChange,
    handleSearch,
    handleStatusFilterChange,
    handleViewModeChange,
    handlePageChange,
    handleRefresh,
    handleToggleActive,
  };
};
