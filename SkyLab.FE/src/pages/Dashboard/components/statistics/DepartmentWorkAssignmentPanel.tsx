import React from "react";
import { Card, Col, Empty, Radio, Row, Typography } from "antd";
import { BarChartOutlined, TableOutlined, TeamOutlined } from "../../../../components/common/Icon";
import type {
  DepartmentWorkAssignmentDto,
  TechnicianWorkDto,
} from "../../../../services/statisticsService";
import { AVATAR_COLORS, DeptWorkView, STATUS_CONFIG, getInitials } from "./utils";

const { Text } = Typography;

const TechAvatar: React.FC<{ name: string; index: number }> = ({ name, index }) => (
  <span className="dept-work-avatar" style={{ background: AVATAR_COLORS[index % AVATAR_COLORS.length] }}>
    {getInitials(name)}
  </span>
);

const TechBars: React.FC<{ technicians: TechnicianWorkDto[] }> = ({ technicians }) => (
  <div>
    {technicians.map((tech, tIdx) => (
      <div key={tech.technicianId} className="dept-work-bar-row">
        <div className="dept-work-bar-name">
          <TechAvatar name={tech.technicianName} index={tIdx} />
          <span className="dept-work-name-text">{tech.technicianName}</span>
        </div>
        <div className="dept-work-bar-container">
          {STATUS_CONFIG.map((s) => {
            const val = tech[s.key];
            if (!val) return null;
            const pct = (val / tech.totalCount) * 100;
            return (
              <div
                key={s.key}
                className="dept-work-bar-segment"
                style={{ width: `${pct}%`, background: s.color }}
              >
                {pct > 8 ? val : ""}
              </div>
            );
          })}
        </div>
        <span className="dept-work-bar-total">{tech.totalCount} mẫu</span>
      </div>
    ))}
  </div>
);

const TechTable: React.FC<{ technicians: TechnicianWorkDto[] }> = ({ technicians }) => (
  <table className="dept-work-table">
    <thead>
      <tr>
        <th style={{ textAlign: "left" }}>Nhân viên</th>
        {STATUS_CONFIG.map((s) => (
          <th key={s.key} style={{ color: s.color }}>
            {s.label}
          </th>
        ))}
        <th>Tổng</th>
      </tr>
    </thead>
    <tbody>
      {technicians.map((tech, tIdx) => (
        <tr key={tech.technicianId}>
          <td>
            <div className="dept-work-name-cell">
              <TechAvatar name={tech.technicianName} index={tIdx} />
              <span className="dept-work-name-text">{tech.technicianName}</span>
            </div>
          </td>
          {STATUS_CONFIG.map((s) => (
            <td key={s.key}>
              <span className="dept-work-badge" style={{ background: `${s.color}18`, color: s.color }}>
                {tech[s.key]}
              </span>
            </td>
          ))}
          <td className="dept-work-total">{tech.totalCount}</td>
        </tr>
      ))}
    </tbody>
  </table>
);

export interface DepartmentWorkAssignmentPanelProps {
  departmentWorkAssignments: DepartmentWorkAssignmentDto[];
  deptWorkView: DeptWorkView;
  onDeptWorkViewChange: (view: DeptWorkView) => void;
}

/** Phân công công việc theo phòng ban: mỗi phòng 1 panel, xem dạng bảng hoặc thanh */
const DepartmentWorkAssignmentPanel: React.FC<DepartmentWorkAssignmentPanelProps> = ({
  departmentWorkAssignments,
  deptWorkView,
  onDeptWorkViewChange,
}) => (
  <Card
    className="list-card"
    style={{ marginBottom: 16 }}
    title={
      <>
        <TeamOutlined /> Phân công công việc theo phòng ban
      </>
    }
    extra={
      <Radio.Group
        value={deptWorkView}
        onChange={(e) => onDeptWorkViewChange(e.target.value)}
        optionType="button"
        buttonStyle="solid"
        size="small"
      >
        <Radio.Button value="table">
          <TableOutlined /> Bảng
        </Radio.Button>
        <Radio.Button value="chart">
          <BarChartOutlined /> Biểu đồ
        </Radio.Button>
      </Radio.Group>
    }
  >
    <div style={{ padding: "0 16px 16px" }}>
      <div style={{ display: "flex", gap: 12, flexWrap: "wrap", marginBottom: 12 }}>
        <Text style={{ fontSize: 12, color: "#8c8c8c" }}>Trạng thái:</Text>
        {STATUS_CONFIG.map((s) => (
          <span key={s.key} style={{ display: "flex", alignItems: "center", gap: 4 }}>
            <span
              style={{ width: 10, height: 10, borderRadius: "50%", background: s.color, display: "inline-block" }}
            />
            <Text style={{ fontSize: 12 }}>{s.fullLabel}</Text>
          </span>
        ))}
      </div>
      <Row gutter={[16, 16]}>
        {departmentWorkAssignments.map((dept) => (
          <Col key={dept.labId} xs={24} lg={12}>
            <div className="dept-work-panel">
              <div className="dept-work-header">
                <Text className="dept-work-header-title">{dept.labName}</Text>
                <span className="dept-work-header-badge">{dept.totalIndicators} mẫu</span>
              </div>
              {dept.technicians.length === 0 ? (
                <Empty
                  description="Không có dữ liệu"
                  image={Empty.PRESENTED_IMAGE_SIMPLE}
                  style={{ margin: "24px 0" }}
                />
              ) : deptWorkView === "chart" ? (
                <TechBars technicians={dept.technicians} />
              ) : (
                <TechTable technicians={dept.technicians} />
              )}
            </div>
          </Col>
        ))}
      </Row>
    </div>
  </Card>
);

export default DepartmentWorkAssignmentPanel;
