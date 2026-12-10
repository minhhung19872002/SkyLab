import React from "react";
import { SamplingTicketDisplayStatus } from "../../../types/samplingTicket";
import { DISPLAY_STATUS_META } from "./utils";

export interface SamplingStatusTagProps {
  status: SamplingTicketDisplayStatus;
  /** Ghi đè nhãn (vd "Đã lấy" cho từng mẫu) */
  label?: string;
  size?: "small" | "default";
}

const SamplingStatusTag: React.FC<SamplingStatusTagProps> = ({ status, label, size = "default" }) => {
  const meta = DISPLAY_STATUS_META[status];
  if (!meta) return null;
  return (
    <span
      style={{
        display: "inline-flex",
        alignItems: "center",
        whiteSpace: "nowrap",
        padding: size === "small" ? "0 8px" : "2px 10px",
        borderRadius: 12,
        fontSize: size === "small" ? 12 : 13,
        lineHeight: size === "small" ? "20px" : "20px",
        background: meta.background,
        border: `1px solid ${meta.border}`,
        color: meta.color,
        fontWeight: meta.strong ? 500 : 400,
      }}
    >
      {label ?? meta.label}
    </span>
  );
};

export default React.memo(SamplingStatusTag);
