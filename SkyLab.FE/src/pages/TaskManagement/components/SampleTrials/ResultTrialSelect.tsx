import React, { useState } from "react";
import { Select, Typography } from "antd";
import { LaboratoryTaskIndicatorDto } from "../../../../types/laboratoryTask";

const { Text } = Typography;

const MAX_VALUE = "__max__";

export interface ResultTrialSelectProps {
  indicator: LaboratoryTaskIndicatorDto;
  disabled?: boolean;
  /** trialId = null → lấy KQ MAX. Handler tự try/catch, không ném lỗi */
  onChange: (indicatorId: string, trialId: string | null) => Promise<void>;
}

/**
 * Cột "Kết quả" ở chế độ mẫu thử: mặc định KQ MAX, QLKT chọn mẫu thử khác để hiển thị.
 * Tự quản loading (async self-loading pattern).
 */
const ResultTrialSelect = React.memo<ResultTrialSelectProps>(function ResultTrialSelect({
  indicator,
  disabled,
  onChange,
}) {
  const [loading, setLoading] = useState(false);
  const trials = indicator.trials ?? [];
  const allHaveResult = trials.length > 0 && trials.every((t) => !!t.result?.trim());

  // BA: còn mẫu thử chưa nhập KQ → không hiển thị KQ; 1 mẫu thử → chỉ hiện text
  if (!allHaveResult) return <Text>-</Text>;
  if (trials.length === 1) return <Text>{indicator.result || "-"}</Text>;

  const maxTrial = trials.find((t) => t.id === indicator.maxResultTrialId) ?? trials.find((t) => t.isMaxResult);
  const value = indicator.selectedResultTrialId ?? MAX_VALUE;
  // Nhiều mẫu thử cùng KQ lớn nhất → liệt kê đủ (bug #11)
  const maxTrialNos = trials.filter((t) => t.isMaxResult).map((t) => t.trialNo);
  if (maxTrialNos.length === 0 && maxTrial) maxTrialNos.push(maxTrial.trialNo);

  const options = [
    {
      value: MAX_VALUE,
      label: `MAX${maxTrial?.result ? `: ${maxTrial.result}` : ""}`,
      title: maxTrialNos.length > 0 ? `Kết quả lớn nhất (mẫu thử ${maxTrialNos.join(", ")})` : "Kết quả lớn nhất",
    },
    ...trials.map((t) => ({
      value: t.id,
      label: `Mẫu thử ${t.trialNo}: ${t.result}`,
    })),
  ];

  return (
    <Select
      size="small"
      style={{ width: "100%" }}
      value={value}
      options={options}
      loading={loading}
      disabled={disabled || loading}
      popupMatchSelectWidth={false}
      onChange={async (v: string) => {
        setLoading(true);
        try {
          await onChange(indicator.id, v === MAX_VALUE ? null : v);
        } finally {
          setLoading(false);
        }
      }}
    />
  );
});

export default ResultTrialSelect;
