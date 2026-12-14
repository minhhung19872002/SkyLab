import React from "react";
import { Typography } from "antd";
import { TestRequestDto } from "../../../../types/testRequest";

const { Title, Text } = Typography;

export interface RecipientInvoiceSectionProps {
  data: TestRequestDto;
}

interface PartyRow {
  label: string;
  value?: string | null;
}

const PartyBlock: React.FC<{ title: string; isOther?: boolean; rows: PartyRow[] }> = ({
  title,
  isOther,
  rows,
}) => (
  <div className="detail-item-col">
    <Text strong>{title}</Text>
    {isOther ? (
      rows.map((r) => (
        <div className="detail-item" key={r.label}>
          <Text type="secondary">{r.label}:</Text>
          <Text>{r.value?.trim() || "-"}</Text>
        </div>
      ))
    ) : (
      <Text type="secondary">Như trên (dùng thông tin khách hàng)</Text>
    )}
  </div>
);

/** Đơn vị nhận báo cáo kết quả + Thông tin xuất hóa đơn (Như trên / Khác) */
const RecipientInvoiceSection: React.FC<RecipientInvoiceSectionProps> = ({ data }) => (
  <div className="detail-section">
    <Title level={5} style={{ marginBottom: 12 }}>
      Đơn vị nhận báo cáo &amp; xuất hóa đơn
    </Title>
    <div className="detail-column-list" style={{ gap: 16 }}>
      <PartyBlock
        title="Đơn vị nhận báo cáo kết quả"
        isOther={data.reportRecipientIsOther}
        rows={[
          { label: "Tên đơn vị", value: data.reportRecipientName },
          { label: "Địa chỉ", value: data.reportRecipientAddress },
          { label: "Người liên hệ", value: data.reportRecipientContactPerson },
          { label: "Điện thoại", value: data.reportRecipientPhone },
          { label: "Email", value: data.reportRecipientEmail },
        ]}
      />
      <PartyBlock
        title="Thông tin xuất hóa đơn"
        isOther={data.invoiceIsOther}
        rows={[
          { label: "Tên công ty", value: data.invoiceCompanyName },
          { label: "Mã số thuế", value: data.invoiceTaxCode },
          { label: "Người liên hệ", value: data.invoiceContactPerson },
          { label: "Điện thoại", value: data.invoicePhone },
          { label: "Email", value: data.invoiceEmail },
        ]}
      />
    </div>
  </div>
);

export default RecipientInvoiceSection;
