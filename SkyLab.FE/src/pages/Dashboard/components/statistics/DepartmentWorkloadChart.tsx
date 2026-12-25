import React from "react";
import { Card, Empty } from "antd";
import { Column } from "@ant-design/charts";
import { BarChartOutlined } from "../../../../components/common/Icon";
import type { WorkloadByDepartmentDto } from "../../../../services/statisticsService";
import { EMPTY_STYLE } from "./utils";

export interface DepartmentWorkloadChartProps {
  workloadByDepartment: WorkloadByDepartmentDto[];
}

/** Khối lượng công việc theo phòng (cột chồng) */
const DepartmentWorkloadChart: React.FC<DepartmentWorkloadChartProps> = ({ workloadByDepartment }) => (
  <Card
    className="list-card"
    title={
      <>
        <BarChartOutlined /> Khối lượng công việc theo phòng
      </>
    }
  >
    {workloadByDepartment.length > 0 ? (
      <Column
        data={workloadByDepartment.flatMap((item) => [
          { department: item.department, type: "Chờ xử lý", value: item.pendingTasks },
          { department: item.department, type: "Đang thực hiện", value: item.inProgressTasks },
          { department: item.department, type: "Hoàn thành", value: item.completedTasks },
        ])}
        xField="department"
        yField="value"
        colorField="type"
        stack={true}
        height={300}
        legend={{ position: "top" }}
        scale={{
          color: {
            domain: ["Chờ xử lý", "Đang thực hiện", "Hoàn thành"],
            range: ["#faad14", "#1890ff", "#52c41a"],
          },
        }}
        label={{ text: "value", position: "inside", textBaseline: "bottom" }}
      />
    ) : (
      <Empty description="Không có dữ liệu" style={EMPTY_STYLE(300)} />
    )}
  </Card>
);

export default DepartmentWorkloadChart;
