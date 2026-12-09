import React from "react";
import StatCard from "./StatCard";

export interface DutyScheduleStats {
  total: number;
  active: number;
  expired: number;
}

export interface DutyScheduleStatsCardsProps {
  stats: DutyScheduleStats;
}

const DutyScheduleStatsCards: React.FC<DutyScheduleStatsCardsProps> = ({ stats }) => (
  <div className="dashboard-stats-grid employees-stats-grid three-cols">
    <StatCard title="Tổng lịch trực" value={stats.total} icon="calendar-check" iconTone="contract" />
    <StatCard title="Còn sử dụng" value={stats.active} icon="check-circle" iconTone="green" valueColor="#52C41A" />
    <StatCard title="Hết hạn" value={stats.expired} icon="x-circle" iconTone="red" valueColor="#F5222D" />
  </div>
);

export default DutyScheduleStatsCards;
