import { useCallback, useMemo, useState } from "react";
import dayjs, { type Dayjs } from "dayjs";
import { message } from "antd";
import technicianCompetencyService, {
  type CompetencyEvidence,
} from "../../../services/technicianCompetencyService";
import { getApiErrorMessage } from "../../../utils/errorHandler";
import { expiryFromPreset, validateEvidenceFile, type ExpiryPreset } from "./utils";

/** Ngày đánh giá / ngày hết hạn / thời hạn / tệp minh chứng — dùng chung cho Thêm ủy quyền và Đánh giá lại */
export interface EvaluationFormState {
  evaluatedDate: Dayjs | null;
  expiryDate: Dayjs | null;
  preset: ExpiryPreset;
  evidence: CompetencyEvidence | null;
}

export interface EvaluationFormHandlers {
  onEvaluatedDateChange: (value: Dayjs | null) => void;
  onExpiryDateChange: (value: Dayjs | null) => void;
  onPresetChange: (value: Exclude<ExpiryPreset, null>) => void;
  onUploadEvidence: (file: File) => Promise<void>;
  onRemoveEvidence: () => void;
}

/** Mặc định: ngày đánh giá = hôm nay, Không thời hạn (ngày hết hạn trống) */
export const createEvaluationState = (evidence: CompetencyEvidence | null = null): EvaluationFormState => ({
  evaluatedDate: dayjs().startOf("day"),
  expiryDate: null,
  preset: 0,
  evidence,
});

export const useEvaluationForm = (onChanged?: () => void) => {
  const [state, setState] = useState<EvaluationFormState>(() => createEvaluationState());

  const reset = useCallback((evidence: CompetencyEvidence | null = null) => {
    setState(createEvaluationState(evidence));
  }, []);

  const onEvaluatedDateChange = useCallback(
    (value: Dayjs | null) => {
      setState((s) => ({ ...s, evaluatedDate: value, expiryDate: expiryFromPreset(value, s.preset, s.expiryDate) }));
      onChanged?.();
    },
    [onChanged]
  );

  const onExpiryDateChange = useCallback(
    (value: Dayjs | null) => {
      // Tự chọn ngày → bỏ chọn thời hạn; xoá ngày → Không thời hạn
      setState((s) => ({ ...s, expiryDate: value, preset: value ? null : 0 }));
      onChanged?.();
    },
    [onChanged]
  );

  const onPresetChange = useCallback(
    (value: Exclude<ExpiryPreset, null>) => {
      setState((s) => ({ ...s, preset: value, expiryDate: expiryFromPreset(s.evaluatedDate, value, s.expiryDate) }));
      onChanged?.();
    },
    [onChanged]
  );

  const onUploadEvidence = useCallback(async (file: File) => {
    const error = validateEvidenceFile(file);
    if (error) {
      message.error(error);
      return;
    }
    try {
      const result = await technicianCompetencyService.uploadEvidence(file);
      setState((s) => ({ ...s, evidence: { fileId: result.fileId, fileName: result.fileName } }));
    } catch (err) {
      message.error(getApiErrorMessage(err, "Tải tệp minh chứng thất bại"));
    }
  }, []);

  const onRemoveEvidence = useCallback(() => {
    setState((s) => ({ ...s, evidence: null }));
  }, []);

  const handlers = useMemo<EvaluationFormHandlers>(
    () => ({ onEvaluatedDateChange, onExpiryDateChange, onPresetChange, onUploadEvidence, onRemoveEvidence }),
    [onEvaluatedDateChange, onExpiryDateChange, onPresetChange, onUploadEvidence, onRemoveEvidence]
  );

  return { state, handlers, reset };
};
