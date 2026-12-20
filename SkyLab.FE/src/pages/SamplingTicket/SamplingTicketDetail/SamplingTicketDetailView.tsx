import React from "react";
import { Alert, Button, Card, Result, Space, Spin } from "antd";
import { ArrowLeftOutlined, CameraOutlined, EditOutlined } from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";
import "../../../styles/ListCard.css";
import "../SamplingTicket.css";
import CustomerInfoCard from "../shared/CustomerInfoCard";
import SamplingHistoryTimeline from "../shared/SamplingHistoryTimeline";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import SamplingSteps from "../shared/SamplingSteps";
import { SamplingTicketPermissions } from "../SamplingTicketList/SamplingTicketTable";
import SampleResultList from "./SampleResultList";
import TicketInfoCard from "./TicketInfoCard";

export interface SamplingTicketDetailViewProps {
  loading: boolean;
  ticket: SamplingTicketDto | null;
  isMobile: boolean;
  perms: SamplingTicketPermissions;
  openKeys: string[];
  onOpenKeysChange: (keys: string[]) => void;
  onBack: () => void;
  onEdit: () => void;
  onSample: () => void;
}

const SamplingTicketDetailView: React.FC<SamplingTicketDetailViewProps> = ({
  loading,
  ticket,
  isMobile,
  perms,
  openKeys,
  onOpenKeysChange,
  onBack,
  onEdit,
  onSample,
}) => {
  if (!ticket) {
    return (
      <Spin spinning={loading}>
        <Card className="list-card" style={{ minHeight: 240 }}>
          {!loading && (
            <Result
              status="404"
              title="Không tìm thấy phiếu lấy mẫu"
              extra={<Button onClick={onBack}>Về danh sách</Button>}
            />
          )}
        </Card>
      </Spin>
    );
  }

  const st = ticket.status;
  const isSampled = st === SamplingTicketStatus.Sampled;
  const isNotSampled = !isSampled;
  /** Sửa phiếu được khi chưa có mẫu nào được xác nhận lấy */
  const canEditTicket = isNotSampled && ticket.items.every((i) => !i.isTaken);
  const isOverdue = ticket.displayStatus === SamplingTicketDisplayStatus.Overdue;

  const actions = (
    <Space wrap>
      {canEditTicket && perms.canEdit && (
        <Button icon={<EditOutlined />} onClick={onEdit}>
          Sửa
        </Button>
      )}
      {isNotSampled && perms.canSample && (
        <Button type="primary" icon={<CameraOutlined />} onClick={onSample}>
          Lấy mẫu
        </Button>
      )}
      {isSampled && perms.canSample && (
        <Button icon={<EditOutlined />} onClick={onSample}>
          Sửa lấy mẫu
        </Button>
      )}
    </Space>
  );

  const alerts = (
    <>
      {isOverdue && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
          message={`Phiếu đã quá ngày hẹn lấy mẫu ${ticket.overdueDays} ngày. Vẫn có thể xác nhận lấy mẫu, hệ thống ghi nhận thời gian thực tế.`}
        />
      )}
    </>
  );

  return (
    <Spin spinning={loading}>
      <div className="sampling-detail">
        <div className="sampling-detail-topbar">
          <Button icon={<ArrowLeftOutlined />} onClick={onBack}>
            Quay lại
          </Button>
        </div>

        <Card
          className="list-card"
          title={
            <div className="card-header-flex">
              <Space wrap>
                <span>Phiếu lấy mẫu {ticket.ticketNumber}</span>
                <SamplingStatusTag status={ticket.displayStatus} />
              </Space>
              {actions}
            </div>
          }
        >
          {!isMobile && (
            <div className="sampling-steps-bar">
              <SamplingSteps status={st} block />
            </div>
          )}

          {alerts}

          {/* Cột chính: thông tin phiếu + kết quả từng mẫu · Cột phụ: khách hàng + lịch sử */}
          <div className="sampling-detail-cols">
            <div className="sampling-detail-col">
              <TicketInfoCard ticket={ticket} />
              <SampleResultList
                items={ticket.items}
                ticketStatus={ticket.displayStatus}
                openKeys={openKeys}
                onOpenKeysChange={onOpenKeysChange}
              />
            </div>
            <div className="sampling-detail-col sampling-detail-side">
              <CustomerInfoCard
                customerName={ticket.customerName}
                contactPerson={ticket.contactPerson}
                phone={ticket.phone}
                address={ticket.address}
              />
              <SamplingHistoryTimeline logs={ticket.logs} />
            </div>
          </div>
        </Card>
      </div>
    </Spin>
  );
};

export default SamplingTicketDetailView;
