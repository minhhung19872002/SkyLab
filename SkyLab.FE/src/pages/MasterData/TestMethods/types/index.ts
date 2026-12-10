import {
  TestMethodDto,
  TestMethodWithIndicatorsDto,
  TestMethodIndicatorDto,
  CreateTestMethodDto,
  UpdateTestMethodDto,
  AddIndicatorsToTestMethodDto,
} from "../../../../services/masterDataService";

export interface TestMethodsTabProps {
  onDataChange?: () => void;
  refreshKey?: number;
}

export interface TestMethodsActions {
  handleCreate: () => void;
  handleDownloadTemplate: () => void;
  handleImport: () => void;
  /** Admin: tải template ID | Tên phương pháp | Action (đổ sẵn toàn bộ phương pháp) */
  handleDownloadAdminTemplate: () => Promise<void>;
  /** Admin: mở modal nhập A/U/D */
  handleAdminImport: () => void;
}

export interface GroupedTestMethodData extends TestMethodWithIndicatorsDto {
  key: string;
}

// Import types
export interface ImportRowError {
  rowNumber: number;
  columnName: string;
  errorMessage: string;
  value?: string;
}

export interface ImportValidationResult {
  isValid: boolean;
  totalRows: number;
  validRows: number;
  invalidRows: number;
  errors: ImportRowError[];
}

export interface TestMethodImportPreviewGroup {
  /** Số dòng trong file Excel (dòng 1 = header) */
  rowNumber: number;
  testMethodName: string;
  formattedName?: string;
  description?: string;
  isNew: boolean;
  existingId?: string;
  isValid: boolean;
  errors: string[];
}

export interface TestMethodImportPreviewDto {
  validationResult: ImportValidationResult;
  groups: TestMethodImportPreviewGroup[];
  totalTestMethods: number;
  newTestMethods: number;
  updateTestMethods: number;
  errorFileBase64?: string;
  errorFileName?: string;
}

export interface ImportResultDto {
  success: boolean;
  totalRows: number;
  importedRows: number;
  skippedRows: number;
  failedRows: number;
  errors: ImportRowError[];
  message?: string;
}

export type {
  TestMethodDto,
  TestMethodWithIndicatorsDto,
  TestMethodIndicatorDto,
  CreateTestMethodDto,
  UpdateTestMethodDto,
  AddIndicatorsToTestMethodDto,
};