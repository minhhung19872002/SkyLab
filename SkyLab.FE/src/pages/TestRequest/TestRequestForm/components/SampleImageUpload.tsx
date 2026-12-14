import React, { useState, useRef } from "react";
import { Upload, Tooltip, message } from "antd";
import {
  PlusOutlined,
  CloseOutlined,
  LoadingOutlined,
  CloudOutlined,
} from "../../../../components/common/Icon";
import type { UploadProps, RcFile } from "antd/es/upload/interface";
import { fileService } from "../../../../services/fileService";
import { AttachmentInfo } from "../types";
import SampleImagePreviewModal from "./SampleImagePreviewModal";

// Re-export AttachmentInfo for convenience
export type { AttachmentInfo } from "../types";

interface SampleImageUploadProps {
  attachments: AttachmentInfo[];
  onChange: (attachments: AttachmentInfo[]) => void;
  disabled?: boolean;
  /** Tiêu đề phía trên (VD: "Hình ảnh mẫu 4") */
  title?: React.ReactNode;
}

/** Giới hạn khớp với fileService.getValidationError */
const FILE_HINT = "JPG, PNG, GIF, BMP, WEBP, tối đa 10 MB/ảnh";

/**
 * Ô ảnh mẫu (mock 1920): tiêu đề + gợi ý định dạng, các ảnh dạng ô vuông lớn,
 * ô "Thêm ảnh" viền đứt, dòng gợi ý bên dưới. Bấm ảnh để xem, X để xoá.
 */
const SampleImageUpload: React.FC<SampleImageUploadProps> = ({
  attachments = [],
  onChange,
  disabled = false,
  title = "Hình ảnh",
}) => {
  const [uploading, setUploading] = useState(false);
  const [previewVisible, setPreviewVisible] = useState(false);

  // Use refs to batch files from multi-select
  const pendingFilesRef = useRef<RcFile[]>([]);
  const uploadTimeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  // Handle multiple file upload
  const handleBeforeUpload = (file: RcFile): boolean => {
    // Validate each file
    const error = fileService.getValidationError(file);
    if (error) {
      message.error(`${file.name}: ${error}`);
      return false;
    }

    // Add file to pending batch
    pendingFilesRef.current.push(file);

    // Clear previous timeout and set new one
    // This ensures we wait until all files from the selection are collected
    if (uploadTimeoutRef.current) {
      clearTimeout(uploadTimeoutRef.current);
    }

    uploadTimeoutRef.current = setTimeout(() => {
      const filesToUpload = [...pendingFilesRef.current];
      pendingFilesRef.current = [];
      if (filesToUpload.length > 0) {
        uploadFiles(filesToUpload);
      }
    }, 100);

    return false; // Prevent default upload behavior
  };

  // Upload all pending files with offline support
  const uploadFiles = async (files: RcFile[]) => {
    if (files.length === 0) return;

    setUploading(true);

    try {
      // Upload files with offline support
      const results = await fileService.uploadMultipleImagesOffline(files);

      const newAttachments: AttachmentInfo[] = results.map((result) => ({
        fileId: result.fileId,
        fileName: result.fileName,
        fileSize: result.fileSize,
        url: result.url,
        isOffline: result.isOffline,
      }));

      onChange([...attachments, ...newAttachments]);

      const offlineCount = results.filter((r) => r.isOffline).length;
      const onlineCount = results.length - offlineCount;

      if (offlineCount > 0 && onlineCount > 0) {
        message.info(
          `Đã tải ${onlineCount} hình ảnh. ${offlineCount} hình ảnh sẽ được đồng bộ khi có mạng.`
        );
      } else if (offlineCount > 0) {
        message.info(
          `${offlineCount} hình ảnh được lưu tạm. Sẽ đồng bộ khi có mạng.`
        );
      } else {
        message.success(`Đã tải ${results.length} hình ảnh thành công`);
      }
    } catch (error: any) {
      console.error("Upload error:", error);
      message.error(error?.response?.data?.message || "Không thể tải hình ảnh");
    } finally {
      setUploading(false);
    }
  };

  // Handle remove attachment
  const handleRemove = async (fileId: string) => {
    // If it's an offline file, remove from IndexedDB
    if (fileService.isOfflineFile(fileId)) {
      await fileService.removePendingUpload(fileId);
    }
    const newAttachments = attachments.filter((a) => a.fileId !== fileId);
    onChange(newAttachments);
  };

  const uploadProps: UploadProps = {
    beforeUpload: handleBeforeUpload,
    showUploadList: false,
    accept: "image/jpeg,image/png,image/gif,image/bmp,image/webp",
    disabled: disabled || uploading,
    multiple: true,
  };

  const hasImages = attachments.length > 0;

  return (
    <div className="trf-img">
      <div className="trf-img-title">
        {title} · {FILE_HINT}
      </div>

      <div className="trf-img-list">
        {attachments.map((attachment) => (
          <Tooltip
            key={attachment.fileId}
            title={attachment.isOffline ? "Chờ đồng bộ khi có mạng" : attachment.fileName}
          >
            <div
              className={`trf-img-thumb${attachment.isOffline ? " is-offline" : ""}`}
              onClick={() => setPreviewVisible(true)}
            >
              <img src={attachment.url} alt={attachment.fileName} />
              {attachment.isOffline && (
                <span className="trf-img-offline">
                  <CloudOutlined />
                </span>
              )}
              {!disabled && (
                <button
                  type="button"
                  className="trf-img-remove"
                  aria-label="Xoá ảnh"
                  onClick={(e) => {
                    e.stopPropagation();
                    handleRemove(attachment.fileId);
                  }}
                >
                  <CloseOutlined />
                </button>
              )}
            </div>
          </Tooltip>
        ))}

        {!disabled && (
          <Upload {...uploadProps}>
            <button type="button" className="trf-img-add" disabled={uploading}>
              {uploading ? <LoadingOutlined spin /> : <PlusOutlined />}
              <span>{uploading ? "Đang tải..." : "Thêm ảnh"}</span>
            </button>
          </Upload>
        )}
      </div>

      <div className="trf-img-hint">
        {hasImages
          ? `${attachments.length} ảnh · bấm vào ảnh để xem lớn`
          : "Chưa có ảnh. Có thể chọn nhiều ảnh cùng lúc (ảnh nhãn mẫu, bao bì, tình trạng mẫu)."}
      </div>

      {/* Preview Modal */}
      <SampleImagePreviewModal
        visible={previewVisible}
        attachments={attachments}
        onClose={() => setPreviewVisible(false)}
        onRemove={disabled ? undefined : handleRemove}
      />
    </div>
  );
};

export default SampleImageUpload;
