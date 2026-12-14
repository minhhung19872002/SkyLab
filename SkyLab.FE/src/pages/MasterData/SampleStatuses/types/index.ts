import type { ImportValidationResult } from "../../../../services/importService";

export interface SampleConditionTabProps {
  onDataChange?: () => void;
  refreshKey?: number;
}

export interface SampleConditionActions {
  handleCreate: () => void;
  handleDownloadTemplate: () => Promise<void>;
  handleImport: () => void;
}

// Import Excel (template 2 cột: Tình trạng mẫu | Mô tả)
export interface SampleConditionImportPreviewItem {
  rowNumber: number;
  name: string;
  description?: string;
  isValid: boolean;
  errors: string[];
}

export interface SampleConditionImportPreviewDto {
  validationResult: ImportValidationResult;
  items: SampleConditionImportPreviewItem[];
  newConditions: number;
  errorFileBase64?: string;
  errorFileName?: string;
}

export type { SampleConditionDto, CreateUpdateSampleConditionDto } from "../../../../services/masterDataService";
