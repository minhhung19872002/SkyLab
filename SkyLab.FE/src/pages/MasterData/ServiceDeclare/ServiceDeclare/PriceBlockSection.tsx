import React from "react";
import { Button, Input } from "antd";
import { NumericFormat } from "react-number-format";
import { DownOutlined } from "../../../../components/common/Icon";
import IndicatorMethodCard, { type IndicatorMethodCardView, type MethodRowCallbacks } from "./IndicatorMethodCard";
import type { DeclareColumn } from "./utils";

export interface PriceBlockStats {
  /** Dòng giá nhập được (mới + có sẵn của dịch vụ) */
  rowCount: number;
  pendingCount: number;
  subcontractCount: number;
}

export interface PriceBlockView {
  column: DeclareColumn;
  cards: IndicatorMethodCardView[];
  stats: PriceBlockStats;
  folded: boolean;
  blockPrice: number | null;
}

export interface SharedBlockProps extends MethodRowCallbacks {
  onToggleFold: (columnKey: string) => void;
  onBlockPriceChange: (columnKey: string, value: number | null) => void;
  onFillBlock: (columnKey: string) => void;
  onPick: (indicatorId: string, specimenKey: string) => void;
}

export interface PriceBlockSectionProps extends PriceBlockView, SharedBlockProps {}

const headStyle: React.CSSProperties = {
  position: "sticky",
  top: 0,
  zIndex: 2,
  minHeight: 46,
  padding: "0 12px 0 16px",
  display: "flex",
  alignItems: "center",
  gap: 10,
  background: "#e6f4ff",
  borderBottom: "1px solid #91caff",
  borderTop: "1px solid #91caff",
};
const foldButtonStyle: React.CSSProperties = {
  flex: 1,
  minWidth: 0,
  height: 44,
  border: 0,
  background: "transparent",
  padding: 0,
  display: "flex",
  alignItems: "center",
  gap: 10,
  cursor: "pointer",
  font: "inherit",
  textAlign: "left",
};
const blockNameStyle: React.CSSProperties = {
  minWidth: 0,
  overflow: "hidden",
  textOverflow: "ellipsis",
  whiteSpace: "nowrap",
  fontSize: 15,
  fontWeight: 500,
  color: "#0958d9",
};
const tagBase: React.CSSProperties = {
  flex: "none",
  fontSize: 12,
  lineHeight: "18px",
  padding: "0 6px",
  borderRadius: 4,
  border: "1px solid",
};
const pendingTag: React.CSSProperties = { ...tagBase, background: "#fffbe6", color: "#ad4e00", borderColor: "#ffd591" };
const subTag: React.CSSProperties = { ...tagBase, background: "#f9f0ff", color: "#531dab", borderColor: "#d3adf7" };
const legacyTag: React.CSSProperties = { ...tagBase, background: "#f5f5f5", color: "#595959", borderColor: "#d9d9d9" };

/** Khối giá của 1 nền mẫu: tiêu đề dính + giá chung + thẻ từng chỉ tiêu */
const PriceBlockSection: React.FC<PriceBlockSectionProps> = ({
  column,
  cards,
  stats,
  folded,
  blockPrice,
  onToggleFold,
  onBlockPriceChange,
  onFillBlock,
  onPick,
  ...rowCallbacks
}) => (
  <section aria-label={`Giá cho ${column.name}`} style={{ paddingBottom: folded ? 0 : 12 }}>
    <div style={headStyle}>
      <button
        type="button"
        style={foldButtonStyle}
        aria-expanded={!folded}
        title={column.name}
        onClick={() => onToggleFold(column.key)}
      >
        <DownOutlined
          style={{
            flex: "none",
            fontSize: 12,
            color: "#0958d9",
            transition: "transform .15s",
            transform: folded ? "rotate(-90deg)" : undefined,
          }}
        />
        <span style={blockNameStyle}>{column.name}</span>
        <span style={{ flex: "none", fontSize: 13, color: "#595959" }}>
          {cards.length} chỉ tiêu · {stats.rowCount} dòng giá
        </span>
        {column.legacy && <span style={legacyTag}>chỉ sửa / bỏ, không thêm mới</span>}
        {stats.pendingCount > 0 && <span style={pendingTag}>{stats.pendingCount} chờ định giá</span>}
        {stats.subcontractCount > 0 && <span style={subTag}>{stats.subcontractCount} hợp đồng phụ</span>}
      </button>
      <span style={{ flex: "none", display: "flex", alignItems: "center", gap: 6, fontSize: 13, color: "#595959" }}>
        Giá cho cả nền mẫu
        <NumericFormat
          value={blockPrice ?? ""}
          onValueChange={(values, info) => {
            if (info.source === "event") onBlockPriceChange(column.key, values.floatValue ?? null);
          }}
          onKeyDown={(e: React.KeyboardEvent<HTMLInputElement>) => {
            if (e.key === "Enter") onFillBlock(column.key);
          }}
          allowNegative={false}
          decimalScale={2}
          thousandSeparator="."
          decimalSeparator=","
          customInput={Input}
          placeholder="Nhập giá"
          aria-label={`Giá cho cả ${column.name}`}
          className="svc-declare-price"
          style={{ width: 110, height: 30 }}
        />
        <Button
          color="primary"
          variant="outlined"
          style={{ height: 30, padding: "0 10px", fontSize: 13 }}
          title="Điền vào các ô giá còn trống của nền mẫu này"
          disabled={blockPrice == null || stats.pendingCount === 0}
          onClick={() => onFillBlock(column.key)}
        >
          Điền ô trống
        </Button>
      </span>
    </div>
    {!folded &&
      cards.map((card) => (
        <IndicatorMethodCard
          key={card.indicatorId}
          {...card}
          specimenKey={column.key}
          legacy={column.legacy}
          onPick={onPick}
          {...rowCallbacks}
        />
      ))}
  </section>
);

export default PriceBlockSection;
