import React, { useState } from "react";
import { Avatar, Button, Space, Switch, Tag, Tooltip } from "antd";
import {
  ClockCircleOutlined,
  EditOutlined,
  KeyOutlined,
  UserOutlined,
} from "../../../components/common/Icon";
import type { EmployeeDto } from "../../../services/employeeService";
import {
  ALL_BRANCHES_LABEL,
  UNSYNCED_TOOLTIP,
  getAccountTypeInfo,
  getRoleColor,
  getRoleLabel,
  type BranchTagInfo,
} from "./utils";

export interface EmployeeRowPermissions {
  canEdit: boolean;
  canGrantTemporary: boolean;
}

// ---------------------------------------------------------------------------

export interface EmployeeNameCellProps {
  fullName: string;
  username: string;
  isActive: boolean;
  isMultiBranch?: boolean;
  /** Tag trạng thái đồng bộ offline (nếu có) */
  syncTag?: React.ReactNode;
}

export const EmployeeNameCell: React.FC<EmployeeNameCellProps> = ({
  fullName,
  username,
  isActive,
  isMultiBranch,
  syncTag,
}) => (
  <div className="employee-name-cell">
    <Avatar icon={<UserOutlined />} style={{ backgroundColor: isActive ? "#1890ff" : "#d9d9d9", flex: "0 0 auto" }} />
    <div className="employee-name-cell-text">
      <div className="employee-name-cell-name">
        <span>{fullName}</span>
        {isMultiBranch && (
          <Tooltip title="Được phân công ở nhiều chi nhánh">
            <Tag color="purple" className="employee-multi-branch-badge">
              Nhiều chi nhánh
            </Tag>
          </Tooltip>
        )}
      </div>
      <div className="employee-name-cell-username">@{username}</div>
      {syncTag}
    </div>
  </div>
);

// ---------------------------------------------------------------------------

export interface RoleTagsProps {
  roles: string[];
  /** Bấm "+N" để xem đủ */
  onMore?: () => void;
  max?: number;
}

export const RoleTags: React.FC<RoleTagsProps> = ({ roles, onMore, max = 2 }) => {
  if (roles.length === 0) {
    return (
      <Tag className="employee-role-tag" style={{ backgroundColor: "#8C8C8C" }}>
        Chưa phân quyền
      </Tag>
    );
  }
  const remaining = roles.length - max;
  return (
    <Space size={[0, 4]} wrap>
      {roles.slice(0, max).map((role) => (
        <Tag key={role} className="employee-role-tag" style={{ backgroundColor: getRoleColor(role) }}>
          {getRoleLabel(role)}
        </Tag>
      ))}
      {remaining > 0 && (
        <Tag
          style={{ cursor: onMore ? "pointer" : "default", borderRadius: 18, padding: "2px 8px" }}
          onClick={(e) => {
            e.stopPropagation();
            onMore?.();
          }}
        >
          +{remaining}
        </Tag>
      )}
    </Space>
  );
};

// ---------------------------------------------------------------------------

export interface BranchTagsProps {
  branches: BranchTagInfo[];
  max?: number;
}

export const BranchTags: React.FC<BranchTagsProps> = ({ branches, max = 2 }) => {
  if (branches.length === 0) return <span style={{ color: "#bfbfbf" }}>-</span>;
  if (branches.some((b) => b.isAll)) {
    return <Tag color="gold">{ALL_BRANCHES_LABEL}</Tag>;
  }
  const hidden = branches.slice(max);
  return (
    <Space size={[0, 4]} wrap>
      {branches.slice(0, max).map((b) => (
        <Tag key={b.key} color="blue">
          {b.label}
        </Tag>
      ))}
      {hidden.length > 0 && (
        <Tooltip title={hidden.map((b) => b.label).join(", ")}>
          <Tag>+{hidden.length}</Tag>
        </Tooltip>
      )}
    </Space>
  );
};

// ---------------------------------------------------------------------------

export const AccountTypeTag: React.FC<{
  record: Pick<EmployeeDto, "isTemporaryAccount" | "isExpired" | "accountExpirationDate">;
}> = ({ record }) => {
  const info = getAccountTypeInfo(record);
  const tag = (
    <Tag
      icon={info.temporary ? <ClockCircleOutlined /> : undefined}
      className="employee-role-tag"
      style={{ backgroundColor: info.color }}
    >
      {info.label}
    </Tag>
  );
  return info.tooltip ? <Tooltip title={info.tooltip}>{tag}</Tooltip> : tag;
};

// ---------------------------------------------------------------------------

export interface ActiveSwitchProps {
  id: string;
  checked: boolean;
  disabled?: boolean;
  tooltip?: string;
  /** Handler tự try/catch, luôn resolve */
  onToggle: (id: string, checked: boolean) => Promise<void>;
}

/** Switch bật/tắt tài khoản tự quản loading (Async Button — Self-loading Pattern) */
export const ActiveSwitch = React.memo<ActiveSwitchProps>(function ActiveSwitch({
  id,
  checked,
  disabled,
  tooltip,
  onToggle,
}) {
  const [loading, setLoading] = useState(false);
  return (
    <Tooltip title={tooltip}>
      <span onClick={(e) => e.stopPropagation()} onDoubleClick={(e) => e.stopPropagation()}>
        <Switch
          checked={checked}
          loading={loading}
          disabled={disabled || loading}
          checkedChildren="Hoạt động"
          unCheckedChildren="Vô hiệu"
          onChange={async (next) => {
            setLoading(true);
            try {
              await onToggle(id, next);
            } finally {
              setLoading(false);
            }
          }}
        />
      </span>
    </Tooltip>
  );
});

// ---------------------------------------------------------------------------

export interface EmployeeRowActionsProps {
  employee: EmployeeDto;
  unsynced?: boolean;
  permissions: EmployeeRowPermissions;
  onEdit: (employee: EmployeeDto) => void;
  onResetPassword: (employee: EmployeeDto) => void;
  onAddSchedule?: (employee: EmployeeDto) => void;
}

export const EmployeeRowActions: React.FC<EmployeeRowActionsProps> = ({
  employee,
  unsynced = false,
  permissions,
  onEdit,
  onResetPassword,
  onAddSchedule,
}) => (
  <Space size="small" onDoubleClick={(e) => e.stopPropagation()}>
    {permissions.canGrantTemporary && onAddSchedule && (
      <Tooltip title={unsynced ? UNSYNCED_TOOLTIP : "Cấp quyền tạm thời"}>
        <Button
          type="link"
          size="small"
          disabled={unsynced}
          icon={<ClockCircleOutlined />}
          onClick={(e) => {
            e.stopPropagation();
            onAddSchedule(employee);
          }}
        />
      </Tooltip>
    )}
    {permissions.canEdit && (
      <Tooltip title={unsynced ? UNSYNCED_TOOLTIP : "Sửa"}>
        <Button
          type="link"
          size="small"
          disabled={unsynced}
          icon={<EditOutlined />}
          onClick={(e) => {
            e.stopPropagation();
            onEdit(employee);
          }}
        />
      </Tooltip>
    )}
    {permissions.canEdit && (
      <Tooltip title={unsynced ? UNSYNCED_TOOLTIP : "Đặt lại mật khẩu"}>
        <Button
          type="link"
          size="small"
          disabled={unsynced}
          icon={<KeyOutlined />}
          onClick={(e) => {
            e.stopPropagation();
            onResetPassword(employee);
          }}
        />
      </Tooltip>
    )}
  </Space>
);
