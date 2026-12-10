import React from "react";
import { Alert, Button, Card, Col, FormInstance, Result, Row, Space, Spin, Typography } from "antd";
import {
  ArrowLeftOutlined,
  CameraOutlined,
  CheckOutlined,
  CloseOutlined,
  EditOutlined,
} from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";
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

const { Title } = Typography;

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
        <Card style={{ borderRadius: 12, minHeight: 240 }}>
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

  return (
    <Spin spinning={loading}>
      <Space direction="vertical" size={12} style={{ width: "100%" }}>
        <Card style={{ borderRadius: 12 }} styles={{ body: { padding: isMobile ? 12 : "14px 20px" } }}>
          <div style={{ display: "flex", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
            <Button type="text" icon={<ArrowLeftOutlined />} onClick={onBack} aria-label="Quay lại" />
            <Title level={isMobile ? 5 : 4} style={{ margin: 0 }}>
              Phiếu lấy mẫu {ticket.ticketNumber}
            </Title>
            <SamplingStatusTag status={ticket.displayStatus} />
            <div style={{ flex: 1 }} />
            {actions}
          </div>
          {!isMobile && (
            <div style={{ marginTop: 14 }}>
              <SamplingSteps status={st} />
            </div>
          )}
        </Card>

        {isRejected && (
          <Alert
            type="error"
            showIcon
            message={
              <span>
                Quản lý đã từ chối phiếu. Lý do: <b>{ticket.rejectionReason || "—"}</b>
                {ticket.rejectedByName && ` (${ticket.rejectedByName})`}. Vui lòng chỉnh lại và gửi duyệt.
              </span>
            }
          />
        )}
        {isPending && (
          <Alert type="warning" showIcon message="Phiếu đang chờ quản lý phê duyệt. Sau khi duyệt mới có thể lấy mẫu." />
        )}
        {isOverdue && (
          <Alert
            type="error"
            showIcon
            message={`Phiếu đã quá ngày hẹn lấy mẫu ${ticket.overdueDays} ngày. Vẫn có thể xác nhận lấy mẫu, hệ thống ghi nhận thời gian thực tế.`}
          />
        )}

        <Row gutter={[12, 12]}>
          <Col xs={24} xl={17}>
            <Space direction="vertical" size={12} style={{ width: "100%" }}>
              <TicketInfoCard ticket={ticket} compact={isMobile} />
              <CustomerInfoCard
                customerName={ticket.customerName}
                contactPerson={ticket.contactPerson}
                phone={ticket.phone}
                address={ticket.address}
                compact={isMobile}
              />
              <SampleResultList
                items={ticket.items}
                ticketStatus={ticket.displayStatus}
                openKeys={openKeys}
                onOpenKeysChange={onOpenKeysChange}
              />
            </Space>
          </Col>
          <Col xs={24} xl={7}>
            <SamplingHistoryTimeline logs={ticket.logs} />
          </Col>
        </Row>
      </Space>

      <RejectTicketModal open={rejectOpen} form={rejectForm} onCancel={onCancelReject} onConfirm={onConfirmReject} />
    </Spin>
  );
};

export default SamplingTicketDetailView;
