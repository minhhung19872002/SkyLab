import React from "react";
import { Input } from "antd";
import type { InputProps } from "antd";
import { toNonNegativeIntegerFormValue, type NonNegativeIntegerFormValue } from "./nonNegativeInteger";

export interface NonNegativeIntegerFormInputProps
  extends Omit<InputProps, "value" | "onChange" | "defaultValue" | "type"> {
  value?: NonNegativeIntegerFormValue;
  onChange?: (value: NonNegativeIntegerFormValue) => void;
}

/**
 * Ô số nguyên không âm cho antd Form.Item (dùng kèm nonNegativeIntegerRules).
 * Giữ nguyên chữ người dùng gõ ("-5", "12.5", "abc") để Form báo lỗi và chặn Lưu,
 * không tự bỏ dấu "-" / "." như NumericFormat (bug #49 reopen).
 */
const NonNegativeIntegerFormInput: React.FC<NonNegativeIntegerFormInputProps> = ({
  value,
  onChange,
  ...rest
}) => (
  <Input
    {...rest}
    inputMode="numeric"
    value={value === null || value === undefined ? "" : String(value)}
    onChange={(e) => onChange?.(toNonNegativeIntegerFormValue(e.target.value))}
  />
);

export default NonNegativeIntegerFormInput;
