import React from "react";
import { Card, Col, Row, Statistic } from "antd";
import { HistoryOutlined } from "../../../components/common/Icon";
import type { AuditLogStatisticsDto } from "../../../services/auditLogService";

export interface AuditLogStatsCardsProps {
  /** Thống kê theo chi nhánh đang chọn ("Tất cả chi nhánh" = toàn hệ thống) */
  stats: AuditLogStatisticsDto | null;
  loading: boolean;
}

const ITEMS: { key: keyof AuditLogStatisticsDto; title: string; color?: string; icon?: boolean }[] = [
  { key: "total", title: "Tổng lịch sử", icon: true },
  { key: "today", title: "Hôm nay", color: "#1890ff" },
  { key: "gets", title: "GET", color: "#1890ff" },
  { key: "posts", title: "POST", color: "#52c41a" },
  { key: "puts", title: "PUT", color: "#fa8c16" },
  { key: "deletes", title: "DELETE", color: "#ff4d4f" },
];

const AuditLogStatsCards: React.FC<AuditLogStatsCardsProps> = ({ stats, loading }) => (
  <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
    {ITEMS.map((item) => (
      <Col key={item.key} xs={12} sm={8} md={4}>
        <Card>
          <Statistic
            title={item.title}
            value={stats?.[item.key] ?? 0}
            loading={loading && !stats}
            prefix={item.icon ? <HistoryOutlined /> : undefined}
            styles={item.color ? { content: { color: item.color } } : undefined}
          />
        </Card>
      </Col>
    ))}
  </Row>
);

export default AuditLogStatsCards;
