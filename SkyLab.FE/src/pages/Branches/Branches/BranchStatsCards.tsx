import React from "react";
import type { BranchStatsDto } from "../../../services/branchService";
import StatCard from "../../Employees/Employees/StatCard";

export interface BranchStatsCardsProps {
  stats: BranchStatsDto;
}

const BranchStatsCards: React.FC<BranchStatsCardsProps> = ({ stats }) => (
  <div className="dashboard-stats-grid branches-stats-grid">
    <StatCard title="Tổng chi nhánh" value={stats.total} icon="building" iconTone="contract" />
    <StatCard title="Đang hoạt động" value={stats.active} icon="check-circle" iconTone="green" valueColor="#52C41A" />
    <StatCard title="Ngừng hoạt động" value={stats.inactive} icon="pause-circle" iconTone="red" valueColor="#F5222D" />
    <StatCard
      title="Chi nhánh chưa có giám đốc"
      value={stats.withoutDirector}
      icon="person-exclamation"
      iconTone="orange"
      valueColor="#FA8C16"
    />
  </div>
);

export default BranchStatsCards;
