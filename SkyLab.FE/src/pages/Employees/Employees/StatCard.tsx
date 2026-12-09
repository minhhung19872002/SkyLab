import React from "react";
import { Card, Typography } from "antd";
import Icon from "../../../components/common/Icon";

const { Text } = Typography;

export interface StatCardProps {
  title: string;
  value: number;
  icon: string;
  /** Lớp màu của icon trong Dashboard.css (contract, green, red, purple, orange...) */
  iconTone: string;
  /** Màu chữ số; bỏ trống dùng màu mặc định */
  valueColor?: string;
}

const StatCard: React.FC<StatCardProps> = ({ title, value, icon, iconTone, valueColor }) => (
  <Card className="dashboard-stat-card" variant="borderless">
    <div className="dashboard-stat-content">
      <div className="dashboard-stat-info">
        <Text className="dashboard-stat-title">{title}</Text>
        <div
          className="dashboard-stat-value"
          style={
            valueColor
              ? {
                  background: valueColor,
                  WebkitBackgroundClip: "text",
                  WebkitTextFillColor: "transparent",
                  backgroundClip: "text",
                }
              : undefined
          }
        >
          {value}
        </div>
      </div>
      <div className={`dashboard-stat-icon ${iconTone}`}>
        <Icon name={icon} />
      </div>
    </div>
  </Card>
);

export default StatCard;
