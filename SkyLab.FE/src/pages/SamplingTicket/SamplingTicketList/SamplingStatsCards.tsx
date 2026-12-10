import React from "react";
import Icon, { BarChartOutlined, DownOutlined } from "../../../components/common/Icon";
import { SamplingTicketStatsDto } from "../../../types/samplingTicket";
import { DISPLAY_STATUS_META, STATUS_FILTERS, countOf } from "../shared/utils";

export interface SamplingStatsCardsProps {
  stats: SamplingTicketStatsDto | null;
  activeKey: string;
  open: boolean;
  onToggle: () => void;
  onSelect: (key: string) => void;
}

const ALL_TONE = { icon: "clipboard-data", iconBg: "#096dd9", iconColor: "#fff", valueColor: "#096dd9" };

const toneOf = (key: string) => {
  const f = STATUS_FILTERS.find((x) => x.key === key);
  if (!f || f.status === undefined) return ALL_TONE;
  const meta = DISPLAY_STATUS_META[f.status];
  return { icon: meta.icon, iconBg: meta.background, iconColor: meta.color, valueColor: meta.color };
};

/** Thống kê yêu cầu lấy mẫu (theo mock BA): thanh tiêu đề thu gọn/mở rộng + thẻ bấm để lọc */
const SamplingStatsCards: React.FC<SamplingStatsCardsProps> = ({ stats, activeKey, open, onToggle, onSelect }) => {
  const filters = STATUS_FILTERS.filter((f) => f.key !== "tuchoi" || (stats?.rejected ?? 0) > 0);
  return (
    <div className="sampling-stats">
      <div className="sampling-stats-bar">
        <span className="sampling-stats-title">
          <BarChartOutlined />
          <span>Thống kê yêu cầu lấy mẫu</span>
        </span>
        {!open && (
          <div className="sampling-stats-inline">
            {filters.map((f) => (
              <button
                key={f.key}
                type="button"
                className={activeKey === f.key ? "is-active" : undefined}
                aria-pressed={activeKey === f.key}
                onClick={() => onSelect(f.key)}
              >
                {f.label} <b style={{ color: toneOf(f.key).valueColor }}>{countOf(stats, f.key)}</b>
              </button>
            ))}
          </div>
        )}
        <button type="button" className="sampling-stats-toggle" aria-expanded={open} onClick={onToggle}>
          {open ? "Thu gọn" : "Mở rộng"}
          <DownOutlined rotate={open ? 180 : 0} />
        </button>
      </div>
      {open && (
        <div className="sampling-stats-cards">
          {filters.map((f) => {
            const tone = toneOf(f.key);
            const active = activeKey === f.key;
            return (
              <button
                key={f.key}
                type="button"
                className={`sampling-stat-card${active ? " is-active" : ""}`}
                aria-pressed={active}
                onClick={() => onSelect(f.key)}
              >
                <span className="sampling-stat-head">
                  <span className="sampling-stat-label">{f.label}</span>
                  <span className="sampling-stat-icon" style={{ background: tone.iconBg, color: tone.iconColor }}>
                    <Icon name={tone.icon} />
                  </span>
                </span>
                <span className="sampling-stat-value" style={{ color: tone.valueColor }}>
                  {countOf(stats, f.key)}
                </span>
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
};

export default React.memo(SamplingStatsCards);
