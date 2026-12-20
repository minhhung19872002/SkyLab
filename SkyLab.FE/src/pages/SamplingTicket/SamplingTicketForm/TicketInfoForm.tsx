import React from "react";
import { Col, DatePicker, Form, FormInstance, Row, Select, Spin, Typography } from "antd";
import { SamplingTestRequestLookupDto } from "../../../types/samplingTicket";
import { UserLookupDto } from "../../../services/userService";
import { SAMPLER_DEPARTMENT_NAME } from "../shared/utils";

const { Title, Text } = Typography;

export interface TicketFormValues {
  testRequestId?: string;
  samplerId?: string;
  appointmentDate?: import("dayjs").Dayjs;
}

export interface TicketInfoFormProps {
  form: FormInstance<TicketFormValues>;
  options: SamplingTestRequestLookupDto[];
  optionsLoading: boolean;
  samplers: UserLookupDto[];
  samplersLoading: boolean;
  /** Chi nhánh chưa có nhân viên nào thuộc "Phòng nhận mẫu" → dropdown rỗng, hiện cảnh báo */
  noSamplerStaff: boolean;
  disabled?: boolean;
  onSearchTestRequest: (text: string) => void;
  onTestRequestChange: (id?: string) => void;
}

/**
 * "Thông tin phiếu": phiếu thử nghiệm (bắt buộc — số phiếu lấy mẫu chính là số phiếu thử nghiệm),
 * người lấy mẫu (bắt buộc, nhân viên thuộc "Phòng nhận mẫu" của chi nhánh), ngày hẹn (không giới hạn)
 */
const TicketInfoForm: React.FC<TicketInfoFormProps> = ({
  form,
  options,
  optionsLoading,
  samplers,
  samplersLoading,
  noSamplerStaff,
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
            extra="Chỉ hiện phiếu có hình thức “Lấy mẫu tại nhà” và chưa có phiếu lấy mẫu. Số phiếu lấy mẫu = số phiếu thử nghiệm."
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
            name="samplerId"
            label="Người lấy mẫu"
            rules={[{ required: true, message: "Vui lòng chọn người lấy mẫu" }]}
            extra={
              noSamplerStaff ? (
                <Text type="warning">
                  Chi nhánh chưa có nhân viên thuộc “{SAMPLER_DEPARTMENT_NAME}”. Vào Quản lý nhân viên gán phòng ban
                  “{SAMPLER_DEPARTMENT_NAME}” cho người lấy mẫu.
                </Text>
              ) : (
                `Nhân viên thuộc “${SAMPLER_DEPARTMENT_NAME}” của chi nhánh.`
              )
            }
          >
            <Select
              showSearch
              allowClear
              placeholder="Chọn người lấy mẫu"
              optionFilterProp="search"
              loading={samplersLoading}
              notFoundContent={
                samplersLoading ? (
                  <Spin size="small" />
                ) : noSamplerStaff ? (
                  `Chưa có nhân viên thuộc “${SAMPLER_DEPARTMENT_NAME}”`
                ) : (
                  "Không có nhân viên phù hợp"
                )
              }
              options={samplers.map((u) => ({
                value: u.id,
                label: u.departmentName ? `${u.displayName} · ${u.departmentName}` : u.displayName,
                search: `${u.displayName} ${u.userName} ${u.departmentName ?? ""}`,
              }))}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={8}>
          <Form.Item
            name="appointmentDate"
            label="Ngày hẹn lấy mẫu"
            rules={[{ required: true, message: "Vui lòng chọn ngày hẹn lấy mẫu" }]}
          >
            <DatePicker format="DD/MM/YYYY" style={{ width: "100%" }} placeholder="Chọn ngày" />
          </Form.Item>
        </Col>
      </Row>
    </Form>
  </div>
);

export default TicketInfoForm;
