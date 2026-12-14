import React from "react";
import { Form } from "antd";

/**
 * Các trường đã bỏ khỏi form mới (BA chốt theo mock 1920) nhưng VẪN giữ cột DB/DTO và vẫn được
 * map vào template in → đăng ký ẩn để:
 * - sửa phiếu cũ: giá trị đang có được gửi lại nguyên vẹn (onFinish chỉ trả field đã đăng ký);
 * - tạo mới: dùng giá trị mặc định ở initialValues của Form;
 * - nháp tự lưu (getFieldsValue) vẫn giữ các giá trị này.
 */
export const LEGACY_HIDDEN_FIELDS = [
  "methodRequirement", // Yêu cầu về phương pháp
  "methodCustomerDetail",
  "resultCopyCount", // Số bản
  "separatePassedResults", // Tách riêng CT đạt
  "conformityDeclaration", // Công bố hợp quy
  "samplingRequirement", // Lấy mẫu TTKN/KH
  "changeRequest", // Thay đổi YC
  "agreeTerms", // Đồng ý quy định chung
] as const;

/** Control rỗng: chỉ để Form.Item giữ giá trị, không render gì */
const HiddenValue: React.FC<{ value?: unknown; onChange?: (v: unknown) => void }> = () => null;

const HiddenLegacyFields: React.FC = () => (
  <>
    {LEGACY_HIDDEN_FIELDS.map((name) => (
      <Form.Item key={name} name={name} noStyle>
        <HiddenValue />
      </Form.Item>
    ))}
  </>
);

export default React.memo(HiddenLegacyFields);
