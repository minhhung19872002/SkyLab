import React from "react";
import { Button } from "antd";
import { IndicatorName } from "../../../../components/common";
import MethodPriceRow, { METHOD_ROW_COLUMNS, type MethodPriceRowProps } from "./MethodPriceRow";
import { BarChartIcon } from "./DeclareIcons";

/** 1 chỉ tiêu phụ dưới dòng phương pháp của cha — chỉ hiện tên (giá / ĐVT / HĐ phụ theo cha) */
export interface SubIndicatorLineView {
  rowKey: string;
  name: string;
  formattedName?: string | null;
}

/** Dữ liệu 1 dòng giá (không gồm callback) */
export type MethodRowView = Omit<
  MethodPriceRowProps,
  "onRemove" | "onPriceChange" | "onUnitChange" | "onCopyPrice" | "onSubcontractChange"
> & {
  /** Chỉ tiêu phụ đi theo chỉ tiêu cha ở phương pháp này */
  subs?: SubIndicatorLineView[];
};

export type MethodRowCallbacks = Pick<
  MethodPriceRowProps,
  "onRemove" | "onPriceChange" | "onUnitChange" | "onCopyPrice" | "onSubcontractChange"
>;

/**
 * Chưa có phương pháp ở nền mẫu này:
 * required = phải chọn (chặn lưu) · optional = dịch vụ cũ không khai báo ở nền mẫu này (không chặn)
 */
export type EmptyMethodNotice = "required" | "optional";

export interface IndicatorMethodCardView {
  indicatorId: string;
  indicatorName: string;
  formattedName?: string | null;
  groupName?: string | null;
  rows: MethodRowView[];
  emptyNotice?: EmptyMethodNotice;
}

export interface IndicatorMethodCardProps extends IndicatorMethodCardView, MethodRowCallbacks {
  specimenKey: string;
  /** Khối "Mọi nền mẫu" cũ: chỉ bỏ được phương pháp, không thêm */
  legacy: boolean;
  onPick: (indicatorId: string, specimenKey: string) => void;
}

const cardStyle: React.CSSProperties = {
  margin: "10px 16px 0 30px",
  border: "1px solid #adc6ff",
  borderRadius: 10,
  overflow: "hidden",
  background: "#fff",
};
const headStyle: React.CSSProperties = {
  minHeight: 48,
  padding: "6px 12px",
  display: "flex",
  alignItems: "center",
  gap: 10,
  background: "#f0f5ff",
  borderBottom: "1px solid #d6e4ff",
};
const iconBoxStyle: React.CSSProperties = {
  flex: "none",
  width: 28,
  height: 28,
  borderRadius: 8,
  background: "#2f54eb",
  display: "inline-flex",
  alignItems: "center",
  justifyContent: "center",
};
const nameStyle: React.CSSProperties = {
  display: "block",
  fontSize: 15,
  lineHeight: "22px",
  fontWeight: 500,
  color: "#1d39c4",
  whiteSpace: "nowrap",
  overflow: "hidden",
  textOverflow: "ellipsis",
};
const groupStyle: React.CSSProperties = { display: "block", fontSize: 12, lineHeight: "18px", color: "#595959" };
const ppCountBase: React.CSSProperties = {
  flex: "none",
  fontSize: 12,
  lineHeight: "20px",
  padding: "0 8px",
  borderRadius: 10,
  border: "1px solid",
};
const ppCountMulti: React.CSSProperties = { ...ppCountBase, background: "#e6fffb", color: "#006d75", borderColor: "#87e8de" };
const ppCountOne: React.CSSProperties = { ...ppCountBase, background: "#fff", color: "#595959", borderColor: "#d9d9d9" };
const columnHeadStyle: React.CSSProperties = {
  display: "grid",
  gridTemplateColumns: METHOD_ROW_COLUMNS,
  gap: 10,
  alignItems: "center",
  height: 30,
  padding: "0 12px 0 22px",
  background: "#fafafa",
  borderBottom: "1px solid #f0f0f0",
  fontSize: 12,
  fontWeight: 500,
  color: "#595959",
};
const subLineStyle: React.CSSProperties = {
  display: "flex",
  alignItems: "center",
  gap: 6,
  minHeight: 30,
  padding: "2px 12px 2px 48px",
  fontSize: 13,
  color: "#595959",
  background: "#fafafa",
  borderTop: "1px dashed #f0f0f0",
};
const subNoteStyle: React.CSSProperties = { flex: "none", marginLeft: "auto", fontSize: 12, color: "#8c8c8c" };
const noticeBase: React.CSSProperties = { margin: 0, padding: "10px 16px 10px 22px", fontSize: 13 };
const requiredNotice: React.CSSProperties = { ...noticeBase, background: "#fff1f0", color: "#cf1322" };
const optionalNotice: React.CSSProperties = { ...noticeBase, background: "#fafafa", color: "#8c8c8c" };

/** Thẻ 1 chỉ tiêu trong khối nền mẫu: tiêu đề + các dòng phương pháp (ĐVT, giá, HĐ phụ) */
const IndicatorMethodCard: React.FC<IndicatorMethodCardProps> = ({
  indicatorId,
  indicatorName,
  formattedName,
  groupName,
  rows,
  emptyNotice,
  specimenKey,
  legacy,
  onPick,
  ...callbacks
}) => {
  const count = rows.length;
  return (
    <div style={cardStyle} role="group" aria-label={`Chỉ tiêu ${indicatorName}`}>
      <div style={headStyle}>
        <span style={iconBoxStyle}>
          <BarChartIcon />
        </span>
        <span style={{ flex: 1, minWidth: 0 }}>
          <span style={nameStyle} title={indicatorName}>
            <IndicatorName name={indicatorName} formattedName={formattedName} />
          </span>
          {groupName && <span style={groupStyle}>Nhóm: {groupName}</span>}
        </span>
        {count > 0 && <span style={count > 1 ? ppCountMulti : ppCountOne}>{count} phương pháp</span>}
        {!legacy &&
          (count === 0 ? (
            <Button type="primary" style={{ height: 30, borderRadius: 8 }} onClick={() => onPick(indicatorId, specimenKey)}>
              + Chọn phương pháp
            </Button>
          ) : (
            <Button
              style={{ height: 30, borderRadius: 8, borderColor: "#91caff", color: "#096dd9" }}
              onClick={() => onPick(indicatorId, specimenKey)}
            >
              + Thêm / đổi phương pháp
            </Button>
          ))}
      </div>
      {count > 0 ? (
        <>
          <div role="row" style={columnHeadStyle}>
            <span>Phương pháp</span>
            <span title="Đơn vị tính của chỉ tiêu, hiển thị trên phiếu kết quả">ĐVT</span>
            <span style={{ textAlign: "right" }}>Đơn giá (đ)</span>
            <span />
            <span>Hợp đồng phụ</span>
            <span />
          </div>
          {rows.map(({ subs, ...r }) => (
            <React.Fragment key={r.rowKey}>
              <MethodPriceRow {...r} {...callbacks} />
              {/* BA: chỉ tiêu phụ hiện dạng cây dưới cha, không có ô giá — tiền tính theo chỉ tiêu cha */}
              {subs?.map((sub) => (
                <div key={sub.rowKey} style={subLineStyle} title={`${sub.name} — chỉ tiêu phụ`}>
                  <span aria-hidden style={{ color: "#bfbfbf" }}>
                    └
                  </span>
                  <span style={{ minWidth: 0, overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
                    <IndicatorName name={sub.name} formattedName={sub.formattedName} />
                  </span>
                  <span style={subNoteStyle}>Chỉ tiêu phụ · giá theo chỉ tiêu cha</span>
                </div>
              ))}
            </React.Fragment>
          ))}
        </>
      ) : emptyNotice === "optional" ? (
        <p style={optionalNotice}>Dịch vụ chưa khai báo chỉ tiêu này ở nền mẫu này — bấm “Chọn phương pháp” nếu cần.</p>
      ) : (
        <p style={requiredNotice} role="alert">
          Chưa chọn phương pháp — bấm “Chọn phương pháp”. 1 chỉ tiêu có thể chọn nhiều phương pháp.
        </p>
      )}
    </div>
  );
};

export default IndicatorMethodCard;
