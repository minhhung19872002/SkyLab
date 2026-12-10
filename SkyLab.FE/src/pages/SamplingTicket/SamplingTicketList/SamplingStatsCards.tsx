import React from "react";
import { Button, Typography } from "antd";
import { DownOutlined, UpOutlined } from "../../../components/common/Icon";
import { SamplingTicketStatsDto } from "../../../types/samplingTicket";
import { DISPLAY_STATUS_META, STATUS_FILTERS } from "../shared/utils";

const { Text } = Typography;

export interface SamplingStatsCardsProps {
  stats: SamplingTicketStatsDto | null;
  open: boolean;
  activeKey: string;
  onToggle: () => void;
  onSelect: (key: string) => void;
}

const countOf = (stats: SamplingTicketStatsDto | null, key: string) => {
  if (!stats) return 0;
  switch (key) {
    case "cho": return stats.pendingApproval;
    case "tre": return stats.overdue;
    case "chua": return stats.notSampled;
    case "xong": return stats.sampled;
    case "tuchoi": return stats.rejected;
    default: return stats.total;
  }
};

const valueColor = (key: string) => {
  const f = STATUS_FILTERS.find((x) => x.key === key);
  if (!f || f.status === undefined) return "#096dd9";
  const meta = DISPLAY_STATUS_META[f.status];
  // Trễ hạn: tag đỏ đặc → số dùng màu nền
  return meta.strong ? meta.background : meta.color;
};

/** "Thống kê yêu cầu lấy mẫu": bấm thẻ để lọc theo trạng thái */
const SamplingStatsCards: React.FC<SamplingStatsCardsProps> = ({ stats, open, activeKey, onToggle, onSelect }) => {
  const filters = STATUS_FILTERS.filter((f) => f.key !== "tuchoi" || (stats?.rejected ?? 0) > 0);
  return (
    <div style={{ marginBottom: 16 }}>
      <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginBottom: 8 }}>
        <Text strong style={{ fontSize: 15 }}>Thống kê yêu cầu lấy mẫu</Text>
        <Button type="link" size="small" onClick={onToggle} icon={open ? <UpOutlined /> : <DownOutlined />}>
          {open ? "Thu gọn" : "Mở rộng"}
        </Button>
      </div>
      {open ? (
        <div style={{ display: "flex", flexWrap: "wrap", gap: 12 }}>
          {filters.map((f) => {
            const active = activeKey === f.key;
            const color = valueColor(f.key);
            return (
              <button
                key={f.key}
                type="button"
                className="sampling-stat-card"
                aria-pressed={active}
                style={active ? { borderColor: color } : undefined}
                onClick={() => onSelect(f.key)}
              >
                <div className="label">{f.label}</div>
                <div className="value" style={{ color }}>{countOf(stats, f.key)}</div>
              </button>
            );
          })}
        </div>
      ) : (
        <div className="sampling-chip-row">
          {filters.map((f) => (
            <button
              key={f.key}
              type="button"
              className={`sampling-chip${activeKey === f.key ? " is-active" : ""}`}
              onClick={() => onSelect(f.key)}
            >
              {f.label} {countOf(stats, f.key)}
            </button>
          ))}
        </div>
      )}
    </div>
  );
};

export { countOf };
export default React.memo(SamplingStatsCards);
