import React from "react";
import { Steps } from "antd";
import { SamplingTicketStatus } from "../../../types/samplingTicket";

export interface SamplingStepsProps {
  /** undefined = phiếu mới đang tạo */
  status?: SamplingTicketStatus;
  /** Giãn hết chiều ngang (trang chi tiết) */
  block?: boolean;
}

/** Thanh tiến trình: 1 Tạo phiếu → 2 Lấy mẫu (đã bỏ bước phê duyệt) */
const SamplingSteps: React.FC<SamplingStepsProps> = ({ status, block }) => {
  let current = 0;
  let stepStatus: "wait" | "process" | "finish" | "error" = "process";
  if (status === SamplingTicketStatus.Sampled) {
    current = 1;
    stepStatus = "finish";
  } else if (status !== undefined) {
    current = 1;
  }
  return (
    <Steps
      size="small"
      current={current}
      status={stepStatus}
      responsive={false}
      items={[{ title: "Tạo phiếu" }, { title: "Lấy mẫu" }]}
      style={block ? undefined : { maxWidth: 400 }}
    />
  );
};

export default React.memo(SamplingSteps);
