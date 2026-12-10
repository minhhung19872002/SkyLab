import React from "react";
import { Button, Card, Space, Typography } from "antd";
import { SamplingTicketItemDto } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";
import SampleEntryFields from "./SampleEntryFields";
import SamplePickerList from "./SamplePickerList";
import { PickerFilter, SampleDraft, SpecimenTypeOption } from "./utils";

const { Text } = Typography;

export interface BulkTouchPanelProps {
  items: SamplingTicketItemDto[];
  selectedIds: string[];
  draft: SampleDraft;
  specimenTypes: SpecimenTypeOption[];
  canEdit: boolean;
  selectionError: boolean;
  filter: PickerFilter;
  search: string;
  /** Trong hộp thoại (iPad) thì bỏ thanh dính đáy */
  inDialog?: boolean;
  onFilterChange: (f: PickerFilter) => void;
  onSearchChange: (v: string) => void;
  onToggleSelect: (id: string) => void;
  onSelectAllPending: () => void;
  onDraftChange: (patch: Partial<SampleDraft>) => void;
  onApply: () => Promise<void>;
}

/** "Nhập nhiều mẫu cùng lúc" trên mobile / iPad */
const BulkTouchPanel: React.FC<BulkTouchPanelProps> = ({
  items,
  selectedIds,
  draft,
  specimenTypes,
  canEdit,
  selectionError,
  filter,
  search,
  inDialog,
  onFilterChange,
  onSearchChange,
  onToggleSelect,
  onSelectAllPending,
  onDraftChange,
  onApply,
}) => {
  const pendingCount = items.filter((i) => !i.isTaken).length;
  const footer = (
    <>
      <AsyncButton type="primary" size="large" block disabled={!canEdit} onClick={onApply}>
        {`Lưu thông tin cho ${selectedIds.length} mẫu`}
      </AsyncButton>
      <Text type="secondary" style={{ display: "block", textAlign: "center", marginTop: 6, fontSize: 12 }}>
        Sau khi lưu, bạn vẫn sửa riêng từng mẫu được.
      </Text>
    </>
  );
  return (
    <Space direction="vertical" size={12} style={{ width: "100%" }}>
      <Card
        size="small"
        style={{ borderRadius: 12 }}
        title={`Áp dụng ${selectedIds.length} mẫu`}
        extra={
          pendingCount > 0 && (
            <Button size="small" type="link" onClick={onSelectAllPending}>
              {selectedIds.length === pendingCount ? "Bỏ chọn tất cả" : `Chọn tất cả chưa lấy (${pendingCount})`}
            </Button>
          )
        }
      >
        {selectionError && selectedIds.length === 0 && (
          <Text type="danger" style={{ display: "block", marginBottom: 8 }}>
            Chọn ít nhất 1 mẫu chưa lấy
          </Text>
        )}
        <SamplePickerList
          items={items}
          filter={filter}
          search={search}
          multi
          selectedIds={selectedIds}
          maxHeight={inDialog ? 260 : 320}
          onFilterChange={onFilterChange}
          onSearchChange={onSearchChange}
          onPick={onToggleSelect}
          onToggleSelect={onToggleSelect}
        />
      </Card>
      <Card size="small" title="Thông tin chung cho các mẫu đã chọn" style={{ borderRadius: 12 }}>
        <SampleEntryFields
          draft={draft}
          specimenTypes={specimenTypes}
          disabled={!canEdit}
          touch
          imageHint="Cần tối thiểu 1 hình ảnh"
          onChange={onDraftChange}
        />
      </Card>
      {inDialog ? footer : <div className="sampling-mobile-footer">{footer}</div>}
    </Space>
  );
};

export default BulkTouchPanel;
