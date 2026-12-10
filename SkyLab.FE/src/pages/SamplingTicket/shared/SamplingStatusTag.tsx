import React from "react";
import StatusTag from "../../../components/common/StatusTag";
import { SamplingTicketDisplayStatus } from "../../../types/samplingTicket";
import { DISPLAY_STATUS_META } from "./utils";

export interface SamplingStatusTagProps {
  status: SamplingTicketDisplayStatus;
  /** Ghi đè nhãn (vd "Đã lấy" cho từng mẫu) */
  label?: string;
  size?: "small" | "default";
}

/** Tag trạng thái phiếu lấy mẫu — dùng StatusTag chung của hệ thống */
const SamplingStatusTag: React.FC<SamplingStatusTagProps> = ({ status, label, size = "default" }) => {
  const meta = DISPLAY_STATUS_META[status];
  if (!meta) return null;
  return (
    <StatusTag
      color={meta.tagColor}
      style={size === "small" ? { minWidth: 0, fontSize: 12, padding: "0 8px", lineHeight: "20px" } : undefined}
    >
      {label ?? meta.label}
    </StatusTag>
  );
};

export default React.memo(SamplingStatusTag);
