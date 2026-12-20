import React, { useState } from "react";
import {
  Card,
  Radio,
  Spin,
  Button,
  Space,
  Typography,
  Tag,
  Tooltip,
} from "antd";
import { ArrowLeftOutlined } from "@ant-design/icons";
import { useParams, useNavigate } from "react-router-dom";
import { useEmployeeDetail } from "./hooks";
import UserInfoTab from "./components/UserInfoTab";
import UserPermissionsTab from "./components/UserPermissionsTab";
import UserRolesTab from "./components/UserRolesTab";
import { PATH_ROUTES } from "../../constants/routes";
import { PERMISSIONS } from "../../constants/permissionMapping";
import { authService } from "../../services/authService";
import { ALL_BRANCHES, getStoredBranch } from "../../services/branchContext";
import CompetencyTab from "./Competency/CompetencyTab";
import { isTechnicianAtBranch } from "./Competency/utils";
import "./EmployeeDetail.css";

const { Title } = Typography;

/** Chi nhánh đang làm việc (chế độ "Tất cả chi nhánh" = null) */
const getCurrentBranchId = (): string | null => {
  const stored = getStoredBranch();
  if (stored === ALL_BRANCHES) return null;
  return stored ?? authService.getUserInfo()?.currentBranchId ?? null;
};

const EmployeeDetail: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const {
    employee,
    loading,
    saving,
    permissionsLoading,
    rolesLoading,
    permissionGroups,
    userRoles,
    handleUpdateEmployee,
    handleSavePermissions,
    handleAddRole,
    handleRemoveRole: _handleRemoveRole,
  } = useEmployeeDetail(id || "");

  const [activeTab, setActiveTab] = useState<string>("info");

  // Tab Năng lực thử nghiệm: chỉ khi nhân viên là Thử nghiệm viên tại chi nhánh đang chọn
  const showCompetencyTab =
    !!employee &&
    authService.hasPermission(PERMISSIONS.TechnicianCompetencies.Default) &&
    isTechnicianAtBranch(employee, getCurrentBranchId());
  const currentTab = activeTab === "competency" && !showCompetencyTab ? "info" : activeTab;

  if (loading && !employee) {
    return (
      <div className="page-wrapper" style={{ textAlign: "center" }}>
        <Spin size="large" />
      </div>
    );
  }

  if (!employee) {
    return (
      <div className="page-wrapper">
        <Card>
          <div style={{ textAlign: "center", padding: 48 }}>
            <Title level={4}>Không tìm thấy nhân viên</Title>
            <Button
              type="primary"
              onClick={() => navigate(PATH_ROUTES.employees.index)}
            >
              Quay lại danh sách
            </Button>
          </div>
        </Card>
      </div>
    );
  }

  return (
    <div className="page-wrapper employee-detail">
      <div style={{ marginBottom: 16 }}>
        <Space>
          <Tooltip title="Quay lại">
            <Button
              shape="circle"
              icon={<ArrowLeftOutlined />}
              onClick={() => navigate(PATH_ROUTES.employees.index)}
            />
          </Tooltip>
          <Title level={4} style={{ margin: 0 }}>
            {employee.fullName}
          </Title>
          <Tag color={employee.isActive ? "green" : "default"}>
            {employee.isActive ? "Hoạt động" : "Ngừng hoạt động"}
          </Tag>
          {employee.roles.length > 0 && (
            <Space size={4}>
              {employee.roles.map((role) => (
                <Tag key={role} color="blue">
                  {role}
                </Tag>
              ))}
            </Space>
          )}
        </Space>
      </div>

      <div className="statistics-detail-tabs">
        <Radio.Group
          value={currentTab}
          onChange={(e) => setActiveTab(e.target.value)}
          optionType="button"
        >
          <Radio.Button value="info">Thông tin người dùng</Radio.Button>
          <Radio.Button value="permissions">Quyền truy cập</Radio.Button>
          <Radio.Button value="roles">Danh sách nhóm quyền</Radio.Button>
          {showCompetencyTab && <Radio.Button value="competency">Năng lực thử nghiệm</Radio.Button>}
        </Radio.Group>
      </div>
      <div style={{ borderBottom: "1px solid #f0f0f0" }} />

      {currentTab === "info" && (
        <UserInfoTab
          employee={employee}
          loading={loading}
          saving={saving}
          onSave={handleUpdateEmployee}
        />
      )}

      {currentTab === "permissions" && (
        <UserPermissionsTab
          permissionGroups={permissionGroups}
          loading={permissionsLoading}
          saving={saving}
          onSave={handleSavePermissions}
        />
      )}

      {currentTab === "roles" && (
        <UserRolesTab
          userRoles={userRoles}
          loading={rolesLoading}
          saving={saving}
          onAddRole={handleAddRole}
        />
      )}

      {currentTab === "competency" && <CompetencyTab userId={employee.id} />}
    </div>
  );
};

export default EmployeeDetail;
