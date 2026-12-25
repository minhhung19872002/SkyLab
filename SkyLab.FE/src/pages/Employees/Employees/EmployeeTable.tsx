import React from "react";
import { Space, Table, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import { MailOutlined, PhoneOutlined } from "../../../components/common/Icon";
import SyncStatusTag from "../../../components/common/SyncStatusTag";
import type { EmployeeDto } from "../../../services/employeeService";
import type { EmployeeRow } from "../hooks/useEmployeeList";
import {
  AccountTypeTag,
  ActiveSwitch,
  BranchTags,
  EmployeeNameCell,
  EmployeeRowActions,
  RoleTags,
  type EmployeeRowPermissions,
} from "./EmployeeCells";
import { PAGE_SIZE_OPTIONS, UNSYNCED_TOOLTIP, getEmployeeBranchTags } from "./utils";

export interface EmployeeTableProps {
  employees: EmployeeRow[];
  loading: boolean;
  currentPage: number;
  pageSize: number;
  totalCount: number;
  permissions: EmployeeRowPermissions;
  onPageChange: (page: number, size: number) => void;
  onOpenDetail: (employeeId: string) => void;
  onEdit: (employee: EmployeeDto) => void;
  onResetPassword: (employee: EmployeeDto) => void;
  onAddSchedule: (employee: EmployeeDto) => void;
  onViewRoles: (fullName: string, roles: string[]) => void;
  onToggleActive: (id: string, checked: boolean) => Promise<void>;
}

const buildColumns = (props: EmployeeTableProps): ColumnsType<EmployeeRow> => [
  {
    title: "Nhân viên",
    key: "employee",
    width: 260,
    fixed: "left",
    render: (_, record) => (
      <EmployeeNameCell
        fullName={record.fullName}
        username={record.username}
        isActive={record.isActive}
        syncTag={<SyncStatusTag record={record} />}
      />
    ),
  },
  {
    title: "Chi nhánh",
    key: "branches",
    width: 200,
    render: (_, record) => <BranchTags branches={getEmployeeBranchTags(record)} />,
  },
  {
    title: "Email",
    dataIndex: "email",
    key: "email",
    width: 260,
    render: (email: string) => (
      <div style={{ display: "flex", alignItems: "center", gap: 8, minWidth: 0 }}>
        <MailOutlined style={{ color: "#1890ff", flexShrink: 0 }} />
        <Typography.Text style={{ fontSize: 13, minWidth: 0 }} ellipsis={{ tooltip: email }}>
          {email || "-"}
        </Typography.Text>
      </div>
    ),
  },
  {
    title: "Điện thoại",
    dataIndex: "phone",
    key: "phone",
    width: 130,
    render: (phone: string) => (
      <Space style={{ whiteSpace: "nowrap" }}>
        <PhoneOutlined style={{ color: "#52c41a" }} />
        {phone || "-"}
      </Space>
    ),
  },
  {
    title: "Phòng ban",
    dataIndex: "department",
    key: "department",
    width: 150,
    render: (value: string) => value || "-",
  },
  {
    title: "Chức vụ",
    dataIndex: "position",
    key: "position",
    width: 140,
    render: (value: string) => value || "-",
  },
  {
    title: "Nhóm quyền",
    key: "roles",
    width: 200,
    render: (_, record) => {
      const roles = record.roles?.length ? record.roles : record.role ? [record.role] : [];
      return <RoleTags roles={roles} onMore={() => props.onViewRoles(record.fullName, roles)} />;
    },
  },
  {
    title: "Loại TK",
    key: "accountType",
    width: 140,
    render: (_, record) => <AccountTypeTag record={record} />,
  },
  {
    title: "Trạng thái",
    key: "isActive",
    width: 130,
    render: (_, record) => (
      <ActiveSwitch
        id={record.id}
        checked={record.isActive}
        disabled={!props.permissions.canEdit || !!record._isUnsyncedCreate}
        tooltip={record._isUnsyncedCreate ? UNSYNCED_TOOLTIP : undefined}
        onToggle={props.onToggleActive}
      />
    ),
  },
  {
    title: "Thao tác",
    key: "actions",
    width: 130,
    fixed: "right",
    render: (_, record) => (
      <EmployeeRowActions
        employee={record}
        // Bản ghi tạo offline chưa có tài khoản trên server → chưa thao tác được
        unsynced={!!record._isUnsyncedCreate}
        permissions={props.permissions}
        onEdit={props.onEdit}
        onResetPassword={props.onResetPassword}
        onAddSchedule={props.onAddSchedule}
      />
    ),
  },
];

const EmployeeTable: React.FC<EmployeeTableProps> = (props) => (
  <Table<EmployeeRow>
    columns={buildColumns(props)}
    dataSource={props.employees}
    rowKey="id"
    loading={props.loading}
    pagination={{
      current: props.currentPage,
      pageSize: props.pageSize,
      total: props.totalCount,
      pageSizeOptions: PAGE_SIZE_OPTIONS,
      showSizeChanger: true,
      showTotal: (total, range) => (
        <>
          Hiển thị <b>{range[0]}-{range[1]}/{total}</b>
        </>
      ),
      onChange: props.onPageChange,
    }}
    scroll={{ x: 1540 }}
    onRow={(record) => ({
      onDoubleClick: () => {
        if (!record._isUnsyncedCreate) props.onOpenDetail(record.id);
      },
      style: { cursor: record._isUnsyncedCreate ? "default" : "pointer" },
    })}
  />
);

export default EmployeeTable;
