import React from "react";
import type { EmployeeStatsDto } from "../../../services/employeeService";
import StatCard from "./StatCard";

export interface EmployeeStatsCardsProps {
  stats: EmployeeStatsDto;
}

const EmployeeStatsCards: React.FC<EmployeeStatsCardsProps> = ({ stats }) => (
  <div className="dashboard-stats-grid employees-stats-grid">
    <StatCard title="Tổng nhân viên" value={stats.total} icon="people-fill" iconTone="contract" />
    <StatCard title="Đang hoạt động" value={stats.active} icon="check-circle" iconTone="green" valueColor="#52C41A" />
    <StatCard title="Vô hiệu hóa" value={stats.inactive} icon="x-circle" iconTone="red" valueColor="#F5222D" />
    <StatCard
      title="Nhiều chi nhánh"
      value={stats.multiBranch}
      icon="diagram-3"
      iconTone="purple"
      valueColor="#722ED1"
    />
    <StatCard
      title="Tài khoản tạm thời"
      value={stats.temporary}
      icon="clock-history"
      iconTone="orange"
      valueColor="#FA8C16"
    />
  </div>
);

export default EmployeeStatsCards;
