import React from "react";
import { Button, Col, Form, Input, Modal, Row, Switch } from "antd";
import { Controller, type Control, type FieldErrors } from "react-hook-form";
import { NumericFormat } from "react-number-format";
import AsyncSubmitButton from "../../../components/common/AsyncSubmitButton";
import type { BranchFormValues } from "./utils";

export interface BranchFormModalProps {
  open: boolean;
  isEdit: boolean;
  control: Control<BranchFormValues>;
  errors: FieldErrors<BranchFormValues>;
  onCancel: () => void;
  onSubmit: () => Promise<void>;
}

const fieldStatus = (hasError: boolean) => (hasError ? "error" : undefined);

const BranchFormModal: React.FC<BranchFormModalProps> = ({
  open,
  isEdit,
  control,
  errors,
  onCancel,
  onSubmit,
}) => (
  <Modal
    open={open}
    title={isEdit ? "Chỉnh sửa chi nhánh" : "Thêm chi nhánh"}
    width={720}
    onCancel={onCancel}
    destroyOnHidden
    maskClosable={false}
    footer={[
      <Button key="cancel" onClick={onCancel}>
        Hủy
      </Button>,
      <AsyncSubmitButton key="submit" label={isEdit ? "Cập nhật" : "Tạo mới"} onSubmit={onSubmit} />,
    ]}
  >
    <Form layout="vertical" component="div">
      <Row gutter={16}>
        <Col xs={24} md={8}>
          <Form.Item
            label="Mã chi nhánh"
            required
            validateStatus={fieldStatus(!!errors.code)}
            help={errors.code?.message}
          >
            <Controller
              name="code"
              control={control}
              render={({ field }) => <Input {...field} placeholder="VD: DAKLAK" maxLength={50} />}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={16}>
          <Form.Item
            label="Tên chi nhánh"
            required
            validateStatus={fieldStatus(!!errors.name)}
            help={errors.name?.message}
          >
            <Controller
              name="name"
              control={control}
              render={({ field }) => <Input {...field} placeholder="Tên chi nhánh" maxLength={256} />}
            />
          </Form.Item>
        </Col>
        <Col span={24}>
          <Form.Item
            label="Địa chỉ"
            validateStatus={fieldStatus(!!errors.address)}
            help={errors.address?.message}
          >
            <Controller
              name="address"
              control={control}
              render={({ field }) => <Input {...field} placeholder="Địa chỉ" maxLength={512} />}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            label="Số điện thoại"
            validateStatus={fieldStatus(!!errors.phone)}
            help={errors.phone?.message}
          >
            <Controller
              name="phone"
              control={control}
              render={({ field }) => <Input {...field} placeholder="Số điện thoại" maxLength={20} />}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            label="Email"
            validateStatus={fieldStatus(!!errors.email)}
            help={errors.email?.message}
          >
            <Controller
              name="email"
              control={control}
              render={({ field }) => <Input {...field} placeholder="Email" maxLength={256} />}
            />
          </Form.Item>
        </Col>
        <Col span={24}>
          <Form.Item
            label="Mô tả"
            validateStatus={fieldStatus(!!errors.description)}
            help={errors.description?.message}
          >
            <Controller
              name="description"
              control={control}
              render={({ field }) => (
                <Input.TextArea {...field} rows={3} placeholder="Ghi chú thêm" maxLength={1000} />
              )}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            label="Thứ tự hiển thị"
            validateStatus={fieldStatus(!!errors.sortOrder)}
            help={errors.sortOrder?.message}
          >
            <Controller
              name="sortOrder"
              control={control}
              render={({ field, fieldState }) => (
                <NumericFormat
                  value={field.value ?? ""}
                  onValueChange={(values) => field.onChange(values.floatValue ?? null)}
                  onBlur={field.onBlur}
                  allowNegative={false}
                  decimalScale={0}
                  thousandSeparator="."
                  decimalSeparator=","
                  customInput={Input}
                  style={{ width: "100%" }}
                  placeholder="0"
                  status={fieldState.error ? "error" : undefined}
                />
              )}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item label="Trạng thái">
            <Controller
              name="isActive"
              control={control}
              render={({ field }) => (
                <Switch
                  checked={field.value}
                  onChange={field.onChange}
                  checkedChildren="Hoạt động"
                  unCheckedChildren="Ngừng"
                />
              )}
            />
          </Form.Item>
        </Col>
      </Row>
    </Form>
  </Modal>
);

export default BranchFormModal;
