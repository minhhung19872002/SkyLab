import React, { useState } from "react";
import { Button } from "antd";

export interface CreateServicesButtonProps {
  label: string;
  disabled?: boolean;
  /** Handler tự try/catch, không re-throw */
  onSubmit: () => Promise<void>;
}

/** Nút "Tạo N dịch vụ" / "Lưu thay đổi" — tự quản loading */
const CreateServicesButton = React.memo<CreateServicesButtonProps>(function CreateServicesButton({ label, disabled, onSubmit }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="primary"
      style={{ height: 38, padding: "0 18px", borderRadius: 8, fontWeight: 500 }}
      loading={loading}
      disabled={disabled || loading}
      onClick={async () => {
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

export default CreateServicesButton;
