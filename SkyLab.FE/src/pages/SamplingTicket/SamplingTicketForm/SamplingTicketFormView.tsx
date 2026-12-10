import React from "react";
import { Alert, Button, Card, Col, FormInstance, Row, Space, Spin, Typography } from "antd";
import { ArrowLeftOutlined, SendOutlined } from "../../../components/common/Icon";
import {
  SamplingTestRequestLookupDto,
  SamplingTestRequestPreviewDto,
  SamplingTicketDisplayStatus,
  SamplingTicketDto,
  SamplingTicketStatus,
} from "../../../types/samplingTicket";
import "../SamplingTicket.css";
import AsyncButton from "../shared/AsyncButton";
import CustomerInfoCard from "../shared/CustomerInfoCard";
import SamplingHistoryTimeline from "../shared/SamplingHistoryTimeline";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import SamplingSteps from "../shared/SamplingSteps";
import SampleListTable from "./SampleListTable";
import TicketInfoForm, { TicketFormValues } from "./TicketInfoForm";

const { Title, Text } = Typography;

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
  const title = isEdit ? `Phiếu lấy mẫu ${ticket?.ticketNumber ?? ""}` : "Tạo phiếu lấy mẫu";
  const submitLabel = isRejected ? "Gửi duyệt lại" : isEdit ? "Lưu & gửi duyệt" : "Gửi duyệt";

  return (
    <Spin spinning={loading}>
      <Space direction="vertical" size={12} style={{ width: "100%" }}>
        <Card style={{ borderRadius: 12 }} styles={{ body: { padding: "14px 20px" } }}>
          <div style={{ display: "flex", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
            <Button type="text" icon={<ArrowLeftOutlined />} onClick={onCancel} aria-label="Quay lại" />
            <Title level={4} style={{ margin: 0 }}>
              {title}
            </Title>
            {ticket ? (
              <SamplingStatusTag status={ticket.displayStatus} />
            ) : (
              <Text type="secondary">Phiếu mới</Text>
            )}
            <div style={{ flex: 1 }} />
            <Space>
              <Button onClick={onCancel}>Hủy</Button>
              <AsyncButton type="primary" icon={<SendOutlined />} onClick={onSubmit}>
                {submitLabel}
              </AsyncButton>
            </Space>
          </div>
          <div style={{ marginTop: 14 }}>
            <SamplingSteps status={ticket?.status} />
          </div>
        </Card>

        {isRejected && (
          <Alert
            type="error"
            showIcon
            message={
              <span>
                Quản lý đã từ chối phiếu. Lý do: <b>{ticket?.rejectionReason || "—"}</b>. Vui lòng chỉnh lại và gửi
                duyệt.
              </span>
            }
          />
        )}

        <Row gutter={[12, 12]}>
          <Col xs={24} xl={isEdit ? 17 : 24}>
            <Space direction="vertical" size={12} style={{ width: "100%" }}>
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
                <Card size="small" style={{ borderRadius: 12 }}>
                  <Spin spinning={previewLoading}>
                    <Text type="secondary">
                      Chọn phiếu thử nghiệm để xem thông tin hợp đồng, khách hàng và mẫu.
                    </Text>
                  </Spin>
                </Card>
              )}
            </Space>
          </Col>
          {isEdit && (
            <Col xs={24} xl={7}>
              <SamplingHistoryTimeline logs={ticket?.logs ?? []} />
            </Col>
          )}
        </Row>
      </Space>
    </Spin>
  );
};

export default SamplingTicketFormView;
