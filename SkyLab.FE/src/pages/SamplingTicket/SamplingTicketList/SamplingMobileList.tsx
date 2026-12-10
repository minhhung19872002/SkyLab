import React from "react";
import { Button, Empty, Input, Spin } from "antd";
import dayjs from "dayjs";
import { ClockCircleOutlined, EnvironmentOutlined } from "../../../components/common/Icon";
import {
  SamplingTicketDisplayStatus,
  SamplingTicketListItemDto,
  SamplingTicketStatsDto,
} from "../../../types/samplingTicket";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import { STATUS_FILTERS, countOf } from "../shared/utils";

export interface SamplingMobileListProps {
  data: SamplingTicketListItemDto[];
  total: number;
  loading: boolean;
  stats: SamplingTicketStatsDto | null;
  activeKey: string;
  searchInput: string;
  hasMore: boolean;
  onSearchInputChange: (v: string) => void;
  onSearch: () => void;
  onSelectStatus: (key: string) => void;
  onLoadMore: () => void;
  onOpen: (row: SamplingTicketListItemDto) => void;
}

/** Giờ hẹn chỉ hiện khi có giờ cụ thể (ngày hẹn nhập không giờ thì 00:00) */
const fmtAppointment = (v: string) => {
  const d = dayjs(v);
  return d.hour() || d.minute() ? d.format("HH:mm · DD/MM/YYYY") : d.format("DD/MM/YYYY");
};

const metaLine = (r: SamplingTicketListItemDto): React.ReactNode => {
  const count = `${r.takenSamples > 0 ? `${r.takenSamples}/` : ""}${r.totalSamples} mẫu`;
  switch (r.displayStatus) {
    case SamplingTicketDisplayStatus.Overdue:
      return (
        <>
          <b className="stc-overdue">Trễ {r.overdueDays} ngày</b> · Hẹn {fmtAppointment(r.appointmentDate)} · {count}
        </>
      );
    case SamplingTicketDisplayStatus.Sampled: {
      const at = r.completedAt || r.firstTakenAt;
      return `${at ? `Lấy lúc ${dayjs(at).format("HH:mm · DD/MM/YYYY")} · ` : ""}${r.takenSamples}/${r.totalSamples} mẫu`;
    }
    case SamplingTicketDisplayStatus.PendingApproval:
      return `Dự kiến ${fmtAppointment(r.appointmentDate)} · ${r.totalSamples} mẫu`;
    default:
      return `Hẹn ${fmtAppointment(r.appointmentDate)} · ${count}`;
  }
};

const note = (r: SamplingTicketListItemDto) => {
  if (r.displayStatus === SamplingTicketDisplayStatus.PendingApproval) return "Đang chờ quản lý duyệt, chưa thể lấy mẫu";
  if (r.displayStatus === SamplingTicketDisplayStatus.Rejected)
    return `Bị từ chối${r.rejectionReason ? `: ${r.rejectionReason}` : ""}`;
  return null;
};

const toneClass = (s: SamplingTicketDisplayStatus) => {
  switch (s) {
    case SamplingTicketDisplayStatus.PendingApproval:
    case SamplingTicketDisplayStatus.Rejected:
      return " is-muted";
    case SamplingTicketDisplayStatus.Overdue:
      return " is-overdue";
    case SamplingTicketDisplayStatus.Sampled:
      return " is-done";
    default:
      return "";
  }
};

/** Mobile / iPad: "Chọn phiếu lấy mẫu" dạng thẻ (mobile 1 cột, iPad 2 cột) */
const SamplingMobileList: React.FC<SamplingMobileListProps> = ({
  data,
  total,
  loading,
  stats,
  activeKey,
  searchInput,
  hasMore,
  onSearchInputChange,
  onSearch,
  onSelectStatus,
  onLoadMore,
  onOpen,
}) => (
  <div className="sampling-mlist">
    <div className="sampling-mlist-filters">
      <Input.Search
        size="large"
        className="sampling-mlist-search"
        placeholder="Tìm mã phiếu, khách hàng"
        value={searchInput}
        onChange={(e) => onSearchInputChange(e.target.value)}
        onSearch={onSearch}
        allowClear
      />
      <div className="sampling-chip-row">
        {STATUS_FILTERS.filter((f) => f.key !== "tuchoi" || (stats?.rejected ?? 0) > 0).map((f) => (
          <button
            key={f.key}
            type="button"
            className={`sampling-chip${activeKey === f.key ? " is-active" : ""}`}
            onClick={() => onSelectStatus(f.key)}
          >
            {f.label} · {countOf(stats, f.key)}
          </button>
        ))}
      </div>
    </div>
    <div className="sampling-mlist-count">{total} phiếu</div>
    <Spin spinning={loading && data.length === 0}>
      {data.length === 0 && !loading ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có phiếu lấy mẫu" />
      ) : (
        <div className="sampling-ticket-grid">
          {data.map((r) => {
            const n = note(r);
            const inProgress =
              r.takenSamples > 0 &&
              r.totalSamples > 0 &&
              (r.displayStatus === SamplingTicketDisplayStatus.NotSampled ||
                r.displayStatus === SamplingTicketDisplayStatus.Overdue);
            return (
              <button
                key={r.id}
                type="button"
                className={`sampling-ticket-card${toneClass(r.displayStatus)}`}
                onClick={() => onOpen(r)}
              >
                <div className="stc-head">
                  <span className="stc-code">{r.ticketNumber}</span>
                  <SamplingStatusTag status={r.displayStatus} size="small" />
                </div>
                <div className="stc-customer">{r.customerName}</div>
                {r.address && (
                  <div className="stc-line">
                    <EnvironmentOutlined />
                    <span>{r.address}</span>
                  </div>
                )}
                <div className="stc-line">
                  <ClockCircleOutlined />
                  <span>{metaLine(r)}</span>
                </div>
                {inProgress && (
                  <div className="stc-progress" title={`Đã lấy ${r.takenSamples}/${r.totalSamples} mẫu`}>
                    <div style={{ width: `${Math.round((r.takenSamples / r.totalSamples) * 100)}%` }} />
                  </div>
                )}
                {n && <div className="stc-note">{n}</div>}
              </button>
            );
          })}
        </div>
      )}
    </Spin>
    {hasMore && (
      <Button block size="large" style={{ marginTop: 12 }} loading={loading} onClick={onLoadMore}>
        Xem thêm
      </Button>
    )}
  </div>
);

export default React.memo(SamplingMobileList);
