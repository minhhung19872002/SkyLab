import React from "react";
import { Button, Form, FormInstance, Input, Modal } from "antd";
import AsyncButton from "../shared/AsyncButton";

export interface RejectFormValues {
  reason?: string;
}

export interface RejectTicketModalProps {
  open: boolean;
  form: FormInstance<RejectFormValues>;
  onCancel: () => void;
  onConfirm: () => Promise<void>;
}

/** Từ chối phê duyệt: bắt buộc nhập lý do */
const RejectTicketModal: React.FC<RejectTicketModalProps> = ({ open, form, onCancel, onConfirm }) => (
  <Modal
    open={open}
    title="Từ chối phiếu lấy mẫu"
    onCancel={onCancel}
    forceRender
    footer={[
      <Button key="cancel" onClick={onCancel}>
        Bỏ qua
      </Button>,
      <AsyncButton key="ok" type="primary" danger onClick={onConfirm}>
        Xác nhận từ chối
      </AsyncButton>,
    ]}
  >
    <Form form={form} layout="vertical">
      <Form.Item
        name="reason"
        label="Lý do từ chối"
        rules={[{ required: true, whitespace: true, message: "Vui lòng nhập lý do từ chối" }]}
      >
        <Input.TextArea rows={3} maxLength={2000} showCount placeholder="Nhập lý do từ chối phê duyệt" autoFocus />
      </Form.Item>
    </Form>
  </Modal>
);

export default RejectTicketModal;
