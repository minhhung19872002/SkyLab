import React from "react";
import { Button, Modal, Typography } from "antd";
import type { TechnicianCompetencyDto } from "../../../services/technicianCompetencyService";
import type { EvaluationFormHandlers, EvaluationFormState } from "./useEvaluationForm";
import { EvaluationFields } from "./EvaluationFields";
import { AsyncButton } from "./AsyncButton";
import { itemNameOf } from "./utils";

const { Text } = Typography;

export interface ReevaluateModalProps {
  /** null = đóng */
  row: TechnicianCompetencyDto | null;
  form: EvaluationFormState;
  formHandlers: EvaluationFormHandlers;
  error: string | null;
  onClose: () => void;
  onSave: () => Promise<void>;
}

export const ReevaluateModal: React.FC<ReevaluateModalProps> = ({ row, form, formHandlers, error, onClose, onSave }) => (
  <Modal
    open={!!row}
    onCancel={onClose}
    width={640}
    destroyOnHidden
    maskClosable={false}
    title={
      <div>
        <div>Đánh giá lại</div>
        {row && (
          <Text type="secondary" style={{ fontSize: 13, fontWeight: 400 }}>
            {itemNameOf(row)}
          </Text>
        )}
      </div>
    }
    footer={
      <>
        <Button onClick={onClose}>Hủy</Button>
        <AsyncButton type="primary" onClick={onSave}>
          Lưu
        </AsyncButton>
      </>
    }
  >
    <EvaluationFields form={form} handlers={formHandlers} />
    {error && <div className="competency-error-box">{error}</div>}
  </Modal>
);

export default ReevaluateModal;
