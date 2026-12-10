import React from "react";
import { Button, Checkbox, Empty, Input, Modal, Radio } from "antd";
import { SearchOutlined } from "../../../../components/common/Icon";
import { FlaskIcon } from "./DeclareIcons";

export type BulkPickScope = "all" | "empty";
export type BulkPickMode = "add" | "replace";

export interface MethodPickOption {
  id: string;
  name: string;
  checked: boolean;
}

/** Xem trước 1 chỉ tiêu khi chọn hàng loạt */
export interface BulkPickPreviewItem {
  indicatorId: string;
  indicatorName: string;
  /** PP bị bỏ (chỉ khi Thay thế) */
  removed: string[];
  /** Trước đó chưa có PP nào */
  hadNone: boolean;
  result: { name: string; isNew: boolean }[];
}

export interface MethodPickBulkProps {
  scope: BulkPickScope;
  mode: BulkPickMode;
  allCount: number;
  emptyCount: number;
  specimenCount: number;
  preview: BulkPickPreviewItem[];
  /** Số dòng đã nhập giá/ĐVT sẽ bị bỏ */
  loseCount: number;
  onScopeChange: (scope: BulkPickScope) => void;
  onModeChange: (mode: BulkPickMode) => void;
}

export interface MethodPickSingleProps {
  indicatorName: string;
  specimenName: string;
  /** Áp dụng cho mọi nền mẫu đã chọn */
  applyAll: boolean;
  specimenCount: number;
  onApplyAllChange: (value: boolean) => void;
}

export interface MethodPickModalProps {
  open: boolean;
  /** Có = chọn hàng loạt, không = chọn cho 1 chỉ tiêu */
  bulk?: MethodPickBulkProps;
  single?: MethodPickSingleProps;
  query: string;
  options: MethodPickOption[];
  draftCount: number;
  onQueryChange: (value: string) => void;
  onToggle: (methodId: string) => void;
  onCancel: () => void;
  onSave: () => void;
}

const headStyle: React.CSSProperties = {
  height: 54,
  flex: "none",
  padding: "0 12px 0 20px",
  background: "linear-gradient(90deg, #1e63f8, #009ae3)",
  color: "#fff",
  display: "flex",
  alignItems: "center",
  gap: 10,
};
const closeStyle: React.CSSProperties = {
  width: 32,
  height: 32,
  border: 0,
  borderRadius: 8,
  background: "rgba(255,255,255,.16)",
  color: "#fff",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  cursor: "pointer",
};
const optionBase: React.CSSProperties = {
  display: "flex",
  alignItems: "center",
  gap: 10,
  width: "100%",
  padding: "8px 10px",
  borderRadius: 8,
  margin: 0,
};
const optionOn: React.CSSProperties = { ...optionBase, background: "#e6f4ff" };
const sectionLabel: React.CSSProperties = { fontSize: 13, fontWeight: 500, color: "rgba(0,0,0,.85)" };
const chipBase: React.CSSProperties = { lineHeight: "20px", padding: "0 6px", borderRadius: 4, fontSize: 12, border: "1px solid" };
const removedChip: React.CSSProperties = {
  ...chipBase,
  background: "#fff1f0",
  color: "#cf1322",
  borderColor: "#ffa39e",
  textDecoration: "line-through",
};
const newChip: React.CSSProperties = { ...chipBase, background: "#f6ffed", color: "#237804", borderColor: "#b7eb8f" };
const keptChip: React.CSSProperties = { ...chipBase, background: "#fff", color: "#595959", borderColor: "#d9d9d9" };

const BulkPreview: React.FC<{ bulk: MethodPickBulkProps }> = ({ bulk }) => {
  const replace = bulk.mode === "replace";
  return (
    <div
      style={{
        width: 420,
        flex: "none",
        boxSizing: "border-box",
        margin: "10px 12px 10px 0",
        padding: "12px 14px",
        borderRadius: 8,
        display: "flex",
        flexDirection: "column",
        gap: 10,
        overflowY: "auto",
        ...(replace ? { background: "#fffbe6", border: "1px solid #ffd591" } : { background: "#f5faff", border: "1px solid #91caff" }),
      }}
    >
      <div style={{ fontWeight: 500, color: replace ? "#ad4e00" : "#0958d9" }}>
        {replace ? "Sẽ thay thế phương pháp của " : "Sẽ thêm phương pháp cho "}
        {bulk.preview.length} chỉ tiêu (ở mọi nền mẫu đã chọn)
      </div>
      {bulk.preview.length === 0 && (
        <div style={{ fontSize: 13, color: "#8c8c8c" }}>Tích phương pháp ở bên trái để xem trước.</div>
      )}
      {bulk.preview.map((p) => (
        <div
          key={p.indicatorId}
          style={{
            display: "flex",
            flexDirection: "column",
            gap: 4,
            paddingBottom: 8,
            fontSize: 13,
            borderBottom: `1px dashed ${replace ? "#ffd591" : "#91caff"}`,
          }}
        >
          <span style={{ fontWeight: 500 }}>{p.indicatorName}</span>
          <span style={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: 4 }}>
            {p.removed.map((name) => (
              <span key={name} style={removedChip}>
                {name}
              </span>
            ))}
            {p.hadNone && <span style={{ color: "#8c8c8c", fontSize: 12 }}>(chưa có phương pháp)</span>}
            {(p.removed.length > 0 || p.hadNone) && <span aria-hidden="true" style={{ color: "#8c8c8c" }}>→</span>}
            {p.result.map((r) => (
              <span key={r.name} style={r.isNew ? newChip : keptChip}>
                {r.name}
                {r.isNew ? " (mới)" : ""}
              </span>
            ))}
          </span>
        </div>
      ))}
      {bulk.loseCount > 0 && (
        <div role="alert" style={{ fontSize: 13, color: "#cf1322" }}>
          {bulk.loseCount} dòng đã nhập giá/ĐVT của phương pháp bị bỏ sẽ bị xóa.
        </div>
      )}
    </div>
  );
};

/** Modal chọn phương pháp cho 1 chỉ tiêu / hàng loạt (1 chỉ tiêu có thể nhiều phương pháp) */
const MethodPickModal: React.FC<MethodPickModalProps> = ({
  open,
  bulk,
  single,
  query,
  options,
  draftCount,
  onQueryChange,
  onToggle,
  onCancel,
  onSave,
}) => {
  const title = bulk ? "Chọn phương pháp hàng loạt" : `Chọn phương pháp · ${single?.indicatorName ?? ""}`;
  const targetCount = bulk ? (bulk.scope === "empty" ? bulk.emptyCount : bulk.allCount) : 0;
  const saveLabel = bulk ? `${bulk.mode === "replace" ? "Thay thế cho" : "Áp dụng cho"} ${targetCount} chỉ tiêu` : "Lưu";
  const saveDisabled = bulk ? draftCount === 0 || targetCount === 0 : false;
  return (
    <Modal
      open={open}
      onCancel={onCancel}
      footer={null}
      closable={false}
      width={bulk ? 1000 : 560}
      destroyOnHidden
      rootClassName="svc-declare-modal"
      styles={{ body: { padding: 0 } }}
    >
      <div
        role="document"
        aria-labelledby="svc-pick-title"
        style={{ maxHeight: "calc(100vh - 80px)", height: bulk ? 640 : 560, display: "flex", flexDirection: "column" }}
      >
        <div style={headStyle}>
          <FlaskIcon size={18} color="#fff" />
          <h2
            id="svc-pick-title"
            title={title}
            style={{
              margin: 0,
              flex: 1,
              minWidth: 0,
              fontSize: 16,
              lineHeight: "24px",
              fontWeight: 500,
              color: "#fff",
              whiteSpace: "nowrap",
              overflow: "hidden",
              textOverflow: "ellipsis",
            }}
          >
            {title}
          </h2>
          <button type="button" onClick={onCancel} aria-label="Đóng" style={closeStyle}>
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" aria-hidden="true">
              <path d="M6 6l12 12M18 6 6 18" />
            </svg>
          </button>
        </div>
        <div style={{ flex: 1, minHeight: 0, display: "flex" }}>
          <div style={{ flex: 1, minWidth: 0, display: "flex", flexDirection: "column", padding: "12px 16px", gap: 10 }}>
            {bulk && (
              <div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
                <span style={sectionLabel}>Áp dụng cho</span>
                <Radio.Group value={bulk.scope} onChange={(e) => bulk.onScopeChange(e.target.value)}>
                  <Radio value="all">Tất cả chỉ tiêu ({bulk.allCount})</Radio>
                  <Radio value="empty" disabled={bulk.emptyCount === 0}>
                    Chỉ tiêu chưa có phương pháp ({bulk.emptyCount})
                  </Radio>
                </Radio.Group>
                <span style={sectionLabel}>Cách áp dụng</span>
                <Radio.Group value={bulk.mode} onChange={(e) => bulk.onModeChange(e.target.value)}>
                  <Radio value="add">Thêm vào phương pháp đang có</Radio>
                  <Radio value="replace">Thay thế</Radio>
                </Radio.Group>
                <span style={{ fontSize: 12, color: "#595959" }}>
                  Áp dụng cho mọi nền mẫu đã chọn ({bulk.specimenCount}) · sau đó vẫn chỉnh riêng được từng chỉ tiêu
                </span>
              </div>
            )}
            {single && (
              <span style={{ fontSize: 13, color: "#595959" }}>
                Nền mẫu: <b style={{ fontWeight: 500, color: "rgba(0,0,0,.85)" }}>{single.specimenName}</b>
              </span>
            )}
            <Input
              allowClear
              autoFocus
              prefix={<SearchOutlined style={{ color: "#8c8c8c" }} />}
              placeholder="Tìm tên phương pháp, kỹ thuật…"
              aria-label="Tìm phương pháp"
              value={query}
              onChange={(e) => onQueryChange(e.target.value)}
            />
            <div style={{ flex: 1, minHeight: 0, overflowY: "auto" }} role="listbox" aria-multiselectable="true">
              {options.length === 0 && <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Không tìm thấy phương pháp." />}
              {options.map((o) => (
                <Checkbox
                  key={o.id}
                  className="svc-declare-row"
                  style={o.checked ? optionOn : optionBase}
                  checked={o.checked}
                  onChange={() => onToggle(o.id)}
                >
                  <span style={{ fontWeight: 500, color: "rgba(0,0,0,.88)" }}>{o.name}</span>
                </Checkbox>
              ))}
            </div>
          </div>
          {bulk && <BulkPreview bulk={bulk} />}
        </div>
        <div
          style={{
            flex: "none",
            padding: "10px 16px",
            borderTop: "1px solid #f0f0f0",
            display: "flex",
            alignItems: "center",
            gap: 10,
          }}
        >
          {single && single.specimenCount > 1 && (
            <Checkbox checked={single.applyAll} onChange={(e) => single.onApplyAllChange(e.target.checked)}>
              Áp dụng cho mọi nền mẫu đã chọn ({single.specimenCount})
            </Checkbox>
          )}
          <span style={{ marginLeft: "auto", fontSize: 13, color: "#595959" }}>Đã chọn {draftCount}</span>
          <Button onClick={onCancel}>Hủy</Button>
          <Button type="primary" disabled={saveDisabled} onClick={onSave}>
            {saveLabel}
          </Button>
        </div>
      </div>
    </Modal>
  );
};

export default MethodPickModal;
