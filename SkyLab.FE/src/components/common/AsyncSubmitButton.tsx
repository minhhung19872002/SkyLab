import React, { useState } from "react";
import { Button, type ButtonProps } from "antd";

export interface AsyncSubmitButtonProps {
  label: React.ReactNode;
  /** Handler phải tự try/catch, không ném lỗi ra ngoài */
  onSubmit: () => Promise<void>;
  /** Chỉ cho trạng thái bên ngoài; loading của chính nút do nút tự quản */
  disabled?: boolean;
  type?: ButtonProps["type"];
  danger?: boolean;
  icon?: React.ReactNode;
  size?: ButtonProps["size"];
}

/** Nút gọi API tự quản trạng thái loading (xem "Async Button — Self-loading Pattern" trong CLAUDE.md) */
const AsyncSubmitButton = React.memo<AsyncSubmitButtonProps>(function AsyncSubmitButton({
  label,
  onSubmit,
  disabled,
  type = "primary",
  danger,
  icon,
  size,
}) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type={type}
      danger={danger}
      icon={icon}
      size={size}
      loading={loading}
      disabled={disabled || loading}
      onClick={async (e) => {
        e.stopPropagation();
        setLoading(true);
        try {
          await onSubmit();
        } finally {
          setLoading(false);
        }
      }}
    >
      {label}
    </Button>
  );
});

export default AsyncSubmitButton;
