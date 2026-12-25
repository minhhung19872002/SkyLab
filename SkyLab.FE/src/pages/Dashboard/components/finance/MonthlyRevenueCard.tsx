import { Card, Select, Spin, Table } from "antd";
import type { ColumnsType } from "antd/es/table";
import { Column } from "@ant-design/charts";

export interface MonthlyRevenueCardProps<T extends object> {
  title: string;
  subtitle: string;
  columns: ColumnsType<T>;
  rows: T[];
  rowKey: keyof T & string;
  selected: string | null;
  names: string[];
  selectPlaceholder: string;
  noDataText: string;
  noSelectionText: string;
  loadingTable: boolean;
  loadingChart: boolean;
  chartConfig: any;
  hasChartData: boolean;
  onSelect: (value: string | null) => void;
}

/** Bảng top 10 (trái) + biểu đồ doanh thu theo tháng của dòng đang chọn (phải) */
function MonthlyRevenueCard<T extends object>({
  title,
  subtitle,
  columns,
  rows,
  rowKey,
  selected,
  names,
  selectPlaceholder,
  noDataText,
  noSelectionText,
  loadingTable,
  loadingChart,
  chartConfig,
  hasChartData,
  onSelect,
}: MonthlyRevenueCardProps<T>) {
  return (
    <Card
      className="dashboard-revenue-card"
      bordered={false}
      title={
        <div className="dashboard-revenue-header">
          <span className="dashboard-revenue-title">{title}</span>
          <span className="dashboard-revenue-subtitle">{subtitle}</span>
        </div>
      }
    >
      <div className="dashboard-revenue-content">
        <div className="dashboard-revenue-table">
          <Spin spinning={loadingTable}>
            <Table<T>
              dataSource={rows}
              columns={columns}
              rowKey={rowKey}
              size="small"
              pagination={false}
              scroll={{ x: 280 }}
              onRow={(record) => ({
                onClick: () => onSelect(String(record[rowKey])),
                style: { cursor: "pointer" },
              })}
              rowClassName={(record) => (selected === String(record[rowKey]) ? "selected-row" : "")}
            />
          </Spin>
        </div>

        <div className="dashboard-revenue-chart">
          <div className="dashboard-revenue-chart-header">
            <Select
              placeholder={selectPlaceholder}
              style={{ width: 280 }}
              value={selected}
              onChange={onSelect}
              options={names.map((name) => ({ label: name, value: name }))}
              showSearch
              filterOption={(input, option) =>
                (option?.label ?? "").toLowerCase().includes(input.toLowerCase())
              }
            />
          </div>
          <Spin spinning={loadingChart}>
            {hasChartData ? (
              <Column {...chartConfig} height={300} />
            ) : (
              <div className="dashboard-chart-empty">{selected ? noDataText : noSelectionText}</div>
            )}
          </Spin>
        </div>
      </div>
    </Card>
  );
}

export default MonthlyRevenueCard;
