import React from "react";
import { Button } from "antd";
import CreateServicesButton from "./CreateServicesButton";
import { PILL_STYLE } from "./utils";

export interface DeclareSummary {
  serviceName: string;
  specimenCount: number;
  indicatorCount: number;
  newCount: number;
  /** Sửa dịch vụ: dòng có sẵn bị đổi giá / ĐVT / HĐ phụ */
  updateCount: number;
  /** Sửa dịch vụ: dòng có sẵn bị bỏ */
  deleteCount: number;
  /** Bộ đã có ở dịch vụ khác → BA 07/12: thêm tên dịch vụ này, dùng chung ĐVT / giá / HĐ phụ */
  takenCount: number;
  pendingCount: number;
  subcontractCount: number;
}

export interface DeclareFooterProps {
  editing: boolean;
  summary: DeclareSummary;
  /** Lỗi chặn nút lưu (vd "Chưa nhập tên dịch vụ", "2 dòng chưa nhập ĐVT") */
  problems: string[];
  canSubmit: boolean;
  onCancel: () => void;
  onSubmit: () => Promise<void>;
}

const newPill: React.CSSProperties = { ...PILL_STYLE, background: "#e6f4ff", color: "#0958d9", borderColor: "#91caff", fontWeight: 500 };
const updatePill: React.CSSProperties = { ...PILL_STYLE, background: "#e6fffb", color: "#006d75", borderColor: "#87e8de" };
const deletePill: React.CSSProperties = { ...PILL_STYLE, background: "#fff1f0", color: "#cf1322", borderColor: "#ffa39e" };
const sharedPill: React.CSSProperties = { ...PILL_STYLE, background: "#f9f0ff", color: "#531dab", borderColor: "#d3adf7" };
const pendingPill: React.CSSProperties = { ...PILL_STYLE, background: "#fffbe6", color: "#ad4e00", borderColor: "#ffd591" };
const subPill: React.CSSProperties = { ...PILL_STYLE, background: "#f9f0ff", color: "#531dab", borderColor: "#d3adf7" };
const problemPill: React.CSSProperties = { ...PILL_STYLE, background: "#fff1f0", color: "#cf1322", borderColor: "#ffa39e" };

const createLabel = (count: number) => (count === 1 ? "Tạo dịch vụ" : `Tạo ${count} dịch vụ`);

/** Chân phiếu: tóm tắt + Hủy / Tạo N dịch vụ (Lưu thay đổi khi sửa) */
const DeclareFooter: React.FC<DeclareFooterProps> = ({ editing, summary, problems, canSubmit, onCancel, onSubmit }) => (
  <div
    style={{
      padding: "12px 20px",
      borderTop: "1px solid #bae0ff",
      background: "#fff",
      display: "flex",
      alignItems: "center",
      gap: 12,
      flexWrap: "wrap",
      boxShadow: "0 -2px 8px rgba(0,0,0,.04)",
    }}
  >
    <div style={{ flex: 1, minWidth: 300, display: "flex", flexWrap: "wrap", alignItems: "center", gap: "6px 8px" }}>
      <span style={{ color: "#595959" }}>
        {summary.serviceName.trim() || "Chưa đặt tên dịch vụ"} · {summary.specimenCount} nền mẫu × {summary.indicatorCount} chỉ
        tiêu
      </span>
      <span aria-hidden="true" style={{ color: "#8c8c8c" }}>→</span>
      {(summary.newCount > 0 || (!editing && summary.takenCount === 0)) && (
        <span style={newPill}>
          {summary.newCount} {editing ? "dòng mới" : "dịch vụ mới"}
        </span>
      )}
      {summary.updateCount > 0 && <span style={updatePill}>{summary.updateCount} dòng sửa</span>}
      {summary.deleteCount > 0 && <span style={deletePill}>{summary.deleteCount} dòng bỏ</span>}
      {summary.takenCount > 0 && (
        <span style={sharedPill} title="Bộ đã có ở dịch vụ khác — thêm vào dịch vụ này, dùng chung ĐVT / đơn giá / HĐ phụ">
          {summary.takenCount} dùng chung với dịch vụ khác
        </span>
      )}
      {summary.pendingCount > 0 && <span style={pendingPill}>{summary.pendingCount} chờ định giá</span>}
      {summary.subcontractCount > 0 && <span style={subPill}>{summary.subcontractCount} hợp đồng phụ</span>}
      {problems.length > 0 && (
        <span role="alert" style={problemPill}>
          {problems.join(" · ")}
        </span>
      )}
    </div>
    <span style={{ display: "inline-flex", gap: 8 }}>
      <Button onClick={onCancel} style={{ height: 38, padding: "0 16px", borderRadius: 8 }}>
        Hủy
      </Button>
      <CreateServicesButton
        label={editing ? "Lưu thay đổi" : createLabel(summary.newCount + summary.takenCount)}
        disabled={!canSubmit}
        onSubmit={onSubmit}
      />
    </span>
  </div>
);

export default DeclareFooter;
