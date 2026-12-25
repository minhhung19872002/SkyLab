import React from "react";
import { Alert, Tabs } from "antd";
import DashboardToolbar, { DashboardToolbarProps } from "./DashboardToolbar";
import OverviewTab, { OverviewTabProps } from "./overview/OverviewTab";
import FinanceSection, { FinanceSectionProps } from "./finance/FinanceSection";
import StatisticsSection, { StatisticsSectionProps } from "./statistics/StatisticsSection";
import type { DashboardTab } from "../utils";
import "../Dashboard.css";

/**
 * Presentational root của "Báo cáo tổng quan": thanh lọc + 3 tab
 * Tổng quan (kèm phần Tài chính bên dưới) · Xu hướng (phần Thống kê cũ, cần quyền Thống kê).
 */
export interface DashboardContainerProps {
  error: string | null;
  toolbar: DashboardToolbarProps;
  activeTab: DashboardTab;
  /** Mép dưới header của layout (px) → thanh tab dính ngay dưới header khi cuộn */
  tabsStickyTop: number;
  overviewTab: OverviewTabProps;
  /** null = không có quyền Thống kê → ẩn tab Xu hướng */
  statistics: StatisticsSectionProps | null;
  /** Phần Tài chính, hiện dưới tab Tổng quan */
  finance: FinanceSectionProps;
  onTabChange: (tab: DashboardTab) => void;
}

const DashboardContainer: React.FC<DashboardContainerProps> = ({
  error,
  toolbar,
  activeTab,
  tabsStickyTop,
  overviewTab,
  statistics,
  finance,
  onTabChange,
}) => {
  const items = [
    {
      key: "tongquan",
      label: "Tổng quan",
      children: (
        <>
          <OverviewTab {...overviewTab} />
          <FinanceSection {...finance} />
        </>
      ),
    },
    ...(statistics
      ? [{ key: "xuhuong", label: "Xu hướng", children: <StatisticsSection {...statistics} /> }]
      : []),
  ];

  return (
    <div>
      <DashboardToolbar {...toolbar} />
      {error && <Alert className="dashboard-error" message="Lỗi" description={error} type="error" showIcon />}
      <Tabs
        className="dashboard-tabs"
        style={{ "--dashboard-tabs-top": `${tabsStickyTop}px` } as React.CSSProperties}
        activeKey={activeTab}
        onChange={(key) => onTabChange(key as DashboardTab)}
        items={items}
      />
    </div>
  );
};

export default DashboardContainer;
