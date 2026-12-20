import React from "react";
import { Button, Space, Table, Tag, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import { PaperClipOutlined } from "@ant-design/icons";
import type { TechnicianCompetencyDto } from "../../../services/technicianCompetencyService";
import { NO_EXPIRY_TEXT, formatApiDate } from "./utils";

const { Text } = Typography;

export interface CompetencyTableProps {
  rows: TechnicianCompetencyDto[];
  loading: boolean;
  canManage: boolean;
  onReevaluate: (row: TechnicianCompetencyDto) => void;
  onRevoke: (row: TechnicianCompetencyDto) => void;
  onHistory: (row: TechnicianCompetencyDto) => void;
  onDownloadEvidence: (fileId: string, fileName: string) => void;
}

export const CompetencyTable: React.FC<CompetencyTableProps> = ({
  rows,
  loading,
  canManage,
  onReevaluate,
  onRevoke,
  onHistory,
  onDownloadEvidence,
}) => {
  const columns: ColumnsType<TechnicianCompetencyDto> = [
    {
      title: "STT",
      key: "index",
      width: 60,
      align: "center",
      render: (_v, _r, index) => index + 1,
    },
    { title: "Nền mẫu", dataIndex: "specimenTypeName", key: "specimenTypeName", width: 200 },
    {
      title: "Chỉ tiêu",
      dataIndex: "indicatorName",
      key: "indicatorName",
      render: (v: string) => <Text strong>{v}</Text>,
    },
    {
      title: "Phương pháp",
      dataIndex: "testMethodName",
      key: "testMethodName",
      render: (v: string, row) => (
        <div>
          <div>{v}</div>
          {row.evidenceFileId && (
            <Button
              type="link"
              size="small"
              icon={<PaperClipOutlined />}
              className="competency-evidence-link"
              title={row.evidenceFileName ?? undefined}
              onClick={() => onDownloadEvidence(row.evidenceFileId!, row.evidenceFileName ?? "minh-chung")}
            >
              1 tệp minh chứng
            </Button>
          )}
        </div>
      ),
    },
    {
      title: "Ngày đánh giá",
      dataIndex: "evaluatedDate",
      key: "evaluatedDate",
      width: 130,
      render: (v: string) => formatApiDate(v),
    },
    {
      title: "Ngày hết hạn",
      dataIndex: "expiryDate",
      key: "expiryDate",
      width: 150,
      render: (v: string | null, row) =>
        v ? (
          <Space size={4} wrap>
            <span className={row.isExpired ? "competency-expired-text" : undefined}>{formatApiDate(v)}</span>
            {row.isExpired && <Tag color="red">Hết hạn</Tag>}
          </Space>
        ) : (
          <Text type="secondary">{NO_EXPIRY_TEXT}</Text>
        ),
    },
    {
      title: "Thao tác",
      key: "actions",
      width: canManage ? 230 : 90,
      render: (_v, row) => (
        <Space size={0}>
          {canManage && (
            <Button type="link" size="small" onClick={() => onReevaluate(row)}>
              Đánh giá lại
            </Button>
          )}
          <Button type="link" size="small" onClick={() => onHistory(row)}>
            Lịch sử
          </Button>
          {canManage && (
            <Button type="link" size="small" danger onClick={() => onRevoke(row)}>
              Thu hồi
            </Button>
          )}
        </Space>
      ),
    },
  ];

  return (
    <Table
      rowKey="id"
      size="middle"
      columns={columns}
      dataSource={rows}
      loading={loading}
      pagination={false}
      scroll={{ x: 900 }}
      locale={{ emptyText: "Chưa có ủy quyền nào." }}
    />
  );
};

export default CompetencyTable;
