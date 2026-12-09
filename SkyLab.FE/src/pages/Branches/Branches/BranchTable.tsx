import React from "react";
import { Button, Table, Tag, Tooltip, Typography, type TableColumnsType } from "antd";
import { DeleteOutlined, EditOutlined } from "../../../components/common/Icon";
import type { BranchDto } from "../../../services/branchService";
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
      title: "Mã",
      dataIndex: "code",
      key: "code",
      width: 120,
      render: (code: string) => <Text strong>{code}</Text>,
    },
    {
      title: "Tên chi nhánh",
      dataIndex: "name",
      key: "name",
      ellipsis: true,
      render: (name: string, record) => (
        <div>
          <div>{name}</div>
          {record.description && (
            <Text type="secondary" style={{ fontSize: 12 }}>
              {record.description}
            </Text>
          )}
        </div>
      ),
    },
    {
      title: "Địa chỉ",
      dataIndex: "address",
      key: "address",
      ellipsis: true,
      render: (value?: string | null) => value || <Text type="secondary">—</Text>,
    },
    {
      title: "Số điện thoại",
      dataIndex: "phone",
      key: "phone",
      width: 140,
      render: (value?: string | null) => value || <Text type="secondary">—</Text>,
    },
    {
      title: "Trạng thái",
      dataIndex: "isActive",
      key: "isActive",
      width: 150,
      render: (isActive: boolean) =>
        isActive ? <Tag color="success">Đang hoạt động</Tag> : <Tag>Ngừng hoạt động</Tag>,
    },
    {
      title: "Thứ tự",
      dataIndex: "sortOrder",
      key: "sortOrder",
      width: 90,
      align: "right",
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
              <Button type="text" icon={<EditOutlined />} onClick={() => onEdit(record)} />
            </Tooltip>
          )}
          {canDelete && (
            <Tooltip title="Xoá">
              <Button type="text" danger icon={<DeleteOutlined />} onClick={() => onDelete(record)} />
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
      scroll={{ x: 900 }}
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
