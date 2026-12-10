import React, { useState } from "react";
import { Button, Checkbox, Input } from "antd";
import { NumericFormat } from "react-number-format";

export interface BulkPriceBarProps {
  /** Số dòng đang tích (trong các dòng khớp bộ lọc) */
  selectedCount: number;
  /** Số dòng tích được (đang dùng, khớp bộ lọc — kể cả dòng trong nhóm đang gập) */
  selectableCount: number;
  onSelectAll: (checked: boolean) => void;
  /** Ghi giá vào bản nháp cho các dòng đã chọn (chưa lưu) */
  onApply: (price: number) => void;
}

/**
 * Ô nhập giá + nút "Áp giá" tự giữ giá đang gõ (local state) → gõ phím chỉ render lại ô này,
 * không render lại cả danh sách. Bỏ chọn hết → thanh đổi chế độ, ô bị gỡ → giá tự xoá.
 */
const BulkPriceApply = React.memo<{ onApply: (price: number) => void }>(function BulkPriceApply({ onApply }) {
  const [price, setPrice] = useState<number | null>(null);
  const apply = () => {
    if (price != null) onApply(price);
  };
  return (
    <>
      <span className="svc-bulk-label">Áp cùng giá</span>
      <NumericFormat
        aria-label="Giá áp cho các dòng đã chọn"
        className="svc-bulk-input"
        value={price ?? ""}
        onValueChange={(values) => setPrice(values.floatValue ?? null)}
        allowNegative={false}
        decimalScale={0}
        thousandSeparator="."
        decimalSeparator=","
        customInput={Input}
        suffix=" đ"
        placeholder="VD: 120.000 đ"
        onKeyDown={(e: React.KeyboardEvent) => {
          if (e.key === "Enter") {
            e.preventDefault();
            apply();
          }
        }}
      />
      <Button type="primary" disabled={price == null} onClick={apply}>
        Áp giá
      </Button>
    </>
  );
});

/** Thanh trên danh sách: "Chọn tất cả" · khi có dòng được tích → "Đã chọn N dòng · Áp cùng giá [..] [Áp giá]" */
const BulkPriceBar: React.FC<BulkPriceBarProps> = ({ selectedCount, selectableCount, onSelectAll, onApply }) => {
  const hasSelection = selectedCount > 0;
  const allSelected = hasSelection && selectedCount === selectableCount;
  return (
    <div className={`svc-bulk-bar${hasSelection ? " is-active" : ""}`}>
      <Checkbox
        checked={allSelected}
        indeterminate={hasSelection && !allSelected}
        disabled={selectableCount === 0}
        onChange={(e) => onSelectAll(e.target.checked)}
      >
        <span className="svc-bulk-title">{hasSelection ? `Đã chọn ${selectedCount} dòng` : "Chọn tất cả"}</span>
      </Checkbox>
      {hasSelection ? (
        <>
          <BulkPriceApply onApply={onApply} />
          <Button type="link" onClick={() => onSelectAll(false)}>
            Bỏ chọn
          </Button>
        </>
      ) : (
        <span className="svc-bulk-hint">Tích chọn nhiều dòng để áp cùng một giá</span>
      )}
    </div>
  );
};

export default BulkPriceBar;
