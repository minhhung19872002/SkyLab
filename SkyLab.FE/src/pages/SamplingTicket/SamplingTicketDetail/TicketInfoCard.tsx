import React from "react";
import { Typography } from "antd";
import { SamplingTicketDisplayStatus, SamplingTicketDto } from "../../../types/samplingTicket";
import { fmtDate, fmtDateTime } from "../shared/utils";

const { Text, Title } = Typography;

export interface TicketInfoCardProps {
  ticket: SamplingTicketDto;
}

/** "Thông tin phiếu" (khối nền xám giống màn chi tiết phiếu thử nghiệm) */
const TicketInfoCard: React.FC<TicketInfoCardProps> = ({ ticket }) => {
  const overdue = ticket.displayStatus === SamplingTicketDisplayStatus.Overdue;
  return (
    <div className="detail-section">
      <Title level={5}>Thông tin phiếu</Title>
      <div className="detail-column-list detail-grid-2">
        <div className="detail-item">
          <Text type="secondary">Số phiếu lấy mẫu:</Text>
          <Text strong>{ticket.ticketNumber}</Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Phiếu thử nghiệm:</Text>
          <span>
            <Text strong>{ticket.testRequestCode || "—"}</Text>
            {ticket.requestNumber && ticket.requestNumber !== ticket.testRequestCode && (
              <Text type="secondary"> ({ticket.requestNumber})</Text>
            )}
          </span>
        </div>
        <div className="detail-item">
          <Text type="secondary">Ngày hẹn lấy mẫu:</Text>
          <Text strong type={overdue ? "danger" : undefined}>
            {fmtDate(ticket.appointmentDate)}
            {overdue && ticket.overdueDays > 0 && ` · quá hẹn ${ticket.overdueDays} ngày`}
          </Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Ngày phê duyệt:</Text>
          {ticket.approvedAt ? (
            <span>
              <Text strong>{fmtDateTime(ticket.approvedAt)}</Text>
              {ticket.approvedByName && <Text type="secondary"> · {ticket.approvedByName}</Text>}
            </span>
          ) : (
            <Text>—</Text>
          )}
        </div>
        <div className="detail-item">
          <Text type="secondary">Người lấy mẫu:</Text>
          <Text strong>{ticket.samplerName || "—"}</Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Hoàn tất lấy mẫu:</Text>
          <Text strong>{fmtDateTime(ticket.completedAt)}</Text>
        </div>
        {ticket.creatorName && (
          <div className="detail-item">
            <Text type="secondary">Người tạo:</Text>
            <Text strong>{ticket.creatorName}</Text>
          </div>
        )}
      </div>
    </div>
  );
};

export default React.memo(TicketInfoCard);
