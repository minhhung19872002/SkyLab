import React from "react";
import { Avatar, Button, Space, Table, Tooltip, Typography } from "antd";
import type { ColumnsType, TablePaginationConfig, TableProps } from "antd/es/table";
import { EyeOutlined, UserOutlined } from "../../../components/common/Icon";
import type { AuditLogDto } from "../../../services/auditLogService";
import { HttpMethodTag, StatusCodeTag } from "./AuditLogTags";
import {
  AuditLogSortField,
  AuditLogSortOrder,
  PAGE_SIZE_OPTIONS,
  formatDateTime,
  formatIp,
  formatUserName,
} from "./utils";

const { Text } = Typography;

export interface AuditLogTableChange {
  page: number;
  pageSize: number;
  /** null = bỏ sắp xếp → về mặc định (mới nhất trước) */
  sortField: AuditLogSortField | null;
  sortOrder: AuditLogSortOrder | null;
  isSortChange: boolean;
}

export interface AuditLogTableProps {
  data: AuditLogDto[];
  total: number;
  loading: boolean;
  page: number;
  pageSize: number;
  sortField: AuditLogSortField;
  sortOrder: AuditLogSortOrder;
  isFiltering: boolean;
  onChange: (change: AuditLogTableChange) => void;
  onViewDetail: (record: AuditLogDto) => void;
}

const SORTABLE: AuditLogSortField[] = ["executionTime", "executionDuration"];

const buildColumns = (
  sortField: AuditLogSortField,
  sortOrder: AuditLogSortOrder,
  onViewDetail: (record: AuditLogDto) => void
): ColumnsType<AuditLogDto> => [
  {
    title: "Thời gian",
    dataIndex: "executionTime",
    key: "executionTime",
    width: 160,
    sorter: true,
    sortDirections: ["descend", "ascend"],
    sortOrder: sortField === "executionTime" ? sortOrder : null,
    render: (value: string) => (
      <Tooltip title={formatDateTime(value, true)}>
        <span>{formatDateTime(value)}</span>
      </Tooltip>
    ),
  },
  {
    title: "Người dùng",
    key: "user",
    width: 170,
    render: (_, record) => (
      <Space>
        <Avatar size="small" icon={<UserOutlined />} />
        <Text>{formatUserName(record.userName)}</Text>
      </Space>
    ),
  },
  {
    title: "Method",
    dataIndex: "httpMethod",
    key: "httpMethod",
    width: 90,
    render: (method?: string) => <HttpMethodTag method={method} />,
  },
  {
    title: "URL",
    dataIndex: "url",
    key: "url",
    ellipsis: { showTitle: false },
    render: (url?: string) => (
      <Tooltip title={url}>
        <Text>{url || "-"}</Text>
      </Tooltip>
    ),
  },
  {
    title: "Status",
    dataIndex: "httpStatusCode",
    key: "httpStatusCode",
    width: 80,
    render: (code?: number) => <StatusCodeTag code={code} />,
  },
  {
    title: "Thời gian xử lý",
    dataIndex: "executionDuration",
    key: "executionDuration",
    width: 130,
    sorter: true,
    sortDirections: ["descend", "ascend"],
    sortOrder: sortField === "executionDuration" ? sortOrder : null,
    render: (duration: number) => (
      <Text type={duration > 1000 ? "danger" : undefined}>{duration} ms</Text>
    ),
  },
  {
    title: "IP",
    dataIndex: "clientIpAddress",
    key: "clientIpAddress",
    width: 130,
    render: (ip?: string) => formatIp(ip),
  },
  {
    title: "",
    key: "actions",
    width: 60,
    fixed: "right",
    render: (_, record) => (
      <Tooltip title="Xem chi tiết">
        <Button type="link" icon={<EyeOutlined />} onClick={() => onViewDetail(record)} />
      </Tooltip>
    ),
  },
];

const AuditLogTable: React.FC<AuditLogTableProps> = ({
  data,
  total,
  loading,
  page,
  pageSize,
  sortField,
  sortOrder,
  isFiltering,
  onChange,
  onViewDetail,
}) => {
  const handleChange: TableProps<AuditLogDto>["onChange"] = (
    pagination: TablePaginationConfig,
    _filters,
    sorter,
    extra
  ) => {
    const single = Array.isArray(sorter) ? sorter[0] : sorter;
    const key = single?.columnKey as AuditLogSortField | undefined;
    const order = single?.order ?? null;
    const isSortable = key !== undefined && SORTABLE.includes(key);

    onChange({
      page: pagination.current ?? 1,
      pageSize: pagination.pageSize ?? pageSize,
      sortField: isSortable && order ? key : null,
      sortOrder: isSortable && order ? order : null,
      isSortChange: extra.action === "sort",
    });
  };

  return (
    <Table<AuditLogDto>
      columns={buildColumns(sortField, sortOrder, onViewDetail)}
      dataSource={data}
      rowKey="id"
      loading={loading}
      onChange={handleChange}
      scroll={{ x: 1200 }}
      locale={isFiltering ? { emptyText: "Không có lịch sử nào khớp điều kiện tìm kiếm" } : undefined}
      pagination={{
        current: page,
        pageSize,
        total,
        pageSizeOptions: PAGE_SIZE_OPTIONS,
        showSizeChanger: true,
        showTotal: (count, range) => (
          <>
            Hiển thị <b>{count === 0 ? 0 : `${range[0]}-${range[1]}`}/{count}</b>
          </>
        ),
      }}
    />
  );
};

export default AuditLogTable;
