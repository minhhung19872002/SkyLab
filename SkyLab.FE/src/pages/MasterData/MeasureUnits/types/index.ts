import type { ImportValidationResult } from "../../../../services/importService";

export interface MeasureUnitTabProps {
  onDataChange?: () => void;
  refreshKey?: number;
}

export interface MeasureUnitActions {
  handleCreate: () => void;
  handleDownloadTemplate: () => Promise<void>;
  handleImport: () => void;
}

// Import Excel (template 1 cột: Tên đơn vị tính — mã DVT-XXXX tự sinh)
export interface MeasureUnitImportPreviewItem {
  rowNumber: number;
  /** Chữ thường */
  name: string;
  /** HTML có chỉ số trên / dưới đọc từ định dạng Excel */
  formattedName: string;
  isValid: boolean;
  errors: string[];
}

export interface MeasureUnitImportPreviewDto {
  validationResult: ImportValidationResult;
  items: MeasureUnitImportPreviewItem[];
  newUnits: number;
  errorFileBase64?: string;
  errorFileName?: string;
}

export type { MeasureUnitDto, CreateUpdateMeasureUnitDto } from "../../../../services/masterDataService";
