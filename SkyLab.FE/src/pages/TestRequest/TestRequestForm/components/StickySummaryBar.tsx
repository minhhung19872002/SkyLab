// @ts-nocheck
import React from "react";
import dayjs from "dayjs";

export interface StickySummaryBarProps {
  contractNumber?: string;
  expectedCompletionDate?: dayjs.Dayjs | string | null;
  customerName?: string;
  contactPerson?: string;
  phone?: string;
}

const formatDate = (value?: dayjs.Dayjs | string | null) => {
  if (!value) return "";
  const d = dayjs.isDayjs(value) ? value : dayjs(value);
  return d.isValid() ? d.format("DD/MM/YYYY") : "";
};

const Item: React.FC<{ label: string; value?: string; wrap?: boolean }> = ({
  label,
  value,
  wrap,
}) => (
  <div className="sticky-summary-item">
    <span className="sticky-summary-label">{label}</span>
    <span
      className={`sticky-summary-value${wrap ? " is-wrap" : ""}`}
      title={value || undefined}
    >
      {value?.trim() ? value : "—"}
    </span>
  </div>
);

/** Thanh thông tin nhanh của phiếu (5 cột theo mock) — hiện khi cuộn qua phần đầu form */
const StickySummaryBar: React.FC<StickySummaryBarProps> = ({
  contractNumber,
  expectedCompletionDate,
  customerName,
  contactPerson,
  phone,
}) => (
  <div className="sticky-summary-bar" role="region" aria-label="Thông tin nhanh của phiếu">
    <Item label="Số phiếu" value={contractNumber} />
    <Item label="Ngày hẹn trả kết quả" value={formatDate(expectedCompletionDate)} />
    <Item label="Khách hàng" value={customerName} wrap />
    <Item label="Người liên hệ" value={contactPerson} />
    <Item label="Điện thoại" value={phone} />
  </div>
);

export default React.memo(StickySummaryBar);
