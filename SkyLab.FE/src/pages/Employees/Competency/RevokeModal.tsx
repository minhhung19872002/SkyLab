import React from "react";
import { Button, Input, Modal, Typography } from "antd";
import type { TechnicianCompetencyDto } from "../../../services/technicianCompetencyService";
import { AsyncButton } from "./AsyncButton";
import { MAX_REASON_LENGTH, itemNameOf } from "./utils";

const { Text, Paragraph } = Typography;

export interface RevokeModalProps {
  /** null = đóng */
  row: TechnicianCompetencyDto | null;
  reason: string;
  error: string | null;
  onReasonChange: (value: string) => void;
  onClose: () => void;
  onConfirm: () => Promise<void>;
}

export const RevokeModal: React.FC<RevokeModalProps> = ({ row, reason, error, onReasonChange, onClose, onConfirm }) => (
  <Modal
    open={!!row}
    onCancel={onClose}
    width={560}
    destroyOnHidden
    maskClosable={false}
    title={row ? `Thu hồi ủy quyền: ${itemNameOf(row)}?` : "Thu hồi ủy quyền"}
    footer={
      <>
        <Button onClick={onClose}>Hủy</Button>
        <AsyncButton type="primary" danger onClick={onConfirm}>
          Xác nhận thu hồi
        </AsyncButton>
      </>
    }
  >
    <Paragraph type="secondary">
      Dòng này sẽ được gỡ khỏi danh sách và thử nghiệm viên không còn được chọn khi phân công. Thao tác được ghi vào
      lịch sử.
    </Paragraph>
    <div className="competency-field-label">
      Lý do thu hồi <span className="competency-required">*</span>
    </div>
    <Input.TextArea
      value={reason}
      onChange={(e) => onReasonChange(e.target.value)}
      placeholder="Ví dụ: PT không đạt, phương pháp thay đổi"
      maxLength={MAX_REASON_LENGTH}
      showCount
      autoSize={{ minRows: 3, maxRows: 6 }}
      status={error ? "error" : undefined}
    />
    {error && <Text type="danger">{error}</Text>}
  </Modal>
);

export default RevokeModal;
