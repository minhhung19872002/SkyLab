import React from "react";
import { Alert, Space } from "antd";
import { SamplingTicketDisplayStatus, SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";

export interface EntryBannersProps {
  ticket: SamplingTicketDto;
  /** Người dùng có quyền nhập lấy mẫu trên phiếu này không */
  canEdit: boolean;
}

/** Thông báo theo trạng thái phiếu: không có quyền / trễ hạn / đã lấy đủ */
const EntryBanners: React.FC<EntryBannersProps> = ({ ticket, canEdit }) => {
  const overdue = ticket.displayStatus === SamplingTicketDisplayStatus.Overdue;
  const done = ticket.status === SamplingTicketStatus.Sampled;
  const noPermission = !canEdit;
  if (!overdue && !done && !noPermission) return null;
  return (
    <Space direction="vertical" size={8} style={{ width: "100%" }}>
      {noPermission && (
        <Alert type="warning" showIcon message="Bạn không có quyền nhập lấy mẫu. Liên hệ quản trị để được cấp quyền." />
      )}
      {overdue && (
        <Alert
          type="warning"
          showIcon
          message="Phiếu đã quá ngày hẹn lấy mẫu. Vẫn nhập được, hệ thống ghi nhận thời gian lấy mẫu thực tế."
        />
      )}
      {done && (
        <Alert type="success" showIcon message="Đã lấy đủ các mẫu. Phiếu tự chuyển sang trạng thái Đã lấy mẫu." />
      )}
    </Space>
  );
};

export default React.memo(EntryBanners);
