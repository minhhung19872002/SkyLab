import React from "react";
import { Card, Table, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import type { SampleCategorySummaryDto } from "../../../../services/dashboardService";
import { formatVnd } from "../finance/utils";

const { Text } = Typography;

export interface SampleCategoryTableProps {
  loading: boolean;
  rows: SampleCategorySummaryDto[];
  periodLabel: string;
}

const num = (v: number) => (v || 0).toLocaleString("vi-VN");

const columns: ColumnsType<SampleCategorySummaryDto> = [
  { title: "Loại mẫu", dataIndex: "categoryName", key: "categoryName" },
  { title: "Số mẫu", dataIndex: "sampleCount", key: "sampleCount", align: "right", width: 140, render: num },
  { title: "Số hợp đồng", dataIndex: "contractCount", key: "contractCount", align: "right", width: 140, render: num },
  { title: "Tổng chỉ tiêu", dataIndex: "indicatorCount", key: "indicatorCount", align: "right", width: 140, render: num },
  {
    title: "Tổng tiền (₫)",
    dataIndex: "totalAmount",
    key: "totalAmount",
    align: "right",
    width: 180,
    render: (v: number) => formatVnd(v),
  },
];

/** Gom theo Danh mục nền mẫu; nền mẫu chưa gắn danh mục → "Chưa phân loại" (BE xếp cuối) */
const SampleCategoryTable: React.FC<SampleCategoryTableProps> = ({ loading, rows, periodLabel }) => {
  const sum = (pick: (r: SampleCategorySummaryDto) => number) => rows.reduce((s, r) => s + (pick(r) || 0), 0);

  return (
    <Card
      className="dashboard-section-card"
      bordered={false}
      title={
        <div className="dashboard-revenue-header">
          <span className="dashboard-revenue-title">Loại mẫu của phòng</span>
          <span className="dashboard-revenue-subtitle">
            Theo danh mục nền mẫu, hợp đồng nhận trong {periodLabel}. Một hợp đồng có nhiều loại mẫu được đếm ở
            từng loại.
          </span>
        </div>
      }
    >
      <Table<SampleCategorySummaryDto>
        rowKey={(r) => r.categoryId || "uncategorized"}
        size="small"
        loading={loading}
        columns={columns}
        dataSource={rows}
        pagination={false}
        scroll={{ x: 700 }}
        summary={() =>
          rows.length > 1 ? (
            <Table.Summary.Row className="money-summary-row">
              <Table.Summary.Cell index={0}>
                <Text strong>Tổng</Text>
              </Table.Summary.Cell>
              <Table.Summary.Cell index={1} align="right">
                <Text strong>{num(sum((r) => r.sampleCount))}</Text>
              </Table.Summary.Cell>
              <Table.Summary.Cell index={2} align="right">
                <Text type="secondary">—</Text>
              </Table.Summary.Cell>
              <Table.Summary.Cell index={3} align="right">
                <Text strong>{num(sum((r) => r.indicatorCount))}</Text>
              </Table.Summary.Cell>
              <Table.Summary.Cell index={4} align="right">
                <Text strong>{formatVnd(sum((r) => r.totalAmount))}</Text>
              </Table.Summary.Cell>
            </Table.Summary.Row>
          ) : null
        }
      />
    </Card>
  );
};

export default SampleCategoryTable;
