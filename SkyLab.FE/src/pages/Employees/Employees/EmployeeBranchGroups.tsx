import React from "react";
import { Collapse, Empty, Spin, Table, Tag } from "antd";
import type { ColumnsType } from "antd/es/table";
import Icon from "../../../components/common/Icon";
import type {
  EmployeeBranchGroupDto,
  EmployeeBranchMemberDto,
  EmployeeDto,
} from "../../../services/employeeService";
import {
  ActiveSwitch,
  EmployeeNameCell,
  EmployeeRowActions,
  RoleTags,
  type EmployeeRowPermissions,
} from "./EmployeeCells";
import { SYSTEM_GROUP_LABEL, formatBranchName, getBranchGroupKey, memberToEmployee } from "./utils";

export interface EmployeeBranchGroupsProps {
  groups: EmployeeBranchGroupDto[];
  loading: boolean;
  /** Chỉ quản trị toàn hệ thống thấy nhóm "Toàn hệ thống" */
  isSystemAdmin: boolean;
  permissions: EmployeeRowPermissions;
  onOpenDetail: (employeeId: string) => void;
  onEdit: (employee: EmployeeDto) => void;
  onResetPassword: (employee: EmployeeDto) => void;
  onAddSchedule: (employee: EmployeeDto) => void;
  onViewRoles: (fullName: string, roles: string[]) => void;
  onToggleActive: (id: string, checked: boolean) => Promise<void>;
}

const GROUP_PAGE_SIZE = 20;

const isSystemGroup = (group: EmployeeBranchGroupDto) => group.isAllBranches || group.branchId === null;

const buildColumns = (props: EmployeeBranchGroupsProps): ColumnsType<EmployeeBranchMemberDto> => [
  {
    title: "Nhân viên",
    key: "employee",
    width: 260,
    render: (_, member) => (
      <EmployeeNameCell
        fullName={member.fullName}
        username={member.username}
        isActive={member.isActive}
        isMultiBranch={member.isMultiBranch}
      />
    ),
  },
  {
    title: "Phòng ban",
    dataIndex: "departmentName",
    key: "departmentName",
    width: 170,
    render: (value: string | null) => value || "-",
  },
  {
    title: "Chức vụ",
    dataIndex: "position",
    key: "position",
    width: 150,
    render: (value: string | null) => value || "-",
  },
  {
    title: "Nhóm quyền",
    key: "roles",
    width: 220,
    render: (_, member) => (
      <RoleTags
        roles={member.roleNames ?? []}
        onMore={() => props.onViewRoles(member.fullName, member.roleNames ?? [])}
      />
    ),
  },
  {
    title: "Trạng thái",
    key: "isActive",
    width: 130,
    render: (_, member) => (
      <ActiveSwitch
        id={member.id}
        checked={member.isActive}
        disabled={!props.permissions.canEdit}
        tooltip={member.isExpired ? "Tài khoản đã hết hạn" : undefined}
        onToggle={props.onToggleActive}
      />
    ),
  },
  {
    title: "Thao tác",
    key: "actions",
    width: 130,
    render: (_, member) => (
      <EmployeeRowActions
        employee={memberToEmployee(member)}
        permissions={props.permissions}
        onEdit={props.onEdit}
        onResetPassword={props.onResetPassword}
        onAddSchedule={props.onAddSchedule}
      />
    ),
  },
];

const GroupHeader: React.FC<{ group: EmployeeBranchGroupDto }> = ({ group }) => {
  const system = isSystemGroup(group);
  return (
    <div className="employee-branch-group-header">
      <Icon name={system ? "globe2" : "building"} />
      <span className="group-name">{system ? SYSTEM_GROUP_LABEL : formatBranchName(group.branchName, group.branchCode)}</span>
      {!system && group.branchCode && <span className="group-code">{group.branchCode}</span>}
      <Tag color={system ? "red" : "blue"} style={{ marginInlineStart: 4 }}>
        {group.employees.length} nhân viên
      </Tag>
    </div>
  );
};

const EmployeeBranchGroups: React.FC<EmployeeBranchGroupsProps> = (props) => {
  const visibleGroups = props.groups.filter((g) => props.isSystemAdmin || !isSystemGroup(g));
  const keys = visibleGroups.map(getBranchGroupKey);
  const columns = buildColumns(props);

  if (!props.loading && visibleGroups.length === 0) {
    return <Empty description="Không có nhân viên nào" style={{ padding: 32 }} />;
  }

  return (
    <Spin spinning={props.loading}>
      <Collapse
        // Nhóm thay đổi (lọc / đổi chi nhánh) → mở lại tất cả
        key={keys.join("|")}
        className="employee-branch-groups"
        defaultActiveKey={keys}
        items={visibleGroups.map((group) => ({
          key: getBranchGroupKey(group),
          label: <GroupHeader group={group} />,
          styles: { body: { padding: 0 } },
          children: (
            <Table<EmployeeBranchMemberDto>
              size="middle"
              columns={columns}
              dataSource={group.employees}
              rowKey="id"
              locale={{ emptyText: "Chưa có nhân viên" }}
              pagination={
                group.employees.length > GROUP_PAGE_SIZE
                  ? { pageSize: GROUP_PAGE_SIZE, showSizeChanger: false, size: "small" }
                  : false
              }
              scroll={{ x: 1000 }}
              onRow={(member) => ({
                onDoubleClick: () => props.onOpenDetail(member.id),
                style: { cursor: "pointer" },
              })}
            />
          ),
        }))}
      />
    </Spin>
  );
};

export default EmployeeBranchGroups;
