import React from "react";
import { Alert } from "antd";

export interface NotPrintableSamplesAlertProps {
  /** Mã các mẫu còn chỉ tiêu chưa được QLKT duyệt (đã bị ẩn khỏi danh sách in) */
  sampleCodes?: string[];
}

/** Thông báo mẫu không thể in kết quả vì còn chỉ tiêu chưa được QLKT duyệt */
const NotPrintableSamplesAlert: React.FC<NotPrintableSamplesAlertProps> = ({
  sampleCodes,
}) => {
  if (!sampleCodes || sampleCodes.length === 0) return null;
  return (
    <Alert
      type="warning"
      showIcon
      style={{ marginBottom: 16 }}
      message={`Không thể in kết quả mẫu ${sampleCodes.join(", ")}: mẫu còn chỉ tiêu chưa được QLKT duyệt.`}
    />
  );
};

export default NotPrintableSamplesAlert;
