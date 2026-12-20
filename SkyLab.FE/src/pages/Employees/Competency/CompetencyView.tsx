import React from "react";
import { Alert, Button, Space } from "antd";
import { HistoryOutlined, PlusOutlined } from "@ant-design/icons";
import type {
  TechnicianCompetencyDto,
  TechnicianCompetencyProfileDto,
} from "../../../services/technicianCompetencyService";
import { CompetencyTable } from "./CompetencyTable";
import { CompetencyProfileSection } from "./CompetencyProfileSection";
import { AddCompetencyModal, type AddCompetencyModalProps } from "./AddCompetencyModal";
import { ReevaluateModal, type ReevaluateModalProps } from "./ReevaluateModal";
import { RevokeModal, type RevokeModalProps } from "./RevokeModal";
import { CompetencyHistoryModal, type CompetencyHistoryModalProps } from "./CompetencyHistoryModal";
import "./Competency.css";

export interface CompetencyViewProps {
  loading: boolean;
  /** BE xác nhận nhân viên đang là Thử nghiệm viên tại chi nhánh hiện tại */
  isTechnician: boolean;
  canManage: boolean;
  rows: TechnicianCompetencyDto[];
  onOpenAdd: () => Promise<void>;
  onOpenReevaluate: (row: TechnicianCompetencyDto) => void;
  onOpenRevoke: (row: TechnicianCompetencyDto) => void;
  onOpenHistory: (row: TechnicianCompetencyDto | null) => void;
  onDownloadEvidence: (fileId: string, fileName: string) => Promise<void>;

  profile: TechnicianCompetencyProfileDto;
  profileDirty: boolean;
  onProfileChange: (field: keyof TechnicianCompetencyProfileDto, value: string) => void;
  onSaveProfile: () => Promise<void>;

  add: AddCompetencyModalProps;
  reevaluate: ReevaluateModalProps;
  revoke: RevokeModalProps;
  history: CompetencyHistoryModalProps;
}

export const CompetencyView: React.FC<CompetencyViewProps> = ({
  loading,
  isTechnician,
  canManage,
  rows,
  onOpenAdd,
  onOpenReevaluate,
  onOpenRevoke,
  onOpenHistory,
  onDownloadEvidence,
  profile,
  profileDirty,
  onProfileChange,
  onSaveProfile,
  add,
  reevaluate,
  revoke,
  history,
}) => (
  <div className="competency-tab">
    {!isTechnician && (
      <Alert
        type="warning"
        showIcon
        message="Nhân viên hiện không có chức vụ Thử nghiệm viên tại chi nhánh này nên không thể thêm, đánh giá lại hoặc thu hồi ủy quyền."
        style={{ marginBottom: 12 }}
      />
    )}

    <div className="competency-banner">
      Danh sách nền mẫu, chỉ tiêu và phương pháp mà thử nghiệm viên này được ủy quyền thực hiện. Người không có trong
      danh sách thì không được phân công.
    </div>

    <div className="competency-section">
      <div className="competency-section-head">
        <div className="competency-section-title">Được ủy quyền thực hiện ({rows.length})</div>
        <Space wrap>
          <Button icon={<HistoryOutlined />} onClick={() => onOpenHistory(null)}>
            Lịch sử thay đổi
          </Button>
          {canManage && (
            <Button type="primary" icon={<PlusOutlined />} className="competency-add-btn" onClick={onOpenAdd}>
              Thêm ủy quyền
            </Button>
          )}
        </Space>
      </div>
      <CompetencyTable
        rows={rows}
        loading={loading}
        canManage={canManage}
        onReevaluate={onOpenReevaluate}
        onRevoke={onOpenRevoke}
        onHistory={onOpenHistory}
        onDownloadEvidence={onDownloadEvidence}
      />
    </div>

    <CompetencyProfileSection
      profile={profile}
      dirty={profileDirty}
      canManage={canManage}
      onChange={onProfileChange}
      onSave={onSaveProfile}
    />

    <AddCompetencyModal {...add} />
    <ReevaluateModal {...reevaluate} />
    <RevokeModal {...revoke} />
    <CompetencyHistoryModal {...history} />
  </div>
);

export default CompetencyView;
