import React, { useEffect, useState } from "react";
import { Form, Input, Modal, Typography } from "antd";

const { Text } = Typography;

export interface TrialRejectModalProps {
  open: boolean;
  /** Mã các mẫu thử bị từ chối (hiển thị cho QLKT kiểm tra) */
  trialCodes: string[];
  onCancel: () => void;
  /** Handler tự try/catch, tự đóng modal khi thành công */
  onConfirm: (reason: string) => Promise<void>;
}

/** Popup nhập lý do từ chối KQ mẫu thử (trả về TNV làm lại) */
const TrialRejectModal: React.FC<TrialRejectModalProps> = ({ open, trialCodes, onCancel, onConfirm }) => {
  const [form] = Form.useForm<{ reason: string }>();
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (open) form.resetFields();
  }, [open, form]);

  const handleOk = async () => {
    let values: { reason: string };
    try {
      values = await form.validateFields();
    } catch {
      return;
    }
    setSubmitting(true);
    try {
      await onConfirm(values.reason.trim());
    } finally {
      setSubmitting(false);
    }
  };

  const preview = trialCodes.slice(0, 6).join(", ") + (trialCodes.length > 6 ? `, … (+${trialCodes.length - 6})` : "");

  return (
    <Modal
      title={`Từ chối kết quả ${trialCodes.length} mẫu thử`}
      open={open}
      onOk={handleOk}
      onCancel={() => !submitting && onCancel()}
      okText="Từ chối kết quả"
      cancelText="Hủy"
      okButtonProps={{ danger: true, loading: submitting }}
      width={520}
      destroyOnHidden
    >
      <div style={{ marginBottom: 12 }}>
        <Text type="secondary">Mẫu thử: </Text>
        <Text>{preview}</Text>
      </div>
      <Form form={form} layout="vertical">
        <Form.Item
          name="reason"
          label="Lý do từ chối kết quả (bắt buộc)"
          rules={[
            { required: true, message: "Vui lòng nhập lý do từ chối" },
            { whitespace: true, message: "Vui lòng nhập lý do từ chối" },
          ]}
        >
          <Input.TextArea rows={3} placeholder="Nhập lý do để người thực hiện biết cần sửa gì" maxLength={2000} />
        </Form.Item>
      </Form>
    </Modal>
  );
};

export default TrialRejectModal;
