import React from "react";
import { Input } from "antd";
import { NumericFormat, type NumericFormatProps } from "react-number-format";

export interface FormNumericInputProps
  extends Omit<NumericFormatProps, "value" | "onChange" | "onValueChange" | "customInput" | "size"> {
  /** Kích thước antd Input (không phải thuộc tính size của thẻ input HTML) */
  size?: "small" | "middle" | "large";
  /** antd Form.Item truyền vào: giá trị số (không có ký tự format) */
  value?: number | null;
  onChange?: (value: number | null) => void;
  [key: string]: unknown;
}

/**
 * NumericFormat (định dạng vi-VN: "." nghìn, "," thập phân) dùng được trực tiếp trong antd Form.Item:
 * Form.Item nhận về số (floatValue), không phải chuỗi đã format.
 */
const FormNumericInput: React.FC<FormNumericInputProps> = ({
  value,
  onChange,
  ...rest
}) => (
  <NumericFormat
    thousandSeparator="."
    decimalSeparator=","
    allowNegative={false}
    customInput={Input}
    {...rest}
    value={value ?? ""}
    onValueChange={(values, sourceInfo) => {
      // Chỉ phản hồi khi người dùng gõ — tránh vòng lặp khi value đổi từ ngoài vào
      if (sourceInfo.source === "event") onChange?.(values.floatValue ?? null);
    }}
  />
);

export default FormNumericInput;
