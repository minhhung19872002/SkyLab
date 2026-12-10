import React from "react";
import { Card, Descriptions, Typography } from "antd";
import { SamplingTicketDisplayStatus, SamplingTicketDto } from "../../../types/samplingTicket";
import { fmtDate, fmtDateTime } from "../shared/utils";

const { Text } = Typography;

export interface TicketInfoCardProps {
  ticket: SamplingTicketDto;
  compact?: boolean;
}

/** "Thông tin phiếu" (màn xem phiếu) */
const TicketInfoCard: React.FC<TicketInfoCardProps> = ({ ticket, compact }) => {
  const overdue = ticket.displayStatus === SamplingTicketDisplayStatus.Overdue;
  return (
    <Card size="small" title="Thông tin phiếu" style={{ borderRadius: 12 }}>
      <Descriptions
        size="small"
        colon={false}
        column={compact ? 1 : { xs: 1, md: 2, xl: 3 }}
        styles={{ label: { minWidth: 120 } }}
      >
        <Descriptions.Item label="Phiếu thử nghiệm">
          <b>{ticket.testRequestCode}</b>
          {ticket.requestNumber && ticket.requestNumber !== ticket.testRequestCode && (
            <Text type="secondary"> ({ticket.requestNumber})</Text>
          )}
        </Descriptions.Item>
        <Descriptions.Item label="Số phiếu lấy mẫu">
          <b>{ticket.ticketNumber}</b>
        </Descriptions.Item>
        <Descriptions.Item label="Ngày hẹn lấy mẫu">
          <span style={overdue ? { color: "#cf1322", fontWeight: 500 } : undefined}>
            {fmtDate(ticket.appointmentDate)}
            {overdue && ` · quá hẹn ${ticket.overdueDays} ngày`}
          </span>
        </Descriptions.Item>
        <Descriptions.Item label="Ngày phê duyệt">
          {ticket.approvedAt ? (
            <span>
              {fmtDateTime(ticket.approvedAt)}
              {ticket.approvedByName && <Text type="secondary"> · {ticket.approvedByName}</Text>}
            </span>
          ) : (
            "—"
          )}
        </Descriptions.Item>
        <Descriptions.Item label="Người lấy mẫu">{ticket.samplerName || "—"}</Descriptions.Item>
        <Descriptions.Item label="Thời gian hoàn tất lấy mẫu">{fmtDateTime(ticket.completedAt)}</Descriptions.Item>
        {ticket.creatorName && <Descriptions.Item label="Người tạo">{ticket.creatorName}</Descriptions.Item>}
      </Descriptions>
    </Card>
  );
};

export default React.memo(TicketInfoCard);
