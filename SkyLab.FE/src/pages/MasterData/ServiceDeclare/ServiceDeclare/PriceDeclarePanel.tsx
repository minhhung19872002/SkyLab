import React from "react";
import { Button, Empty } from "antd";
import StepLabel, { type StepState } from "./StepLabel";
import QuickFillBar, { type QuickFillBarProps } from "./QuickFillBar";
import PriceBlockSection, { type PriceBlockView, type SharedBlockProps } from "./PriceBlockSection";
import { FlaskIcon } from "./DeclareIcons";

export interface PriceDeclarePanelProps {
  step: StepState;
  /** Đã chọn ít nhất 1 nền mẫu và 1 chỉ tiêu */
  ready: boolean;
  blocks: PriceBlockView[];
  quickFill: QuickFillBarProps;
  shared: SharedBlockProps;
  onOpenBulkPick: () => void;
}

const bulkOn: React.CSSProperties = {
  height: 32,
  borderRadius: 8,
  fontWeight: 500,
  borderColor: "#87e8de",
  background: "#e6fffb",
  color: "#006d75",
};

/** Bước ④ Phương pháp, ĐVT & giá: chọn PP hàng loạt + điền nhanh + khối giá theo từng nền mẫu */
const PriceDeclarePanel: React.FC<PriceDeclarePanelProps> = ({ step, ready, blocks, quickFill, shared, onOpenBulkPick }) => (
  <div style={{ flex: 1, minWidth: 0, display: "flex", flexDirection: "column", minHeight: 0 }}>
    <div
      style={{
        padding: "12px 16px",
        display: "flex",
        alignItems: "center",
        gap: "10px 14px",
        flexWrap: "wrap",
        borderBottom: "1px solid #f0f0f0",
      }}
    >
      <StepLabel index={4} state={step} title="Phương pháp, ĐVT & giá" />
      <Button
        icon={<FlaskIcon />}
        disabled={!ready}
        style={ready ? bulkOn : { height: 32, borderRadius: 8 }}
        onClick={onOpenBulkPick}
      >
        Chọn PP hàng loạt
      </Button>
      {ready && <QuickFillBar {...quickFill} />}
    </div>
    <div style={{ flex: 1, minHeight: 0, overflowY: "auto", position: "relative" }}>
      {!ready ? (
        <Empty
          image={Empty.PRESENTED_IMAGE_SIMPLE}
          style={{ marginTop: 64 }}
          description="Chọn nền mẫu (bước 2) và chỉ tiêu (bước 3) — bảng phương pháp, ĐVT và giá sẽ hiện ở đây."
        />
      ) : (
        <>
          {blocks.map((b) => (
            <PriceBlockSection key={b.column.key} {...b} {...shared} />
          ))}
          <p style={{ margin: 0, padding: "10px 16px", fontSize: 12, color: "#595959" }}>
            3 cách điền nhanh: ô “Điền nhanh” phía trên (cả phiếu) · “Giá cho cả nền mẫu” trên từng nhóm · nút sao chép cạnh ô
            giá để dùng cùng giá cho chỉ tiêu – phương pháp đó ở mọi nền mẫu. Ô để trống → “Chờ định giá”. ĐVT (đơn vị tính hiển
            thị trên phiếu kết quả) điền sẵn theo phương pháp, gõ lại ở từng dòng nếu khác — bắt buộc.
          </p>
        </>
      )}
    </div>
  </div>
);

export default PriceDeclarePanel;
