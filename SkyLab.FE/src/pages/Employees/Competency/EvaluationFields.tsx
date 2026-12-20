import React from "react";
import { Button, Col, DatePicker, Radio, Row, Space, Typography } from "antd";
import { CloseOutlined, FileOutlined } from "@ant-design/icons";
import type { EvaluationFormHandlers, EvaluationFormState } from "./useEvaluationForm";
import { EvidenceUploadButton } from "./AsyncButton";
import { DATE_FORMAT, EXPIRY_PRESET_OPTIONS, NO_EXPIRY_TEXT } from "./utils";

const { Text } = Typography;

export interface EvaluationFieldsProps {
  form: EvaluationFormState;
  handlers: EvaluationFormHandlers;
  /** Ghi chú dưới nút đính kèm */
  evidenceHint?: string;
}

/** Ngày đánh giá, Ngày hết hạn, Thời hạn và Tệp minh chứng */
export const EvaluationFields: React.FC<EvaluationFieldsProps> = ({ form, handlers, evidenceHint }) => (
  <div className="competency-evaluation-fields">
    <Row gutter={16}>
      <Col xs={24} md={12}>
        <div className="competency-field-label">
          Ngày đánh giá <span className="competency-required">*</span>
        </div>
        <DatePicker
          value={form.evaluatedDate}
          onChange={handlers.onEvaluatedDateChange}
          format={DATE_FORMAT}
          placeholder="Chọn ngày đánh giá"
          style={{ width: "100%" }}
          status={form.evaluatedDate ? undefined : "error"}
        />
      </Col>
      <Col xs={24} md={12}>
        <div className="competency-field-label">Ngày hết hạn</div>
        <DatePicker
          value={form.expiryDate}
          onChange={handlers.onExpiryDateChange}
          format={DATE_FORMAT}
          placeholder={form.preset === 0 ? NO_EXPIRY_TEXT : `Để trống = ${NO_EXPIRY_TEXT.toLowerCase()}`}
          style={{ width: "100%" }}
          allowClear
          // Chọn "Không thời hạn" → khoá ngày hết hạn (chọn 12/24 tháng để mở lại rồi sửa ngày nếu cần)
          disabled={form.preset === 0}
          disabledDate={(d) => !!form.evaluatedDate && !d.isAfter(form.evaluatedDate, "day")}
        />
      </Col>
    </Row>

    <div className="competency-preset-row">
      <Text type="secondary">Thời hạn tính từ ngày đánh giá:</Text>
      <Radio.Group
        value={form.preset}
        onChange={(e) => handlers.onPresetChange(e.target.value)}
        options={EXPIRY_PRESET_OPTIONS}
      />
    </div>

    <div className="competency-evidence-row">
      <Space wrap>
        <EvidenceUploadButton
          label={form.evidence ? "Đổi tệp minh chứng" : "Đính kèm tệp minh chứng"}
          onUpload={handlers.onUploadEvidence}
        />
        {form.evidence && (
          <span className="competency-evidence-chip">
            <FileOutlined />
            <span className="competency-evidence-name" title={form.evidence.fileName}>
              {form.evidence.fileName}
            </span>
            <Button
              type="text"
              size="small"
              icon={<CloseOutlined />}
              onClick={handlers.onRemoveEvidence}
              aria-label="Bỏ tệp minh chứng"
            />
          </span>
        )}
      </Space>
      <div>
        <Text type="secondary" style={{ fontSize: 12 }}>
          {evidenceHint ?? "Tệp minh chứng không bắt buộc."} Nhận PDF, Word, Excel, tối đa 10 MB.
        </Text>
      </div>
    </div>
  </div>
);

export default EvaluationFields;
