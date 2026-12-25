import React from "react";
import { Card, Empty, Typography } from "antd";
import { Scatter } from "@ant-design/charts";
import { EnvironmentOutlined } from "../../../../components/common/Icon";
import type { RegionalBubbleDto } from "../../../../services/statisticsService";
import { BUBBLE_COLORS, EMPTY_STYLE } from "./utils";

const { Text } = Typography;

export interface RegionalBubbleChartProps {
  regionalBubbles: RegionalBubbleDto[];
}

/** Phân vùng địa lý khách hàng: X = số mẫu, Y = doanh thu, kích thước = số chỉ tiêu */
const RegionalBubbleChart: React.FC<RegionalBubbleChartProps> = ({ regionalBubbles }) => {
  const wards = [...new Set(regionalBubbles.map((b) => b.ward))];

  return (
    <Card
      style={{ height: "100%" }}
      className="list-card"
      title={
        <>
          <EnvironmentOutlined /> Phân vùng địa lý khách hàng
        </>
      }
      extra={<Text style={{ fontSize: 12, color: "#fff" }}>X: mẫu &middot; Y: DT &middot; ⊙: số chỉ tiêu</Text>}
    >
      <div style={{ padding: "0 16px 16px" }}>
        {regionalBubbles.length > 0 ? (
          <Scatter
            data={regionalBubbles}
            xField="totalSamples"
            yField="totalRevenue"
            sizeField="totalIndicators"
            colorField="ward"
            height={450}
            legend={{ position: "top" }}
            scale={{ color: { range: BUBBLE_COLORS }, size: { range: [12, 60] } }}
            style={{
              fill: (d: RegionalBubbleDto) => {
                const idx = wards.indexOf(d.ward);
                return BUBBLE_COLORS[idx >= 0 ? idx % BUBBLE_COLORS.length : 0];
              },
              fillOpacity: 0.75,
            }}
            axis={{
              x: { title: "Số mẫu thử nghiệm" },
              y: { title: "Doanh thu (triệu đ)" },
            }}
            tooltip={{
              title: "ward",
              items: [
                { field: "totalSamples", name: "Số mẫu" },
                { field: "totalRevenue", name: "Doanh thu (triệu đ)" },
                { field: "totalIndicators", name: "Số chỉ tiêu" },
              ],
            }}
          />
        ) : (
          <Empty description="Không có dữ liệu" style={EMPTY_STYLE(300)} />
        )}
      </div>
    </Card>
  );
};

export default RegionalBubbleChart;
