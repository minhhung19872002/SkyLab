import React, { useState } from "react";
import { Button, Upload } from "antd";
import type { RcFile } from "antd/es/upload/interface";

export interface UploadTriggerProps {
  label: React.ReactNode;
  accept: string;
  /** Handler phải tự try/catch, không ném lỗi ra ngoài */
  onFiles: (files: File[]) => Promise<void>;
  /** "button" = nút antd thường, "side" = nút "+ Thêm" nhỏ ở cột hình */
  variant?: "button" | "side";
  icon?: React.ReactNode;
  ariaLabel?: string;
}

/**
 * Nút chọn file tự quản trạng thái loading (Async Button — Self-loading Pattern).
 * Chọn nhiều file → antd gọi beforeUpload cho từng file; chỉ xử lý 1 lần cho cả lượt chọn.
 */
const UploadTrigger = React.memo<UploadTriggerProps>(function UploadTrigger({
  label,
  accept,
  onFiles,
  variant = "button",
  icon,
  ariaLabel,
}) {
  const [loading, setLoading] = useState(false);

  const beforeUpload = async (file: RcFile, fileList: RcFile[]) => {
    if (file !== fileList[0]) return false;
    setLoading(true);
    try {
      await onFiles(fileList);
    } finally {
      setLoading(false);
    }
    return false;
  };

  return (
    <Upload accept={accept} multiple showUploadList={false} beforeUpload={beforeUpload} disabled={loading}>
      {variant === "side" ? (
        <button type="button" className="tf-side-btn" aria-label={ariaLabel} disabled={loading}>
          {loading ? "Đang tải..." : label}
        </button>
      ) : (
        <Button icon={icon} loading={loading} aria-label={ariaLabel}>
          {label}
        </Button>
      )}
    </Upload>
  );
});

export default UploadTrigger;
