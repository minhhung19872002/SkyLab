import React, { useState } from "react";
import type { SamplingTicketPermissions } from "../shared/utils";
import { Button, Popconfirm, Space, Table, Tooltip, Typography } from "antd";
import type { ColumnsType, TablePaginationConfig } from "antd/es/table";
import {
  DeleteOutlined,
  EditOutlined,
  EyeOutlined,
  ExperimentOutlined,
  PictureOutlined,
} from "../../../components/common/Icon";
import {
  SamplingTicketDisplayStatus,
  SamplingTicketListItemDto,
} from "../../../types/samplingTicket";
import { useHeaderHeight } from "../../../hooks/useHeaderHeight";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import { fmtDate, fmtDateTime, isOverdue } from "../shared/utils";

const { Text } = Typography;

export type { SamplingTicketPermissions };

export interface SamplingTicketTableProps {
  data: SamplingTicketListItemDto[];
  loading: boolean;
  page: number;
  pageSize: number;
  total: number;
  perms: SamplingTicketPermissions;
  onPageChange: (page: number, pageSize: number) => void;
  onView: (row: SamplingTicketListItemDto) => void;
  onOpenTestRequest: (row: SamplingTicketListItemDto) => void;
  onOpenImages: (row: SamplingTicketListItemDto) => void;
  onEdit: (row: SamplingTicketListItemDto) => void;
  onSample: (row: SamplingTicketListItemDto) => void;
  onDelete: (id: string) => Promise<void>;
}

/** Nút xóa tự quản loading (pattern self-loading) */
const DeleteTicketButton = React.memo<{
  id: string;
  onDelete: (id: string) => Promise<void>;
}>(function DeleteTicketButton({ id, onDelete }) {
  const [loading, setLoading] = useState(false);
  return (
    <Popconfirm
      title="Xóa phiếu lấy mẫu?"
      description="Phiếu đã xóa không thể khôi phục."
      okText="Xóa"
      okButtonProps={{ danger: true }}
      cancelText="Hủy"
      onConfirm={async () => {
        setLoading(true);
        try {
          await onDelete(id);
        } finally {
          setLoading(false);
        }
      }}
    >
      <Tooltip title="Xóa">
        <Button
          type="link"
          danger
          icon={<DeleteOutlined />}
          loading={loading}
          onClick={(e) => e.stopPropagation()}
        />
      </Tooltip>
    </Popconfirm>
  );
});

const canTakeSample = (s: SamplingTicketDisplayStatus) =>
  s === SamplingTicketDisplayStatus.NotSampled ||
  s === SamplingTicketDisplayStatus.Overdue;

const canEditTicket = (s: SamplingTicketDisplayStatus) =>
  s === SamplingTicketDisplayStatus.PendingApproval ||
  s === SamplingTicketDisplayStatus.Rejected;

const SamplingTicketTable: React.FC<SamplingTicketTableProps> = ({
  data,
  loading,
  page,
  pageSize,
  total,
  perms,
  onPageChange,
  onView,
  onOpenTestRequest,
  onOpenImages,
  onEdit,
  onSample,
  onDelete,
}) => {
  const headerHeight = useHeaderHeight();

  const columns: ColumnsType<SamplingTicketListItemDto> = [
    {
      title: "Số phiếu lấy mẫu",
      dataIndex: "ticketNumber",
      width: 150,
      fixed: "left",
      render: (v: string, row) => (
        <a
          onClick={(e) => {
            e.stopPropagation();
            onView(row);
          }}
          style={{ fontWeight: 500 }}
        >
          {v}
        </a>
      ),
    },
    {
      title: "Số phiếu thử nghiệm",
      dataIndex: "testRequestCode",
      width: 240,
      render: (v: string, row) => (
        <div style={{ minWidth: 0 }}>
          {v ? (
            <a
              onClick={(e) => {
                e.stopPropagation();
                onOpenTestRequest(row);
              }}
              title="Xem phiếu thử nghiệm"
            >
              {v}
            </a>
          ) : (
            <Text type="secondary">—</Text>
          )}
          <Text
            type="secondary"
            style={{ fontSize: 12 }}
            ellipsis={{ tooltip: row.customerName }}
          >
            {row.customerName}
          </Text>
        </div>
      ),
    },
    {
      title: "Người lấy mẫu",
      dataIndex: "samplerName",
      width: 150,
      render: (v?: string) => v || <Text type="secondary">—</Text>,
    },
    {
      title: "Tổng số mẫu",
      dataIndex: "totalSamples",
      width: 110,
      align: "right",
      render: (v: number, row) =>
        row.takenSamples > 0 && row.takenSamples < v
          ? `${row.takenSamples}/${v}`
          : v,
    },
    {
      title: "Trạng thái",
      dataIndex: "displayStatus",
      width: 130,
      render: (v: SamplingTicketDisplayStatus) => (
        <SamplingStatusTag status={v} />
      ),
    },
    {
      title: "Thư viện hình ảnh",
      dataIndex: "imageCount",
      width: 130,
      render: (v: number, row) =>
        v > 0 ? (
          <a
            className="sampling-image-link"
            title="Xem hình ảnh"
            onClick={(e) => {
              e.stopPropagation();
              onOpenImages(row);
            }}
          >
            <span className="sampling-image-box">
              <PictureOutlined />
            </span>
            {v} ảnh
          </a>
        ) : (
          <Text type="secondary">—</Text>
        ),
    },
    {
      title: "Ngày hẹn lấy mẫu",
      dataIndex: "appointmentDate",
      width: 140,
      render: (v: string, row) => (
        <div>
          <div>{fmtDate(v)}</div>
          {isOverdue(row.displayStatus) && row.overdueDays > 0 && (
            <Text style={{ color: "#cf1322", fontSize: 12, fontWeight: 500 }}>
              Quá hẹn {row.overdueDays} ngày
            </Text>
          )}
        </div>
      ),
    },
    {
      title: "Ngày lấy mẫu",
      key: "takenAt",
      width: 150,
      render: (_, row) => {
        const v = row.completedAt || row.firstTakenAt;
        return v ? fmtDateTime(v) : <Text type="secondary">—</Text>;
      },
    },
    {
      title: "Thao tác",
      key: "actions",
      width: 150,
      align: "center",
      fixed: "right",
      render: (_, row) => (
        <Space size={0} onClick={(e) => e.stopPropagation()}>
          {perms.canSample && canTakeSample(row.displayStatus) && (
            <Tooltip title="Nhập lấy mẫu">
              <Button
                type="link"
                icon={<ExperimentOutlined />}
                onClick={() => onSample(row)}
              />
            </Tooltip>
          )}
          <Tooltip title="Xem phiếu">
            <Button
              type="link"
              icon={<EyeOutlined />}
              onClick={() => onView(row)}
            />
          </Tooltip>
          {perms.canEdit && canEditTicket(row.displayStatus) && (
            <Tooltip
              title={
                row.displayStatus === SamplingTicketDisplayStatus.Rejected
                  ? "Sửa và gửi lại"
                  : "Sửa phiếu"
              }
            >
              <Button
                type="link"
                icon={<EditOutlined />}
                onClick={() => onEdit(row)}
              />
            </Tooltip>
          )}
          {perms.canDelete &&
            row.takenSamples === 0 &&
            row.displayStatus !== SamplingTicketDisplayStatus.Sampled && (
              <DeleteTicketButton id={row.id} onDelete={onDelete} />
            )}
        </Space>
      ),
    },
  ];

  const pagination: TablePaginationConfig = {
    current: page,
    pageSize,
    total,
    showSizeChanger: true,
    pageSizeOptions: [50, 100, 150],
    showTotal: (t, range) => (
      <>
        Hiển thị{" "}
        <b>
          {range[0]}–{range[1]} / {t}
        </b>{" "}
        yêu cầu
      </>
    ),
    onChange: onPageChange,
  };

  return (
    <Table<SamplingTicketListItemDto>
      className="sampling-table"
      rowKey="id"
      columns={columns}
      dataSource={data}
      loading={loading}
      pagination={pagination}
      scroll={{ x: 1400 }}
      sticky={{ offsetHeader: headerHeight }}
      rowClassName={(row) => (isOverdue(row.displayStatus) ? "urgent-row" : "")}
      onRow={(row) => ({
        onDoubleClick: () => onView(row),
        style: { cursor: "pointer" },
      })}
    />
  );
};

export default React.memo(SamplingTicketTable);
