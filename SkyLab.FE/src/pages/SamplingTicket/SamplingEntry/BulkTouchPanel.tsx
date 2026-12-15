import React from "react";
import { Button } from "antd";
import { EditOutlined } from "../../../components/common/Icon";
import { SamplingTicketItemDto } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";
import SampleEntryFields from "./SampleEntryFields";
import { SampleDraft, SpecimenTypeOption } from "./utils";

/** Mobile chỉ hiện vài chip mã mẫu, phần còn lại gom vào "+N mẫu" (bấm để sửa danh sách) */
const MOBILE_CHIP_LIMIT = 6;

export interface BulkTouchPanelProps {
  items: SamplingTicketItemDto[];
  selectedIds: string[];
  draft: SampleDraft;
  specimenTypes: SpecimenTypeOption[];
  canEdit: boolean;
  /** Trong hộp thoại (iPad): hiện đủ chip mã mẫu */
  inDialog?: boolean;
  /** Quay lại màn chọn mẫu */
  onEditSelection: () => void;
  onDraftChange: (patch: Partial<SampleDraft>) => void;
}

/** "Nhập nhiều mẫu" trên mobile / iPad: các mẫu đã chọn + thông tin chung + ảnh */
const BulkTouchPanel: React.FC<BulkTouchPanelProps> = ({
  items,
  selectedIds,
  draft,
  specimenTypes,
  canEdit,
  inDialog,
  onEditSelection,
  onDraftChange,
}) => {
  const selected = new Set(selectedIds);
  const codes = items.filter((i) => selected.has(i.id)).map((i) => i.sampleCode);
  const shown = inDialog ? codes : codes.slice(0, MOBILE_CHIP_LIMIT);
  const hidden = codes.length - shown.length;

  return (
    <>
      <section className="sampling-touch-card">
        <div className="sampling-touch-card-head">
          <h3 className="sampling-touch-card-title">Áp dụng {codes.length} mẫu</h3>
          <Button
            type="text"
            size="large"
            icon={<EditOutlined />}
            aria-label="Sửa danh sách mẫu"
            title="Sửa danh sách mẫu"
            onClick={onEditSelection}
          />
        </div>
        {codes.length === 0 ? (
          <Button type="dashed" block size="large" onClick={onEditSelection}>
            Chọn mẫu cần nhập
          </Button>
        ) : (
          <div className={`sampling-code-chips${inDialog ? " is-scroll" : ""}`}>
            {shown.map((c) => (
              <span key={c} className="sampling-code-chip">
                {c}
              </span>
            ))}
            {hidden > 0 && (
              <button type="button" className="sampling-code-chip is-more" onClick={onEditSelection}>
                +{hidden} mẫu
              </button>
            )}
          </div>
        )}
      </section>
      <SampleEntryFields
        draft={draft}
        specimenTypes={specimenTypes}
        disabled={!canEdit}
        touch
        infoTitle="Thông tin chung cho các mẫu đã chọn"
        imageHint="Cần tối thiểu 1 hình ảnh"
        onChange={onDraftChange}
      />
    </>
  );
};

export interface BulkTouchFooterProps {
  count: number;
  canEdit: boolean;
  /** iPad: thêm nút Hủy cạnh nút lưu */
  onCancel?: () => void;
  onApply: () => Promise<void>;
}

/** Thanh đáy màn nhập nhiều (mobile: dính đáy, iPad: chân hộp thoại) */
export const BulkTouchFooter: React.FC<BulkTouchFooterProps> = ({ count, canEdit, onCancel, onApply }) => (
  <div className={`sampling-touch-actions${onCancel ? " is-row" : ""}`}>
    <div className="sampling-touch-note">
      Thông tin sẽ ghi đè cho tất cả mẫu đã chọn. Sau khi lưu, bạn vẫn sửa riêng từng mẫu được.
    </div>
    {onCancel && (
      <Button size="large" className="sampling-btn-touch" onClick={onCancel}>
        Hủy
      </Button>
    )}
    <AsyncButton
      type="primary"
      size="large"
      block={!onCancel}
      className="sampling-btn-touch"
      disabled={!canEdit || count === 0}
      onClick={onApply}
    >
      {`Lưu thông tin cho ${count} mẫu`}
    </AsyncButton>
  </div>
);

export default BulkTouchPanel;
