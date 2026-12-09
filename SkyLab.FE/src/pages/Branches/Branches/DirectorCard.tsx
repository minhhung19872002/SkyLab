import React from "react";
import { Button, Table, Tag, Typography, type TableColumnsType } from "antd";
import { EditOutlined, SwapOutlined } from "../../../components/common/Icon";
import type { BranchDirectorAssignmentDto, BranchDirectorDto } from "../../../services/branchService";
import PersonAvatar from "./PersonAvatar";
import { DIRECTOR_ASSIGNMENT_PREVIEW, DIRECTOR_POSITION } from "./utils";

const { Text } = Typography;

export interface DirectorCardProps {
  director: BranchDirectorDto;
  /** Nhân viên mới, chưa lưu (tạo khi lưu chi nhánh) */
  isNew: boolean;
  showAllAssignments: boolean;
  onToggleAssignments: () => void;
  onChangeDirector: () => void;
  onEditNewDirector: () => void;
}

const dash = (value?: string | null) => value || <Text type="secondary">—</Text>;

const assignmentColumns: TableColumnsType<BranchDirectorAssignmentDto> = [
  { title: "Chi nhánh", dataIndex: "branchName", key: "branchName" },
  { title: "Phòng ban", dataIndex: "departmentName", key: "departmentName", render: dash },
  { title: "Chức vụ", dataIndex: "position", key: "position", render: dash },
];

/** Thẻ giám đốc đã chọn: thông tin liên hệ + phân công hiện tại (chỉ xem) */
const DirectorCard: React.FC<DirectorCardProps> = ({
  director,
  isNew,
  showAllAssignments,
  onToggleAssignments,
  onChangeDirector,
  onEditNewDirector,
}) => {
  const assignments = director.assignments;
  const hiddenCount = Math.max(0, assignments.length - DIRECTOR_ASSIGNMENT_PREVIEW);
  const shown = showAllAssignments ? assignments : assignments.slice(0, DIRECTOR_ASSIGNMENT_PREVIEW);

  return (
    <div className="director-card">
      <div className="director-card-header">
        <PersonAvatar fullName={director.fullName} size={44} />
        <div className="director-card-identity">
          <div className="director-card-name">
            <span>{director.fullName}</span>
            <Tag color="processing">{DIRECTOR_POSITION}</Tag>
            {isNew && <Tag color="warning">Mới, chưa lưu</Tag>}
            {!director.isActive && <Tag color="error">Đã khoá</Tag>}
          </div>
          <Text type="secondary">@{director.userName}</Text>
        </div>
        <div className="director-card-actions">
          {isNew && (
            <Button icon={<EditOutlined />} onClick={onEditNewDirector}>
              Sửa thông tin
            </Button>
          )}
          <Button icon={<SwapOutlined />} onClick={onChangeDirector}>
            Chọn người khác
          </Button>
        </div>
      </div>

      <div className="director-card-contact">
        <div>
          <div className="director-card-label">Email</div>
          <div>{dash(director.email)}</div>
        </div>
        <div>
          <div className="director-card-label">Số điện thoại</div>
          <div>{dash(director.phone)}</div>
        </div>
      </div>

      <div className="director-card-label">Phân công hiện tại</div>
      {assignments.length === 0 ? (
        <div className="director-card-empty">
          Chưa có phân công nào. Sẽ gán tại chi nhánh này với chức vụ {DIRECTOR_POSITION} khi lưu.
        </div>
      ) : (
        <>
          <Table<BranchDirectorAssignmentDto>
            className="director-card-assignments"
            rowKey={(row) => `${row.branchId ?? "all"}`}
            size="small"
            columns={assignmentColumns}
            dataSource={shown}
            pagination={false}
          />
          {hiddenCount > 0 && (
            <Button type="link" size="small" className="director-card-toggle" onClick={onToggleAssignments}>
              {showAllAssignments ? "Thu gọn" : `Xem thêm ${hiddenCount} phân công`}
            </Button>
          )}
        </>
      )}

      <div className="director-card-footnote">
        {isNew
          ? "Tài khoản nhân viên được tạo khi lưu chi nhánh."
          : "Thông tin lấy từ hồ sơ nhân viên, chỉ xem tại đây."}
      </div>
    </div>
  );
};

export default DirectorCard;
