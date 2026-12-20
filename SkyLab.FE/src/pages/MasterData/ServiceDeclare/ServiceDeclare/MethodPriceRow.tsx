import React from "react";
import { Button, Checkbox, Input } from "antd";
import { NumericFormat } from "react-number-format";
import { CopyOutlined } from "../../../../components/common/Icon";
import { PENDING_PRICE_LABEL, formatPrice } from "../../ServiceCatalog/ServiceCatalog/utils";
import MeasureUnitSelect, { MeasureUnitLabel, plainUnit } from "../../../../components/common/MeasureUnitSelect";
import type { DeclareRowState } from "./utils";

export interface MethodPriceRowProps {
  rowKey: string;
  indicatorId: string;
  indicatorName: string;
  specimenKey: string;
  specimenName: string;
  methodId: string;
  methodName: string;
  state: DeclareRowState;
  /** Sửa dịch vụ: dòng mới thêm → tag "Mới" */
  showNewTag: boolean;
  /** taken: bộ đã có — tên dịch vụ đang chứa ("" = chưa thuộc dịch vụ) + ĐVT / giá / HĐ phụ dùng chung */
  /** unit: ĐVT dạng HTML (chỉ số trên / dưới) */
  taken?: { by: string; unit: string | null; price: number | null; isSubcontract: boolean };
  /** own: bộ còn thuộc các dịch vụ khác (tên nối dấu phẩy) → sửa ĐVT / giá / HĐ phụ áp cho cả các dịch vụ đó */
  sharedWith?: string;
  price: number | null;
  /** ĐVT của chỉ tiêu (hiển thị trên phiếu kết quả) đang hiện trong ô — HTML (chỉ số trên / dưới) */
  unit: string;
  /** ĐVT đã chọn khác ĐVT đang lưu → tô xanh */
  unitChanged: boolean;
  isSubcontract: boolean;
  /** Dòng có sẵn đã có giá mà bị xóa trống → lỗi */
  priceRequired: boolean;
  /** Có nền mẫu khác cùng chỉ tiêu – phương pháp → cho chép giá */
  canCopy: boolean;
  /** Bỏ phương pháp này (không có ở khối "Mọi nền mẫu" cũ thì vẫn cho bỏ) */
  onRemove: (indicatorId: string, specimenKey: string, methodId: string) => void;
  onPriceChange: (rowKey: string, value: number | null) => void;
  onUnitChange: (rowKey: string, value: string) => void;
  onCopyPrice: (indicatorId: string, methodId: string, value: number) => void;
  onSubcontractChange: (rowKey: string, checked: boolean) => void;
}

/** Phương pháp | ĐVT | Đơn giá | chép giá | Hợp đồng phụ | bỏ */
export const METHOD_ROW_COLUMNS = "minmax(0,1fr) 140px 160px 34px 140px 34px";

const gridStyle: React.CSSProperties = {
  display: "grid",
  gridTemplateColumns: METHOD_ROW_COLUMNS,
  alignItems: "center",
  gap: 10,
  minHeight: 46,
  padding: "5px 12px 5px 22px",
};
const ellipsis: React.CSSProperties = { whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" };
const tagBase: React.CSSProperties = {
  flex: "none",
  fontSize: 11,
  lineHeight: "18px",
  padding: "0 6px",
  borderRadius: 4,
  border: "1px solid",
};
const ppTag: React.CSSProperties = { ...tagBase, background: "#e6fffb", color: "#006d75", borderColor: "#87e8de" };
const newTag: React.CSSProperties = { ...tagBase, background: "#f6ffed", color: "#237804", borderColor: "#b7eb8f" };
const sharedTag: React.CSSProperties = { ...tagBase, background: "#f9f0ff", color: "#531dab", borderColor: "#d3adf7" };
const takenValue: React.CSSProperties = { ...ellipsis, minWidth: 0, fontSize: 13, color: "#595959", padding: "0 11px" };
const takenNote: React.CSSProperties = { ...ellipsis, fontSize: 12, color: "#8c8c8c", padding: "0 12px 6px 22px" };
const sharedNote: React.CSSProperties = { ...ellipsis, fontSize: 12, color: "#722ed1", padding: "0 12px 6px 22px" };
const methodNameStyle: React.CSSProperties = { ...ellipsis, minWidth: 0, color: "#006d75", fontWeight: 500 };
const inputBase: React.CSSProperties = { width: "100%", height: 36, borderRadius: 8 };
const emptyInputStyle: React.CSSProperties = { ...inputBase, border: "1px dashed #ffd591", background: "#fffbe6" };
const errorInputStyle: React.CSSProperties = { ...inputBase, border: "1px solid #ff4d4f", background: "#fff1f0" };
const filledInputStyle: React.CSSProperties = { ...inputBase, border: "1px solid #b7eb8f", background: "#f6ffed" };
const unitEmptyStyle: React.CSSProperties = { ...inputBase, fontSize: 13, border: "1px solid #ffa39e", background: "#fff1f0" };
const unitChangedStyle: React.CSSProperties = { ...inputBase, fontSize: 13, border: "1px solid #91caff", background: "#e6f4ff" };
const unitDefaultStyle: React.CSSProperties = { ...inputBase, fontSize: 13 };
const iconButtonBase: React.CSSProperties = { width: 34, height: 34, borderRadius: 8, background: "#fff", padding: 0 };
const copyOn: React.CSSProperties = { ...iconButtonBase, border: "1px solid #91caff", color: "#096dd9" };
const copyOff: React.CSSProperties = { ...iconButtonBase, border: "1px solid #f0f0f0", color: "rgba(0,0,0,.25)" };
const removeStyle: React.CSSProperties = { ...iconButtonBase, border: 0, background: "transparent", color: "#8c8c8c" };

/** 1 dòng giá = chỉ tiêu × nền mẫu × phương pháp — memo theo dòng */
const MethodPriceRow = React.memo<MethodPriceRowProps>(function MethodPriceRow({
  rowKey,
  indicatorId,
  indicatorName,
  specimenKey,
  specimenName,
  methodId,
  methodName,
  state,
  showNewTag,
  taken,
  sharedWith,
  price,
  unit,
  unitChanged,
  isSubcontract,
  priceRequired,
  canCopy,
  onRemove,
  onPriceChange,
  onUnitChange,
  onCopyPrice,
  onSubcontractChange,
}) {
  const label = `${indicatorName} – ${methodName} – ${specimenName}`;
  const removeButton = (
    <Button
      type="text"
      aria-label={`Bỏ phương pháp ${methodName}`}
      title="Bỏ phương pháp này"
      style={removeStyle}
      onClick={() => onRemove(indicatorId, specimenKey, methodId)}
    >
      ✕
    </Button>
  );
  const name = (
    <span style={{ display: "flex", alignItems: "center", gap: 6, minWidth: 0 }}>
      <span style={ppTag}>PP</span>
      <span style={methodNameStyle} title={methodName}>
        {methodName}
      </span>
      {showNewTag && state === "new" && <span style={newTag}>Mới</span>}
      {(state === "taken" || sharedWith) && <span style={sharedTag}>Dùng chung</span>}
    </span>
  );

  // BA 07/12: bộ đã có → thêm tên dịch vụ này, ĐVT / giá / HĐ phụ dùng chung (chỉ xem, sửa ở dịch vụ đang chứa)
  if (state === "taken" && taken) {
    const note = taken.by
      ? `Đã có ở dịch vụ ${taken.by} — thêm vào dịch vụ này, dùng chung ĐVT / đơn giá / HĐ phụ`
      : "Đã có trong danh mục (chưa thuộc dịch vụ) — gắn vào dịch vụ này, giữ ĐVT / đơn giá / HĐ phụ";
    return (
      <div className="svc-declare-price-row" style={{ borderTop: "1px solid #f5f5f5", background: "#fafafa" }}>
        <div style={gridStyle}>
          {name}
          <span style={takenValue} title={plainUnit(taken.unit) || undefined}>
            <MeasureUnitLabel value={taken.unit} empty="—" />
          </span>
          <span style={takenValue}>{taken.price != null ? `${formatPrice(taken.price)} đ` : PENDING_PRICE_LABEL}</span>
          <span />
          <span style={takenValue}>{taken.isSubcontract ? "Hợp đồng phụ" : "—"}</span>
          {removeButton}
        </div>
        <div style={takenNote} title={note}>
          {note}
        </div>
      </div>
    );
  }

  const unitEmpty = !plainUnit(unit);
  const copyEnabled = canCopy && price != null;
  const copyTitle = `Dùng giá này cho ${indicatorName} – ${methodName} ở mọi nền mẫu có phương pháp này`;
  return (
    <div
      className="svc-declare-price-row"
      style={{ borderTop: "1px solid #f5f5f5", background: isSubcontract ? "#fcf7ff" : undefined }}
    >
      <div style={gridStyle}>
        {name}
        {/* ĐVT chọn trong danh mục ĐVT; ĐVT đang lưu ngoài danh mục vẫn hiện + giữ nguyên (snapshot) */}
        <MeasureUnitSelect
          value={unit}
          aria-label={`Đơn vị tính ${label}`}
          status={unitEmpty ? "error" : undefined}
          style={unitEmpty ? unitEmptyStyle : unitChanged ? unitChangedStyle : unitDefaultStyle}
          onChange={(name) => onUnitChange(rowKey, name ?? "")}
        />
        <NumericFormat
          value={price ?? ""}
          onValueChange={(values, info) => {
            if (info.source === "event") onPriceChange(rowKey, values.floatValue ?? null);
          }}
          allowNegative={false}
          decimalScale={2}
          thousandSeparator="."
          decimalSeparator=","
          customInput={Input}
          placeholder={priceRequired ? "Bắt buộc" : PENDING_PRICE_LABEL}
          aria-label={`Giá ${label}`}
          title={priceRequired ? "Dòng đã có giá không được để trống" : price != null ? `${formatPrice(price)} đ` : undefined}
          status={priceRequired ? "error" : undefined}
          className={price == null ? "svc-declare-price" : "svc-declare-price svc-declare-price-filled"}
          style={priceRequired ? errorInputStyle : price == null ? emptyInputStyle : filledInputStyle}
        />
        <Button
          aria-label={copyTitle}
          title={copyEnabled ? copyTitle : undefined}
          icon={<CopyOutlined />}
          disabled={!copyEnabled}
          style={copyEnabled ? copyOn : copyOff}
          onClick={() => price != null && onCopyPrice(indicatorId, methodId, price)}
        />
        <Checkbox
          checked={isSubcontract}
          onChange={(e) => onSubcontractChange(rowKey, e.target.checked)}
          style={{ fontSize: 13, color: "#595959" }}
        >
          Hợp đồng phụ
        </Checkbox>
        {removeButton}
      </div>
      {sharedWith && (
        <div style={sharedNote} title={`Bộ cũng thuộc dịch vụ: ${sharedWith}`}>
          Cũng thuộc dịch vụ: {sharedWith} — sửa ĐVT / đơn giá / HĐ phụ áp cho cả các dịch vụ này
        </div>
      )}
    </div>
  );
});

export default MethodPriceRow;

