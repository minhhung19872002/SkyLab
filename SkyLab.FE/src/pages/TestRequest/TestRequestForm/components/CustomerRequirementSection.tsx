// @ts-nocheck
import React from "react";
import { Form, Input, Radio, Checkbox, Typography } from "antd";
import FormNumericInput from "./FormNumericInput";
import {
  ResultLanguage,
  SampleStorageOption,
  type ComparisonStandardOptionDto,
} from "../../../../types/testRequest";
import ComparisonStandardInput from "./ComparisonStandardInput";

const { Title, Text } = Typography;

const YES_NO_OPTIONS = [
  { label: "Có", value: true },
  { label: "Không", value: false },
];

export interface CustomerRequirementSectionProps {
  isFieldLocked: (fieldName: string) => boolean;
  comparisonStandardOptions: ComparisonStandardOptionDto[];
}

/**
 * "Yêu cầu của khách hàng" (form phiếu mới, theo mock 1920):
 * trả kết quả, ngôn ngữ, tiêu chuẩn so sánh, QR công khai, trả lại mẫu, lưu mẫu, nhà thầu phụ, yêu cầu khác.
 */
const CustomerRequirementSection: React.FC<CustomerRequirementSectionProps> = ({
  isFieldLocked,
  comparisonStandardOptions,
}) => {
  const form = Form.useFormInstance();
  const sampleStorageOption = Form.useWatch("sampleStorageOption", form);
  const isStoringSample = sampleStorageOption === SampleStorageOption.Yes;

  // Không lưu mẫu → xóa số ngày lưu (BE cũng bỏ giá trị khi Lưu mẫu = Không)
  React.useEffect(() => {
    if (sampleStorageOption !== undefined && !isStoringSample) {
      if (form.getFieldValue("sampleStorageDays") != null) {
        form.setFieldValue("sampleStorageDays", null);
      }
    }
  }, [form, sampleStorageOption, isStoringSample]);

  const locked = isFieldLocked("customerRequirements");

  return (
    <div className="form-section">
      <Title level={5} className="section-title">
        Yêu cầu của khách hàng
      </Title>
      <div className="section-body">
        <div className="trf-block">
          <div className="trf-grid2" style={{ gap: "16px 32px" }}>
            <Form.Item label="Trả kết quả">
              <div className="trf-checkgrid" role="group" aria-label="Trả kết quả">
                <Form.Item name="deliveryDirectPickup" valuePropName="checked" noStyle>
                  <Checkbox disabled={locked}>Trực tiếp</Checkbox>
                </Form.Item>
                <Form.Item name="deliveryPostal" valuePropName="checked" noStyle>
                  <Checkbox disabled={locked}>Thư (bưu điện)</Checkbox>
                </Form.Item>
                <Form.Item name="deliveryEmail" valuePropName="checked" noStyle>
                  <Checkbox disabled={locked}>Email</Checkbox>
                </Form.Item>
                <Form.Item name="deliveryFax" valuePropName="checked" noStyle>
                  <Checkbox disabled={locked}>Fax</Checkbox>
                </Form.Item>
              </div>
            </Form.Item>
            <Form.Item name="resultLanguage" label="Ngôn ngữ phiếu kết quả">
              <Radio.Group disabled={locked} style={{ width: "100%" }}>
                <div className="trf-checkgrid">
                  <Radio value={ResultLanguage.Vietnamese}>Tiếng Việt</Radio>
                  <Radio value={ResultLanguage.English}>Tiếng Anh</Radio>
                  <Radio value={ResultLanguage.VietnameseAndEnglish}>Việt - Anh</Radio>
                </div>
              </Radio.Group>
            </Form.Item>
          </div>
        </div>

        <div className="trf-block">
          <Form.Item name="comparisonStandards" label="Tiêu chuẩn so sánh">
            <ComparisonStandardInput options={comparisonStandardOptions} disabled={locked} />
          </Form.Item>
        </div>

        <div className="trf-block">
          <div className="trf-grid2" style={{ gap: "16px 32px" }}>
            <Form.Item
              name="publicResultViaQr"
              label="Đồng ý công khai phiếu kết quả thông qua mã QR code trên phiếu kết quả"
            >
              <Radio.Group options={YES_NO_OPTIONS} disabled={locked} />
            </Form.Item>
            <Form.Item name="returnStoredSample" label="Yêu cầu trả lại mẫu">
              <Radio.Group options={YES_NO_OPTIONS} disabled={locked} />
            </Form.Item>
            <Form.Item label="Lưu mẫu">
              <div style={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: "6px 16px" }}>
                <Form.Item name="sampleStorageOption" noStyle>
                  <Radio.Group disabled={locked}>
                    <Radio value={SampleStorageOption.Yes}>Có</Radio>
                    <Radio value={SampleStorageOption.No}>Không</Radio>
                  </Radio.Group>
                </Form.Item>
                <span style={{ display: "inline-flex", alignItems: "center", gap: 6 }}>
                  <Text type={isStoringSample ? undefined : "secondary"}>Thời gian lưu mẫu</Text>
                  <Form.Item
                    name="sampleStorageDays"
                    noStyle
                    rules={[
                      {
                        validator: (_, v) =>
                          !isStoringSample || v == null || (v >= 1 && v <= 3650)
                            ? Promise.resolve()
                            : Promise.reject(new Error("Thời gian lưu mẫu từ 1 đến 3650 ngày")),
                      },
                    ]}
                  >
                    <FormNumericInput
                      thousandSeparator={false}
                      decimalScale={0}
                      isAllowed={({ floatValue }) => floatValue == null || floatValue <= 3650}
                      placeholder="Số ngày"
                      disabled={locked || !isStoringSample}
                      size="middle"
                      style={{ width: 90 }}
                    />
                  </Form.Item>
                  <Text type={isStoringSample ? undefined : "secondary"}>ngày</Text>
                </span>
              </div>
            </Form.Item>
          </div>
        </div>

        <div className="trf-block">
          <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
            <Form.Item name="subcontractor" label="Nhà thầu phụ (nếu có)">
              <Input placeholder="Tên nhà thầu phụ" maxLength={256} disabled={locked} />
            </Form.Item>
            <Form.Item name="otherRequirements" label="Yêu cầu khác">
              <Input.TextArea
                rows={3}
                maxLength={1000}
                placeholder="Nhập yêu cầu khác"
                disabled={locked}
              />
            </Form.Item>
          </div>
        </div>
      </div>
    </div>
  );
};

export default React.memo(CustomerRequirementSection);
