import React from "react";
import StatusTag from "../../../components/common/StatusTag";
import { SPECIMEN_STATUS_CONFIG, SpecimenStatus } from "../../../types/specimenHistory";

export interface SpecimenStatusTagProps {
  status: SpecimenStatus;
}

/** Tag trạng thái mẫu theo Lịch sử lưu mẫu */
const SpecimenStatusTag: React.FC<SpecimenStatusTagProps> = ({ status }) => {
  const config = SPECIMEN_STATUS_CONFIG[status];
  return <StatusTag color={config?.color || "default"}>{config?.label || status}</StatusTag>;
};

export default SpecimenStatusTag;
