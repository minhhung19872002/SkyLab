import React from "react";
import { Button, Card, Empty, Modal, Space, Tooltip } from "antd";
import { Column } from "@ant-design/charts";
import { BarChartOutlined, FullscreenOutlined } from "../../../../components/common/Icon";
import type { MonthlyTrendDto } from "../../../../services/statisticsService";
import { EMPTY_STYLE } from "./utils";

const TrendColumn: React.FC<{ data: MonthlyTrendDto[] }> = ({ data }) =>
  data.length > 0 ? (
    <Column
      data={data.flatMap((item) => [
        { month: item.month, type: "Yêu cầu", value: item.testRequests },
        { month: item.month, type: "Mẫu", value: item.specimens },
        { month: item.month, type: "Phép thử", value: item.tests },
        { month: item.month, type: "Báo cáo", value: item.reports },
      ])}
      xField="month"
      yField="value"
      colorField="type"
      group={true}
      autoFit
      legend={{ position: "top" }}
      color={["#1890ff", "#722ed1", "#52c41a", "#faad14"]}
    />
  ) : (
    <Empty description="Không có dữ liệu" style={EMPTY_STYLE("100%")} />
  );

export interface MonthlyTrendChartProps {
  monthlyTrends: MonthlyTrendDto[];
  showFullscreen: boolean;
  chartReady: boolean;
  onShowFullscreenChange: (open: boolean) => void;
}

/** Xu hướng theo tháng + modal xem toàn màn hình */
const MonthlyTrendChart: React.FC<MonthlyTrendChartProps> = ({
  monthlyTrends,
  showFullscreen,
  chartReady,
  onShowFullscreenChange,
}) => (
  <>
    <Card
      className="list-card"
      title={
        <>
          <BarChartOutlined /> Xu hướng theo tháng
        </>
      }
      extra={
        <Tooltip title="Xem toàn màn hình">
          <Button
            size="small"
            icon={<FullscreenOutlined />}
            onClick={(e) => {
              e.stopPropagation();
              onShowFullscreenChange(true);
            }}
          />
        </Tooltip>
      }
      hoverable
      style={{ cursor: "pointer" }}
      onClick={() => onShowFullscreenChange(true)}
    >
      <div style={{ height: 300, width: "100%" }}>
        <TrendColumn data={monthlyTrends} />
      </div>
    </Card>

    <Modal
      title={
        <Space>
          <BarChartOutlined /> Xu hướng theo tháng
        </Space>
      }
      open={showFullscreen}
      onCancel={() => onShowFullscreenChange(false)}
      footer={null}
      width="90%"
      styles={{ body: { padding: "24px 0 0 0", overflow: "hidden" } }}
      wrapClassName="chart-fullscreen-modal"
    >
      <div style={{ width: "100%", height: "calc(80vh - 100px)" }}>
        {showFullscreen && chartReady && <TrendColumn data={monthlyTrends} />}
      </div>
    </Modal>
  </>
);

export default MonthlyTrendChart;
