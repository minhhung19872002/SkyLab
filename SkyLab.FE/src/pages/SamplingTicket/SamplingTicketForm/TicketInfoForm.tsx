import React from "react";
import { Col, DatePicker, Form, FormInstance, Input, Row, Select, Spin, Typography } from "antd";
import { SamplingTestRequestLookupDto } from "../../../types/samplingTicket";

const { Title } = Typography;

export interface TicketFormValues {
  testRequestId?: string;
  ticketNumber?: string;
  appointmentDate?: import("dayjs").Dayjs;
}

export interface TicketInfoFormProps {
  form: FormInstance<TicketFormValues>;
  options: SamplingTestRequestLookupDto[];
  optionsLoading: boolean;
  disabled?: boolean;
  onSearchTestRequest: (text: string) => void;
  onTestRequestChange: (id?: string) => void;
}

/** "Thông tin phiếu": phiếu thử nghiệm (bắt buộc), số phiếu lấy mẫu (nhập tay), ngày hẹn (không giới hạn) */
const TicketInfoForm: React.FC<TicketInfoFormProps> = ({
  form,
  options,
  optionsLoading,
  disabled,
  onSearchTestRequest,
  onTestRequestChange,
}) => (
  <div className="detail-section">
    <Title level={5}>Thông tin phiếu</Title>
    <Form form={form} layout="vertical" disabled={disabled} requiredMark>
      <Row gutter={16}>
        <Col xs={24} md={8}>
          <Form.Item
            name="testRequestId"
            label="Phiếu thử nghiệm"
            rules={[{ required: true, message: "Vui lòng chọn phiếu thử nghiệm" }]}
            extra="Chỉ hiện phiếu có hình thức “Lấy mẫu tại nhà” và chưa có phiếu lấy mẫu"
          >
            <Select
              showSearch
              allowClear
              placeholder="Chọn phiếu thử nghiệm"
              filterOption={false}
              onSearch={onSearchTestRequest}
              onChange={(v) => onTestRequestChange(v as string | undefined)}
              notFoundContent={optionsLoading ? <Spin size="small" /> : "Không có phiếu phù hợp"}
              options={options.map((o) => ({
                value: o.id,
                label: `${o.testRequestCode} · ${o.customerName}`,
              }))}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={8}>
          <Form.Item
            name="ticketNumber"
            label="Số phiếu lấy mẫu"
            rules={[
              { required: true, whitespace: true, message: "Vui lòng nhập số phiếu lấy mẫu" },
              { max: 64, message: "Tối đa 64 ký tự" },
            ]}
          >
            <Input placeholder="Nhập số phiếu lấy mẫu" maxLength={64} />
          </Form.Item>
        </Col>
        <Col xs={24} md={8}>
          <Form.Item
            name="appointmentDate"
            label="Ngày hẹn lấy mẫu"
            rules={[{ required: true, message: "Vui lòng chọn ngày hẹn lấy mẫu" }]}
          >
            <DatePicker
              format="DD/MM/YYYY"
              style={{ width: "100%" }}
              placeholder="Chọn ngày"
              className="sampling-date-input"
              // Mặc định picker chỉ lật trái/phải, không dịch ngang → màn hẹp lịch tràn mép trái. Bật shiftX để đẩy vào trong.
              popupAlign={{ overflow: { adjustX: 1, adjustY: 1, shiftX: true } }}
              // Thu ô ngày trên mobile (SamplingTicket.css) để lịch lọt màn hình
              classNames={{ popup: { root: "sampling-date-popup" } }}
            />
          </Form.Item>
        </Col>
      </Row>
    </Form>
  </div>
);

export default TicketInfoForm;
