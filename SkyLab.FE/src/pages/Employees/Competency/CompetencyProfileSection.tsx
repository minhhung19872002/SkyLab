import React from "react";
import { Typography } from "antd";
import type { TechnicianCompetencyProfileDto } from "../../../services/technicianCompetencyService";
import RichTextEditor from "../../../components/common/RichTextEditor";
import { AsyncButton } from "./AsyncButton";
import { isBlankHtml } from "./utils";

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
    <div className={`competency-profile-fields${canManage ? "" : " readonly"}`}>
      {FIELDS.map((f) => {
        const value = profile[f.key] ?? "";
        return (
          <div className="competency-profile-field" key={f.key}>
            <div className="competency-field-label">{f.label}</div>
            {!canManage && isBlankHtml(value) ? (
              <div className="competency-profile-empty">Chưa cập nhật</div>
            ) : (
              <RichTextEditor
                value={value}
                onChange={(html) => onChange(f.key, html)}
                placeholder={f.placeholder}
                disabled={!canManage}
                showToolbar={canManage}
                minHeight={canManage ? 96 : 0}
              />
            )}
          </div>
        );
      })}
    </div>
  </div>
);

export default CompetencyProfileSection;
