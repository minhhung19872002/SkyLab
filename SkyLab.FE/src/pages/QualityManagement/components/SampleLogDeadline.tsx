import React from "react";
import { Tooltip } from "antd";
import { EllipsisTooltip } from "../../../components/common";
import {
  DEADLINE_TEXT_STYLE,
  SAMPLE_LOG_DEADLINE_WARNING_DAYS,
  describeDeadline,
} from "../../../utils/requestDeadline";

const swatchStyle = (background: string): React.CSSProperties => ({
  display: "inline-block",
  width: 14,
  height: 14,
  borderRadius: 3,
  background,
  border: "1px solid rgba(0, 0, 0, 0.15)",
  verticalAlign: "middle",
  marginRight: 6,
  flexShrink: 0,
});

// Đủ chỗ thì nằm 1 dòng như cũ; màn hẹp (điện thoại) thì chữ tự xuống dòng thay vì tràn ngang trang
const itemStyle: React.CSSProperties = { display: "inline-flex", alignItems: "center", maxWidth: "100%" };
const textItemStyle: React.CSSProperties = { maxWidth: "100%" };

export interface SampleLogColorLegendProps {
  /** Trang có màu tím "Chờ QLCL duyệt" (QLCV, QLCL) */
  showQlclPending?: boolean;
}

/** Chú thích ngữ nghĩa màu của bảng "Sổ nhận mẫu giao việc" (BA TIHE_3011). */
export const SampleLogColorLegend: React.FC<SampleLogColorLegendProps> = ({ showQlclPending }) => (
  <div
    style={{
      display: "flex",
      flexWrap: "wrap",
      alignItems: "center",
      gap: "6px 20px",
      fontSize: 12,
      color: "#595959",
      padding: "0 16px 8px",
    }}
  >
    <span style={{ fontWeight: 600 }}>Chú thích:</span>
    <span style={textItemStyle}>
      <span style={{ ...DEADLINE_TEXT_STYLE, marginRight: 6 }}>Số HĐ / Mã mẫu chữ đỏ đậm</span>
      = Sắp tới hạn / trễ hạn (còn ≤ {SAMPLE_LOG_DEADLINE_WARNING_DAYS} ngày tới Ngày YC xong), cả dòng nền đỏ
    </span>
    <span style={itemStyle}>
      <span style={swatchStyle("#FFCCC7")} />
      Nền đỏ, chữ thường = Cần làm / Đang thử nghiệm (chưa tới hạn)
    </span>
    <span style={itemStyle}>
      <span style={swatchStyle("#FFF7E6")} />
      Chờ QLKT duyệt
    </span>
    {showQlclPending && (
      <span style={itemStyle}>
        <span style={swatchStyle("#EFDBFF")} />
        Chờ QLCL duyệt
      </span>
    )}
  </div>
);

export interface DeadlineGroupTextProps {
  text?: string;
  /** Số ngày tới hạn gần nhất của nhóm (null/undefined = không cảnh báo) */
  deadlineDays?: number | null;
}

/** Số HĐ / Mã mẫu: chữ đỏ đậm + tooltip "Trễ hạn N ngày" khi nhóm có dòng sắp tới hạn / trễ hạn. */
export const DeadlineGroupText: React.FC<DeadlineGroupTextProps> = ({ text, deadlineDays }) => {
  const display = text || "-";
  if (deadlineDays === null || deadlineDays === undefined) {
    return <EllipsisTooltip title={display}>{display}</EllipsisTooltip>;
  }
  return (
    <Tooltip title={`${display}: ${describeDeadline(deadlineDays)}`} mouseEnterDelay={0.3}>
      <span className="sal-cell-ellipsis" style={DEADLINE_TEXT_STYLE}>
        {display}
      </span>
    </Tooltip>
  );
};
