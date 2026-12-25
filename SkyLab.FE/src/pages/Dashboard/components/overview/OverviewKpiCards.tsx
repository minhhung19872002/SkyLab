import React from "react";
import { Card, Typography } from "antd";
import Icon from "../../../../components/common/Icon";
import type { DashboardOverviewDto } from "../../../../services/dashboardService";
import { formatCurrency } from "../../columns";

const { Text } = Typography;

export interface OverviewKpiCardsProps {
  overview: DashboardOverviewDto | null;
  /** Cuộn tới phần Tài chính bên dưới (thẻ tiền / hợp đồng có link "Xem … ›") */
  onOpenFinance: () => void;
}

interface KpiCard {
  title: string;
  value: React.ReactNode;
  iconBg: string;
  icon: string;
  valueColor?: string;
  link?: string;
}

const buildCards = (overview: DashboardOverviewDto | null): KpiCard[] => {
  const onTime = overview?.onTimeTests || 0;
  const late = overview?.lateTests || 0;
  const running = onTime + late;
  const percent = (v: number) => (running > 0 ? Math.round((v / running) * 100) : 0);
  // Chưa có giảm trừ (BA chốt) → Doanh thu thuần = Doanh thu thực tế
  const actualRevenue = overview?.totalRevenue || 0;

  return [
    {
      title: "Tổng số hợp đồng",
      value: (overview?.totalContracts || 0).toLocaleString("vi-VN"),
      iconBg: "contract",
      icon: "file-text",
      link: "Xem hợp đồng ›",
    },
    {
      title: "Tổng tiền hợp đồng",
      value: formatCurrency(overview?.totalGrossRevenue || 0),
      iconBg: "gross-revenue",
      icon: "cash-stack",
      link: "Xem tiền theo nền mẫu ›",
    },
    {
      title: "Tổng doanh thu thực tế",
      value: formatCurrency(actualRevenue),
      iconBg: "revenue",
      icon: "currency-dollar",
      valueColor: "#FAAD14",
      link: "Xem doanh thu ›",
    },
    {
      title: "Tổng doanh thu thuần",
      value: formatCurrency(actualRevenue),
      iconBg: "sample",
      icon: "wallet2",
      valueColor: "#722ED1",
      link: "Xem doanh thu ›",
    },
    { title: "TN Đúng hạn", value: `${percent(onTime)}%`, iconBg: "ontime", icon: "check2-circle" },
    { title: "TN Trễ hạn", value: `${percent(late)}%`, iconBg: "late", icon: "clock" },
    { title: "Chờ phê duyệt", value: overview?.pendingApproval || 0, iconBg: "pending", icon: "pencil-square" },
    { title: "Đang thực hiện", value: running, iconBg: "inprogress", icon: "flask-florence" },
  ];
};

const OverviewKpiCards: React.FC<OverviewKpiCardsProps> = ({ overview, onOpenFinance }) => (
  <div className="dashboard-stats-grid">
    {buildCards(overview).map((stat) => (
      <Card key={stat.title} className="dashboard-stat-card" bordered={false}>
        <div className="dashboard-stat-content">
          <div className="dashboard-stat-info">
            <Text className="dashboard-stat-title">{stat.title}</Text>
            <div
              className="dashboard-stat-value"
              style={
                stat.valueColor
                  ? {
                      background: stat.valueColor,
                      WebkitBackgroundClip: "text",
                      WebkitTextFillColor: "transparent",
                      backgroundClip: "text",
                    }
                  : undefined
              }
            >
              {stat.value}
            </div>
            {stat.link && (
              <button type="button" className="dashboard-stat-link" onClick={onOpenFinance}>
                {stat.link}
              </button>
            )}
          </div>
          <div className={`dashboard-stat-icon ${stat.iconBg}`}>
            <Icon name={stat.icon} />
          </div>
        </div>
      </Card>
    ))}
  </div>
);

export default OverviewKpiCards;
