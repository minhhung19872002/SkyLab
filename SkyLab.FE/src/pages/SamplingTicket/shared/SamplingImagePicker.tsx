import React, { useRef, useState } from "react";
import { App, Button, Image, Typography } from "antd";
import {
  CameraOutlined,
  CloseOutlined,
  LoadingOutlined,
  PlusOutlined,
} from "../../../components/common/Icon";
import { fileService } from "../../../services/fileService";
import { SamplingImageInput } from "../../../types/samplingTicket";
import { imageUrl } from "./utils";

const { Text } = Typography;

export interface SamplingImagePickerProps {
  value: SamplingImageInput[];
  onChange: (images: SamplingImageInput[]) => void;
  disabled?: boolean;
  /** Hiện nút chụp ảnh trực tiếp bằng camera (mobile / iPad) */
  camera?: boolean;
  /** Mobile / iPad: lưới ảnh 4:3 giãn theo bề rộng (3 cột mobile, 4 cột iPad) thay cho ô vuông cố định */
  grid?: boolean;
  /** Cạnh ô ảnh (px) */
  size?: number;
  /** Viền đỏ khi bắt buộc mà chưa có ảnh */
  error?: boolean;
  /** Nhãn ô thêm ảnh */
  addLabel?: string;
  /** Báo cho cha biết đang tải ảnh (chặn xác nhận khi ảnh chưa lên xong) */
  onUploadingChange?: (uploading: boolean) => void;
}

/**
 * Ô ảnh lấy mẫu: xem (lightbox có hình trước/sau), xóa, thêm nhiều ảnh cùng lúc hoặc chụp từ camera.
 * Tự quản trạng thái đang tải lên (widget độc lập, không drill loading từ cha).
 */
const SamplingImagePicker: React.FC<SamplingImagePickerProps> = ({
  value,
  onChange,
  disabled,
  camera,
  grid,
  size = 88,
  error,
  addLabel = "Thêm hình",
  onUploadingChange,
}) => {
  const { message } = App.useApp();
  const [uploading, setUploading] = useState(false);
  const fileRef = useRef<HTMLInputElement>(null);
  const cameraRef = useRef<HTMLInputElement>(null);
  // Giữ danh sách mới nhất khi upload xong (tránh ghi đè do closure cũ)
  const valueRef = useRef(value);
  valueRef.current = value;

  const handleFiles = async (fileList: FileList | null) => {
    const files = Array.from(fileList || []);
    if (files.length === 0) return;
    const valid: File[] = [];
    for (const f of files) {
      const err = fileService.getValidationError(f);
      if (err) message.error(`${f.name}: ${err}`);
      else valid.push(f);
    }
    if (valid.length === 0) return;
    setUploading(true);
    onUploadingChange?.(true);
    try {
      const results = await fileService.uploadMultipleImages(valid);
      onChange([
        ...valueRef.current,
        ...results.map((r) => ({ fileId: r.fileId, fileName: r.fileName, fileSize: r.fileSize })),
      ]);
    } catch {
      message.error("Tải ảnh lên thất bại, vui lòng thử lại");
    } finally {
      setUploading(false);
      onUploadingChange?.(false);
    }
  };

  const tile: React.CSSProperties = {
    width: size,
    height: size,
    borderRadius: 8,
    position: "relative",
    overflow: "hidden",
    flex: "none",
  };

  const addTile: React.CSSProperties = {
    ...tile,
    border: `1px dashed ${error ? "#cf1322" : "#d9d9d9"}`,
    background: "#fafafa",
    display: "flex",
    flexDirection: "column",
    alignItems: "center",
    justifyContent: "center",
    gap: 4,
    cursor: disabled || uploading ? "not-allowed" : "pointer",
    color: error ? "#cf1322" : "rgba(0,0,0,.65)",
    fontSize: 12,
  };

  const pick = (ref: React.RefObject<HTMLInputElement | null>) => !uploading && ref.current?.click();

  const inputs = (
    <>
      <input
        ref={fileRef}
        type="file"
        accept="image/*"
        multiple
        hidden
        onChange={(e) => {
          handleFiles(e.target.files);
          e.target.value = "";
        }}
      />
      {camera && (
        <input
          ref={cameraRef}
          type="file"
          accept="image/*"
          capture="environment"
          hidden
          onChange={(e) => {
            handleFiles(e.target.files);
            e.target.value = "";
          }}
        />
      )}
    </>
  );

  if (grid) {
    return (
      <div>
        <div className={`sampling-photo-grid${error ? " has-error" : ""}`}>
          <Image.PreviewGroup>
            {value.map((img, idx) => (
              <div key={`${img.fileId}-${idx}`} className="sampling-photo-tile">
                <Image src={imageUrl(img.fileId)} alt={img.fileName} width="100%" height="100%" />
                {!disabled && (
                  <button
                    type="button"
                    className="sampling-photo-del"
                    aria-label={`Xóa ảnh ${idx + 1}`}
                    onClick={() => onChange(value.filter((_, i) => i !== idx))}
                  >
                    <CloseOutlined />
                  </button>
                )}
              </div>
            ))}
          </Image.PreviewGroup>
          {!disabled && (
            <button type="button" className="sampling-photo-add" disabled={uploading} onClick={() => pick(fileRef)}>
              {uploading ? <LoadingOutlined /> : <PlusOutlined />}
              <span>{uploading ? "Đang tải..." : addLabel}</span>
            </button>
          )}
          {!disabled && camera && (
            <button type="button" className="sampling-photo-add" disabled={uploading} onClick={() => pick(cameraRef)}>
              <CameraOutlined />
              <span>Chụp ảnh</span>
            </button>
          )}
        </div>
        {disabled && value.length === 0 && <Text type="secondary">Chưa có hình ảnh</Text>}
        {inputs}
      </div>
    );
  }

  return (
    <div>
      <div style={{ display: "flex", flexWrap: "wrap", gap: 8 }}>
        <Image.PreviewGroup>
          {value.map((img, idx) => (
            <div key={`${img.fileId}-${idx}`} style={{ ...tile, border: "1px solid #f0f0f0" }}>
              <Image
                src={imageUrl(img.fileId)}
                alt={img.fileName}
                width={size}
                height={size}
                style={{ objectFit: "cover" }}
              />
              {!disabled && (
                <Button
                  size="small"
                  shape="circle"
                  icon={<CloseOutlined />}
                  aria-label={`Xóa ${img.fileName}`}
                  onClick={() => onChange(value.filter((_, i) => i !== idx))}
                  style={{
                    position: "absolute",
                    top: 4,
                    right: 4,
                    width: 22,
                    minWidth: 22,
                    height: 22,
                    background: "rgba(0,0,0,.55)",
                    color: "#fff",
                    border: 0,
                  }}
                />
              )}
            </div>
          ))}
        </Image.PreviewGroup>
        {!disabled && (
          <>
            <div
              role="button"
              tabIndex={0}
              style={addTile}
              onClick={() => !uploading && fileRef.current?.click()}
              onKeyDown={(e) => e.key === "Enter" && !uploading && fileRef.current?.click()}
            >
              {uploading ? <LoadingOutlined /> : <PlusOutlined />}
              <span>{uploading ? "Đang tải..." : addLabel}</span>
            </div>
            {camera && (
              <div
                role="button"
                tabIndex={0}
                style={addTile}
                onClick={() => !uploading && cameraRef.current?.click()}
                onKeyDown={(e) => e.key === "Enter" && !uploading && cameraRef.current?.click()}
              >
                <CameraOutlined />
                <span>Chụp ảnh</span>
              </div>
            )}
          </>
        )}
      </div>
      {disabled && value.length === 0 && <Text type="secondary">Chưa có hình ảnh</Text>}
      {inputs}
    </div>
  );
};

export default React.memo(SamplingImagePicker);
