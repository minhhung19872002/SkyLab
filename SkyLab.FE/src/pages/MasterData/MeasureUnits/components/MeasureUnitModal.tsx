import React from "react";
import { Modal, Form, Input, Switch } from "antd";
import { Controller, UseFormReturn } from "react-hook-form";
import { MeasureUnitFormData, MEASURE_UNIT_NAME_MAX_LENGTH } from "../schemas";
import { MeasureUnitDto } from "../types";

export interface MeasureUnitModalProps {
  open: boolean;
  loading: boolean;
  editingUnit: MeasureUnitDto | null;
  form: UseFormReturn<MeasureUnitFormData>;
  onOk: (data: MeasureUnitFormData) => void;
  onCancel: () => void;
}

const MeasureUnitModal: React.FC<MeasureUnitModalProps> = ({
  open,
  loading,
  editingUnit,
  form,
  onOk,
  onCancel,
}) => {
  const {
    control,
    handleSubmit,
    formState: { errors },
  } = form;

  return (
    <Modal
      title={editingUnit ? "Sửa đơn vị tính" : "Thêm đơn vị tính"}
      open={open}
      onOk={handleSubmit(onOk)}
      onCancel={onCancel}
      confirmLoading={loading}
      okText={editingUnit ? "Cập nhật" : "Tạo mới"}
      cancelText="Hủy"
      destroyOnClose
      width={460}
      centered
      styles={{ body: { paddingTop: 16 } }}
    >
      <Form layout="vertical">
        <Form.Item label="Mã ĐVT">
          <Input value={editingUnit?.code ?? ""} placeholder="Tự sinh khi lưu" disabled />
        </Form.Item>

        <Form.Item
          label="Tên ĐVT"
          required
          validateStatus={errors.name ? "error" : ""}
          help={errors.name?.message}
        >
          <Controller
            name="name"
            control={control}
            render={({ field }) => (
              <Input
                {...field}
                placeholder="VD: mg/kg, CFU/g, %"
                maxLength={MEASURE_UNIT_NAME_MAX_LENGTH}
                showCount
                autoFocus
              />
            )}
          />
        </Form.Item>

        <Form.Item label="Trạng thái" style={{ marginBottom: 0 }}>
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
      </Form>
    </Modal>
  );
};

export default MeasureUnitModal;
