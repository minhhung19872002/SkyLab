import React from "react";
import { Button, Empty, Segmented, Space, Spin, Typography } from "antd";
import dayjs, { Dayjs } from "dayjs";
import { LeftOutlined, RightOutlined } from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketListItemDto } from "../../../types/samplingTicket";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import { DISPLAY_STATUS_META } from "../shared/utils";
import {
  CalendarMode,
  WEEKDAY_LABELS,
  calendarRange,
  rangeLabel,
  sameDay,
  weekdayName,
} from "./utils";

const { Text } = Typography;

export interface SamplingCalendarProps {
  mode: CalendarMode;
  anchor: Dayjs;
  events: SamplingTicketListItemDto[];
  loading: boolean;
  isMobile: boolean;
  onModeChange: (m: CalendarMode) => void;
  onPrev: () => void;
  onNext: () => void;
  onToday: () => void;
  onOpenDay: (d: Dayjs) => void;
  onEventClick: (e: SamplingTicketListItemDto) => void;
}

const MAX_IN_CELL = 3;

const LEGEND: SamplingTicketDisplayStatus[] = [
  SamplingTicketDisplayStatus.PendingApproval,
  SamplingTicketDisplayStatus.Overdue,
  SamplingTicketDisplayStatus.NotSampled,
  SamplingTicketDisplayStatus.Sampled,
];

const eventStyle = (s: SamplingTicketDisplayStatus): React.CSSProperties => {
  const meta = DISPLAY_STATUS_META[s];
  return meta.strong
    ? { background: "#fff1f0", borderLeftColor: meta.background, color: meta.background }
    : { background: meta.background, borderLeftColor: meta.color, color: meta.color };
};

const EventChip: React.FC<{ e: SamplingTicketListItemDto; onClick: (e: SamplingTicketListItemDto) => void }> = ({ e, onClick }) => (
  <button
    type="button"
    className="sampling-cal-event"
    style={eventStyle(e.displayStatus)}
    title={`${e.ticketNumber} · ${e.testRequestCode} · ${e.customerName}`}
    onClick={(ev) => { ev.stopPropagation(); onClick(e); }}
  >
    <div className="ptn">{e.testRequestCode || e.ticketNumber}</div>
    <div className="customer">{e.customerName}</div>
  </button>
);

const DayCard: React.FC<{ e: SamplingTicketListItemDto; onClick: (e: SamplingTicketListItemDto) => void }> = ({ e, onClick }) => (
  <button
    type="button"
    className="sampling-cal-event"
    style={{ ...eventStyle(e.displayStatus), padding: "10px 12px", marginTop: 8 }}
    onClick={() => onClick(e)}
  >
    <div style={{ display: "flex", justifyContent: "space-between", gap: 8, alignItems: "flex-start" }}>
      <div style={{ minWidth: 0 }}>
        <div className="ptn" style={{ fontSize: 14 }}>{e.testRequestCode || "—"}</div>
        <div className="customer" style={{ color: "rgba(0,0,0,.85)" }}>{e.customerName}</div>
      </div>
      <SamplingStatusTag status={e.displayStatus} size="small" />
    </div>
    <div style={{ marginTop: 6, color: "rgba(0,0,0,.65)", display: "flex", flexWrap: "wrap", columnGap: 16 }}>
      <span>Số phiếu lấy mẫu: {e.ticketNumber}</span>
      <span>Người lấy mẫu: {e.samplerName || "—"}</span>
      <span>{e.takenSamples}/{e.totalSamples} mẫu</span>
    </div>
  </button>
);

const SamplingCalendar: React.FC<SamplingCalendarProps> = ({
  mode,
  anchor,
  events,
  loading,
  isMobile,
  onModeChange,
  onPrev,
  onNext,
  onToday,
  onOpenDay,
  onEventClick,
}) => {
  const today = dayjs();
  const [from] = calendarRange(mode, anchor);
  const eventsOf = (d: Dayjs) => events.filter((e) => sameDay(e.appointmentDate, d));

  const header = (
    <div style={{ display: "flex", flexWrap: "wrap", gap: 12, alignItems: "center", justifyContent: "space-between", marginBottom: 12 }}>
      <Space wrap>
        <Segmented<CalendarMode>
          value={mode}
          onChange={onModeChange}
          options={[
            { label: "Ngày", value: "day" },
            { label: "Tuần", value: "week" },
            { label: "Tháng", value: "month" },
          ]}
        />
        <Button icon={<LeftOutlined />} onClick={onPrev} aria-label="Trước" />
        <Text strong style={{ minWidth: 150, display: "inline-block", textAlign: "center" }}>
          {rangeLabel(mode, anchor)}
        </Text>
        <Button icon={<RightOutlined />} onClick={onNext} aria-label="Sau" />
        <Button onClick={onToday}>Hôm nay</Button>
      </Space>
      <Text type="secondary">Hôm nay: {weekdayName(today)}, {today.format("DD/MM/YYYY")}</Text>
    </div>
  );

  const legend = (
    <Space wrap size={16} style={{ marginBottom: 12 }}>
      {LEGEND.map((s) => {
        const st = eventStyle(s);
        return (
          <span key={s} style={{ display: "inline-flex", alignItems: "center", gap: 6 }}>
            <span style={{ width: 12, height: 12, borderRadius: 3, background: st.borderLeftColor as string }} />
            {DISPLAY_STATUS_META[s].label}
          </span>
        );
      })}
    </Space>
  );

  let body: React.ReactNode;
  if (mode === "month" && !isMobile) {
    const days = Array.from({ length: 42 }, (_, i) => from.add(i, "day"));
    body = (
      <div className="sampling-cal-grid">
        {WEEKDAY_LABELS.map((w) => (
          <div key={w} className="sampling-cal-head">{w}</div>
        ))}
        {days.map((d) => {
          const list = eventsOf(d);
          const isToday = d.isSame(today, "day");
          const outside = d.month() !== anchor.month();
          return (
            <div
              key={d.format("YYYY-MM-DD")}
              className={`sampling-cal-cell${outside ? " is-outside" : ""}${isToday ? " is-today" : ""}`}
              onClick={() => onOpenDay(d)}
            >
              <div style={{ display: "flex", justifyContent: "space-between" }}>
                <span style={{ fontWeight: isToday ? 600 : 400 }}>{d.date()}</span>
                {isToday && <Text style={{ fontSize: 12, color: "#096dd9" }}>Hôm nay</Text>}
              </div>
              {list.slice(0, MAX_IN_CELL).map((e) => (
                <EventChip key={e.id} e={e} onClick={onEventClick} />
              ))}
              {list.length > MAX_IN_CELL && (
                <Button type="link" size="small" style={{ padding: 0, height: 20, fontSize: 12 }}>
                  +{list.length - MAX_IN_CELL} phiếu khác
                </Button>
              )}
            </div>
          );
        })}
      </div>
    );
  } else if (mode === "week" || (mode === "month" && isMobile)) {
    // Tuần (và tháng trên mobile): danh sách theo từng ngày
    const count = mode === "week" ? 7 : anchor.daysInMonth();
    const start = mode === "week" ? from : anchor.startOf("month");
    const days = Array.from({ length: count }, (_, i) => start.add(i, "day"));
    body = (
      <div style={{ display: "grid", gridTemplateColumns: isMobile ? "1fr" : "repeat(7, minmax(0, 1fr))", gap: 8 }}>
        {days.map((d) => {
          const list = eventsOf(d);
          if (isMobile && mode === "month" && list.length === 0) return null;
          const isToday = d.isSame(today, "day");
          return (
            <div
              key={d.format("YYYY-MM-DD")}
              style={{
                border: "1px solid #f0f0f0",
                borderRadius: 8,
                padding: 8,
                background: isToday ? "#e6f4ff" : "#fff",
                minHeight: isMobile ? undefined : 200,
              }}
            >
              <button
                type="button"
                onClick={() => onOpenDay(d)}
                style={{ border: 0, background: "none", padding: 0, cursor: "pointer", fontFamily: "inherit", fontWeight: 500 }}
              >
                {weekdayName(d)} {d.format("DD/MM")}
                {isToday && <Text style={{ fontSize: 12, color: "#096dd9", marginLeft: 6 }}>Hôm nay</Text>}
              </button>
              {list.length === 0 ? (
                <div><Text type="secondary" style={{ fontSize: 12 }}>Không có phiếu</Text></div>
              ) : (
                list.map((e) => <EventChip key={e.id} e={e} onClick={onEventClick} />)
              )}
            </div>
          );
        })}
      </div>
    );
  } else {
    const list = eventsOf(anchor);
    body = list.length === 0 ? (
      <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có phiếu nào trong ngày này" />
    ) : (
      <div>{list.map((e) => <DayCard key={e.id} e={e} onClick={onEventClick} />)}</div>
    );
  }

  return (
    <div>
      {header}
      {legend}
      <Spin spinning={loading}>{body}</Spin>
    </div>
  );
};

export default React.memo(SamplingCalendar);
