import React from "react";
import { Steps } from "antd";
import { SamplingTicketStatus } from "../../../types/samplingTicket";

export interface SamplingStepsProps {
  /** undefined = phiếu mới đang tạo */
  status?: SamplingTicketStatus;
  /** Giãn hết chiều ngang (trang chi tiết) */
  block?: boolean;
}

/** Thanh tiến trình: 1 Tạo phiếu → 2 Phê duyệt → 3 Lấy mẫu */
const SamplingSteps: React.FC<SamplingStepsProps> = ({ status, block }) => {
  let current = 0;
  let stepStatus: "wait" | "process" | "finish" | "error" = "process";
  switch (status) {
    case SamplingTicketStatus.PendingApproval:
      current = 1;
      break;
    case SamplingTicketStatus.Rejected:
      current = 1;
      stepStatus = "error";
      break;
    case SamplingTicketStatus.NotSampled:
      current = 2;
      break;
    case SamplingTicketStatus.Sampled:
      current = 2;
      stepStatus = "finish";
      break;
  }
  return (
    <Steps
      size="small"
      current={current}
      status={stepStatus}
      responsive={false}
      items={[
        { title: "Tạo phiếu" },
        { title: status === SamplingTicketStatus.Rejected ? "Bị từ chối" : "Phê duyệt" },
        { title: "Lấy mẫu" },
      ]}
      style={block ? undefined : { maxWidth: 560 }}
    />
  );
};

export default React.memo(SamplingSteps);
