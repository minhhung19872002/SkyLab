import type React from "react";
import { SampleTrialDto, SampleTrialStatus } from "../types/laboratoryTask";
import { colors } from "../theme";

/**
 * BA (17/12/2026): chỉ gắn tag KQ cao nhất khi chỉ tiêu có từ 2 mẫu thử trở lên
 * và TẤT CẢ mẫu thử đã gửi KQ (đã gửi chờ duyệt hoặc đã duyệt; bị từ chối = chưa gửi).
 */
export const shouldTagMaxResult = (trials: SampleTrialDto[]) =>
  trials.length > 1 &&
  trials.every((t) => t.status === SampleTrialStatus.Entered || t.status === SampleTrialStatus.Approved);

/** Tag KQ cao nhất: viền + chữ màu primary đậm, nền trắng */
export const MAX_RESULT_TAG_STYLE: React.CSSProperties = {
  color: colors.primary,
  fontWeight: 600,
  background: colors.white,
  border: `1px solid ${colors.primary}`,
  borderRadius: 4,
  padding: "0 8px",
  display: "inline-block",
};
