// @ts-nocheck
import React from "react";
import { Form, Input, Button } from "antd";
import { PlusOutlined, CloseOutlined } from "@ant-design/icons";
import FormNumericInput from "./FormNumericInput";
import { formatVnd, sumOtherServices } from "./costUtils";

const MAX_OTHER_SERVICES = 100;
const MAX_PRICE = 999_999_999_999;

export interface OtherServicesSectionProps {
  disabled?: boolean;
}

/**
 * "Dịch vụ khác": các dòng tên + giá, cộng vào tổng phiếu.
 * Dòng trống (không tên, giá 0) bị bỏ khi lưu; có giá thì bắt buộc có tên.
 */
const OtherServicesSection: React.FC<OtherServicesSectionProps> = ({ disabled }) => {
  const form = Form.useFormInstance();
  const otherServices = Form.useWatch("otherServices", form);
  const total = sumOtherServices(otherServices);

  return (
    <div className="form-section">
      <Form.List name="otherServices">
        {(fields, { add, remove }) => (
          <>
            <div className="section-head">
              <span>Dịch vụ khác</span>
              <Button
                size="middle"
                icon={<PlusOutlined />}
                onClick={() => add({ name: "", price: null })}
                disabled={disabled || fields.length >= MAX_OTHER_SERVICES}
                style={{ color: "#096dd9", borderColor: "#91caff", borderRadius: 8 }}
              >
                Thêm dịch vụ khác
              </Button>
            </div>

            <div className="trf-th trf-orow">
              <span className="c-idx">STT</span>
              <span className="c-name">Dịch vụ khác</span>
              <span className="trf-num c-price">Giá (VNĐ)</span>
              <span className="c-empty" />
            </div>

            {fields.length === 0 && (
              <div style={{ padding: 16, color: "#595959" }}>
                Chưa có dịch vụ khác. Nhấn “Thêm dịch vụ khác” nếu có.
              </div>
            )}

            {fields.map((field, index) => (
              <div key={field.key} className="trf-tr trf-orow">
                <span className="c-idx">{index + 1}</span>
                <Form.Item
                  className="c-name"
                  name={[field.name, "name"]}
                  dependencies={[["otherServices", field.name, "price"]]}
                  rules={[
                    ({ getFieldValue }) => ({
                      validator: (_, v) => {
                        const price = getFieldValue(["otherServices", field.name, "price"]);
                        if ((v || "").trim() || !price) return Promise.resolve();
                        return Promise.reject(new Error("Vui lòng nhập tên dịch vụ"));
                      },
                    }),
                  ]}
                >
                  <Input
                    size="middle"
                    placeholder="Tên dịch vụ khác"
                    aria-label="Tên dịch vụ khác"
                    maxLength={256}
                    disabled={disabled}
                  />
                </Form.Item>
                <Form.Item className="c-price" name={[field.name, "price"]}>
                  <FormNumericInput
                    size="middle"
                    decimalScale={0}
                    isAllowed={({ floatValue }) => floatValue == null || floatValue <= MAX_PRICE}
                    placeholder="0"
                    aria-label="Giá dịch vụ khác"
                    disabled={disabled}
                    style={{ width: "100%", textAlign: "right" }}
                  />
                </Form.Item>
                <Button
                  type="text"
                  size="middle"
                  icon={<CloseOutlined />}
                  aria-label="Xóa dịch vụ khác"
                  className="trf-ib trf-ib-danger c-del"
                  onClick={() => remove(field.name)}
                  disabled={disabled}
                />
              </div>
            ))}

            <div className="trf-tfoot trf-orow">
              <span className="c-label">Tổng tiền dịch vụ khác</span>
              <span className="trf-num trf-amount c-amt">{formatVnd(total)}</span>
              <span className="c-empty" />
            </div>
          </>
        )}
      </Form.List>
    </div>
  );
};

export default React.memo(OtherServicesSection);
