import React from "react";
import { Card, Input, Table, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import type { ContractRevenueDto, ContractRevenuePagedResult } from "../../../../services/dashboardService";
import { formatVnd } from "./utils";

const { Text } = Typography;

export interface ContractRevenueTableProps {
  loading: boolean;
  data: ContractRevenuePagedResult | null;
  page: number;
  pageSize: number;
  keyword: string;
  periodLabel: string;
  onKeywordChange: (value: string) => void;
  onSearch: (value: string) => void;
  onPageChange: (page: number, pageSize: number) => void;
  onOpenContract: (id: string) => void;
}

/** Chưa có giảm trừ (BA chốt bỏ cột Giảm trừ) → Doanh thu thuần = Doanh thu thực tế */
const netRevenue = (paid: number) => paid;

const ContractRevenueTable: React.FC<ContractRevenueTableProps> = ({
  loading,
  data,
  page,
  pageSize,
  keyword,
  periodLabel,
  onKeywordChange,
  onSearch,
  onPageChange,
  onOpenContract,
}) => {
  const columns: ColumnsType<ContractRevenueDto> = [
    {
      title: "Hợp đồng",
      dataIndex: "contractNumber",
      key: "contractNumber",
      width: 180,
      render: (value: string, record) => (
        <a className="money-row-link" onClick={() => onOpenContract(record.id)}>
          {value || "—"}
        </a>
      ),
    },
    { title: "Khách hàng", dataIndex: "customerName", key: "customerName", ellipsis: true },
    {
      title: "Tổng tiền",
      dataIndex: "totalCost",
      key: "totalCost",
      align: "right",
      width: 170,
      render: (v: number) => formatVnd(v),
    },
    {
      title: "Doanh thu thực tế",
      dataIndex: "paidAmount",
      key: "paidAmount",
      align: "right",
      width: 170,
      render: (v: number) => formatVnd(v),
    },
    {
      title: "Doanh thu thuần",
      key: "netRevenue",
      align: "right",
      width: 170,
      render: (_, record) => formatVnd(netRevenue(record.paidAmount)),
    },
  ];

  const total = data?.totalCount ?? 0;
  const from = total ? (page - 1) * pageSize + 1 : 0;
  const to = Math.min(page * pageSize, total);

  return (
    <Card
      className="dashboard-section-card"
      bordered={false}
      title={
        <div className="dashboard-revenue-header">
          <span className="dashboard-revenue-title">Doanh thu theo hợp đồng, {periodLabel}</span>
          <span className="dashboard-revenue-subtitle">Tính theo hợp đồng nhận trong kỳ đang xem.</span>
        </div>
      }
      extra={
        <Input.Search
          allowClear
          placeholder="Tìm hợp đồng, khách hàng"
          value={keyword}
          onChange={(e) => onKeywordChange(e.target.value)}
          onSearch={onSearch}
          style={{ width: 280 }}
        />
      }
    >
      <Table<ContractRevenueDto>
        rowKey="id"
        size="small"
        loading={loading}
        columns={columns}
        dataSource={data?.items || []}
        scroll={{ x: 760 }}
        pagination={{
          current: page,
          pageSize,
          total,
          showSizeChanger: false,
          showTotal: () => `${from} đến ${to} trên ${total} hợp đồng`,
          onChange: onPageChange,
        }}
        summary={() =>
          total > 0 ? (
            <Table.Summary fixed>
              <Table.Summary.Row className="money-summary-row">
                <Table.Summary.Cell index={0}>
                  <Text strong>Tổng</Text>
                </Table.Summary.Cell>
                <Table.Summary.Cell index={1}>
                  <Text type="secondary">{total} hợp đồng</Text>
                </Table.Summary.Cell>
                <Table.Summary.Cell index={2} align="right">
                  <Text strong>{formatVnd(data?.sumTotalCost ?? 0)}</Text>
                </Table.Summary.Cell>
                <Table.Summary.Cell index={3} align="right">
                  <Text strong>{formatVnd(data?.sumPaidAmount ?? 0)}</Text>
                </Table.Summary.Cell>
                <Table.Summary.Cell index={4} align="right">
                  <Text strong>{formatVnd(netRevenue(data?.sumPaidAmount ?? 0))}</Text>
                </Table.Summary.Cell>
              </Table.Summary.Row>
            </Table.Summary>
          ) : null
        }
      />
    </Card>
  );
};

export default ContractRevenueTable;
