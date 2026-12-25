import React from "react";
import { Card, Typography } from "antd";
import { CheckCircleOutlined } from "../../../../components/common/Icon";
import type { LabStatisticsDto } from "../../../../services/statisticsService";

const { Text } = Typography;

export interface StatisticsSummaryCardsProps {
  totalTests: number;
  labStatistics: LabStatisticsDto[];
}

/** Tổng chỉ tiêu thử nghiệm + thẻ từng phòng (đang làm / chờ, số TNV) */
const StatisticsSummaryCards: React.FC<StatisticsSummaryCardsProps> = ({ totalTests, labStatistics }) => (
  <div className="dashboard-stats-grid statistics-stats-grid">
    <Card className="dashboard-stat-card" bordered={false}>
      <div className="dashboard-stat-content">
        <div className="dashboard-stat-info">
          <Text className="dashboard-stat-title">Tổng chỉ tiêu thử nghiệm</Text>
          <div className="dashboard-stat-value">{totalTests}</div>
        </div>
        <div className="dashboard-stat-icon green">
          <CheckCircleOutlined />
        </div>
      </div>
    </Card>
    {labStatistics.map((lab) => (
      <Card key={lab.labId} className="dashboard-stat-card" bordered={false}>
        <div className="lab-stat-content">
          <Text className="lab-stat-title">{lab.labName}</Text>
          <div className="lab-stat-ratio">
            {lab.inProgressCount}
            <span className="lab-stat-separator"> / </span>
            {lab.pendingCount}
          </div>
          <Text className="lab-stat-technician">{lab.technicianCount} thử nghiệm viên</Text>
        </div>
      </Card>
    ))}
  </div>
);

export default StatisticsSummaryCards;
