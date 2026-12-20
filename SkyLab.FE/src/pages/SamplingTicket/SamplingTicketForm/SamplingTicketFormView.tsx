import React from "react";
import { Button, Card, Col, Empty, FormInstance, Row, Space, Spin, Tag } from "antd";
import { ArrowLeftOutlined, SaveOutlined } from "../../../components/common/Icon";
import { UserLookupDto } from "../../../services/userService";
import {
  SamplingTestRequestLookupDto,
  SamplingTestRequestPreviewDto,
  SamplingTicketDisplayStatus,
  SamplingTicketDto,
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
  samplers: UserLookupDto[];
  samplersLoading: boolean;
  /** Chi nhánh chưa có nhân viên nào thuộc "Phòng nhận mẫu" */
  noSamplerStaff: boolean;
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
  samplers,
  samplersLoading,
  noSamplerStaff,
  preview,
  previewLoading,
  onSearchTestRequest,
  onTestRequestChange,
  onCancel,
  onSubmit,
}) => {
  const title = isEdit ? `Sửa phiếu lấy mẫu ${ticket?.ticketNumber ?? ""}` : "Tạo phiếu lấy mẫu";

  const content = (
    <>
      <TicketInfoForm
        form={form}
        options={options}
        optionsLoading={optionsLoading}
        samplers={samplers}
        samplersLoading={samplersLoading}
        noSamplerStaff={noSamplerStaff}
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
            status={ticket?.displayStatus ?? SamplingTicketDisplayStatus.NotSampled}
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
                <AsyncButton type="primary" icon={<SaveOutlined />} onClick={onSubmit}>
                  Lưu
                </AsyncButton>
              </Space>
            </div>
          }
        >
          <div className="sampling-steps-bar">
            <SamplingSteps status={ticket?.status} />
          </div>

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
