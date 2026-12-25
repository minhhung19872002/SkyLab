import React from "react";
import { Card, Empty } from "antd";
import { Pie } from "@ant-design/charts";
import { PieChartOutlined } from "../../../../components/common/Icon";
import type { SampleMatrixDto } from "../../../../services/statisticsService";
import { EMPTY_STYLE, PIE_COLORS } from "./utils";

export interface SampleDistributionChartProps {
  sampleMatrix: SampleMatrixDto[];
  hiddenPieItems: Set<string>;
  onTogglePieItem: (type: string) => void;
}

/** Phân bố loại mẫu — legend tự vẽ, bấm để ẩn/hiện từng loại */
const SampleDistributionChart: React.FC<SampleDistributionChartProps> = ({
  sampleMatrix,
  hiddenPieItems,
  onTogglePieItem,
}) => {
  const colored = sampleMatrix.map((item, i) => ({ ...item, color: PIE_COLORS[i % PIE_COLORS.length] }));
  const visible = colored.filter((item) => !hiddenPieItems.has(item.specimenType));

  return (
    <Card
      style={{ height: "100%" }}
      className="list-card"
      title={
        <>
          <PieChartOutlined /> Phân bố loại mẫu
        </>
      }
    >
      {sampleMatrix.length > 0 ? (
        <>
          <div className="pie-custom-legend">
            {colored.map((item) => {
              const hidden = hiddenPieItems.has(item.specimenType);
              return (
                <span
                  key={item.specimenType}
                  className={`pie-legend-item ${hidden ? "pie-legend-item--hidden" : ""}`}
                  title={item.specimenType}
                  onClick={() => onTogglePieItem(item.specimenType)}
                >
                  <span className="pie-legend-dot" style={{ background: hidden ? "#d9d9d9" : item.color }} />
                  <span className="pie-legend-label">{item.specimenType}</span>
                </span>
              );
            })}
          </div>
          <Pie
            data={visible.map((item) => ({ type: item.specimenType, value: item.totalCount }))}
            angleField="value"
            colorField="type"
            height={280}
            radius={0.8}
            innerRadius={0.5}
            label={{ text: "value", position: "outside" }}
            legend={false}
            scale={{
              color: {
                domain: visible.map((item) => item.specimenType),
                range: visible.map((item) => item.color),
              },
            }}
            tooltip={{ title: "type" }}
          />
        </>
      ) : (
        <Empty description="Không có dữ liệu" style={EMPTY_STYLE(300)} />
      )}
    </Card>
  );
};

export default SampleDistributionChart;
