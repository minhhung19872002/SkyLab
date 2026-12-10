import React from "react";
import { Alert, Button, Card, Col, Empty, FormInstance, Row, Space, Spin, Tag } from "antd";
import { ArrowLeftOutlined, SendOutlined } from "../../../components/common/Icon";
import {
  SamplingTestRequestLookupDto,
  SamplingTestRequestPreviewDto,
  SamplingTicketDisplayStatus,
  SamplingTicketDto,
  SamplingTicketStatus,
} from "../../../types/samplingTicket";
import "../../../styles/ListCard.css";
import "../SamplingTicket.css";
import AsyncButton from "../shared/AsyncButton";
import CustomerInfoCard from "../shared/CustomerInfoCard";
import SamplingHistoryTimeline from "../shared/SamplingHistoryTimeline";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import SamplingSteps from "../shared/SamplingSteps";
import SampleListTable from "./SampleListTable";
import TicketInfoForm, { TicketFormValues } from "./TicketInfoForm";

export interface SamplingTicketFormViewProps {
  isEdit: boolean;
  loading: boolean;
  ticket: SamplingTicketDto | null;
  form: FormInstance<TicketFormValues>;
  options: SamplingTestRequestLookupDto[];
  optionsLoading: boolean;
  preview: SamplingTestRequestPreviewDto | null;
  previewLoading: boolean;
  onSearchTestRequest: (text: string) => void;
  onTestRequestChange: (id?: string) => void;
  onCancel: () => void;
  onSubmit: () => Promise<void>;
}

const SamplingTicketFormView: React.FC<SamplingTicketFormViewProps> = ({
  isEdit,
  loading,
  ticket,
  form,
  options,
  optionsLoading,
  preview,
  previewLoading,
  onSearchTestRequest,
  onTestRequestChange,
  onCancel,
  onSubmit,
}) => {
  const isRejected = ticket?.status === SamplingTicketStatus.Rejected;
  const title = isEdit ? `Sửa phiếu lấy mẫu ${ticket?.ticketNumber ?? ""}` : "Tạo phiếu lấy mẫu";
  const submitLabel = isRejected ? "Gửi duyệt lại" : isEdit ? "Lưu & gửi duyệt" : "Gửi duyệt";

  const content = (
    <>
      <TicketInfoForm
        form={form}
        options={options}
        optionsLoading={optionsLoading}
        onSearchTestRequest={onSearchTestRequest}
        onTestRequestChange={onTestRequestChange}
      />
      {preview ? (
        <>
          <CustomerInfoCard
            customerName={preview.customerName}
            contactPerson={preview.contactPerson}
            phone={preview.phone}
            address={preview.address}
          />
          <SampleListTable
            samples={preview.samples}
            loading={previewLoading}
            status={ticket?.displayStatus ?? SamplingTicketDisplayStatus.PendingApproval}
          />
        </>
      ) : (
        <div className="detail-section">
          <Spin spinning={previewLoading}>
            <Empty
              image={Empty.PRESENTED_IMAGE_SIMPLE}
              description="Chọn phiếu thử nghiệm để xem thông tin khách hàng và danh sách mẫu cần lấy."
            />
          </Spin>
        </div>
      )}
    </>
  );

  return (
    <Spin spinning={loading}>
      <div className="sampling-detail">
        <div className="sampling-detail-topbar">
          <Button icon={<ArrowLeftOutlined />} onClick={onCancel}>
            Quay lại
          </Button>
        </div>

        <Card
          className="list-card"
          title={
            <div className="card-header-flex">
              <Space wrap>
                <span>{title}</span>
                {ticket ? <SamplingStatusTag status={ticket.displayStatus} /> : <Tag>Phiếu mới</Tag>}
              </Space>
              <Space wrap>
                <Button onClick={onCancel}>Hủy</Button>
                <AsyncButton type="primary" icon={<SendOutlined />} onClick={onSubmit}>
                  {submitLabel}
                </AsyncButton>
              </Space>
            </div>
          }
        >
          <div className="sampling-steps-bar">
            <SamplingSteps status={ticket?.status} />
          </div>

          {isRejected && (
            <Alert
              type="error"
              showIcon
              style={{ marginBottom: 16 }}
              message={
                <span>
                  Quản lý đã từ chối phiếu. Lý do: <b>{ticket?.rejectionReason || "—"}</b>. Vui lòng chỉnh lại và
                  gửi duyệt.
                </span>
              }
            />
          )}

          {isEdit ? (
            <Row gutter={[16, 0]}>
              <Col xs={24} xl={16}>
                {content}
              </Col>
              <Col xs={24} xl={8}>
                <SamplingHistoryTimeline logs={ticket?.logs ?? []} />
              </Col>
            </Row>
          ) : (
            content
          )}
        </Card>
      </div>
    </Spin>
  );
};

export default SamplingTicketFormView;
