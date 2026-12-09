import React from "react";
import { Col, Form, Input, Radio, Row, Typography } from "antd";
import { Controller, type Control, type FieldErrors } from "react-hook-form";
import { LockOutlined } from "../../../components/common/Icon";
import type { EmployeeFormData } from "../schemas/employeeSchema";
import FormSection from "./FormSection";

const { Text } = Typography;

export interface PasswordSectionProps {
  number: number;
  control: Control<EmployeeFormData>;
  errors: FieldErrors<EmployeeFormData>;
  passwordMode: "auto" | "manual";
}

/** Thiết lập mật khẩu — chỉ khi tạo mới */
const PasswordSection: React.FC<PasswordSectionProps> = ({ number, control, errors, passwordMode }) => (
  <FormSection number={number} title="Thiết lập mật khẩu" subtitle="Mật khẩu dùng chung cho mọi chi nhánh.">
    <Form.Item style={{ marginBottom: passwordMode === "manual" ? 16 : 0 }}>
      <Controller
        name="passwordMode"
        control={control}
        render={({ field }) => (
          <Radio.Group
            value={field.value || "auto"}
            onChange={(e) => field.onChange(e.target.value)}
            style={{ display: "flex", flexDirection: "column", gap: 12 }}
          >
            <Radio value="auto">
              <div>
                <div>Tự động tạo và gửi email</div>
                <Text type="secondary" style={{ fontSize: 12 }}>
                  Hệ thống sẽ tạo mật khẩu ngẫu nhiên và gửi đến email nhân viên
                </Text>
              </div>
            </Radio>
            <Radio value="manual">
              <div>
                <div>Nhập mật khẩu thủ công</div>
                <Text type="secondary" style={{ fontSize: 12 }}>
                  Bạn tự nhập mật khẩu và thông báo cho nhân viên
                </Text>
              </div>
            </Radio>
          </Radio.Group>
        )}
      />
    </Form.Item>

    {passwordMode === "manual" && (
      <Row gutter={16}>
        <Col xs={24} md={12}>
          <Form.Item
            label="Mật khẩu"
            required
            validateStatus={errors.password ? "error" : ""}
            help={errors.password?.message}
          >
            <Controller
              name="password"
              control={control}
              render={({ field }) => (
                <Input.Password
                  {...field}
                  value={field.value || ""}
                  prefix={<LockOutlined />}
                  placeholder="Nhập mật khẩu"
                  autoComplete="new-password"
                />
              )}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            label="Xác nhận mật khẩu"
            required
            validateStatus={errors.confirmPassword ? "error" : ""}
            help={errors.confirmPassword?.message}
          >
            <Controller
              name="confirmPassword"
              control={control}
              render={({ field }) => (
                <Input.Password
                  {...field}
                  value={field.value || ""}
                  prefix={<LockOutlined />}
                  placeholder="Xác nhận mật khẩu"
                  autoComplete="new-password"
                />
              )}
            />
          </Form.Item>
        </Col>
        <Col span={24}>
          <Text type="secondary" style={{ fontSize: 12 }}>
            Mật khẩu phải có ít nhất 6 ký tự, bao gồm chữ hoa, chữ thường, số và ký tự đặc biệt.
          </Text>
        </Col>
      </Row>
    )}
  </FormSection>
);

export default PasswordSection;
