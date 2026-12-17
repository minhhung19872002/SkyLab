import React, { useEffect } from "react";
import {
  Card,
  Form,
  Input,
  Button,
  Avatar,
  Typography,
  Spin,
  Row,
  Col,
  Table,
  Tag,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import { UserOutlined, SaveOutlined } from "@ant-design/icons";
import {
  EmployeeBranchAssignmentDto,
  EmployeeDto,
  UpdateEmployeeDto,
} from "../../../services/employeeService";
import { authService } from "../../../services/authService";
import { PERMISSIONS } from "../../../constants/permissionMapping";
import {
  ALL_BRANCHES_LABEL,
  assignmentDtosToInputs,
  formatBranchName,
  getRoleColor,
  getRoleLabel,
} from "../Employees/utils";

const { Text, Title } = Typography;

interface UserInfoTabProps {
  employee: EmployeeDto | null;
  loading: boolean;
  saving: boolean;
  onSave: (data: UpdateEmployeeDto) => Promise<boolean>;
}

interface UserInfoFormValues {
  fullName: string;
  email: string;
  phone?: string;
}

const assignmentColumns: ColumnsType<EmployeeBranchAssignmentDto> = [
  {
    title: "Chi nhánh",
    key: "branch",
    render: (_, a) =>
      a.isAllBranches || a.branchId === null ? (
        <Tag color="gold">{ALL_BRANCHES_LABEL}</Tag>
      ) : (
        formatBranchName(a.branchName, a.branchCode)
      ),
  },
  {
    title: "Phòng ban",
    dataIndex: "departmentName",
    key: "departmentName",
    render: (value: string | null) => value || "-",
  },
  {
    title: "Chức vụ",
    dataIndex: "position",
    key: "position",
    render: (value: string | null) => value || "-",
  },
  {
    title: "Nhóm quyền",
    key: "roles",
    render: (_, a) =>
      a.roleNames?.length
        ? a.roleNames.map((r) => (
            <Tag key={r} color={getRoleColor(r)} style={{ marginBottom: 4 }}>
              {getRoleLabel(r)}
            </Tag>
          ))
        : "-",
  },
];

const UserInfoTab: React.FC<UserInfoTabProps> = ({
  employee,
  loading,
  saving,
  onSave,
}) => {
  const [form] = Form.useForm<UserInfoFormValues>();

  const canEdit = authService.hasPermission(PERMISSIONS.Users.Edit);

  // Initialize form with employee data
  useEffect(() => {
    if (employee) {
      form.setFieldsValue({
        fullName: employee.fullName,
        email: employee.email,
        phone: employee.phone,
      });
    }
  }, [employee, form]);

  const handleSubmit = async (values: UserInfoFormValues) => {
    if (!employee) return;
    // Màn này chỉ sửa thông tin chung → gửi lại nguyên trạng trạng thái & phân công chi nhánh
    await onSave({
      fullName: values.fullName.trim(),
      email: employee.email,
      phone: values.phone?.trim() || undefined,
      isActive: employee.isActive,
      isTemporaryAccount: employee.isTemporaryAccount,
      accountExpirationDate: employee.accountExpirationDate ?? null,
      branchAssignments: assignmentDtosToInputs(employee.branchAssignments),
    });
  };

  if (loading) {
    return (
      <div style={{ textAlign: "center", padding: 48 }}>
        <Spin size="large" />
      </div>
    );
  }

  if (!employee) {
    return null;
  }

  return (
    <Card
      style={{ borderTopLeftRadius: 0 }}
      styles={{ body: { padding: 24 } }}
    >
      <div
        style={{
          backgroundColor: "#e6f4ff",
          padding: 24,
          borderRadius: 8,
          marginBottom: 24,
        }}
      >
        <Title level={5} style={{ marginBottom: 8 }}>
          Thông tin cá nhân
        </Title>
        <Text type="secondary">
          Cập nhật thông tin định danh của bạn trên hệ thống
        </Text>
      </div>

      <Row gutter={48}>
        <Col xs={24} md={8} style={{ textAlign: "center", marginBottom: 24 }}>
          <Avatar
            size={120}
            icon={<UserOutlined />}
            style={{ backgroundColor: "#1890ff", marginBottom: 16 }}
          />
          <div>
            <Text strong style={{ fontSize: 16, display: "block" }}>
              {employee.fullName || employee.username}
            </Text>
            <Text type="secondary">@{employee.username}</Text>
          </div>
        </Col>

        <Col xs={24} md={16}>
          <Form
            form={form}
            layout="vertical"
            onFinish={handleSubmit}
            disabled={!canEdit}
          >
            <Form.Item
              label="Họ và tên"
              name="fullName"
              rules={[{ required: true, whitespace: true, message: "Vui lòng nhập họ và tên" }]}
            >
              <Input placeholder="Nhập họ và tên" />
            </Form.Item>

            <Row gutter={16}>
              <Col xs={24} md={12}>
                <Form.Item label="Email" name="email">
                  <Input disabled />
                </Form.Item>
              </Col>
              <Col xs={24} md={12}>
                <Form.Item
                  label="Số điện thoại"
                  name="phone"
                  rules={[
                    {
                      pattern: /^(0|\+84)[0-9]{9,10}$/,
                      message: "Số điện thoại không hợp lệ",
                    },
                  ]}
                >
                  <Input placeholder="Nhập số điện thoại" />
                </Form.Item>
              </Col>
            </Row>

            <Form.Item
              label="Phân công chi nhánh"
              extra="Phòng ban, chức vụ và nhóm quyền theo từng chi nhánh được chỉnh ở màn Quản lý nhân viên → Chỉnh sửa."
            >
              <Table
                size="small"
                rowKey={(a) => a.branchId ?? "all"}
                columns={assignmentColumns}
                dataSource={employee.branchAssignments ?? []}
                pagination={false}
                locale={{ emptyText: "Chưa được phân công chi nhánh" }}
              />
            </Form.Item>

            {canEdit && (
              <Form.Item style={{ marginTop: 16 }}>
                <Button
                  type="primary"
                  htmlType="submit"
                  icon={<SaveOutlined />}
                  loading={saving}
                  className="gradient-primary-btn"
                >
                  Cập nhật thông tin
                </Button>
              </Form.Item>
            )}
          </Form>
        </Col>
      </Row>
    </Card>
  );
};

export default UserInfoTab;
