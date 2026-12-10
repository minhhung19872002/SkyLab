import React from "react";
import { Card, Typography } from "antd";
import Icon from "../../../components/common/Icon";
import { SamplingTicketStatsDto } from "../../../types/samplingTicket";
import "../../Dashboard/Dashboard.css";
import { DISPLAY_STATUS_META, STATUS_FILTERS, countOf } from "../shared/utils";

const { Text } = Typography;

export interface SamplingStatsCardsProps {
  stats: SamplingTicketStatsDto | null;
  activeKey: string;
  onSelect: (key: string) => void;
}

const cardMeta = (key: string) => {
  const f = STATUS_FILTERS.find((x) => x.key === key);
  if (!f || f.status === undefined) {
    return { icon: "clipboard-data", iconTone: "contract", statColor: undefined as string | undefined };
  }
  const meta = DISPLAY_STATUS_META[f.status];
  return { icon: meta.icon, iconTone: meta.iconTone, statColor: meta.statColor };
};

/** Thẻ thống kê yêu cầu lấy mẫu (kiểu thẻ Dashboard) — bấm thẻ để lọc theo trạng thái */
const SamplingStatsCards: React.FC<SamplingStatsCardsProps> = ({ stats, activeKey, onSelect }) => {
  const filters = STATUS_FILTERS.filter((f) => f.key !== "tuchoi" || (stats?.rejected ?? 0) > 0);
  return (
    <div className={`dashboard-stats-grid sampling-stats-grid cols-${filters.length}`}>
      {filters.map((f) => {
        const active = activeKey === f.key;
        const { icon, iconTone, statColor } = cardMeta(f.key);
        return (
          <Card
            key={f.key}
            variant="borderless"
            className={`dashboard-stat-card sampling-stat-clickable${active ? " is-active" : ""}`}
            role="button"
            tabIndex={0}
            aria-pressed={active}
            onClick={() => onSelect(f.key)}
            onKeyDown={(e) => {
              if (e.key === "Enter" || e.key === " ") {
                e.preventDefault();
                onSelect(f.key);
              }
            }}
          >
            <div className="dashboard-stat-content">
              <div className="dashboard-stat-info">
                <Text className="dashboard-stat-title">{f.key === "all" ? "Tổng yêu cầu" : f.label}</Text>
                <div
                  className="dashboard-stat-value"
                  style={
                    statColor
                      ? {
                          background: statColor,
                          WebkitBackgroundClip: "text",
                          WebkitTextFillColor: "transparent",
                          backgroundClip: "text",
                        }
                      : undefined
                  }
                >
                  {countOf(stats, f.key)}
                </div>
              </div>
              <div className={`dashboard-stat-icon ${iconTone}`}>
                <Icon name={icon} />
              </div>
            </div>
          </Card>
        );
      })}
    </div>
  );
};

export default React.memo(SamplingStatsCards);
