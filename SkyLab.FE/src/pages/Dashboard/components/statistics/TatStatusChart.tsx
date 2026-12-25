import React from "react";
import { Card, Empty } from "antd";
import { Pie } from "@ant-design/charts";
import { PieChartOutlined } from "../../../../components/common/Icon";
import type { TATStatusDto } from "../../../../services/statisticsService";
import { EMPTY_STYLE } from "./utils";

export interface TatStatusChartProps {
  tatStatus: TATStatusDto | null;
}

/** Tình trạng TAT: đúng hạn / trễ hạn */
const TatStatusChart: React.FC<TatStatusChartProps> = ({ tatStatus }) => {
  const onTime = tatStatus?.onTimeCount ?? 0;
  const late = tatStatus?.lateCount ?? 0;

  return (
    <Card
      className="list-card"
      title={
        <>
          <PieChartOutlined /> Tình trạng TAT
        </>
      }
    >
      {onTime + late > 0 ? (
        <Pie
          data={[
            { type: "Đúng hạn", value: onTime },
            { type: "Trễ hạn", value: late },
          ]}
          angleField="value"
          colorField="type"
          height={300}
          radius={0.8}
          innerRadius={0.5}
          color={["#1890ff", "#cf1322"]}
          label={{ text: "value", position: "outside" }}
          legend={{ position: "bottom" }}
          tooltip={{ title: "type" }}
        />
      ) : (
        <Empty description="Không có dữ liệu" style={EMPTY_STYLE(300)} />
      )}
    </Card>
  );
};

export default TatStatusChart;
