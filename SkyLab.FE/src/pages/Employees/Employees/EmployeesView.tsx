import React from "react";
import { Button, Card, Radio, Space } from "antd";
import {
  CalendarOutlined,
  PlusOutlined,
  ReloadOutlined,
  TeamOutlined,
} from "../../../components/common/Icon";
import type { EmployeeDto } from "../../../services/employeeService";
import { DutyScheduleView, PasswordSentModal, TemporaryPermissionModal } from "../components";
import ResetPasswordModal from "../components/ResetPasswordModal";
import type { DutyScheduleListState, EmployeeListState } from "../hooks";
import DutyScheduleStatsCards from "./DutyScheduleStatsCards";
import EmployeeBranchGroups from "./EmployeeBranchGroups";
import type { EmployeeRowPermissions } from "./EmployeeCells";
import EmployeeFormModal, { type EmployeeFormModalProps } from "./EmployeeFormModal";
import EmployeeRolesModal from "./EmployeeRolesModal";
import EmployeeStatsCards from "./EmployeeStatsCards";
import EmployeesToolbar from "./EmployeesToolbar";
import EmployeeTable from "./EmployeeTable";
import type { EmployeePageTab } from "./utils";
import "../../../styles/ListCard.css";
import "../../Dashboard/Dashboard.css";
import "./Employees.css";

export interface EmployeesViewProps {
  activeTab: EmployeePageTab;
  isSystemAdmin: boolean;
  canCreate: boolean;
  canCreateSchedule: boolean;
  canViewRoleDetail: boolean;
  rowPermissions: EmployeeRowPermissions;
  list: EmployeeListState;
  dutySchedule: DutyScheduleListState;
  formModal: EmployeeFormModalProps;
  passwordSentEmail: string | null;
  resetPasswordEmployee: EmployeeDto | null;
  rolesModal: { fullName: string; roles: string[] } | null;
  getRoleId: (roleName: string) => string | undefined;
  onTabChange: (tab: EmployeePageTab) => void;
  onCreate: () => void;
  onEdit: (employee: EmployeeDto) => void;
  onOpenDetail: (employeeId: string) => void;
  onResetPassword: (employee: EmployeeDto) => void;
  onResetPasswordCancel: () => void;
  onResetPasswordSuccess: (email: string, isManual: boolean) => void;
  onPasswordSentClose: () => void;
  onViewRoles: (fullName: string, roles: string[]) => void;
  onRolesModalClose: () => void;
  onOpenRoleDetail: (roleId: string) => void;
}

const EmployeesView: React.FC<EmployeesViewProps> = ({
  activeTab,
  isSystemAdmin,
  canCreate,
  canCreateSchedule,
  canViewRoleDetail,
  rowPermissions,
  list,
  dutySchedule,
  formModal,
  passwordSentEmail,
  resetPasswordEmployee,
  rolesModal,
  getRoleId,
  onTabChange,
  onCreate,
  onEdit,
  onOpenDetail,
  onResetPassword,
  onResetPasswordCancel,
  onResetPasswordSuccess,
  onPasswordSentClose,
  onViewRoles,
  onRolesModalClose,
  onOpenRoleDetail,
}) => {
  const isSchedulesTab = activeTab === "schedules";

  const rowHandlers = {
    permissions: rowPermissions,
    onOpenDetail,
    onEdit,
    onResetPassword,
    onAddSchedule: dutySchedule.handleOpenCreateFromEmployee,
    onViewRoles,
    onToggleActive: list.handleToggleActive,
  };

  return (
    <div>
      {isSchedulesTab ? (
        <DutyScheduleStatsCards stats={dutySchedule.stats} />
      ) : (
        <EmployeeStatsCards stats={list.stats} />
      )}

      <Card
        className="list-card"
        title={
          <Space>
            {isSchedulesTab ? <CalendarOutlined /> : <TeamOutlined />}
            {isSchedulesTab ? "Quản lý lịch trực" : "Quản lý nhân viên"}
          </Space>
        }
        extra={
          <Space>
            <Button
              icon={<ReloadOutlined />}
              onClick={isSchedulesTab ? dutySchedule.handleRefresh : list.handleRefresh}
              aria-label="Tải lại"
            />
            {!isSchedulesTab && canCreate && (
              <Button type="primary" icon={<PlusOutlined />} onClick={onCreate}>
                Thêm nhân viên
              </Button>
            )}
            {isSchedulesTab && canCreateSchedule && (
              <Button type="primary" icon={<PlusOutlined />} onClick={dutySchedule.handleOpenCreate}>
                Thêm lịch trực
              </Button>
            )}
          </Space>
        }
        styles={{ body: { padding: 0 } }}
      >
        <div className="statistics-detail-tabs" style={{ padding: "16px 16px 0" }}>
          <Radio.Group
            value={activeTab}
            onChange={(e) => onTabChange(e.target.value as EmployeePageTab)}
            optionType="button"
          >
            <Radio.Button value="employees">Quản lý nhân viên</Radio.Button>
            <Radio.Button value="schedules">Quản lý lịch trực</Radio.Button>
          </Radio.Group>
        </div>
        <div style={{ borderBottom: "1px solid var(--border)", marginTop: 16 }} />

        {/* Chỉ toolbar thụt 16px; bảng tràn full card như các trang danh sách khác
            (list-card đã lo padding cho phân trang) */}
        {!isSchedulesTab && (
          <>
            <div style={{ padding: "16px 16px 0" }}>
              <EmployeesToolbar
                searchInput={list.searchInput}
                status={list.statusFilter}
                viewMode={list.viewMode}
                onSearchInputChange={list.handleSearchInputChange}
                onSearch={list.handleSearch}
                onStatusChange={list.handleStatusFilterChange}
                onViewModeChange={list.handleViewModeChange}
              />
            </div>
            {list.viewMode === "branch" ? (
              <div style={{ padding: "0 16px 16px" }}>
                <EmployeeBranchGroups
                  groups={list.groups}
                  loading={list.groupsLoading}
                  isSystemAdmin={isSystemAdmin}
                  {...rowHandlers}
                />
              </div>
            ) : (
              <EmployeeTable
                employees={list.employees}
                loading={list.loading}
                currentPage={list.currentPage}
                pageSize={list.pageSize}
                totalCount={list.totalCount}
                onPageChange={list.handlePageChange}
                {...rowHandlers}
              />
            )}
          </>
        )}

        {isSchedulesTab && (
          <DutyScheduleView
            grants={dutySchedule.grants}
            loading={dutySchedule.loading}
            totalCount={dutySchedule.totalCount}
            currentPage={dutySchedule.currentPage}
            pageSize={dutySchedule.pageSize}
            statusFilter={dutySchedule.statusFilter}
            searchInput={dutySchedule.searchInput}
            onSearchInputChange={dutySchedule.handleSearchInputChange}
            onSearch={dutySchedule.handleSearch}
            onClearSearch={dutySchedule.handleClearSearch}
            onStatusFilterChange={dutySchedule.handleStatusFilterChange}
            onPageChange={dutySchedule.handlePageChange}
            onEdit={dutySchedule.handleEdit}
            onExpire={dutySchedule.handleExpire}
          />
        )}
      </Card>

      <EmployeeFormModal {...formModal} />

      <PasswordSentModal open={!!passwordSentEmail} email={passwordSentEmail} onClose={onPasswordSentClose} />

      <ResetPasswordModal
        open={!!resetPasswordEmployee}
        employee={resetPasswordEmployee}
        onCancel={onResetPasswordCancel}
        onSuccess={onResetPasswordSuccess}
      />

      <EmployeeRolesModal
        open={!!rolesModal}
        fullName={rolesModal?.fullName ?? ""}
        roles={rolesModal?.roles ?? []}
        canViewRoleDetail={canViewRoleDetail}
        getRoleId={getRoleId}
        onOpenRoleDetail={onOpenRoleDetail}
        onClose={onRolesModalClose}
      />

      {/* Dùng chung cho cả 2 tab */}
      <TemporaryPermissionModal
        open={dutySchedule.isModalOpen}
        editingGrant={dutySchedule.editingGrant}
        preselectedEmployee={dutySchedule.preselectedEmployee}
        onCancel={dutySchedule.handleModalCancel}
        onSuccess={dutySchedule.handleModalSuccess}
      />
    </div>
  );
};

export default EmployeesView;
