import React from "react";
import { Spin } from "antd";
import type { DashboardOverviewDto, SampleCategorySummaryDto } from "../../../../services/dashboardService";
import OverviewKpiCards from "./OverviewKpiCards";
import SampleCategoryTable from "./SampleCategoryTable";

export interface OverviewTabProps {
  loading: boolean;
  overview: DashboardOverviewDto | null;
  loadingCategories: boolean;
  sampleCategories: SampleCategorySummaryDto[];
  periodLabel: string;
  onOpenFinance: () => void;
}

const OverviewTab: React.FC<OverviewTabProps> = ({
  loading,
  overview,
  loadingCategories,
  sampleCategories,
  periodLabel,
  onOpenFinance,
}) => (
  <>
    <Spin spinning={loading}>
      <OverviewKpiCards overview={overview} onOpenFinance={onOpenFinance} />
    </Spin>
    <SampleCategoryTable loading={loadingCategories} rows={sampleCategories} periodLabel={periodLabel} />
  </>
);

export default OverviewTab;
