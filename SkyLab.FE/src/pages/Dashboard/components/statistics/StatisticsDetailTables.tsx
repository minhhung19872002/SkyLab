import React from "react";
import { Card, Empty, Progress, Radio, Table } from "antd";
import type {
  MonthlyTrendDto,
  TATComplianceDto,
  WorkloadByDepartmentDto,
} from "../../../../services/statisticsService";
import type { StatisticsDetailTab } from "./utils";

const rateBar = (rate: number, good: number, warn: number) => (
  <Progress
    percent={rate}
    size="small"
    style={{ width: 100 }}
    strokeColor={rate >= good ? "#52c41a" : rate >= warn ? "#faad14" : "#cf1322"}
  />
);

const monthlyColumns = [
  { title: "Tháng", dataIndex: "month", key: "month" },
  { title: "Yêu cầu", dataIndex: "testRequests", key: "testRequests" },
  { title: "Mẫu", dataIndex: "specimens", key: "specimens" },
  { title: "Phép thử", dataIndex: "tests", key: "tests" },
  { title: "Báo cáo", dataIndex: "reports", key: "reports" },
];

const departmentColumns = [
  { title: "Phòng ban", dataIndex: "department", key: "department" },
  { title: "Tổng công việc", dataIndex: "totalTasks", key: "totalTasks" },
  { title: "Chờ xử lý", dataIndex: "pendingTasks", key: "pendingTasks" },
  { title: "Đang thực hiện", dataIndex: "inProgressTasks", key: "inProgressTasks" },
  { title: "Hoàn thành", dataIndex: "completedTasks", key: "completedTasks" },
  {
    title: "Hiệu suất",
    key: "completionRate",
    render: (_: unknown, record: WorkloadByDepartmentDto) => rateBar(record.completionRate, 90, 70),
  },
];

const tatColumns = [
  { title: "Kỳ", dataIndex: "period", key: "period" },
  { title: "Tổng yêu cầu", dataIndex: "totalRequests", key: "totalRequests" },
  { title: "Đúng hạn", dataIndex: "onTimeRequests", key: "onTimeRequests" },
  { title: "Trễ hạn", dataIndex: "delayedRequests", key: "delayedRequests" },
  {
    title: "Tỷ lệ tuân thủ",
    key: "complianceRate",
    render: (_: unknown, record: TATComplianceDto) => rateBar(record.complianceRate, 95, 85),
  },
];

const sum = (rows: MonthlyTrendDto[], key: keyof Omit<MonthlyTrendDto, "month">) =>
  rows.reduce((acc, m) => acc + m[key], 0);

export interface StatisticsDetailTablesProps {
  activeTab: StatisticsDetailTab;
  monthlyTrends: MonthlyTrendDto[];
  workloadByDepartment: WorkloadByDepartmentDto[];
  tatCompliance: TATComplianceDto[];
  onActiveTabChange: (tab: StatisticsDetailTab) => void;
}

/** Bảng chi tiết: theo tháng / theo phòng ban / TAT compliance */
const StatisticsDetailTables: React.FC<StatisticsDetailTablesProps> = ({
  activeTab,
  monthlyTrends,
  workloadByDepartment,
  tatCompliance,
  onActiveTabChange,
}) => (
  <>
    <div className="statistics-detail-tabs">
      <Radio.Group
        value={activeTab}
        onChange={(e) => onActiveTabChange(e.target.value)}
        optionType="button"
        buttonStyle="solid"
      >
        <Radio.Button value="monthly">Theo tháng</Radio.Button>
        <Radio.Button value="department">Theo phòng ban</Radio.Button>
        <Radio.Button value="tat">TAT Compliance</Radio.Button>
      </Radio.Group>
    </div>
    <Card className="list-card statistics-detail-card">
      {activeTab === "monthly" &&
        (monthlyTrends.length > 0 ? (
          <Table
            dataSource={monthlyTrends}
            columns={monthlyColumns}
            rowKey="month"
            pagination={false}
            scroll={{ x: 600 }}
            summary={() => (
              <Table.Summary fixed>
                <Table.Summary.Row style={{ backgroundColor: "#fafafa", fontWeight: "bold" }}>
                  <Table.Summary.Cell index={0}>Tổng cộng</Table.Summary.Cell>
                  <Table.Summary.Cell index={1}>{sum(monthlyTrends, "testRequests")}</Table.Summary.Cell>
                  <Table.Summary.Cell index={2}>{sum(monthlyTrends, "specimens")}</Table.Summary.Cell>
                  <Table.Summary.Cell index={3}>{sum(monthlyTrends, "tests")}</Table.Summary.Cell>
                  <Table.Summary.Cell index={4}>{sum(monthlyTrends, "reports")}</Table.Summary.Cell>
                </Table.Summary.Row>
              </Table.Summary>
            )}
          />
        ) : (
          <Empty description="Không có dữ liệu" />
        ))}
      {activeTab === "department" &&
        (workloadByDepartment.length > 0 ? (
          <Table
            dataSource={workloadByDepartment}
            columns={departmentColumns}
            rowKey="department"
            pagination={false}
          />
        ) : (
          <Empty description="Không có dữ liệu" />
        ))}
      {activeTab === "tat" &&
        (tatCompliance.length > 0 ? (
          <Table dataSource={tatCompliance} columns={tatColumns} rowKey="period" pagination={false} />
        ) : (
          <Empty description="Không có dữ liệu" />
        ))}
    </Card>
  </>
);

export default StatisticsDetailTables;
