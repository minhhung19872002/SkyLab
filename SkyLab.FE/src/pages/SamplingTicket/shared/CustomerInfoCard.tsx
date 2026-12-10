import React from "react";
import { Card, Descriptions } from "antd";

export interface CustomerInfoCardProps {
  customerName?: string;
  contactPerson?: string;
  phone?: string;
  address?: string;
  /** Hiển thị dạng 1 cột (mobile / cột hẹp) */
  compact?: boolean;
}

/** "Thông tin khách hàng" — tự lấy theo phiếu thử nghiệm */
const CustomerInfoCard: React.FC<CustomerInfoCardProps> = ({ customerName, contactPerson, phone, address, compact }) => (
  <Card size="small" title="Thông tin khách hàng" style={{ borderRadius: 12 }}>
    <Descriptions size="small" column={compact ? 1 : { xs: 1, md: 2 }} colon={false} styles={{ label: { minWidth: 120 } }}>
      <Descriptions.Item label="Tên khách hàng" span={compact ? 1 : 2}>
        <b>{customerName || "—"}</b>
      </Descriptions.Item>
      <Descriptions.Item label="Người liên hệ">{contactPerson || "—"}</Descriptions.Item>
      <Descriptions.Item label="Số điện thoại">
        {phone ? <a href={`tel:${phone}`}>{phone}</a> : "—"}
      </Descriptions.Item>
      {address && (
        <Descriptions.Item label="Địa chỉ" span={compact ? 1 : 2}>
          {address}
        </Descriptions.Item>
      )}
    </Descriptions>
  </Card>
);

export default React.memo(CustomerInfoCard);
