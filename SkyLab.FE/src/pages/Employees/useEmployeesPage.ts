import { useCallback, useEffect, useMemo, useState } from "react";
import { message } from "antd";
import { useNavigate } from "react-router-dom";
import { authService } from "../../services/authService";
import { ALL_BRANCHES, getStoredBranch } from "../../services/branchContext";
import roleManagementService, { type RoleDto } from "../../services/roleManagementService";
import type { EmployeeDto } from "../../services/employeeService";
import { PERMISSIONS } from "../../constants/permissionMapping";
import { PATH_ROUTES } from "../../constants/routes";
import { useDutyScheduleList, useEmployeeForm, useEmployeeList } from "./hooks";
import type { EmployeesViewProps } from "./Employees/EmployeesView";
import { findRoleId, type EmployeePageTab } from "./Employees/utils";

/** Chi nhánh gợi ý cho dòng phân công đầu tiên khi tạo nhân viên (null nếu đang xem "Tất cả chi nhánh") */
const getPreferredBranchId = (currentBranchId?: string | null): string | null => {
  const stored = getStoredBranch();
  if (stored === ALL_BRANCHES) return null;
  return stored ?? currentBranchId ?? null;
};

/** State + handler cho trang Quản lý nhân viên (Container) */
export const useEmployeesPage = (): EmployeesViewProps => {
  const navigate = useNavigate();
  const [activeTab, setActiveTab] = useState<EmployeePageTab>("employees");

  const userInfo = authService.getUserInfo();
  const isSystemAdmin = !!userInfo?.isSystemAdmin;
  const currentUserId = userInfo?.id ?? null;
  const preferredBranchId = getPreferredBranchId(userInfo?.currentBranchId);

  const canCreate = authService.hasPermission(PERMISSIONS.Users.Create);
  const canEdit = authService.hasPermission(PERMISSIONS.Users.Edit);
  // Lịch trực thuộc 1 chi nhánh: chế độ "Tất cả chi nhánh" chỉ xem, không phân công mới
  const canGrantTemporary =
    authService.hasPermission(PERMISSIONS.TemporaryAccess.Create) && preferredBranchId !== null;
  const canViewRoleDetail = authService.hasPermission(PERMISSIONS.RoleManagement.Default);
  const rowPermissions = useMemo(() => ({ canEdit, canGrantTemporary }), [canEdit, canGrantTemporary]);

  const list = useEmployeeList();
  const dutySchedule = useDutyScheduleList();

  // Modal "Đã gửi mật khẩu" — dùng chung cho tạo mới (mật khẩu tự động) và đặt lại mật khẩu
  const [passwordSentEmail, setPasswordSentEmail] = useState<string | null>(null);
  const [resetPasswordEmployee, setResetPasswordEmployee] = useState<EmployeeDto | null>(null);
  const [rolesModal, setRolesModal] = useState<{ fullName: string; roles: string[] } | null>(null);
  const [rolesList, setRolesList] = useState<RoleDto[]>([]);

  const { reload } = list;
  const form = useEmployeeForm({
    isSystemAdmin,
    preferredBranchId,
    currentUserId,
    onSaved: reload,
    onAutoPasswordSent: setPasswordSentEmail,
  });
  const { openCreate, openEdit, ...formModal } = form;

  // Danh sách nhóm quyền chỉ để map tên → id cho link "Chi tiết"
  useEffect(() => {
    if (!canViewRoleDetail) return;
    let cancelled = false;
    roleManagementService
      .getList({ maxResultCount: 1000 })
      .then((result) => {
        if (!cancelled) setRolesList(result.items || []);
      })
      .catch((error: unknown) => console.error("Error loading roles:", error));
    return () => {
      cancelled = true;
    };
  }, [canViewRoleDetail]);

  const getRoleId = useCallback((roleName: string) => findRoleId(rolesList, roleName), [rolesList]);

  const handleEdit = useCallback((employee: EmployeeDto) => openEdit(employee.id, employee), [openEdit]);

  const handleOpenDetail = useCallback(
    (employeeId: string) => navigate(PATH_ROUTES.employees.detail(employeeId)),
    [navigate]
  );

  const handleResetPasswordSuccess = useCallback((email: string, isManual: boolean) => {
    setResetPasswordEmployee(null);
    if (isManual) {
      message.success("Đã đặt lại mật khẩu thành công");
    } else {
      setPasswordSentEmail(email);
    }
  }, []);

  const handleViewRoles = useCallback(
    (fullName: string, roles: string[]) => setRolesModal({ fullName, roles }),
    []
  );

  const handleOpenRoleDetail = useCallback(
    (roleId: string) => {
      setRolesModal(null);
      navigate(PATH_ROUTES.roleManagement.detail(roleId));
    },
    [navigate]
  );

  return {
    activeTab,
    isSystemAdmin,
    canCreate,
    canCreateSchedule: canGrantTemporary,
    canViewRoleDetail,
    rowPermissions,
    list,
    dutySchedule,
    formModal,
    passwordSentEmail,
    resetPasswordEmployee,
    rolesModal,
    getRoleId,
    onTabChange: setActiveTab,
    onCreate: openCreate,
    onEdit: handleEdit,
    onOpenDetail: handleOpenDetail,
    onResetPassword: setResetPasswordEmployee,
    onResetPasswordCancel: () => setResetPasswordEmployee(null),
    onResetPasswordSuccess: handleResetPasswordSuccess,
    onPasswordSentClose: () => setPasswordSentEmail(null),
    onViewRoles: handleViewRoles,
    onRolesModalClose: () => setRolesModal(null),
    onOpenRoleDetail: handleOpenRoleDetail,
  };
};
