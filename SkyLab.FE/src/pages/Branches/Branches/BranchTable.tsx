import React from "react";
import { Button, Table, Tag, Tooltip, Typography, type TableColumnsType } from "antd";
import { DeleteOutlined, EditOutlined } from "../../../components/common/Icon";
import type { BranchDto } from "../../../services/branchService";
import PersonAvatar from "./PersonAvatar";
import { PAGE_SIZE_OPTIONS } from "./utils";

const { Text } = Typography;

export interface BranchTableProps {
  items: BranchDto[];
  loading: boolean;
  page: number;
  pageSize: number;
  totalCount: number;
  canEdit: boolean;
  canDelete: boolean;
  onPageChange: (page: number, pageSize: number) => void;
  onEdit: (branch: BranchDto) => void;
  onDelete: (branch: BranchDto) => void;
}

const EMPTY = <Text type="secondary">—</Text>;

const BranchTable: React.FC<BranchTableProps> = ({
  items,
  loading,
  page,
  pageSize,
  totalCount,
  canEdit,
  canDelete,
  onPageChange,
  onEdit,
  onDelete,
}) => {
  const columns: TableColumnsType<BranchDto> = [
    {
      title: "Chi nhánh",
      key: "branch",
      width: 240,
      render: (_, record) => (
        <div className="branch-cell-main">
          <Text strong>{record.name}</Text>
          <div>
            <Tag className="branch-code-tag">{record.code}</Tag>
          </div>
        </div>
      ),
    },
    {
      title: "Địa chỉ",
      key: "address",
      render: (_, record) =>
        record.address || record.province ? (
          <div>
            <div>{record.address || "—"}</div>
            {record.province && <Text type="secondary">{record.province}</Text>}
          </div>
        ) : (
          EMPTY
        ),
    },
    {
      title: "Liên hệ",
      key: "contact",
      width: 210,
      render: (_, record) =>
        record.phone || record.email ? (
          <div>
            <div>{record.phone || "—"}</div>
            {record.email && (
              <Text type="secondary" className="branch-cell-ellipsis" title={record.email}>
                {record.email}
              </Text>
            )}
          </div>
        ) : (
          EMPTY
        ),
    },
    {
      title: "Giám đốc",
      key: "director",
      width: 230,
      render: (_, record) =>
        record.director ? (
          <div className="branch-director-cell">
            <PersonAvatar fullName={record.director.fullName} />
            <div className="branch-director-cell-text">
              <div className="branch-cell-ellipsis">{record.director.fullName}</div>
              <Text type="secondary" className="branch-cell-ellipsis">
                @{record.director.userName}
              </Text>
            </div>
          </div>
        ) : (
          <Tag color="warning">Chưa có giám đốc</Tag>
        ),
    },
    {
      title: "Nhân viên",
      dataIndex: "employeeCount",
      key: "employeeCount",
      width: 100,
      align: "center",
    },
    {
      title: "Trạng thái",
      dataIndex: "isActive",
      key: "isActive",
      width: 150,
      render: (isActive: boolean) =>
        isActive ? <Tag color="success">Đang hoạt động</Tag> : <Tag>Ngừng hoạt động</Tag>,
    },
  ];

  if (canEdit || canDelete) {
    columns.push({
      title: "Thao tác",
      key: "actions",
      width: 110,
      align: "center",
      fixed: "right",
      render: (_, record) => (
        <>
          {canEdit && (
            <Tooltip title="Sửa">
              <Button type="text" icon={<EditOutlined />} onClick={() => onEdit(record)} aria-label="Sửa" />
            </Tooltip>
          )}
          {canDelete && (
            <Tooltip title="Xoá">
              <Button
                type="text"
                danger
                icon={<DeleteOutlined />}
                onClick={() => onDelete(record)}
                aria-label="Xoá"
              />
            </Tooltip>
          )}
        </>
      ),
    });
  }

  return (
    <Table<BranchDto>
      rowKey="id"
      columns={columns}
      dataSource={items}
      loading={loading}
      size="middle"
      scroll={{ x: 1100 }}
      locale={{ emptyText: "Chưa có chi nhánh nào" }}
      onRow={(record) =>
        canEdit ? { onDoubleClick: () => onEdit(record), style: { cursor: "pointer" } } : {}
      }
      pagination={{
        current: page,
        pageSize,
        total: totalCount,
        showSizeChanger: true,
        pageSizeOptions: PAGE_SIZE_OPTIONS,
        onChange: onPageChange,
        showTotal: (total, range) => (
          <>
            Hiển thị <b>{range[0]}-{range[1]}/{total}</b>
          </>
        ),
      }}
    />
  );
};

export default BranchTable;
