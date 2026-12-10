import React from "react";
import { Alert, Button, Card, FormInstance, Result, Space, Spin } from "antd";
import {
  ArrowLeftOutlined,
  CameraOutlined,
  CheckOutlined,
  CloseOutlined,
  EditOutlined,
} from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";
import "../../../styles/ListCard.css";
import "../SamplingTicket.css";
import AsyncButton from "../shared/AsyncButton";
import CustomerInfoCard from "../shared/CustomerInfoCard";
import SamplingHistoryTimeline from "../shared/SamplingHistoryTimeline";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import SamplingSteps from "../shared/SamplingSteps";
import { SamplingTicketPermissions } from "../SamplingTicketList/SamplingTicketTable";
import RejectTicketModal, { RejectFormValues } from "./RejectTicketModal";
import SampleResultList from "./SampleResultList";
import TicketInfoCard from "./TicketInfoCard";

export interface SamplingTicketDetailViewProps {
  loading: boolean;
  ticket: SamplingTicketDto | null;
  isMobile: boolean;
  perms: SamplingTicketPermissions;
  openKeys: string[];
  rejectOpen: boolean;
  rejectForm: FormInstance<RejectFormValues>;
  onOpenKeysChange: (keys: string[]) => void;
  onBack: () => void;
  onEdit: () => void;
  onSample: () => void;
  onApprove: () => Promise<void>;
  onOpenReject: () => void;
  onCancelReject: () => void;
  onConfirmReject: () => Promise<void>;
}

const SamplingTicketDetailView: React.FC<SamplingTicketDetailViewProps> = ({
  loading,
  ticket,
  isMobile,
  perms,
  openKeys,
  rejectOpen,
  rejectForm,
  onOpenKeysChange,
  onBack,
  onEdit,
  onSample,
  onApprove,
  onOpenReject,
  onCancelReject,
  onConfirmReject,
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
  const isPending = st === SamplingTicketStatus.PendingApproval;
  const isRejected = st === SamplingTicketStatus.Rejected;
  const isApproved = st === SamplingTicketStatus.NotSampled;
  const isSampled = st === SamplingTicketStatus.Sampled;
  const isOverdue = ticket.displayStatus === SamplingTicketDisplayStatus.Overdue;

  const actions = (
    <Space wrap>
      {isPending && perms.canEdit && (
        <Button icon={<EditOutlined />} onClick={onEdit}>
          Sửa
        </Button>
      )}
      {isPending && perms.canApprove && (
        <>
          <Button danger icon={<CloseOutlined />} onClick={onOpenReject}>
            Từ chối
          </Button>
          <AsyncButton type="primary" icon={<CheckOutlined />} onClick={onApprove}>
            Phê duyệt
          </AsyncButton>
        </>
      )}
      {isRejected && perms.canEdit && (
        <Button type="primary" icon={<EditOutlined />} onClick={onEdit}>
          Sửa & gửi lại
        </Button>
      )}
      {isApproved && perms.canSample && (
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
      {isRejected && (
        <Alert
          type="error"
          showIcon
          style={{ marginBottom: 16 }}
          message={
            <span>
              Quản lý đã từ chối phiếu. Lý do: <b>{ticket.rejectionReason || "—"}</b>
              {ticket.rejectedByName && ` (${ticket.rejectedByName})`}. Vui lòng chỉnh lại và gửi duyệt.
            </span>
          }
        />
      )}
      {isPending && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
          message="Phiếu đang chờ quản lý phê duyệt. Sau khi duyệt mới có thể lấy mẫu."
        />
      )}
      {isOverdue && (
        <Alert
          type="error"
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

      <RejectTicketModal open={rejectOpen} form={rejectForm} onCancel={onCancelReject} onConfirm={onConfirmReject} />
    </Spin>
  );
};

export default SamplingTicketDetailView;
