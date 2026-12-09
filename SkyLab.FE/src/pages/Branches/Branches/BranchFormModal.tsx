import React from "react";
import { Button, Col, Form, Input, Modal, Row, Select, Switch } from "antd";
import { Controller, type Control, type FieldErrors } from "react-hook-form";
import AsyncSubmitButton from "../../../components/common/AsyncSubmitButton";
import FormSection from "../../Employees/Employees/FormSection";
import { normalizeSearchText } from "../../Employees/Employees/utils";
import DirectorSection, { type DirectorSectionProps } from "./DirectorSection";
import type { BranchFormValues } from "./utils";

export interface BranchFormModalProps {
  open: boolean;
  isEdit: boolean;
  control: Control<BranchFormValues>;
  errors: FieldErrors<BranchFormValues>;
  provinceOptions: string[];
  provincesLoading: boolean;
  /** Mục bắt buộc còn trống — nút lưu khoá tới khi đủ */
  missingFields: string[];
  director: DirectorSectionProps;
  onCancel: () => void;
  /** Tự try/catch bên trong, không ném lỗi */
  onSubmit: () => Promise<void>;
}

type TextField = "code" | "name" | "address" | "phone" | "email" | "taxCode";

const fieldStatus = (message?: string) => (message ? "error" : undefined);

const BranchFormModal: React.FC<BranchFormModalProps> = ({
  open,
  isEdit,
  control,
  errors,
  provinceOptions,
  provincesLoading,
  missingFields,
  director,
  onCancel,
  onSubmit,
}) => {
  const textField = (name: TextField, label: string, placeholder: string, maxLength: number, required = false) => (
    <Form.Item
      label={label}
      required={required}
      validateStatus={fieldStatus(errors[name]?.message)}
      help={errors[name]?.message}
    >
      <Controller
        name={name}
        control={control}
        render={({ field }) => <Input {...field} placeholder={placeholder} maxLength={maxLength} />}
      />
    </Form.Item>
  );

  return (
    <Modal
      open={open}
      title={isEdit ? "Sửa chi nhánh" : "Thêm chi nhánh"}
      width={880}
      onCancel={onCancel}
      destroyOnHidden
      maskClosable={false}
      className="employee-form-modal branch-form-modal"
      // Vùng cuộn cắt mọi thứ tràn ra ngoài → chừa 4px cho viền focus của ô nhập, margin âm giữ thẳng hàng với tiêu đề
      styles={{
        body: {
          maxHeight: "calc(100vh - 200px)",
          overflowY: "auto",
          overflowX: "hidden",
          padding: 4,
          marginInline: -4,
        },
      }}
      footer={
        <div className="branch-form-footer">
          <div className="branch-form-missing" role="status">
            {missingFields.length > 0 && `Còn thiếu: ${missingFields.join(", ")}`}
          </div>
          <Button onClick={onCancel}>Hủy</Button>
          <AsyncSubmitButton
            label={isEdit ? "Cập nhật" : "Tạo chi nhánh"}
            onSubmit={onSubmit}
            disabled={missingFields.length > 0}
          />
        </div>
      }
    >
      <Form layout="vertical" component="div" className="employee-form">
        <FormSection number={1} title="Thông tin chi nhánh">
          <Row gutter={16}>
            <Col xs={24} md={8}>
              {textField("code", "Mã chi nhánh", "VD: HP", 50, true)}
            </Col>
            <Col xs={24} md={16}>
              {textField("name", "Tên chi nhánh", "VD: Chi nhánh Hải Phòng", 256, true)}
            </Col>
            <Col xs={24} md={14}>
              {textField("address", "Địa chỉ", "Số nhà, đường, phường/xã", 512, true)}
            </Col>
            <Col xs={24} md={10}>
              <Form.Item
                label="Tỉnh/Thành phố"
                validateStatus={fieldStatus(errors.province?.message)}
                help={errors.province?.message}
              >
                <Controller
                  name="province"
                  control={control}
                  render={({ field }) => (
                    <Select
                      value={field.value ?? undefined}
                      onChange={(value?: string) => field.onChange(value ?? null)}
                      onBlur={field.onBlur}
                      placeholder="Chọn tỉnh/thành phố"
                      loading={provincesLoading}
                      // Giữ được giá trị cũ không còn trong danh mục
                      options={[
                        ...(field.value && !provinceOptions.includes(field.value) ? [field.value] : []),
                        ...provinceOptions,
                      ].map((p) => ({ value: p, label: p }))}
                      showSearch
                      filterOption={(input, option) =>
                        normalizeSearchText(String(option?.label ?? "")).includes(normalizeSearchText(input))
                      }
                      allowClear
                      style={{ width: "100%" }}
                    />
                  )}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              {textField("phone", "Số điện thoại", "VD: 0225 3xxx xxx", 20)}
            </Col>
            <Col xs={24} md={8}>
              {textField("email", "Email", "VD: haiphong@congty.vn", 256)}
            </Col>
            <Col xs={24} md={8}>
              {textField("taxCode", "Mã số thuế", "VD: 0101234567-001", 20)}
            </Col>
            <Col span={24}>
              <Controller
                name="isActive"
                control={control}
                render={({ field }) => (
                  <label className="branch-form-status">
                    <Switch checked={field.value} onChange={field.onChange} />
                    <span>{field.value ? "Đang hoạt động" : "Ngừng hoạt động"}</span>
                  </label>
                )}
              />
            </Col>
          </Row>
        </FormSection>
        <DirectorSection number={2} {...director} />
      </Form>
    </Modal>
  );
};

export default BranchFormModal;
