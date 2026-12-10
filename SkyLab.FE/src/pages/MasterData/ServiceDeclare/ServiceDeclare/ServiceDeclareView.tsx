import React from "react";
import { Spin } from "antd";
import DeclareSetupBar, { type DeclareSetupBarProps } from "./DeclareSetupBar";
import IndicatorTreePanel, { type IndicatorTreePanelProps } from "./IndicatorTreePanel";
import PriceDeclarePanel, { type PriceDeclarePanelProps } from "./PriceDeclarePanel";
import DeclareFooter, { type DeclareFooterProps } from "./DeclareFooter";
import MethodPickModal, { type MethodPickModalProps } from "./MethodPickModal";
import { ClipboardCheckIcon } from "./DeclareIcons";
import "./ServiceDeclare.css";

const pillStyle: React.CSSProperties = {
  marginLeft: "auto",
  height: 28,
  padding: "0 12px",
  borderRadius: 14,
  background: "#fff",
  color: "#0958d9",
  display: "inline-flex",
  alignItems: "center",
  fontSize: 13,
  fontWeight: 500,
};

export interface ServiceDeclareViewProps {
  headerHeight: number;
  loading: boolean;
  /** Đang chỉnh sửa dịch vụ có sẵn */
  editing: boolean;
  /** Nhãn góc phải tiêu đề: "3 dịch vụ mới" / "12 dòng giá" */
  pillLabel: string;
  onBack: () => void;
  setup: DeclareSetupBarProps;
  tree: IndicatorTreePanelProps;
  prices: PriceDeclarePanelProps;
  footer: DeclareFooterProps;
  pickModal: MethodPickModalProps;
}

/** Phiếu khai báo dịch vụ: ① Tên dịch vụ → ② Nền mẫu → ③ Chỉ tiêu → ④ Phương pháp, ĐVT & giá */
const ServiceDeclareView: React.FC<ServiceDeclareViewProps> = ({
  headerHeight,
  loading,
  editing,
  pillLabel,
  onBack,
  setup,
  tree,
  prices,
  footer,
  pickModal,
}) => (
  <div style={{ display: "flex", flexDirection: "column", gap: 12, height: `calc(100vh - ${headerHeight}px - 32px)`, minHeight: 560 }}>
    <div>
      <button
        type="button"
        onClick={onBack}
        style={{
          border: 0,
          background: "transparent",
          padding: 0,
          color: "#595959",
          cursor: "pointer",
          font: "inherit",
          fontSize: 13,
          display: "inline-flex",
          alignItems: "center",
          gap: 4,
        }}
      >
        ‹ Dịch vụ &amp; Bảng giá
      </button>
      <h1 style={{ margin: 0, fontSize: 24, fontWeight: 500, lineHeight: "32px" }}>
        {editing ? "Chỉnh sửa dịch vụ" : "Phiếu khai báo dịch vụ"}
      </h1>
      <div style={{ fontSize: 13, color: "#595959" }}>
        Mỗi chỉ tiêu × nền mẫu × phương pháp = 1 dòng giá · 1 chỉ tiêu có thể chọn nhiều phương pháp · giá để trống →
        “Chờ định giá”
      </div>
    </div>
    <Spin spinning={loading} wrapperClassName="svc-declare-spin">
      <div
        style={{
          height: "100%",
          display: "flex",
          flexDirection: "column",
          background: "#fff",
          boxShadow: "0 2px 8px rgba(0,0,0,.08)",
          borderRadius: 16,
          overflow: "hidden",
        }}
      >
        <div
          style={{
            height: 54,
            flex: "none",
            padding: "0 20px",
            display: "flex",
            alignItems: "center",
            gap: 12,
            background: "linear-gradient(90deg,#1e63f8 0%,#009ae3 100%)",
            color: "#fff",
          }}
        >
          <ClipboardCheckIcon />
          <span style={{ fontSize: 16, lineHeight: "24px", fontWeight: 500 }}>Thông tin khai báo</span>
          <span style={pillStyle}>{pillLabel}</span>
        </div>
        <DeclareSetupBar {...setup} />
        <div style={{ flex: 1, minHeight: 0, display: "flex" }}>
          <IndicatorTreePanel {...tree} />
          <PriceDeclarePanel {...prices} />
        </div>
        <DeclareFooter {...footer} />
      </div>
    </Spin>
    <MethodPickModal {...pickModal} />
  </div>
);

export default ServiceDeclareView;
