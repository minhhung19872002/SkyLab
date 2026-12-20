import React, { useMemo } from "react";
import { unitRuns } from "./measureUnitText";

export interface MeasureUnitLabelProps {
  /** ĐVT dạng HTML (chỉ số trên / dưới) hoặc chữ thường đã thoát HTML */
  value?: string | null;
  /** Hiện khi ĐVT trống */
  empty?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}

/**
 * Hiển thị ĐVT có chỉ số trên / dưới (m³, H₂O). Dựng thẳng React node từ các đoạn chữ
 * (không dùng innerHTML) → an toàn, entity như &amp;lt; hiện đúng chữ.
 */
const MeasureUnitLabel: React.FC<MeasureUnitLabelProps> = ({ value, empty = null, className, style }) => {
  const runs = useMemo(() => unitRuns(value), [value]);
  if (runs.length === 0) return <>{empty}</>;
  return (
    <span className={className} style={style}>
      {runs.map((run, i) =>
        run.script === "sup" ? <sup key={i}>{run.text}</sup> : run.script === "sub" ? <sub key={i}>{run.text}</sub> : (
          <React.Fragment key={i}>{run.text}</React.Fragment>
        ),
      )}
    </span>
  );
};

export default React.memo(MeasureUnitLabel);
