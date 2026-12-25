import React from "react";
import { Col, Row, Spin } from "antd";
import type {
  DepartmentWorkAssignmentDto,
  LabStatisticsDto,
  MonthlyTrendDto,
  RegionalBubbleDto,
  SampleMatrixDto,
  StatisticsOverviewDto,
  TATComplianceDto,
  WorkloadByDepartmentDto,
} from "../../../../services/statisticsService";
import StatisticsSummaryCards from "./StatisticsSummaryCards";
import SampleDistributionChart from "./SampleDistributionChart";
import RegionalBubbleChart from "./RegionalBubbleChart";
import DepartmentWorkloadChart from "./DepartmentWorkloadChart";
import DepartmentWorkAssignmentPanel from "./DepartmentWorkAssignmentPanel";
import StatisticsDetailTables from "./StatisticsDetailTables";
import type { DeptWorkView, StatisticsDetailTab } from "./utils";
import "../../../../styles/ListCard.css";

export interface StatisticsSectionProps {
  loading: boolean;
  overview: StatisticsOverviewDto | null;
  monthlyTrends: MonthlyTrendDto[];
  sampleMatrix: SampleMatrixDto[];
  workloadByDepartment: WorkloadByDepartmentDto[];
  tatCompliance: TATComplianceDto[];
  labStatistics: LabStatisticsDto[];
  regionalBubbles: RegionalBubbleDto[];
  departmentWorkAssignments: DepartmentWorkAssignmentDto[];
  activeTab: StatisticsDetailTab;
  deptWorkView: DeptWorkView;
  hiddenPieItems: Set<string>;
  onActiveTabChange: (tab: StatisticsDetailTab) => void;
  onDeptWorkViewChange: (view: DeptWorkView) => void;
  onTogglePieItem: (type: string) => void;
}

/** Phần "Thống kê" (trước là trang riêng /statistics), nằm dưới các khối của Báo cáo tổng quan */
const StatisticsSection: React.FC<StatisticsSectionProps> = (props) => {
  const totalTests =
    props.overview?.totalTests ?? props.monthlyTrends.reduce((acc, m) => acc + m.tests, 0);

  return (
    <div className="dashboard-statistics-section">
      <Spin spinning={props.loading}>
        <StatisticsSummaryCards totalTests={totalTests} labStatistics={props.labStatistics} />

        <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
          <Col xs={24} lg={8}>
            <SampleDistributionChart
              sampleMatrix={props.sampleMatrix}
              hiddenPieItems={props.hiddenPieItems}
              onTogglePieItem={props.onTogglePieItem}
            />
          </Col>
          <Col xs={24} lg={16}>
            <RegionalBubbleChart regionalBubbles={props.regionalBubbles} />
          </Col>
        </Row>

        <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
          <Col xs={24}>
            <DepartmentWorkloadChart workloadByDepartment={props.workloadByDepartment} />
          </Col>
        </Row>

        {props.departmentWorkAssignments.length > 0 && (
          <DepartmentWorkAssignmentPanel
            departmentWorkAssignments={props.departmentWorkAssignments}
            deptWorkView={props.deptWorkView}
            onDeptWorkViewChange={props.onDeptWorkViewChange}
          />
        )}

        <StatisticsDetailTables
          activeTab={props.activeTab}
          monthlyTrends={props.monthlyTrends}
          workloadByDepartment={props.workloadByDepartment}
          tatCompliance={props.tatCompliance}
          onActiveTabChange={props.onActiveTabChange}
        />
      </Spin>
    </div>
  );
};

export default StatisticsSection;
