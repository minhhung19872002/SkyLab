import React from "react";
import { Checkbox } from "antd";
import { ExperimentOutlined, RightOutlined } from "../../../../components/common/Icon";
import type { ServiceCatalogItemDto } from "../../../../services/serviceCatalogService";
import ServiceRow, { type ServiceRowProps } from "./ServiceRow";
import {
  isSelectableService,
  selectionStateOf,
  type PriceEdits,
  type ServiceSpecimenBlock as SpecimenBlockData,
} from "./utils";

export interface ServiceSpecimenBlockProps {
  block: SpecimenBlockData;
  open: boolean;
  edits: PriceEdits;
  editingId: string | null;
  canEdit: boolean;
  canSetPrice: boolean;
  canDelete: boolean;
  /** Các dòng đang tích chọn để áp giá */
  selected: ReadonlySet<string>;
  onToggle: (foldKey: string, open: boolean) => void;
  onStartEdit: (serviceId: string) => void;
  onEditCommit: (service: ServiceCatalogItemDto, value: number | null) => void;
  onEditCancel: () => void;
  onToggleSelect: (serviceIds: readonly string[], checked: boolean) => void;
  onRowAction: ServiceRowProps["onRowAction"];
}

/** Cấp 2: tiêu đề nền mẫu (gập/mở, ô tích chọn cả nền mẫu) + các dòng chỉ tiêu */
const ServiceSpecimenBlock: React.FC<ServiceSpecimenBlockProps> = ({
  block,
  open,
  edits,
  editingId,
  canEdit,
  canSetPrice,
  canDelete,
  selected,
  onToggle,
  onStartEdit,
  onEditCommit,
  onEditCancel,
  onToggleSelect,
  onRowAction,
}) => {
  const selectableIds = canSetPrice ? block.services.filter(isSelectableService).map((s) => s.id) : [];
  const blockSelection = selectionStateOf(selectableIds, selected);
  return (
    <>
      <div className="svc-specimen-line">
        {selectableIds.length > 0 && (
          <Checkbox
            className="svc-check"
            aria-label={`Chọn cả nền mẫu ${block.name}`}
            checked={blockSelection.checked}
            indeterminate={blockSelection.indeterminate}
            onChange={(e) => onToggleSelect(selectableIds, e.target.checked)}
          />
        )}
        <button
          type="button"
          className={`svc-specimen-head${block.isAll ? " is-all" : ""}`}
          aria-expanded={open}
          onClick={() => onToggle(block.foldKey, !open)}
        >
          <RightOutlined className={`svc-chev${open ? " is-open" : ""}`} style={{ fontSize: 12 }} />
          <ExperimentOutlined style={{ fontSize: 14 }} />
          <span className="svc-specimen-name" title={block.name}>
            {block.name}
          </span>
          <span className="svc-specimen-count">{block.services.length} chỉ tiêu</span>
          {block.pendingCount > 0 && <span className="svc-tag-sm">{block.pendingCount} chờ giá</span>}
        </button>
      </div>
      {open &&
        block.services.map((s) => (
          <ServiceRow
            key={s.id}
            service={s}
            specimenName={block.name}
            editedPrice={edits.get(s.id)}
            isEditing={s.id === editingId}
            canEdit={canEdit}
            canSetPrice={canSetPrice}
            canDelete={canDelete}
            onStartEdit={onStartEdit}
            onEditCommit={onEditCommit}
            onEditCancel={onEditCancel}
            selectable={canSetPrice && isSelectableService(s)}
            checked={selected.has(s.id)}
            onToggleSelect={onToggleSelect}
            onRowAction={onRowAction}
          />
        ))}
    </>
  );
};

export default ServiceSpecimenBlock;
