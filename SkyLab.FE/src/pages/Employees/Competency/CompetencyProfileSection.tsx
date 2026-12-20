import React from "react";
import { Col, Input, Row, Typography } from "antd";
import type { TechnicianCompetencyProfileDto } from "../../../services/technicianCompetencyService";
import { AsyncButton } from "./AsyncButton";
import { MAX_PROFILE_FIELD_LENGTH } from "./utils";

const { Text } = Typography;

const FIELDS: { key: keyof TechnicianCompetencyProfileDto; label: string; placeholder: string }[] = [
  { key: "qualification", label: "Trình độ chuyên môn", placeholder: "Ví dụ: Cử nhân Hoá học" },
  { key: "experience", label: "Kinh nghiệm phòng thử nghiệm", placeholder: "Ví dụ: 5 năm" },
  { key: "training", label: "Đào tạo và chứng chỉ chính", placeholder: "Ví dụ: ISO/IEC 17025:2017" },
];

export interface CompetencyProfileSectionProps {
  profile: TechnicianCompetencyProfileDto;
  dirty: boolean;
  canManage: boolean;
  onChange: (field: keyof TechnicianCompetencyProfileDto, value: string) => void;
  onSave: () => Promise<void>;
}

export const CompetencyProfileSection: React.FC<CompetencyProfileSectionProps> = ({
  profile,
  dirty,
  canManage,
  onChange,
  onSave,
}) => (
  <div className="competency-section">
    <div className="competency-section-head">
      <div>
        <div className="competency-section-title">Hồ sơ năng lực chung</div>
        <Text type="secondary">Trình độ, đào tạo và kinh nghiệm của nhân sự (mục 6.2.2).</Text>
      </div>
      {canManage && (
        <AsyncButton type="primary" onClick={onSave} disabled={!dirty}>
          Lưu hồ sơ
        </AsyncButton>
      )}
    </div>
    <Row gutter={16}>
      {FIELDS.map((f) => (
        <Col xs={24} md={8} key={f.key}>
          <div className="competency-field-label">{f.label}</div>
          <Input.TextArea
            value={profile[f.key] ?? ""}
            onChange={(e) => onChange(f.key, e.target.value)}
            placeholder={canManage ? f.placeholder : undefined}
            maxLength={MAX_PROFILE_FIELD_LENGTH}
            showCount={canManage}
            autoSize={{ minRows: 2, maxRows: 6 }}
            disabled={!canManage}
          />
        </Col>
      ))}
    </Row>
  </div>
);

export default CompetencyProfileSection;
