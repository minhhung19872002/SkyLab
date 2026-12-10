import React from "react";
import { Typography } from "antd";

const { Text, Title } = Typography;

export interface CustomerInfoCardProps {
  customerName?: string;
  contactPerson?: string;
  phone?: string;
  address?: string;
}

/** "Thông tin khách hàng" — tự lấy theo phiếu thử nghiệm (khối nền xám) */
const CustomerInfoCard: React.FC<CustomerInfoCardProps> = ({ customerName, contactPerson, phone, address }) => (
  <div className="detail-section">
    <Title level={5}>Thông tin khách hàng</Title>
    <div className="detail-column-list">
      <div className="detail-item">
        <Text type="secondary">Tên khách hàng:</Text>
        <Text strong>{customerName || "—"}</Text>
      </div>
      <div className="detail-item">
        <Text type="secondary">Người liên hệ:</Text>
        <Text strong>{contactPerson || "—"}</Text>
      </div>
      <div className="detail-item">
        <Text type="secondary">Số điện thoại:</Text>
        {phone ? (
          <a href={`tel:${phone}`} style={{ fontWeight: 600 }}>
            {phone}
          </a>
        ) : (
          <Text strong>—</Text>
        )}
      </div>
      <div className="detail-item">
        <Text type="secondary">Địa chỉ:</Text>
        <Text strong>{address || "—"}</Text>
      </div>
    </div>
  </div>
);

export default React.memo(CustomerInfoCard);
