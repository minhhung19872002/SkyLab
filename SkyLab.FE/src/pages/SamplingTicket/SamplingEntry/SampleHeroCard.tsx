import React from "react";
import { CheckCircleOutlined, EnvironmentOutlined, PhoneOutlined } from "../../../components/common/Icon";
import { SamplingTicketDto, SamplingTicketItemDto } from "../../../types/samplingTicket";

export interface SampleHeroCardProps {
  ticket: SamplingTicketDto;
  item: SamplingTicketItemDto;
  /** Số thứ tự mẫu (bắt đầu từ 1) */
  index: number;
  total: number;
}

/** Đầu màn lấy mẫu: khách hàng + liên hệ (bấm gọi) + địa chỉ, ô mã mẫu đang nhập */
const SampleHeroCard: React.FC<SampleHeroCardProps> = ({ ticket, item, index, total }) => (
  <section className="sampling-hero">
    <div className="sampling-hero-customer">{ticket.customerName}</div>
    {(ticket.contactPerson || ticket.phone) && (
      <div className="sampling-hero-contact">
        {ticket.contactPerson && (
          <span>
            <span className="sampling-hero-muted">Người liên hệ</span> {ticket.contactPerson}
          </span>
        )}
        {ticket.phone && (
          <a className="sampling-hero-call" href={`tel:${ticket.phone}`} aria-label={`Gọi ${ticket.phone}`}>
            <PhoneOutlined /> {ticket.phone}
          </a>
        )}
      </div>
    )}
    {ticket.address && (
      <div className="sampling-hero-address">
        <EnvironmentOutlined /> <span>{ticket.address}</span>
      </div>
    )}
    <div className="sampling-hero-sample">
      <div className="sampling-hero-sample-main">
        <div className="sampling-hero-sample-label">Mã mẫu</div>
        <div className="sampling-hero-sample-code">{item.sampleCode}</div>
        {item.sampleName && <div className="sampling-hero-sample-name">{item.sampleName}</div>}
      </div>
      <div className="sampling-hero-sample-side">
        <span className="sampling-pill">
          Mẫu {index}/{total}
        </span>
        {item.isTaken && (
          <span className="sampling-pill is-success">
            <CheckCircleOutlined /> Đã lấy
          </span>
        )}
      </div>
    </div>
  </section>
);

export default React.memo(SampleHeroCard);
