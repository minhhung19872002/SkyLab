import React from "react";
import { Empty, Timeline, Typography } from "antd";
import { SamplingTicketLogDto } from "../../../types/samplingTicket";
import { LOG_DOT_COLOR, fmtDateTime, logText } from "./utils";

const { Text, Title } = Typography;

export interface SamplingHistoryTimelineProps {
  logs: SamplingTicketLogDto[];
  /** Mới nhất lên đầu (mặc định: theo thứ tự thời gian) */
  newestFirst?: boolean;
}

/** "Lịch sử xử lý": ghi lại từ lúc tạo phiếu → duyệt/từ chối → lấy từng mẫu → hoàn tất */
const SamplingHistoryTimeline: React.FC<SamplingHistoryTimelineProps> = ({ logs, newestFirst }) => {
  const list = newestFirst ? [...logs].reverse() : logs;
  return (
    <div className="detail-section sampling-history">
      <Title level={5}>Lịch sử xử lý</Title>
      {list.length === 0 ? (
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          description="Chưa có hoạt động. Lịch sử được ghi sau khi gửi duyệt."
        />
      ) : (
        <Timeline
          style={{ marginTop: 8 }}
          items={list.map((log) => ({
            key: log.id,
            color: LOG_DOT_COLOR[log.action] ?? "#096dd9",
            children: (
              <div>
                <div style={{ color: "rgba(0,0,0,.88)" }}>{logText(log)}</div>
                <Text type="secondary" style={{ fontSize: 12 }}>
                  {log.changedByName || "Hệ thống"} · {fmtDateTime(log.changedAt)}
                </Text>
              </div>
            ),
          }))}
        />
      )}
    </div>
  );
};

export default React.memo(SamplingHistoryTimeline);
