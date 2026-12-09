import React from "react";
import { Col, DatePicker, Form, Input, Row, Switch, Typography } from "antd";
import { Controller, type Control, type FieldErrors } from "react-hook-form";
import dayjs from "dayjs";
import {
  ClockCircleOutlined,
  MailOutlined,
  PhoneOutlined,
  UserOutlined,
} from "../../../components/common/Icon";
import type { EmployeeFormData } from "../schemas/employeeSchema";
import FormSection from "./FormSection";

const { Text } = Typography;

export interface EmployeeGeneralSectionProps {
  number: number;
  isEditing: boolean;
  control: Control<EmployeeFormData>;
  errors: FieldErrors<EmployeeFormData>;
  isTemporaryAccount: boolean;
}

const EmployeeGeneralSection: React.FC<EmployeeGeneralSectionProps> = ({
  number,
  isEditing,
  control,
  errors,
  isTemporaryAccount,
}) => (
  <FormSection number={number} title="Thông tin chung" subtitle="Dùng cho mọi chi nhánh. Chỉ nhập một lần.">
    <Row gutter={16}>
      <Col xs={24} md={12}>
        <Form.Item
          label="Tên đăng nhập"
          required
          validateStatus={errors.username ? "error" : ""}
          help={errors.username?.message}
        >
          <Controller
            name="username"
            control={control}
            render={({ field }) => (
              <Input
                {...field}
                prefix={<UserOutlined />}
                placeholder="nguyen.van.a"
                disabled={isEditing}
                autoComplete="off"
              />
            )}
          />
        </Form.Item>
      </Col>
      <Col xs={24} md={12}>
        <Form.Item
          label="Họ và tên"
          required
          validateStatus={errors.fullName ? "error" : ""}
          help={errors.fullName?.message}
        >
          <Controller
            name="fullName"
            control={control}
            render={({ field }) => <Input {...field} placeholder="Nguyễn Văn A" />}
          />
        </Form.Item>
      </Col>
    </Row>

    <Row gutter={16}>
      <Col xs={24} md={12}>
        <Form.Item label="Email" required validateStatus={errors.email ? "error" : ""} help={errors.email?.message}>
          <Controller
            name="email"
            control={control}
            render={({ field }) => (
              <Input {...field} prefix={<MailOutlined />} placeholder="email@cenlab.vn" disabled={isEditing} />
            )}
          />
        </Form.Item>
      </Col>
      <Col xs={24} md={12}>
        <Form.Item label="Số điện thoại" validateStatus={errors.phone ? "error" : ""} help={errors.phone?.message}>
          <Controller
            name="phone"
            control={control}
            render={({ field }) => (
              <Input {...field} value={field.value || ""} prefix={<PhoneOutlined />} placeholder="0905123456" />
            )}
          />
        </Form.Item>
      </Col>
    </Row>

    <Form.Item label="Trạng thái">
      <Controller
        name="isActive"
        control={control}
        render={({ field }) => (
          <Switch
            checked={field.value}
            onChange={field.onChange}
            checkedChildren="Hoạt động"
            unCheckedChildren="Vô hiệu"
          />
        )}
      />
    </Form.Item>
    <div className="employee-form-temp-box">
      <Row gutter={16}>
        <Col xs={24} md={12}>
          <Form.Item
            label={
              <span>
                <ClockCircleOutlined style={{ marginRight: 8 }} />
                Tài khoản tạm thời
              </span>
            }
            style={{ marginBottom: 0 }}
          >
            <div style={{ display: "flex", flexDirection: "column", alignItems: "flex-start", gap: 6 }}>
              <Controller
                name="isTemporaryAccount"
                control={control}
                render={({ field }) => (
                  <Switch
                    checked={field.value}
                    onChange={field.onChange}
                    checkedChildren="Có"
                    unCheckedChildren="Không"
                  />
                )}
              />
              <Text type="secondary" style={{ fontSize: 12 }}>
                Tài khoản sẽ tự động vô hiệu hóa khi hết hạn
              </Text>
            </div>
          </Form.Item>
        </Col>
        {isTemporaryAccount && (
          <Col xs={24} md={12}>
            <Form.Item
              label="Ngày hết hạn"
              required
              validateStatus={errors.accountExpirationDate ? "error" : ""}
              help={errors.accountExpirationDate?.message}
              extra="Sau ngày này tài khoản không đăng nhập được, ở mọi chi nhánh."
              style={{ marginBottom: 0 }}
            >
              <Controller
                name="accountExpirationDate"
                control={control}
                render={({ field }) => (
                  <DatePicker
                    ref={field.ref}
                    onBlur={field.onBlur}
                    value={field.value ? dayjs(field.value) : null}
                    onChange={(date) => field.onChange(date ? date.endOf("day").toDate() : null)}
                    format="DD/MM/YYYY"
                    disabledDate={(current) => current && current < dayjs().startOf("day")}
                    placeholder="Chọn ngày hết hạn"
                    style={{ width: "100%" }}
                  />
                )}
              />
            </Form.Item>
          </Col>
        )}
      </Row>
    </div>
  </FormSection>
);

export default EmployeeGeneralSection;
