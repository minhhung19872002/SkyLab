import React from "react";
import { Button, Card, Descriptions, Progress, Space, Typography } from "antd";
import { CheckCircleOutlined, UnorderedListOutlined } from "../../../components/common/Icon";
import { SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";

const { Text, Title } = Typography;

export interface FinishPanelProps {
  ticket: SamplingTicketDto;
  canEdit: boolean;
  onReview: () => void;
  onComplete: () => Promise<void>;
}

/** "Xác nhận hoàn tất phiếu": tiến độ + tóm tắt, bấm hoàn tất khi đã lấy đủ */
const FinishPanel: React.FC<FinishPanelProps> = ({ ticket, canEdit, onReview, onComplete }) => {
  const total = ticket.items.length;
  const taken = ticket.items.filter((i) => i.isTaken).length;
  const withImage = ticket.items.filter((i) => i.isTaken && i.images.length > 0).length;
  const all = total > 0 && taken === total;
  const done = ticket.status === SamplingTicketStatus.Sampled;

  return (
    <Space direction="vertical" size={12} style={{ width: "100%" }}>
      <Card size="small" style={{ borderRadius: 12 }}>
        <Text type="secondary">Tiến độ lấy mẫu</Text>
        <Title level={4} style={{ margin: "4px 0 8px" }}>
          Đã lấy {taken} / {total} mẫu
        </Title>
        <Progress percent={total ? Math.round((taken / total) * 100) : 0} strokeColor="#52c41a" showInfo={false} />
        <Text type={all ? "success" : "warning"}>
          {all ? (
            <>
              <CheckCircleOutlined /> Tất cả mẫu của phiếu đã có đủ thông tin và ảnh.
            </>
          ) : (
            `Còn ${total - taken} mẫu chưa lấy.`
          )}
        </Text>
      </Card>

      <Card size="small" title="Thông tin phiếu" style={{ borderRadius: 12 }}>
        <Descriptions size="small" column={1} colon={false}>
          <Descriptions.Item label="Khách hàng">
            <b>{ticket.customerName}</b>
          </Descriptions.Item>
          <Descriptions.Item label="Người liên hệ">
            {[ticket.contactPerson, ticket.phone].filter(Boolean).join(" · ") || "—"}
          </Descriptions.Item>
          {ticket.address && <Descriptions.Item label="Địa chỉ lấy mẫu">{ticket.address}</Descriptions.Item>}
          <Descriptions.Item label="Số mẫu đã lấy">
            {taken} / {total}
          </Descriptions.Item>
          <Descriptions.Item label="Mẫu có ảnh">
            {withImage} / {total}
          </Descriptions.Item>
        </Descriptions>
        <Button block icon={<UnorderedListOutlined />} onClick={onReview} style={{ marginTop: 8 }}>
          Xem lại danh sách mẫu
        </Button>
      </Card>

      <div className="sampling-mobile-footer">
        {done ? (
          <Text type="success" style={{ display: "block", textAlign: "center" }}>
            <CheckCircleOutlined /> Phiếu đã ở trạng thái Đã lấy mẫu.
          </Text>
        ) : (
          <>
            <Text type="secondary" style={{ display: "block", textAlign: "center", marginBottom: 8, fontSize: 13 }}>
              Sau khi xác nhận, phiếu chuyển sang trạng thái Đã lấy mẫu.
            </Text>
            <AsyncButton type="primary" size="large" block disabled={!all || !canEdit} onClick={onComplete}>
              Xác nhận hoàn tất phiếu lấy mẫu
            </AsyncButton>
          </>
        )}
      </div>
    </Space>
  );
};

export default FinishPanel;
