import React from "react";
import { Button } from "antd";
import { CheckCircleOutlined, UnorderedListOutlined } from "../../../components/common/Icon";
import { SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";

const finishStats = (ticket: SamplingTicketDto) => {
  const total = ticket.items.length;
  const taken = ticket.items.filter((i) => i.isTaken).length;
  const withImage = ticket.items.filter((i) => i.isTaken && i.images.length > 0).length;
  return { total, taken, withImage, all: total > 0 && taken === total };
};

export interface FinishPanelProps {
  ticket: SamplingTicketDto;
  /** Trong hộp thoại (iPad): nút "Xem lại danh sách mẫu" nằm ở chân hộp thoại */
  inDialog?: boolean;
  onReview: () => void;
}

/** "Hoàn tất phiếu": tiến độ, thông tin phiếu, số mẫu đã lấy / có ảnh */
const FinishPanel: React.FC<FinishPanelProps> = ({ ticket, inDialog, onReview }) => {
  const { total, taken, withImage, all } = finishStats(ticket);
  const percent = total ? Math.round((taken / total) * 100) : 0;
  const contact = [ticket.contactPerson, ticket.phone].filter(Boolean).join(" · ");

  return (
    <>
      <section className={`sampling-finish-progress${all ? " is-done" : ""}`}>
        <div className="sampling-finish-progress-label">Tiến độ lấy mẫu</div>
        <div className="sampling-finish-progress-value">
          Đã lấy {taken} / {total} mẫu
        </div>
        <div className="sampling-finish-bar">
          <div style={{ width: `${percent}%` }} />
        </div>
        <div className="sampling-finish-progress-msg">
          {all ? (
            <>
              <CheckCircleOutlined /> Tất cả mẫu của phiếu đã có đủ thông tin và ảnh.
            </>
          ) : (
            `Còn ${total - taken} mẫu chưa lấy, cần lấy đủ trước khi hoàn tất phiếu.`
          )}
        </div>
      </section>

      <section className="sampling-touch-card">
        <h3 className="sampling-touch-card-title">Thông tin phiếu</h3>
        <div className="sampling-kv-grid">
          <div>
            <div className="sampling-kv-label">Khách hàng</div>
            <div className="sampling-kv-value">{ticket.customerName}</div>
          </div>
          <div>
            <div className="sampling-kv-label">Người liên hệ</div>
            <div className="sampling-kv-value">{contact || "—"}</div>
          </div>
          {ticket.address && (
            <div className="is-wide">
              <div className="sampling-kv-label">Địa chỉ lấy mẫu</div>
              <div className="sampling-kv-value">{ticket.address}</div>
            </div>
          )}
        </div>
      </section>

      <section className="sampling-touch-card sampling-kv-grid">
        <div>
          <div className="sampling-kv-label">Số mẫu đã lấy</div>
          <div className={`sampling-kv-big${all ? " is-success" : ""}`}>
            {taken} / {total}
          </div>
        </div>
        <div>
          <div className="sampling-kv-label">Mẫu có ảnh</div>
          <div className={`sampling-kv-big${total > 0 && withImage === total ? " is-success" : ""}`}>
            {withImage} / {total}
          </div>
        </div>
      </section>

      {!inDialog && (
        <Button size="large" block className="sampling-btn-touch" icon={<UnorderedListOutlined />} onClick={onReview}>
          Xem lại danh sách mẫu
        </Button>
      )}
    </>
  );
};

export interface FinishFooterProps {
  ticket: SamplingTicketDto;
  canEdit: boolean;
  /** iPad: nút "Xem lại danh sách mẫu" đặt cạnh nút xác nhận */
  onReview?: () => void;
  onComplete: () => Promise<void>;
}

/** Chân màn hoàn tất: ghi chú + nút xác nhận (xanh lá) */
export const FinishFooter: React.FC<FinishFooterProps> = ({ ticket, canEdit, onReview, onComplete }) => {
  const { all } = finishStats(ticket);
  if (ticket.status === SamplingTicketStatus.Sampled) {
    return (
      <div className="sampling-touch-actions">
        <div className="sampling-touch-note is-success">
          <CheckCircleOutlined /> Phiếu đã ở trạng thái Đã lấy mẫu.
        </div>
        {onReview && (
          <Button size="large" block className="sampling-btn-touch" onClick={onReview}>
            Xem lại danh sách mẫu
          </Button>
        )}
      </div>
    );
  }
  return (
    <div className="sampling-touch-actions">
      <div className="sampling-touch-note is-center">Sau khi xác nhận, phiếu chuyển sang trạng thái Đã lấy mẫu.</div>
      <div className="sampling-touch-actions-row">
        {onReview && (
          <Button size="large" className="sampling-btn-touch" style={{ flex: 1 }} onClick={onReview}>
            Xem lại danh sách mẫu
          </Button>
        )}
        <AsyncButton
          color="green"
          variant="solid"
          size="large"
          className="sampling-btn-touch"
          style={{ flex: 1.3 }}
          disabled={!all || !canEdit}
          onClick={onComplete}
        >
          Xác nhận hoàn tất phiếu lấy mẫu
        </AsyncButton>
      </div>
    </div>
  );
};

export default FinishPanel;
