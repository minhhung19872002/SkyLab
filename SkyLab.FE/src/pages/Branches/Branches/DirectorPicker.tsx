import React from "react";
import { Input, Table, Tooltip, Typography, type TableColumnsType } from "antd";
import { SearchOutlined } from "../../../components/common/Icon";
import type { BranchDirectorDto } from "../../../services/branchService";
import PersonAvatar from "./PersonAvatar";
import { getPrimaryPosition } from "./utils";

const { Text } = Typography;

export interface DirectorPickerProps {
  candidates: BranchDirectorDto[];
  loading: boolean;
  search: string;
  onSearchChange: (value: string) => void;
  onSelect: (candidate: BranchDirectorDto) => void;
}

const WorkingBranches: React.FC<{ person: BranchDirectorDto }> = ({ person }) => {
  if (person.isAllBranches) return <span>Tất cả chi nhánh</span>;
  const names = [...new Set(person.assignments.map((a) => a.branchName))];
  if (names.length === 0) return <Text type="secondary">Chưa phân công</Text>;
  if (names.length === 1) return <span>{names[0]}</span>;
  return (
    <Tooltip title={names.join(", ")}>
      <span>
        {names[0]} <Text type="secondary">+{names.length - 1} chi nhánh khác</Text>
      </span>
    </Tooltip>
  );
};

const columns: TableColumnsType<BranchDirectorDto> = [
  {
    title: "Nhân viên",
    key: "person",
    render: (_, record) => (
      <div className="branch-director-cell">
        <PersonAvatar fullName={record.fullName} size={28} />
        <div className="branch-director-cell-text">
          <div className="branch-cell-ellipsis">{record.fullName}</div>
          <Text type="secondary" className="branch-cell-ellipsis">
            @{record.userName}
          </Text>
        </div>
      </div>
    ),
  },
  {
    title: "Chi nhánh làm việc",
    key: "branches",
    width: 240,
    render: (_, record) => <WorkingBranches person={record} />,
  },
  {
    title: "Chức vụ",
    key: "position",
    width: 180,
    render: (_, record) => getPrimaryPosition(record) ?? <Text type="secondary">—</Text>,
  },
];

/** Tìm + chọn 1 nhân viên đang hoạt động làm giám đốc */
const DirectorPicker: React.FC<DirectorPickerProps> = ({ candidates, loading, search, onSearchChange, onSelect }) => (
  <div className="director-picker">
    <Input
      prefix={<SearchOutlined />}
      placeholder="Tìm nhân viên theo tên hoặc tài khoản"
      value={search}
      onChange={(e) => onSearchChange(e.target.value)}
      allowClear
    />
    <Table<BranchDirectorDto>
      className="director-picker-table"
      rowKey="id"
      size="small"
      tableLayout="fixed"
      columns={columns}
      dataSource={candidates}
      loading={loading}
      pagination={false}
      scroll={{ y: 240 }}
      rowSelection={{
        type: "radio",
        selectedRowKeys: [],
        onSelect: (record) => onSelect(record),
        columnWidth: 40,
      }}
      onRow={(record) => ({ onClick: () => onSelect(record), style: { cursor: "pointer" } })}
      locale={{
        emptyText: 'Không tìm thấy nhân viên phù hợp. Bấm "Tạo nhân viên mới" ở góc trên bên phải để thêm.',
      }}
    />
    <div className="director-picker-hint">
      Chọn từ danh sách nhân viên đang hoạt động. Nếu người này đang làm việc ở chi nhánh khác, họ được thêm một
      phân công mới tại chi nhánh này, phân công cũ giữ nguyên.
    </div>
  </div>
);

export default DirectorPicker;
