import React from "react";
import { Button, Empty, Modal, Space, Tag } from "antd";
import { getRoleColor, getRoleLabel } from "./utils";

export interface EmployeeRolesModalProps {
  open: boolean;
  fullName: string;
  roles: string[];
  /** Có quyền mở trang chi tiết nhóm quyền */
  canViewRoleDetail: boolean;
  getRoleId: (roleName: string) => string | undefined;
  onOpenRoleDetail: (roleId: string) => void;
  onClose: () => void;
}

const EmployeeRolesModal: React.FC<EmployeeRolesModalProps> = ({
  open,
  fullName,
  roles,
  canViewRoleDetail,
  getRoleId,
  onOpenRoleDetail,
  onClose,
}) => (
  <Modal title={`Nhóm quyền - ${fullName}`} open={open} onCancel={onClose} footer={null} destroyOnHidden>
    {roles.length === 0 ? (
      <Empty description="Chưa phân quyền" />
    ) : (
      <Space direction="vertical" size={12} style={{ width: "100%" }}>
        {roles.map((roleName) => {
          const roleId = getRoleId(roleName);
          return (
            <div
              key={roleName}
              style={{
                display: "flex",
                alignItems: "center",
                justifyContent: "space-between",
                padding: "8px 12px",
                borderRadius: 8,
                border: "1px solid var(--border)",
              }}
            >
              <Tag className="employee-role-tag" style={{ backgroundColor: getRoleColor(roleName), padding: "2px 12px" }}>
                {getRoleLabel(roleName)}
              </Tag>
              {roleId && canViewRoleDetail && (
                <Button type="link" size="small" onClick={() => onOpenRoleDetail(roleId)}>
                  Chi tiết
                </Button>
              )}
            </div>
          );
        })}
      </Space>
    )}
  </Modal>
);

export default EmployeeRolesModal;
