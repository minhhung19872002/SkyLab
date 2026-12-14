// @ts-nocheck
import React from "react";
import { Form, Input, Radio } from "antd";

export interface AlternatePartyField {
  name: string;
  label: string;
  required?: boolean;
  requiredMessage?: string;
  placeholder?: string;
  maxLength: number;
  /** true = chiếm cả 2 cột của lưới */
  full?: boolean;
  type?: "email";
}

export interface AlternatePartyBlockProps {
  /** Tiêu đề khối, vd "Đơn vị nhận báo cáo kết quả" */
  title: string;
  /** Số thứ tự hiển thị trong badge (theo mock: 10, 11) */
  order?: number;
  /** Field boolean: false = "Như trên" (dùng TT khách hàng), true = "Khác" */
  flagName: string;
  fields: AlternatePartyField[];
  disabled?: boolean;
}

/**
 * Khối "Như trên / Khác" (Đơn vị nhận báo cáo KQ, Thông tin xuất hóa đơn).
 * Chọn "Như trên" → ẩn các ô và KHÔNG gửi giá trị (BE cũng xóa trắng các ô khi cờ = false).
 */
const AlternatePartyBlock: React.FC<AlternatePartyBlockProps> = ({
  title,
  order,
  flagName,
  fields,
  disabled,
}) => {
  const form = Form.useFormInstance();
  const isOther = Form.useWatch(flagName, form) === true;

  return (
    <div className="trf-alt-box">
      <div className="trf-alt-head">
        <span>
          {order != null && <span className="trf-nb">{order}</span>}
          {title}
        </span>
        <Form.Item name={flagName} noStyle>
          <Radio.Group
            className="trf-seg"
            optionType="button"
            buttonStyle="solid"
            disabled={disabled}
            aria-label={title}
            options={[
              { label: "Như trên", value: false },
              { label: "Khác", value: true },
            ]}
          />
        </Form.Item>
      </div>
      {isOther ? (
        <div className="trf-grid2">
          {fields.map((f) => (
            <Form.Item
              key={f.name}
              className={f.full ? "s2" : undefined}
              name={f.name}
              label={f.label}
              rules={[
                ...(f.required
                  ? [
                      {
                        required: true,
                        whitespace: true,
                        message: f.requiredMessage || `Vui lòng nhập ${f.label.toLowerCase()}`,
                      },
                    ]
                  : []),
                ...(f.type === "email"
                  ? [{ type: "email", message: "Email không hợp lệ" }]
                  : []),
              ]}
            >
              <Input
                placeholder={f.placeholder || `Nhập ${f.label.toLowerCase()}`}
                maxLength={f.maxLength}
                disabled={disabled}
              />
            </Form.Item>
          ))}
        </div>
      ) : (
        <div className="trf-alt-note">Dùng thông tin khách hàng ở trên.</div>
      )}
    </div>
  );
};

export default React.memo(AlternatePartyBlock);
