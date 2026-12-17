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
  const withResult = trials.filter((t) => !!t.result?.trim());

  // 1 mẫu thử hoặc chưa có KQ nào → chỉ hiện text
  if (trials.length <= 1 || withResult.length === 0) {
    return <Text>{indicator.result || "-"}</Text>;
  }

  const maxTrial = trials.find((t) => t.id === indicator.maxResultTrialId) ?? trials.find((t) => t.isMaxResult);
  const value = indicator.selectedResultTrialId ?? MAX_VALUE;

  const options = [
    {
      value: MAX_VALUE,
      label: `MAX${maxTrial?.result ? `: ${maxTrial.result}` : ""}`,
      title: maxTrial ? `Kết quả lớn nhất (mẫu thử ${maxTrial.trialNo})` : "Kết quả lớn nhất",
    },
    ...trials.map((t) => ({
      value: t.id,
      label: `Mẫu thử ${t.trialNo}: ${t.result?.trim() ? t.result : "chưa có KQ"}`,
      disabled: !t.result?.trim(),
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
