import React from "react";
import { Button, Empty, Image, Modal, Result, Skeleton, Space, Typography } from "antd";
import { EyeOutlined, PictureOutlined } from "../../../components/common/Icon";
import type { SamplingTicketDto, SamplingTicketListItemDto } from "../../../types/samplingTicket";
import { fmtDateTime, imageUrl } from "../shared/utils";

const { Text } = Typography;

export interface SamplingImagePreviewState {
  open: boolean;
  row: SamplingTicketListItemDto;
  ticket: SamplingTicketDto | null;
  loading: boolean;
  error: string | null;
}

export interface SamplingImagePreviewModalProps {
  state: SamplingImagePreviewState | null;
  onClose: () => void;
  onRetry: () => void;
  onViewDetail: () => void;
}

/** Xem nhanh hình ảnh lấy mẫu của 1 phiếu (nhóm theo mẫu, bấm ảnh để phóng to / chuyển ảnh) */
const SamplingImagePreviewModal: React.FC<SamplingImagePreviewModalProps> = ({
  state,
  onClose,
  onRetry,
  onViewDetail,
}) => {
  const row = state?.row;
  const groups = (state?.ticket?.items ?? []).filter((it) => it.images.length > 0);
  const imageTotal = groups.reduce((s, it) => s + it.images.length, 0);

  let body: React.ReactNode;
  if (!state || state.loading) {
    body = <Skeleton active paragraph={{ rows: 4 }} />;
  } else if (state.error) {
    body = (
      <Result
        status="warning"
        title={state.error}
        extra={
          <Button type="primary" onClick={onRetry}>
            Thử lại
          </Button>
        }
      />
    );
  } else if (groups.length === 0) {
    body = <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Phiếu chưa có hình ảnh" />;
  } else {
    body = (
      // 1 PreviewGroup cho cả phiếu → khi phóng to chuyển được qua ảnh của mẫu khác
      <Image.PreviewGroup>
        <div className="sampling-gallery">
          {groups.map((it) => (
            <section key={it.id} className="sampling-gallery-group">
              <div className="sampling-gallery-head">
                <span className="code">{it.sampleCode}</span>
                <span className="name">{it.sampleName}</span>
                <Text type="secondary" className="count">
                  {it.images.length} ảnh
                </Text>
              </div>
              {(it.specimenTypeName || it.quantity || it.takenByName) && (
                <div className="sampling-gallery-meta">
                  {[
                    it.specimenTypeName,
                    it.quantity,
                    it.takenByName ? `Người lấy: ${it.takenByName}${it.takenAt ? ` · ${fmtDateTime(it.takenAt)}` : ""}` : null,
                  ]
                    .filter(Boolean)
                    .join(" · ")}
                </div>
              )}
              <div className="sampling-gallery-thumbs">
                {it.images.map((im) => (
                  <Image
                    key={im.id}
                    src={imageUrl(im.fileId)}
                    alt={im.fileName}
                    width={112}
                    height={112}
                    rootClassName="sampling-gallery-thumb"
                  />
                ))}
              </div>
            </section>
          ))}
        </div>
      </Image.PreviewGroup>
    );
  }

  return (
    <Modal
      open={!!state?.open}
      onCancel={onClose}
      width={880}
      destroyOnHidden
      title={
        <Space size={8} wrap>
          <PictureOutlined style={{ color: "#096dd9" }} />
          <span>Hình ảnh lấy mẫu</span>
          {row && <Text type="secondary">· Phiếu {row.ticketNumber}</Text>}
        </Space>
      }
      footer={
        <Space>
          <Button onClick={onClose}>Đóng</Button>
          <Button type="primary" icon={<EyeOutlined />} onClick={onViewDetail}>
            Xem chi tiết phiếu
          </Button>
        </Space>
      }
    >
      {row && (
        <div className="sampling-gallery-info">
          <span>
            Phiếu thử nghiệm: <b>{row.testRequestCode}</b>
          </span>
          <span className="customer" title={row.customerName}>
            Khách hàng: <b>{row.customerName}</b>
          </span>
          {!state?.loading && !state?.error && imageTotal > 0 && (
            <span>
              Tổng: <b>{imageTotal}</b> ảnh / <b>{groups.length}</b> mẫu
            </span>
          )}
        </div>
      )}
      {body}
    </Modal>
  );
};

export default SamplingImagePreviewModal;
