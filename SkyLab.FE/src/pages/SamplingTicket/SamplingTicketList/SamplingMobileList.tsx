import React from "react";
import { Button, Empty, Input, Spin, Typography } from "antd";
import dayjs from "dayjs";
import { EnvironmentOutlined } from "../../../components/common/Icon";
import {
  SamplingTicketDisplayStatus,
  SamplingTicketListItemDto,
  SamplingTicketStatsDto,
} from "../../../types/samplingTicket";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import { STATUS_FILTERS, fmtDate } from "../shared/utils";
import { countOf } from "./SamplingStatsCards";

const { Text } = Typography;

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

const subLine = (r: SamplingTicketListItemDto) => {
  switch (r.displayStatus) {
    case SamplingTicketDisplayStatus.PendingApproval:
      return `Dự kiến ${fmtDate(r.appointmentDate)} · ${r.totalSamples} mẫu`;
    case SamplingTicketDisplayStatus.Overdue:
      return `Trễ ${r.overdueDays} ngày · Hẹn ${fmtDate(r.appointmentDate)} · ${r.takenSamples}/${r.totalSamples} mẫu`;
    case SamplingTicketDisplayStatus.Sampled: {
      const at = r.completedAt || r.firstTakenAt;
      return `${at ? `Lấy lúc ${dayjs(at).format("HH:mm · DD/MM/YYYY")} · ` : ""}${r.takenSamples}/${r.totalSamples} mẫu`;
    }
    case SamplingTicketDisplayStatus.Rejected:
      return `Hẹn ${fmtDate(r.appointmentDate)} · ${r.totalSamples} mẫu`;
    default:
      return `Hẹn ${fmtDate(r.appointmentDate)} · ${r.takenSamples > 0 ? `${r.takenSamples}/` : ""}${r.totalSamples} mẫu`;
  }
};

const note = (r: SamplingTicketListItemDto) => {
  if (r.displayStatus === SamplingTicketDisplayStatus.PendingApproval) return "Đang chờ quản lý duyệt, chưa thể lấy mẫu";
  if (r.displayStatus === SamplingTicketDisplayStatus.Rejected) return `Bị từ chối${r.rejectionReason ? `: ${r.rejectionReason}` : ""}`;
  return null;
};

/** Mobile / iPad: "Chọn phiếu lấy mẫu" dạng thẻ */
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
  <div>
    <Text type="secondary">{total} phiếu</Text>
    <Input.Search
      style={{ margin: "8px 0 12px" }}
      placeholder="Tìm mã phiếu, khách hàng"
      value={searchInput}
      onChange={(e) => onSearchInputChange(e.target.value)}
      onSearch={onSearch}
      allowClear
    />
    <div className="sampling-chip-row" style={{ marginBottom: 12 }}>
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
    <Spin spinning={loading && data.length === 0}>
      {data.length === 0 && !loading ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không có phiếu lấy mẫu" />
      ) : (
        <div style={{ display: "grid", gap: 10 }}>
          {data.map((r) => {
            const n = note(r);
            const overdue = r.displayStatus === SamplingTicketDisplayStatus.Overdue;
            return (
              <button
                key={r.id}
                type="button"
                className={`sampling-mobile-card${overdue ? " is-overdue" : ""}`}
                onClick={() => onOpen(r)}
              >
                <div style={{ display: "flex", justifyContent: "space-between", gap: 8, alignItems: "center" }}>
                  <Text strong>{r.ticketNumber}</Text>
                  <SamplingStatusTag status={r.displayStatus} size="small" />
                </div>
                <div style={{ marginTop: 4, fontWeight: 500 }}>{r.customerName}</div>
                {r.address && (
                  <div style={{ color: "rgba(0,0,0,.65)", fontSize: 13 }}>
                    <EnvironmentOutlined /> {r.address}
                  </div>
                )}
                <div style={{ marginTop: 4, fontSize: 13, color: overdue ? "#cf1322" : "rgba(0,0,0,.65)" }}>
                  {subLine(r)}
                </div>
                {n && <div style={{ marginTop: 4, fontSize: 12, color: "#d48806" }}>{n}</div>}
              </button>
            );
          })}
        </div>
      )}
    </Spin>
    {hasMore && (
      <Button block style={{ marginTop: 12 }} loading={loading} onClick={onLoadMore}>
        Xem thêm
      </Button>
    )}
  </div>
);

export default React.memo(SamplingMobileList);
