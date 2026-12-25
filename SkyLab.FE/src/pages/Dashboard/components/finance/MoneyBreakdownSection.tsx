import React from "react";
import { Button, Card, Empty, Spin } from "antd";
import { formatVnd, MoneyBar, MoneyBreakdownView } from "./utils";

export interface MoneyBreakdownSectionProps {
  loading: boolean;
  view: MoneyBreakdownView;
  selectedSpecimenKey: string | null;
  selectedIndicatorId: string | null;
  periodLabel: string;
  onSelectSpecimen: (key: string | null) => void;
  onSelectIndicator: (id: string | null) => void;
  onClearSelection: () => void;
  onOpenContract: (id: string) => void;
}

const BarList: React.FC<{
  bars: MoneyBar[];
  selectedKey?: string | null;
  emptyText: string;
  onClick: (key: string) => void;
  linkStyle?: boolean;
}> = ({ bars, selectedKey, emptyText, onClick, linkStyle }) =>
  bars.length === 0 ? (
    <div className="money-empty">{emptyText}</div>
  ) : (
    <div className="money-list">
      {bars.map((b) => (
        <button
          key={b.key}
          type="button"
          className={`money-row${selectedKey === b.key ? " active" : ""}`}
          aria-pressed={selectedKey === b.key}
          onClick={() => onClick(b.key)}
        >
          <span className="money-row-label">
            <span className={linkStyle ? "money-row-link" : undefined}>{b.name}</span>
            {b.subName && <small>{b.subName}</small>}
            <i className="money-row-bar" style={{ width: `${b.widthPercent}%` }} />
          </span>
          <span className="money-row-value">
            <b>{formatVnd(b.amount)}</b>
            {b.contractTotal !== undefined && <small>/ {formatVnd(b.contractTotal)}</small>}
          </span>
        </button>
      ))}
    </div>
  );

const MoneyBreakdownSection: React.FC<MoneyBreakdownSectionProps> = ({
  loading,
  view,
  selectedSpecimenKey,
  selectedIndicatorId,
  periodLabel,
  onSelectSpecimen,
  onSelectIndicator,
  onClearSelection,
  onOpenContract,
}) => {
  const hasSelection = !!selectedSpecimenKey || !!selectedIndicatorId;

  return (
    <Card
      className="dashboard-section-card"
      bordered={false}
      title={
        <div className="dashboard-revenue-header">
          <span className="dashboard-revenue-title">Tổng tiền theo nền mẫu, chỉ tiêu và hợp đồng</span>
          <span className="dashboard-revenue-subtitle">
            Hợp đồng nhận trong {periodLabel}. Chọn nền mẫu để xem chỉ tiêu, chọn chỉ tiêu để xem hợp đồng.
          </span>
        </div>
      }
      extra={
        hasSelection && (
          <Button type="link" onClick={onClearSelection}>
            Bỏ chọn, xem tất cả
          </Button>
        )
      }
    >
      <Spin spinning={loading}>
        {view.slices.length === 0 ? (
          <Empty description="Không có hợp đồng trong kỳ" />
        ) : (
          <div className="money-grid">
            <section className="money-col" aria-label="Tổng tiền theo nền mẫu">
              <h3>1. Tổng tiền theo nền mẫu</h3>
              <div className="money-sub">Cả phòng</div>
              <svg className="money-pie" viewBox="0 0 100 100" role="img" aria-label="Biểu đồ tròn tiền theo nền mẫu">
                {view.slices.map((s) => (
                  <path
                    key={s.key}
                    d={s.path}
                    fill={s.color}
                    stroke="#fff"
                    strokeWidth={0.6}
                    opacity={!selectedSpecimenKey || selectedSpecimenKey === s.key ? 1 : 0.3}
                    style={{ cursor: s.selectable ? "pointer" : "default" }}
                    onClick={() =>
                      s.selectable && onSelectSpecimen(selectedSpecimenKey === s.key ? null : s.key)
                    }
                  >
                    <title>{`${s.name}: ${formatVnd(s.amount)}`}</title>
                  </path>
                ))}
              </svg>
              <div className="money-list">
                {view.slices.map((s) => (
                  <button
                    key={s.key}
                    type="button"
                    className={`money-row${selectedSpecimenKey === s.key ? " active" : ""}`}
                    aria-pressed={selectedSpecimenKey === s.key}
                    disabled={!s.selectable}
                    title={s.selectable ? undefined : "Phí dịch vụ khác, không gắn với chỉ tiêu"}
                    onClick={() => onSelectSpecimen(selectedSpecimenKey === s.key ? null : s.key)}
                  >
                    <i className="money-dot" style={{ background: s.color }} />
                    <span className="money-row-label">{s.name}</span>
                    <span className="money-row-value">
                      <b>{formatVnd(s.amount)}</b>
                    </span>
                  </button>
                ))}
              </div>
              <div className="money-total">
                <span>Tổng</span>
                <b>{formatVnd(view.total)}</b>
              </div>
            </section>

            <section className="money-col" aria-label="Tiền theo chỉ tiêu">
              <h3>2. Tiền theo chỉ tiêu</h3>
              <div className="money-sub">{view.specimenLabel}</div>
              <BarList
                bars={view.indicatorBars}
                selectedKey={selectedIndicatorId}
                emptyText="Không có chỉ tiêu tính tiền"
                onClick={(key) => onSelectIndicator(selectedIndicatorId === key ? null : key)}
              />
              <div className="money-total">
                <span>Tổng</span>
                <b>{formatVnd(view.indicatorTotal)}</b>
              </div>
            </section>

            <section className="money-col" aria-label="Tiền theo hợp đồng">
              <h3>3. Tiền theo hợp đồng</h3>
              <div className="money-sub">{view.contractLabel}</div>
              <BarList
                bars={view.contractBars}
                emptyText="Không có hợp đồng"
                onClick={onOpenContract}
                linkStyle
              />
              <div className="money-total">
                <span>Tổng</span>
                <b>{formatVnd(view.contractTotal)}</b>
              </div>
            </section>
          </div>
        )}
      </Spin>
    </Card>
  );
};

export default MoneyBreakdownSection;
