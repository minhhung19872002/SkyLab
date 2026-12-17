import React from "react";
import { Tooltip } from "antd";
import { SampleTrialDto, SampleTrialProgress } from "../../../../types/laboratoryTask";
import { countTrialProgress, TRIAL_PROGRESS_META, TRIAL_PROGRESS_ORDER } from "./utils";

export interface TrialProgressSummaryProps {
  trials?: SampleTrialDto[];
}

/** Cột "Thực hiện": số mẫu thử theo từng trạng thái (ẩn trạng thái = 0) */
const TrialProgressSummary: React.FC<TrialProgressSummaryProps> = ({ trials }) => {
  if (!trials || trials.length === 0) return <span style={{ color: "#bfbfbf" }}>—</span>;
  const counts = countTrialProgress(trials);
  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 2 }}>
      {TRIAL_PROGRESS_ORDER.filter((p) => counts[p] > 0).map((p: SampleTrialProgress) => {
        const meta = TRIAL_PROGRESS_META[p];
        return (
          <Tooltip key={p} title={`${counts[p]}/${trials.length} mẫu thử ${meta.label.toLowerCase()}`}>
            <span style={{ display: "inline-flex", alignItems: "center", gap: 6, fontSize: 12, whiteSpace: "nowrap" }}>
              <i
                style={{
                  width: 8,
                  height: 8,
                  borderRadius: 2,
                  background: meta.color,
                  display: "inline-block",
                  flexShrink: 0,
                }}
              />
              <span style={{ color: meta.color }}>
                {meta.label}: {counts[p]}
              </span>
            </span>
          </Tooltip>
        );
      })}
    </div>
  );
};

export default TrialProgressSummary;
