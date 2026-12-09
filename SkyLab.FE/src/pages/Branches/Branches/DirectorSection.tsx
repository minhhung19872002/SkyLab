import React from "react";
import { Alert, Button } from "antd";
import { PlusOutlined } from "../../../components/common/Icon";
import type { BranchDirectorDto } from "../../../services/branchService";
import FormSection from "../../Employees/Employees/FormSection";
import DirectorCard from "./DirectorCard";
import DirectorPicker from "./DirectorPicker";
import { DIRECTOR_POSITION } from "./utils";

export interface DirectorSectionProps {
  /** Giám đốc đang chọn (nhân viên có sẵn hoặc nhân viên mới chưa lưu); null = chưa chọn */
  director: BranchDirectorDto | null;
  isNew: boolean;
  error?: string;
  /** Khi đổi giám đốc lúc sửa: tên giám đốc cũ */
  replacedDirectorName: string | null;
  canCreateEmployee: boolean;
  candidates: BranchDirectorDto[];
  candidatesLoading: boolean;
  candidateSearch: string;
  showAllAssignments: boolean;
  onCandidateSearchChange: (value: string) => void;
  onSelectCandidate: (candidate: BranchDirectorDto) => void;
  onChangeDirector: () => void;
  onCreateEmployee: () => void;
  onEditNewDirector: () => void;
  onToggleAssignments: () => void;
}

const DirectorSection: React.FC<DirectorSectionProps & { number: number }> = ({
  number,
  director,
  isNew,
  error,
  replacedDirectorName,
  canCreateEmployee,
  candidates,
  candidatesLoading,
  candidateSearch,
  showAllAssignments,
  onCandidateSearchChange,
  onSelectCandidate,
  onChangeDirector,
  onCreateEmployee,
  onEditNewDirector,
  onToggleAssignments,
}) => (
  <FormSection
    number={number}
    title="Người đại diện pháp luật"
    extra={
      canCreateEmployee && (
        <Button icon={<PlusOutlined />} onClick={onCreateEmployee}>
          Tạo nhân viên mới
        </Button>
      )
    }
  >
    <Alert
      type="info"
      showIcon
      title={`Giám đốc chi nhánh là người đại diện pháp luật. Mỗi chi nhánh bắt buộc có đúng 1 người. Người được chọn tự động được gán vào chi nhánh này với chức vụ "${DIRECTOR_POSITION}".`}
    />
    {director ? (
      <DirectorCard
        director={director}
        isNew={isNew}
        showAllAssignments={showAllAssignments}
        onToggleAssignments={onToggleAssignments}
        onChangeDirector={onChangeDirector}
        onEditNewDirector={onEditNewDirector}
      />
    ) : (
      <DirectorPicker
        candidates={candidates}
        loading={candidatesLoading}
        search={candidateSearch}
        onSearchChange={onCandidateSearchChange}
        onSelect={onSelectCandidate}
      />
    )}
    {replacedDirectorName && (
      <Alert
        type="warning"
        showIcon
        title={`${replacedDirectorName} thôi làm giám đốc khi lưu: vẫn giữ phân công tại chi nhánh này, chỉ bỏ chức vụ "${DIRECTOR_POSITION}".`}
      />
    )}
    {error && <div className="director-section-error">{error}</div>}
  </FormSection>
);

export default DirectorSection;
