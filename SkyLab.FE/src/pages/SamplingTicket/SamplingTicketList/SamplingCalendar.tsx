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
  SamplingTicketDisplayStatus.NotSampled,
  SamplingTicketDisplayStatus.Overdue,
  SamplingTicketDisplayStatus.Sampled,
  SamplingTicketDisplayStatus.Rejected,
];

const MODE_OPTIONS = [
  { label: "Ngày", value: "day" as CalendarMode },
  { label: "Tuần", value: "week" as CalendarMode },
  { label: "Tháng", value: "month" as CalendarMode },
];

const eventStyle = (s: SamplingTicketDisplayStatus): React.CSSProperties => {
  const meta = DISPLAY_STATUS_META[s];
  return { background: meta.background, borderLeftColor: meta.statColor, color: meta.color };
};

const eventTitle = (e: SamplingTicketListItemDto) =>
  [e.ticketNumber, e.testRequestCode, e.customerName].filter(Boolean).join(" · ");

const EventChip: React.FC<{ e: SamplingTicketListItemDto; onClick: (e: SamplingTicketListItemDto) => void }> = ({
  e,
  onClick,
}) => (
  <button
    type="button"
    className="sampling-cal-event"
    style={eventStyle(e.displayStatus)}
    title={eventTitle(e)}
    onClick={(ev) => {
      ev.stopPropagation();
      onClick(e);
    }}
  >
    <div className="ptn">{e.testRequestCode || e.ticketNumber}</div>
    <div className="customer">{e.customerName || "—"}</div>
  </button>
);

const DayCard: React.FC<{ e: SamplingTicketListItemDto; onClick: (e: SamplingTicketListItemDto) => void }> = ({
  e,
  onClick,
}) => (
  <button
    type="button"
    className="sampling-cal-event is-card"
    style={eventStyle(e.displayStatus)}
    title={eventTitle(e)}
    onClick={() => onClick(e)}
  >
    <div style={{ display: "flex", justifyContent: "space-between", gap: 8, alignItems: "flex-start" }}>
      <div style={{ minWidth: 0 }}>
        <div className="ptn">{e.testRequestCode || "—"}</div>
        <div className="customer" style={{ color: "rgba(0,0,0,.85)" }}>
          {e.customerName || "—"}
        </div>
      </div>
      <SamplingStatusTag status={e.displayStatus} size="small" />
    </div>
    <div className="meta">
      <span>Số phiếu lấy mẫu: {e.ticketNumber}</span>
      <span>Người lấy mẫu: {e.samplerName || "—"}</span>
      <span>
        Đã lấy: {e.takenSamples}/{e.totalSamples} mẫu
      </span>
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

  const toolbar = (
    <div className="sampling-cal-toolbar">
      <Space wrap>
        <Segmented<CalendarMode> value={mode} onChange={onModeChange} options={MODE_OPTIONS} />
        <Space.Compact>
          <Button icon={<LeftOutlined />} onClick={onPrev} aria-label="Trước" title="Trước" />
          <Button onClick={onToday}>Hôm nay</Button>
          <Button icon={<RightOutlined />} onClick={onNext} aria-label="Sau" title="Sau" />
        </Space.Compact>
        <span className="sampling-cal-range">{rangeLabel(mode, anchor)}</span>
      </Space>
      {!isMobile && (
        <Text type="secondary">
          Hôm nay: {weekdayName(today)}, {today.format("DD/MM/YYYY")}
        </Text>
      )}
    </div>
  );

  const legend = (
    <div className="sampling-cal-legend">
      {LEGEND.map((s) => (
        <span key={s}>
          <span className="sampling-cal-legend-dot" style={{ background: DISPLAY_STATUS_META[s].statColor }} />
          {DISPLAY_STATUS_META[s].label}
        </span>
      ))}
    </div>
  );

  let body: React.ReactNode;
  if (mode === "month" && !isMobile) {
    const days = Array.from({ length: 42 }, (_, i) => from.add(i, "day"));
    body = (
      <div className="sampling-cal-grid">
        {WEEKDAY_LABELS.map((w) => (
          <div key={w} className="sampling-cal-head">
            {w}
          </div>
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
              title="Xem lịch ngày này"
            >
              <div className="sampling-cal-day-head">
                <span style={{ fontWeight: isToday ? 600 : 400 }}>{d.date()}</span>
                {isToday && <span className="sampling-cal-today-label">Hôm nay</span>}
              </div>
              {list.slice(0, MAX_IN_CELL).map((e) => (
                <EventChip key={e.id} e={e} onClick={onEventClick} />
              ))}
              {list.length > MAX_IN_CELL && (
                <span className="sampling-cal-more">+{list.length - MAX_IN_CELL} phiếu khác</span>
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
    const days = Array.from({ length: count }, (_, i) => start.add(i, "day")).filter(
      // tháng trên mobile: chỉ hiện ngày có phiếu
      (d) => !(isMobile && mode === "month") || eventsOf(d).length > 0
    );
    body =
      days.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có phiếu nào trong tháng này" />
      ) : (
        <div className={`sampling-cal-days${isMobile ? " is-single" : ""}`}>
          {days.map((d) => {
            const list = eventsOf(d);
            const isToday = d.isSame(today, "day");
            return (
              <div key={d.format("YYYY-MM-DD")} className={`sampling-cal-day${isToday ? " is-today" : ""}`}>
                <button type="button" className="sampling-cal-day-link" onClick={() => onOpenDay(d)}>
                  {weekdayName(d)} {d.format("DD/MM")}
                  {isToday && (
                    <span className="sampling-cal-today-label" style={{ marginLeft: 6 }}>
                      Hôm nay
                    </span>
                  )}
                </button>
                {list.length === 0 ? (
                  <div>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                      Không có phiếu
                    </Text>
                  </div>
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
    body =
      list.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có phiếu nào trong ngày này" />
      ) : (
        <div>
          {list.map((e) => (
            <DayCard key={e.id} e={e} onClick={onEventClick} />
          ))}
        </div>
      );
  }

  return (
    <div>
      {toolbar}
      {legend}
      <Spin spinning={loading}>{body}</Spin>
    </div>
  );
};

export default React.memo(SamplingCalendar);
