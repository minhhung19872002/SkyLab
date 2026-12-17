import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Image, Modal, Spin, Tooltip, Typography, Upload, message } from "antd";
import type { RcFile } from "antd/es/upload/interface";
import { CloseOutlined, PlusOutlined } from "../../../../components/common/Icon";
import {
  SampleTestingImageDto,
  SampleTestingImageType,
} from "../../../../types/testing";
import fileService from "../../../../services/fileService";
import testingService from "../../../../services/testingService";
import { getApiErrorMessage } from "../../../../utils/errorHandler";

const { Text } = Typography;

/** Tối đa số hình mỗi loại (trước/sau) cho 1 mẫu thử — khớp BE. */
export const MAX_TRIAL_IMAGES_PER_TYPE = 5;

const THUMB = 56;

export interface TrialImagesModalProps {
  open: boolean;
  taskId?: string;
  sampleId?: string;
  sampleTitle?: React.ReactNode;
  indicatorCount: number;
  /** Số mẫu thử của mẫu (= max số mẫu thử giữa các chỉ tiêu). */
  trialCount: number;
  canUpload: boolean;
  onClose: () => void;
  /** Gọi khi danh sách hình thay đổi (upload/xoá) để parent refresh. */
  onChanged?: (sampleId: string, images: SampleTestingImageDto[]) => void;
}

type ImageKey = `${number}-${SampleTestingImageType}`;

const keyOf = (trialNo: number, type: SampleTestingImageType): ImageKey =>
  `${trialNo}-${type}` as ImageKey;

/** Ô danh sách hình của 1 mẫu thử + 1 loại hình. Tự quản trạng thái uploading. */
const TrialImageCell: React.FC<{
  images: SampleTestingImageDto[];
  canUpload: boolean;
  onUpload: (files: RcFile[]) => Promise<void>;
  onDelete: (image: SampleTestingImageDto) => void;
}> = ({ images, canUpload, onUpload, onDelete }) => {
  const [uploading, setUploading] = useState(false);

  const beforeUpload = async (file: RcFile, fileList: RcFile[]) => {
    // Chọn nhiều file → antd gọi beforeUpload cho từng file; chỉ xử lý 1 lần cho cả batch
    if (file !== fileList[0]) return false;
    setUploading(true);
    try {
      await onUpload(fileList);
    } finally {
      setUploading(false);
    }
    return false;
  };

  return (
    <div style={{ display: "flex", flexWrap: "wrap", gap: 6, alignItems: "center" }}>
      <Image.PreviewGroup>
        {images.map((img) => (
          <div
            key={img.id}
            style={{
              position: "relative",
              width: THUMB,
              height: THUMB,
              border: "1px solid #d9d9d9",
              borderRadius: 6,
              overflow: "hidden",
            }}
          >
            <Image
              src={fileService.getFileUrl(img.fileId)}
              alt={img.fileName}
              width={THUMB}
              height={THUMB}
              style={{ objectFit: "cover" }}
            />
            {canUpload && (
              <Tooltip title="Xoá hình">
                <span
                  onClick={(e) => {
                    e.stopPropagation();
                    onDelete(img);
                  }}
                  style={{
                    position: "absolute",
                    top: 2,
                    right: 2,
                    width: 16,
                    height: 16,
                    borderRadius: "50%",
                    background: "rgba(0,0,0,0.55)",
                    color: "#fff",
                    fontSize: 9,
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    cursor: "pointer",
                  }}
                >
                  <CloseOutlined />
                </span>
              </Tooltip>
            )}
          </div>
        ))}
      </Image.PreviewGroup>
      {canUpload && images.length < MAX_TRIAL_IMAGES_PER_TYPE && (
        <Upload
          accept="image/*"
          multiple
          showUploadList={false}
          beforeUpload={beforeUpload}
          disabled={uploading}
        >
          <div
            style={{
              width: THUMB,
              height: THUMB,
              border: "1px dashed #bfbfbf",
              borderRadius: 6,
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
              cursor: uploading ? "wait" : "pointer",
              background: "#fafafa",
            }}
          >
            {uploading ? <Spin size="small" /> : <PlusOutlined style={{ color: "#8c8c8c" }} />}
          </div>
        </Upload>
      )}
      {!canUpload && images.length === 0 && (
        <Text type="secondary" style={{ fontSize: 12 }}>
          Chưa có hình
        </Text>
      )}
    </div>
  );
};

/** Popup "Hình trước / sau thử nghiệm" theo từng mẫu thử của 1 mẫu. */
const TrialImagesModal: React.FC<TrialImagesModalProps> = ({
  open,
  taskId,
  sampleId,
  sampleTitle,
  indicatorCount,
  trialCount,
  canUpload,
  onClose,
  onChanged,
}) => {
  const [images, setImages] = useState<SampleTestingImageDto[]>([]);
  const [loading, setLoading] = useState(false);
  // Đánh dấu đã upload/xoá → báo parent sau khi state cập nhật (tránh side effect trong setState)
  const dirtyRef = useRef(false);

  useEffect(() => {
    if (!dirtyRef.current || !sampleId) return;
    dirtyRef.current = false;
    onChanged?.(sampleId, images);
  }, [images, onChanged, sampleId]);

  useEffect(() => {
    if (!open || !taskId || !sampleId) return;
    let cancelled = false;
    setLoading(true);
    setImages([]);
    testingService
      .getSampleTestingImages(taskId, sampleId)
      .then((res) => {
        if (!cancelled) setImages(res ?? []);
      })
      .catch((err) => {
        if (!cancelled) message.error(getApiErrorMessage(err, "Không tải được hình ảnh"));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [open, taskId, sampleId]);

  const grouped = useMemo(() => {
    const map = new Map<ImageKey, SampleTestingImageDto[]>();
    for (const img of images) {
      const k = keyOf(img.trialNo ?? 1, img.imageType);
      const list = map.get(k);
      if (list) list.push(img);
      else map.set(k, [img]);
    }
    return map;
  }, [images]);

  // Hiện đủ số mẫu thử; nếu có hình thuộc mẫu thử lớn hơn (dữ liệu cũ) vẫn hiện để không mất hình
  const rowCount = useMemo(() => {
    const maxNo = images.reduce((m, img) => Math.max(m, img.trialNo ?? 1), 0);
    return Math.max(1, trialCount, maxNo);
  }, [images, trialCount]);

  const trialNos = useMemo(
    () => Array.from({ length: rowCount }, (_, i) => i + 1),
    [rowCount],
  );

  const countWith = (type: SampleTestingImageType) =>
    trialNos.filter((no) => (grouped.get(keyOf(no, type))?.length ?? 0) > 0).length;

  const handleUpload = useCallback(
    async (trialNo: number, type: SampleTestingImageType, files: RcFile[]) => {
      if (!taskId || !sampleId) return;
      const imageFiles = files.filter((f) => f.type.startsWith("image/"));
      if (imageFiles.length < files.length) {
        message.warning(`Đã bỏ qua ${files.length - imageFiles.length} file không phải hình ảnh`);
      }
      if (imageFiles.length === 0) return;
      const current = grouped.get(keyOf(trialNo, type))?.length ?? 0;
      const remaining = MAX_TRIAL_IMAGES_PER_TYPE - current;
      if (remaining <= 0) {
        message.warning(`Mỗi mẫu thử tối đa ${MAX_TRIAL_IMAGES_PER_TYPE} hình`);
        return;
      }
      if (imageFiles.length > remaining) {
        message.warning(`Chỉ upload được thêm ${remaining} hình cho mẫu thử này`);
      }
      try {
        const uploaded = await testingService.uploadSampleTestingImages(
          taskId,
          sampleId,
          type,
          imageFiles.slice(0, remaining),
          trialNo,
        );
        if (uploaded.length > 0) {
          // BE có thể không trả trialNo → gán theo mẫu thử đang upload
          const withNo = uploaded.map((img) => ({ ...img, trialNo: img.trialNo ?? trialNo }));
          setImages((prev) => [...prev, ...withNo]);
          dirtyRef.current = true;
          message.success(`Đã thêm ${uploaded.length} hình`);
        }
      } catch (err) {
        message.error(getApiErrorMessage(err, "Upload hình ảnh thất bại"));
      }
    },
    [grouped, sampleId, taskId],
  );

  const handleDelete = useCallback(
    (image: SampleTestingImageDto) => {
      Modal.confirm({
        title: "Xoá hình ảnh",
        content: "Bạn có chắc muốn xoá hình này?",
        okText: "Xoá",
        okType: "danger",
        cancelText: "Huỷ",
        onOk: async () => {
          try {
            await testingService.deleteSampleTestingImage(image.id);
            setImages((prev) => prev.filter((x) => x.id !== image.id));
            dirtyRef.current = true;
            message.success("Đã xoá hình");
          } catch (err) {
            message.error(getApiErrorMessage(err, "Xoá hình ảnh thất bại"));
          }
        },
      });
    },
    [],
  );

  const beforeCount = countWith(SampleTestingImageType.BeforeTesting);
  const afterCount = countWith(SampleTestingImageType.AfterTesting);

  const cellStyle: React.CSSProperties = {
    padding: "10px 12px",
    borderBottom: "1px solid #f0f0f0",
    verticalAlign: "top",
  };
  const headStyle: React.CSSProperties = {
    ...cellStyle,
    background: "#fafafa",
    fontWeight: 600,
    fontSize: 13,
    textAlign: "left",
  };

  return (
    <Modal
      open={open}
      title="Hình trước / sau thử nghiệm"
      onCancel={onClose}
      footer={null}
      width={856}
      destroyOnHidden
    >
      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          flexWrap: "wrap",
          gap: 8,
          marginBottom: 12,
          padding: "8px 12px",
          background: "#f5f8ff",
          border: "1px solid #d6e4ff",
          borderRadius: 6,
        }}
      >
        <div>
          <div style={{ fontWeight: 600 }}>{sampleTitle}</div>
          <Text type="secondary" style={{ fontSize: 12 }}>
            {indicatorCount} chỉ tiêu · {rowCount} mẫu thử
          </Text>
        </div>
        <div style={{ display: "flex", gap: 16, fontSize: 13 }}>
          <span>
            Hình trước:{" "}
            <b style={{ color: beforeCount === rowCount ? "#389e0d" : "#d46b08" }}>
              {beforeCount}/{rowCount}
            </b>{" "}
            mẫu thử
          </span>
          <span>
            Hình sau:{" "}
            <b style={{ color: afterCount === rowCount ? "#389e0d" : "#d46b08" }}>
              {afterCount}/{rowCount}
            </b>{" "}
            mẫu thử
          </span>
        </div>
      </div>

      <Spin spinning={loading}>
        <div style={{ maxHeight: "60vh", overflowY: "auto", border: "1px solid #f0f0f0", borderRadius: 6 }}>
          <table style={{ width: "100%", borderCollapse: "collapse" }}>
            <thead style={{ position: "sticky", top: 0, zIndex: 1 }}>
              <tr>
                <th style={{ ...headStyle, width: 120 }}>Mẫu thử</th>
                <th style={headStyle}>Hình trước thử nghiệm</th>
                <th style={headStyle}>Hình sau thử nghiệm</th>
              </tr>
            </thead>
            <tbody>
              {trialNos.map((no) => (
                <tr key={no}>
                  <td style={{ ...cellStyle, fontWeight: 500 }}>Mẫu thử {no}</td>
                  {[SampleTestingImageType.BeforeTesting, SampleTestingImageType.AfterTesting].map(
                    (type) => (
                      <td key={type} style={cellStyle}>
                        <TrialImageCell
                          images={grouped.get(keyOf(no, type)) ?? []}
                          canUpload={canUpload}
                          onUpload={(files) => handleUpload(no, type, files)}
                          onDelete={handleDelete}
                        />
                      </td>
                    ),
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Spin>

      {canUpload && (
        <Text type="secondary" style={{ display: "block", marginTop: 8, fontSize: 12 }}>
          Bấm + để thêm hình cho từng mẫu thử (tối đa {MAX_TRIAL_IMAGES_PER_TYPE} hình mỗi loại). Bấm × để xoá hình.
        </Text>
      )}
    </Modal>
  );
};

export default TrialImagesModal;
