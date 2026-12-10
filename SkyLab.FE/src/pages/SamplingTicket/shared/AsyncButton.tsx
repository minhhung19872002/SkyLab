import React, { useState } from "react";
import { Button, ButtonProps } from "antd";

export interface AsyncButtonProps extends Omit<ButtonProps, "onClick" | "loading"> {
  /** Handler phải tự try/catch (không re-throw) để Promise luôn resolve */
  onClick: () => Promise<void>;
}

/** Nút gọi API tự quản loading (pattern self-loading, không drill state từ cha) */
const AsyncButton = React.memo<AsyncButtonProps>(function AsyncButton({ onClick, disabled, ...rest }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      {...rest}
      loading={loading}
      disabled={disabled || loading}
      onClick={async (e) => {
        e.stopPropagation();
        setLoading(true);
        try {
          await onClick();
        } finally {
          setLoading(false);
        }
      }}
    />
  );
});

export default AsyncButton;
