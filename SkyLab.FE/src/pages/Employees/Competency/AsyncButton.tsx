import React, { useState } from "react";
import { Button, Upload, type ButtonProps } from "antd";
import { PaperClipOutlined } from "@ant-design/icons";
import { EVIDENCE_ACCEPT } from "./utils";

export interface AsyncButtonProps extends Omit<ButtonProps, "onClick" | "loading"> {
  /** Phải tự try/catch bên trong (không throw) */
  onClick: () => Promise<void>;
}

/** Nút gọi API tự quản loading (CLAUDE.md — Async Button Self-loading Pattern) */
export const AsyncButton = React.memo<AsyncButtonProps>(function AsyncButton({ onClick, disabled, ...rest }) {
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

export interface EvidenceUploadButtonProps {
  label: string;
  disabled?: boolean;
  /** Phải tự try/catch bên trong (không throw) */
  onUpload: (file: File) => Promise<void>;
}

/** Chọn + tải tệp minh chứng (PDF/Word/Excel), tự quản loading */
export const EvidenceUploadButton = React.memo<EvidenceUploadButtonProps>(function EvidenceUploadButton({
  label,
  disabled,
  onUpload,
}) {
  const [loading, setLoading] = useState(false);
  return (
    <Upload
      accept={EVIDENCE_ACCEPT}
      showUploadList={false}
      maxCount={1}
      disabled={disabled || loading}
      beforeUpload={(file) => {
        setLoading(true);
        onUpload(file).finally(() => setLoading(false));
        return Upload.LIST_IGNORE;
      }}
    >
      <Button icon={<PaperClipOutlined />} loading={loading} disabled={disabled || loading}>
        {label}
      </Button>
    </Upload>
  );
});
