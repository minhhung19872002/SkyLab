import React from "react";
import { Button, Modal, Space, Table, Tag, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import { PaperClipOutlined } from "@ant-design/icons";
import {
  CompetencyAction,
  type CompetencyActionValue,
  type TechnicianCompetencyDto,
  type TechnicianCompetencyHistoryDto,
} from "../../../services/technicianCompetencyService";
import { formatDateTime, itemNameOf } from "./utils";

const { Text } = Typography;

const ACTION_TAGS: Record<CompetencyActionValue, { label: string; color: string }> = {
  [CompetencyAction.Added]: { label: "Thêm ủy quyền", color: "blue" },
  [CompetencyAction.Reevaluated]: { label: "Đánh giá lại", color: "green" },
  [CompetencyAction.Revoked]: { label: "Thu hồi", color: "red" },
};

export interface CompetencyHistoryModalProps {
  open: boolean;
  /** Đang lọc theo 1 dòng (null = toàn bộ) */
  row: TechnicianCompetencyDto | null;
  items: TechnicianCompetencyHistoryDto[];
  loading: boolean;
  onShowAll: () => void;
  onClose: () => void;
  onDownloadEvidence: (fileId: string, fileName: string) => void;
}

export const CompetencyHistoryModal: React.FC<CompetencyHistoryModalProps> = ({
  open,
  row,
  items,
  loading,
  onShowAll,
  onClose,
  onDownloadEvidence,
}) => {
  const columns: ColumnsType<TechnicianCompetencyHistoryDto> = [
    {
      title: "Thời điểm",
      dataIndex: "creationTime",
      key: "creationTime",
      width: 140,
      render: (v: string) => formatDateTime(v),
    },
    {
      title: "Người thực hiện",
      dataIndex: "creatorName",
      key: "creatorName",
      width: 160,
      render: (v: string | null) => v || "—",
    },
    {
      title: "Hành động",
      dataIndex: "action",
      key: "action",
      width: 130,
      render: (v: CompetencyActionValue) => {
        const tag = ACTION_TAGS[v];
        return tag ? <Tag color={tag.color}>{tag.label}</Tag> : "—";
      },
    },
    { title: "Mục ủy quyền", dataIndex: "itemName", key: "itemName" },
    {
      title: "Nội dung",
      dataIndex: "detail",
      key: "detail",
      render: (v: string, h) => (
        <div>
          <div>{v || "—"}</div>
          {h.evidenceFileId && h.action !== CompetencyAction.Revoked && (
            <Button
              type="link"
              size="small"
              icon={<PaperClipOutlined />}
              className="competency-evidence-link"
              title={h.evidenceFileName ?? undefined}
              onClick={() => onDownloadEvidence(h.evidenceFileId!, h.evidenceFileName ?? "minh-chung")}
            >
              {h.evidenceFileName ?? "Tệp minh chứng"}
            </Button>
          )}
        </div>
      ),
    },
    {
      title: "Lý do",
      dataIndex: "reason",
      key: "reason",
      width: 200,
      render: (v: string | null) => v || "—",
    },
  ];

  return (
    <Modal
      open={open}
      onCancel={onClose}
      width={1120}
      destroyOnHidden
      title="Lịch sử thay đổi"
      footer={
        <div className="competency-history-footer">
          <Text type="secondary" style={{ fontSize: 12 }}>
            Lịch sử được ghi tự động, không sửa hoặc xóa được.
          </Text>
          <Button onClick={onClose}>Đóng</Button>
        </div>
      }
    >
      {row && (
        <Space style={{ marginBottom: 12 }} wrap>
          <Text type="secondary">Đang xem:</Text>
          <Tag color="processing">{itemNameOf(row)}</Tag>
          <Button type="link" size="small" onClick={onShowAll}>
            Xem tất cả
          </Button>
        </Space>
      )}
      <Table
        rowKey="id"
        size="small"
        columns={columns}
        dataSource={items}
        loading={loading}
        pagination={items.length > 20 ? { pageSize: 20, showSizeChanger: false } : false}
        scroll={{ x: 1000, y: 480 }}
        locale={{ emptyText: "Chưa có thay đổi nào." }}
      />
    </Modal>
  );
};

export default CompetencyHistoryModal;
