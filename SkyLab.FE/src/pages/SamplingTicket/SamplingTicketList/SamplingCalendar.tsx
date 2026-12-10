import React from "react";
import { Button, Empty, Radio, Spin } from "antd";
import dayjs, { Dayjs } from "dayjs";
import { LeftOutlined, RightOutlined } from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketListItemDto } from "../../../types/samplingTicket";
import { DISPLAY_STATUS_META } from "../shared/utils";
import {
  CalendarMode,
  WEEKDAY_LABELS,
  calendarRange,
  rangeLabel,
  sameDay,
  weekdayName,
} from "./utils";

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

const MAX_IN_CELL = 2;

const LEGEND: SamplingTicketDisplayStatus[] = [
  SamplingTicketDisplayStatus.PendingApproval,
  SamplingTicketDisplayStatus.Overdue,
  SamplingTicketDisplayStatus.NotSampled,
  SamplingTicketDisplayStatus.Sampled,
  SamplingTicketDisplayStatus.Rejected,
];

const MODE_OPTIONS = [
  { label: "Ngày", value: "day" as CalendarMode },
  { label: "Tuần", value: "week" as CalendarMode },
  { label: "Tháng", value: "month" as CalendarMode },
];

const isLate = (s: SamplingTicketDisplayStatus) => s === SamplingTicketDisplayStatus.Overdue;

/** Ô sự kiện: nền nhạt theo trạng thái, riêng trễ hạn nền đỏ đậm chữ trắng (theo mock) */
const solidStyle = (s: SamplingTicketDisplayStatus): React.CSSProperties => {
  if (isLate(s)) return { background: "#cf1322", borderColor: "#cf1322", color: "#fff" };
  const m = DISPLAY_STATUS_META[s];
  return { background: m.background, borderColor: m.border, color: "rgba(0,0,0,.85)" };
};

/** Khung dòng ở chế độ Ngày: luôn nền nhạt */
const lightStyle = (s: SamplingTicketDisplayStatus): React.CSSProperties => {
  const m = DISPLAY_STATUS_META[s];
  return { background: m.background, borderColor: m.border };
};

const badgeText = (e: SamplingTicketListItemDto) =>
  DISPLAY_STATUS_META[e.displayStatus].label +
  (isLate(e.displayStatus) && e.overdueDays > 0 ? ` ${e.overdueDays} ngày` : "");

const StatusBadge: React.FC<{ e: SamplingTicketListItemDto }> = ({ e }) => {
  const m = DISPLAY_STATUS_META[e.displayStatus];
  const style: React.CSSProperties = isLate(e.displayStatus)
    ? { background: "#cf1322", borderColor: "#cf1322", color: "#fff", fontWeight: 500 }
    : { background: m.background, borderColor: m.border, color: m.color };
  return (
    <span className="sampling-cal-badge" style={style}>
      {badgeText(e)}
    </span>
  );
};

const eventTitle = (e: SamplingTicketListItemDto) =>
  [e.ticketNumber, e.testRequestCode, e.customerName, badgeText(e)].filter(Boolean).join(" · ");

type EventProps = { e: SamplingTicketListItemDto; onClick: (e: SamplingTicketListItemDto) => void };

/** Sự kiện trong ô lịch tháng */
const MonthEvent: React.FC<EventProps> = ({ e, onClick }) => (
  <button
    type="button"
    className="sampling-cal-event"
    style={solidStyle(e.displayStatus)}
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

/** Thẻ sự kiện ở lịch tuần */
const WeekEvent: React.FC<EventProps> = ({ e, onClick }) => (
  <button
    type="button"
    className="sampling-cal-event is-week"
    style={solidStyle(e.displayStatus)}
    title={eventTitle(e)}
    onClick={() => onClick(e)}
  >
    <div className="ptn">{e.testRequestCode || e.ticketNumber}</div>
    <div className="customer">{e.customerName || "—"}</div>
    <div>
      <StatusBadge e={e} />
    </div>
  </button>
);

/** Dòng phiếu ở lịch ngày */
const DayRow: React.FC<EventProps> = ({ e, onClick }) => (
  <button
    type="button"
    className="sampling-cal-dayrow"
    style={lightStyle(e.displayStatus)}
    title={eventTitle(e)}
    onClick={() => onClick(e)}
  >
    <div className="main">
      <div className="ptn">{e.testRequestCode || "—"}</div>
      <div>{e.customerName || "—"}</div>
    </div>
    <div className="meta">
      <div>
        Số phiếu lấy mẫu: <span>{e.ticketNumber}</span>
      </div>
      <div>
        Người lấy mẫu: <span>{e.samplerName || "—"}</span>
      </div>
      <div>
        Đã lấy: <span>{e.takenSamples}/{e.totalSamples} mẫu</span>
      </div>
    </div>
    <div>
      <StatusBadge e={e} />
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
      <Radio.Group
        className="sampling-cal-modes"
        value={mode}
        onChange={(e) => onModeChange(e.target.value as CalendarMode)}
        options={MODE_OPTIONS}
        optionType="button"
        buttonStyle="solid"
      />
      <div className="sampling-cal-nav">
        <Button icon={<LeftOutlined />} onClick={onPrev} aria-label="Trước" title="Trước" />
        <span className="sampling-cal-range">{rangeLabel(mode, anchor)}</span>
        <Button icon={<RightOutlined />} onClick={onNext} aria-label="Sau" title="Sau" />
        <Button color="primary" variant="outlined" onClick={onToday}>
          Hôm nay
        </Button>
      </div>
      {!isMobile && (
        <span className="sampling-cal-today-chip">
          <span className="dot" />
          Hôm nay: {weekdayName(today)}, {today.format("DD/MM/YYYY")}
        </span>
      )}
      <div className="sampling-cal-legend">
        {LEGEND.map((s) => (
          <span key={s}>
            <span className="sampling-cal-legend-box" style={solidStyle(s)} />
            {DISPLAY_STATUS_META[s].label}
          </span>
        ))}
      </div>
    </div>
  );

  let body: React.ReactNode;
  if (mode === "month" && !isMobile) {
    const days = Array.from({ length: 42 }, (_, i) => from.add(i, "day"));
    body = (
      <div className="sampling-cal-frame">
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
                  <span className="num">{d.date()}</span>
                  {isToday && <span className="sampling-cal-today-label">Hôm nay</span>}
                </div>
                {list.slice(0, MAX_IN_CELL).map((e) => (
                  <MonthEvent key={e.id} e={e} onClick={onEventClick} />
                ))}
                {list.length > MAX_IN_CELL && (
                  <span className="sampling-cal-more">+{list.length - MAX_IN_CELL} phiếu khác</span>
                )}
              </div>
            );
          })}
        </div>
      </div>
    );
  } else if (mode === "week" || (mode === "month" && isMobile)) {
    // Tuần: 7 cột; tháng trên mobile: danh sách các ngày có phiếu
    const count = mode === "week" ? 7 : anchor.daysInMonth();
    const start = mode === "week" ? from : anchor.startOf("month");
    const days = Array.from({ length: count }, (_, i) => start.add(i, "day")).filter(
      (d) => !(isMobile && mode === "month") || eventsOf(d).length > 0
    );
    body =
      days.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có phiếu nào trong tháng này" />
      ) : (
        <div className="sampling-cal-frame">
          <div className={`sampling-cal-week${isMobile ? " is-single" : ""}`}>
            {days.map((d) => {
              const list = eventsOf(d);
              const isToday = d.isSame(today, "day");
              return (
                <div key={d.format("YYYY-MM-DD")} className={`sampling-cal-col${isToday ? " is-today" : ""}`}>
                  <button type="button" className="sampling-cal-col-head" onClick={() => onOpenDay(d)}>
                    <span className="wd">{WEEKDAY_LABELS[(d.day() + 6) % 7]}</span>
                    <span>{d.format("DD/MM")}</span>
                  </button>
                  <div className="sampling-cal-col-body">
                    {list.length === 0 ? (
                      <span className="sampling-cal-empty">Không có phiếu</span>
                    ) : (
                      list.map((e) => <WeekEvent key={e.id} e={e} onClick={onEventClick} />)
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      );
  } else {
    const list = eventsOf(anchor);
    body = (
      <div className="sampling-cal-dayframe">
        {anchor.isSame(today, "day") && <span className="sampling-cal-today-pill">Hôm nay</span>}
        {list.length === 0 ? (
          <div className="sampling-cal-day-empty">Không có phiếu nào trong ngày này</div>
        ) : (
          list.map((e) => <DayRow key={e.id} e={e} onClick={onEventClick} />)
        )}
      </div>
    );
  }

  return (
    <div className="sampling-cal">
      {toolbar}
      <Spin spinning={loading}>{body}</Spin>
    </div>
  );
};

export default React.memo(SamplingCalendar);
