import React from "react";
import { Button, Empty, Space, Table, Tag, Tooltip, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import { DeleteOutlined, HistoryOutlined, PrinterOutlined } from "../../../components/common/Icon";
import StatusTag from "../../../components/common/StatusTag";
import { formatDateTime } from "../../../utils/formatters";
import { ReportVersionDto, ReportVersionStatus } from "../../../types/reportVersion";
import {
  REPORT_VERSION_STATUS_COLORS,
  REPORT_VERSION_STATUS_LABELS,
  formatVersionSamples,
  getReprintDisabledReason,
} from "./utils";

const { Text } = Typography;

export interface ReportVersionTableProps {
  versions: ReportVersionDto[];
  loading: boolean;
  /** Không có phiên bản nào (khác với lọc ra rỗng) */
  hasAnyVersion: boolean;
  /** Quyền "In báo cáo" — In lại + Tiêu hủy */
  canManage: boolean;
  onHistory: (version: ReportVersionDto) => void;
  onReprint: (version: ReportVersionDto) => void;
  onDestroy: (version: ReportVersionDto) => void;
}

const ReportVersionTable: React.FC<ReportVersionTableProps> = ({
  versions,
  loading,
  hasAnyVersion,
  canManage,
  onHistory,
  onReprint,
  onDestroy,
}) => {
  const columns: ColumnsType<ReportVersionDto> = [
    {
      title: "Phiên bản",
      key: "code",
      width: 260,
      render: (_, record) => (
        <Space direction="vertical" size={0}>
          <Space size={6} wrap>
            <Text strong>{record.code}</Text>
            {record.isLegacy && (
              <Tooltip title="Bản in trước khi có quản lý phiên bản — không có file lưu">
                <Tag style={{ margin: 0 }}>Bản in cũ</Tag>
              </Tooltip>
            )}
          </Space>
          <Tooltip title={formatVersionSamples(record) || undefined}>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {record.samples.length} mẫu
              {record.templateNames ? ` · ${record.templateNames}` : ""}
            </Text>
          </Tooltip>
        </Space>
      ),
    },
    {
      title: "Thời điểm in",
      dataIndex: "printedAt",
      key: "printedAt",
      width: 160,
      render: (value: string) => formatDateTime(value),
    },
    {
      title: "Người in",
      dataIndex: "printerName",
      key: "printerName",
      width: 180,
      ellipsis: true,
      render: (value?: string) => value || "-",
    },
    {
      title: "Trạng thái",
      key: "status",
      width: 240,
      render: (_, record) => (
        <Space direction="vertical" size={2}>
          <StatusTag color={REPORT_VERSION_STATUS_COLORS[record.status]}>
            {REPORT_VERSION_STATUS_LABELS[record.status]}
          </StatusTag>
          {record.status === ReportVersionStatus.PendingDestruction && record.pendingDestructionAt && (
            <Text type="secondary" style={{ fontSize: 12 }}>
              Từ {formatDateTime(record.pendingDestructionAt)}
            </Text>
          )}
          {record.status === ReportVersionStatus.Destroyed && (
            <Text type="secondary" style={{ fontSize: 12 }}>
              Tiêu hủy: {formatDateTime(record.destroyedAt)}
              {record.destroyedByName ? ` · ${record.destroyedByName}` : ""}
            </Text>
          )}
        </Space>
      ),
    },
    {
      title: "Thao tác",
      key: "actions",
      width: 200,
      render: (_, record) => {
        const reprintDisabledReason = getReprintDisabledReason(record);
        return (
          <Space size={4} wrap>
            <Button size="small" icon={<HistoryOutlined />} onClick={() => onHistory(record)}>
              Lịch sử
            </Button>
            {canManage && record.status === ReportVersionStatus.Active && (
              <Tooltip title={reprintDisabledReason ?? "In lại file đã lưu của phiên bản này (gồm cả chỉnh sửa đã Save)"}>
                <Button
                  size="small"
                  type="primary"
                  icon={<PrinterOutlined />}
                  disabled={!!reprintDisabledReason}
                  onClick={() => onReprint(record)}
                >
                  In
                </Button>
              </Tooltip>
            )}
            {canManage && record.status === ReportVersionStatus.PendingDestruction && (
              <Button size="small" danger icon={<DeleteOutlined />} onClick={() => onDestroy(record)}>
                Tiêu hủy
              </Button>
            )}
          </Space>
        );
      },
    },
  ];

  return (
    <Table<ReportVersionDto>
      rowKey="id"
      size="small"
      columns={columns}
      dataSource={versions}
      loading={loading}
      pagination={false}
      scroll={{ x: 1040 }}
      rowClassName={(record) =>
        record.status === ReportVersionStatus.PendingDestruction ? "report-version-row-pending" : ""
      }
      locale={{
        emptyText: (
          <Empty
            image={Empty.PRESENTED_IMAGE_SIMPLE}
            description={
              hasAnyVersion
                ? "Không có phiên bản nào ở trạng thái này"
                : "Chưa có phiên bản nào. Bấm \"In kết quả\" để tạo phiên bản đầu tiên."
            }
          />
        ),
      }}
    />
  );
};

export default ReportVersionTable;
