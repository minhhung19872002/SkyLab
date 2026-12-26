import React, { useRef, useState } from "react";
import { Button, Checkbox, Input, Tag, Tooltip } from "antd";
import { NumericFormat } from "react-number-format";
import { IndicatorName } from "../../../../components/common";
import { MeasureUnitLabel, storedUnitHtml } from "../../../../components/common/MeasureUnitSelect";
import { CheckCircleOutlined, DeleteOutlined, StopOutlined } from "../../../../components/common/Icon";
import type { ServiceCatalogItemDto } from "../../../../services/serviceCatalogService";
import { formatPrice, isSubRow, otherGroupNamesOf, PENDING_PRICE_LABEL } from "./utils";

export type ServiceRowAction = "toggle" | "delete";

export interface ServiceRowProps {
  service: ServiceCatalogItemDto;
  specimenName: string;
  /** Giá đã sửa chưa lưu (undefined = chưa sửa) */
  editedPrice?: number;
  isEditing: boolean;
  canEdit: boolean;
  canDelete: boolean;
  onStartEdit: (serviceId: string) => void;
  onEditCommit: (service: ServiceCatalogItemDto, value: number | null) => void;
  onEditCancel: () => void;
  /** Hiện ô tích chọn dòng (có quyền sửa giá + dịch vụ đang dùng) */
  selectable: boolean;
  checked: boolean;
  onToggleSelect: (serviceIds: readonly string[], checked: boolean) => void;
  /** Ngừng / kích hoạt lại, xóa dòng (cha hỏi xác nhận khi xóa). Promise luôn resolve — cha tự bắt lỗi. */
  onRowAction: (action: ServiceRowAction, service: ServiceCatalogItemDto) => Promise<void>;
}

/**
 * Ô nhập giá tự giữ giá trị đang gõ (local state) → gõ phím chỉ render lại ô này.
 * Chỉ báo lên cha khi Enter / blur (ghi nhận) hoặc Esc (bỏ).
 */
const PriceEditInput = React.memo<{
  service: ServiceCatalogItemDto;
  initialValue: number | null;
  ariaLabel: string;
  onCommit: (service: ServiceCatalogItemDto, value: number | null) => void;
  onCancel: () => void;
}>(function PriceEditInput({ service, initialValue, ariaLabel, onCommit, onCancel }) {
  const [value, setValue] = useState<number | null>(initialValue);
  // Enter rồi blur (hoặc Esc rồi blur khi ô bị gỡ) chỉ xử lý 1 lần
  const doneRef = useRef(false);
  const finish = (commit: boolean) => {
    if (doneRef.current) return;
    doneRef.current = true;
    if (commit) onCommit(service, value);
    else onCancel();
  };

  return (
    <NumericFormat
      autoFocus
      aria-label={ariaLabel}
      className="svc-price-input"
      value={value ?? ""}
      onValueChange={(values) => setValue(values.floatValue ?? null)}
      allowNegative={false}
      decimalScale={0}
      thousandSeparator="."
      decimalSeparator=","
      customInput={Input}
      onKeyDown={(e: React.KeyboardEvent) => {
        if (e.key === "Enter") {
          e.preventDefault();
          finish(true);
        }
        if (e.key === "Escape") {
          e.preventDefault();
          finish(false);
        }
      }}
      onBlur={() => finish(true)}
    />
  );
});

const SubcontractCell: React.FC<{ service: ServiceCatalogItemDto }> = ({ service }) => {
  if (!service.isSubcontract) {
    return (
      <span className="svc-sub-none" title="Không có hợp đồng phụ">
        —
      </span>
    );
  }
  // BA TIHE_1811: ẩn đơn vị nhận thầu, chỉ hiện có/không
  return (
    <span className="svc-sub-tag" title="Có hợp đồng phụ">
      Có
    </span>
  );
};

/** Nút Ngừng / Kích hoạt lại tự quản loading → bấm chỉ render lại đúng nút này */
const ToggleActiveButton = React.memo<{
  service: ServiceCatalogItemDto;
  onRowAction: ServiceRowProps["onRowAction"];
}>(function ToggleActiveButton({ service, onRowAction }) {
  const [loading, setLoading] = useState(false);
  const label = service.isActive ? "Tắt hoạt động" : "Bật hoạt động";
  return (
    <Tooltip title={label}>
      <Button
        type="link"
        size="small"
        className="svc-act-btn"
        aria-label={`${label} ${service.indicatorName}`}
        loading={loading}
        disabled={loading}
        icon={service.isActive ? <StopOutlined /> : <CheckCircleOutlined />}
        onClick={async () => {
          setLoading(true);
          try {
            await onRowAction("toggle", service);
          } finally {
            setLoading(false);
          }
        }}
      />
    </Tooltip>
  );
});

/**
 * Dòng chỉ tiêu phụ đi theo dòng cha (BA 15/12): hiện dạng cây dưới cha để xem — chỉ tên, PP, ĐVT;
 * không ô giá / tích chọn / thao tác, không có `data-service-id` → không mở menu chuột phải.
 */
const SubServiceRow = React.memo<{ service: ServiceCatalogItemDto }>(function SubServiceRow({ service }) {
  return (
    <div className={`svc-grid svc-row is-sub${service.isActive ? "" : " is-inactive"}`}>
      <span className="svc-cell svc-indicator" title={service.indicatorName}>
        <span className="svc-sub-branch" aria-hidden="true" />
        <IndicatorName
          className="svc-clamp svc-indicator-name"
          name={service.indicatorName}
          formattedName={service.indicatorFormattedName ?? undefined}
        />
      </span>
      <span className="svc-cell" title={service.testMethodName}>
        <span className="svc-clamp">{service.testMethodName}</span>
      </span>
      <span className="svc-unit" title={service.unit ?? undefined}>
        <MeasureUnitLabel value={storedUnitHtml(service.unit, service.formattedUnit)} empty="—" />
      </span>
      <span className="svc-price-cell">
        <span className="svc-sub-price" title="Chỉ tiêu phụ đi kèm chỉ tiêu cha — giá tính ở chỉ tiêu cha">
          Theo chỉ tiêu cha
        </span>
      </span>
      <span className="svc-cell" />
      <span className="svc-status-cell" />
      <span className="svc-actions-cell" />
    </div>
  );
});

/**
 * 1 dòng Chỉ tiêu + Phương pháp + giá. React.memo: sửa 1 giá chỉ render lại đúng dòng đó.
 * Menu chuột phải dùng chung (ServiceCellContextMenu) qua `data-service-id`.
 */
const ServiceRow = React.memo<ServiceRowProps>(function ServiceRow({
  service,
  specimenName,
  editedPrice,
  isEditing,
  canEdit,
  canDelete,
  onStartEdit,
  onEditCommit,
  onEditCancel,
  selectable,
  checked,
  onToggleSelect,
  onRowAction,
}) {
  if (isSubRow(service)) return <SubServiceRow service={service} />;
  const edited = editedPrice !== undefined;
  const price = edited ? editedPrice : service.priceAtDate;
  const pending = service.isActive && price == null;
  const editable = canEdit && service.isActive;
  const priceLabel = `Đơn giá ${service.indicatorName} – ${specimenName}`;

  const rowClass = `svc-grid svc-row${edited ? " is-edited" : ""}${service.isActive ? "" : " is-inactive"}${
    checked ? " is-selected" : ""
  }`;
  const priceClass = `svc-price${pending ? " is-pending" : ""}${edited ? " is-edited" : ""}`;
  // BA 07/12: bộ thuộc nhiều tên dịch vụ → dùng chung ĐVT / giá / HĐ phụ
  const sharedWith = otherGroupNamesOf(service);

  return (
    <div className={rowClass} data-service-id={service.id} data-card-group-id={service.cardGroupId ?? undefined}>
      {selectable && (
        <Checkbox
          className="svc-check"
          aria-label={`Chọn ${priceLabel}`}
          checked={checked}
          onChange={(e) => onToggleSelect([service.id], e.target.checked)}
        />
      )}
      <span className="svc-cell svc-indicator" title={service.indicatorName}>
        <IndicatorName
          className="svc-clamp svc-indicator-name"
          name={service.indicatorName}
          formattedName={service.indicatorFormattedName ?? undefined}
        />
        {sharedWith.length > 0 && (
          <Tooltip title={`Dùng chung ĐVT / đơn giá / HĐ phụ với dịch vụ: ${sharedWith.join(", ")}`}>
            <Tag color="purple" className="svc-shared-tag">
              +{sharedWith.length} DV
            </Tag>
          </Tooltip>
        )}
      </span>
      <span className="svc-cell" title={service.testMethodName}>
        <span className="svc-clamp">{service.testMethodName}</span>
      </span>
      <span className="svc-unit" title={service.unit ?? undefined}>
        <MeasureUnitLabel value={storedUnitHtml(service.unit, service.formattedUnit)} empty="—" />
      </span>
      <span className="svc-price-cell">
        {isEditing ? (
          <PriceEditInput
            service={service}
            initialValue={price ?? null}
            ariaLabel={priceLabel}
            onCommit={onEditCommit}
            onCancel={onEditCancel}
          />
        ) : (
          <button
            type="button"
            className={priceClass}
            // aria-disabled thay vì disabled: nút disabled nuốt sự kiện chuột phải → menu dòng không mở
            aria-disabled={!editable}
            aria-label={`Sửa ${priceLabel}`}
            title={editable ? "Bấm để sửa giá · chuột phải để xem thêm" : undefined}
            onClick={editable ? () => onStartEdit(service.id) : undefined}
          >
            <span className="svc-price-value">{pending ? (editable ? "Nhập giá" : PENDING_PRICE_LABEL) : formatPrice(price)}</span>
            {/* Chưa có giá cũ → không hiện dòng giá cũ ("—" gạch ngang làm ô cao lên) */}
            {edited && service.priceAtDate != null && (
              <span className="svc-price-old">{formatPrice(service.priceAtDate)}</span>
            )}
          </button>
        )}
      </span>
      <span className="svc-cell">
        <SubcontractCell service={service} />
      </span>
      {/* BA 02/12: cột Trạng thái + cột Thao tác riêng (giống tab Chỉ tiêu) */}
      <span className="svc-status-cell">
        <Tag color={service.isActive ? "green" : "red"} className="svc-status-tag">
          {service.isActive ? "Hoạt động" : "Ngừng"}
        </Tag>
      </span>
      {/* Ngừng = ẩn khỏi tạo phiếu thử nghiệm · Xóa = xóa khỏi dịch vụ */}
      <span className="svc-actions-cell">
        {canEdit && <ToggleActiveButton service={service} onRowAction={onRowAction} />}
        {canDelete && (
          <Tooltip title="Xóa khỏi dịch vụ">
            <Button
              type="link"
              size="small"
              danger
              className="svc-act-btn"
              aria-label={`Xóa ${service.indicatorName} khỏi dịch vụ`}
              icon={<DeleteOutlined />}
              onClick={() => onRowAction("delete", service)}
            />
          </Tooltip>
        )}
      </span>
    </div>
  );
});

export default ServiceRow;
