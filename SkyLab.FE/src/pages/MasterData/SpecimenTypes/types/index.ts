import {
  SpecimenTypeDto,
  SpecimenTypeWithIndicatorsDto,
  SpecimenTypeIndicatorDto,
  CreateUpdateSpecimenTypeDto,
  AddIndicatorsToSpecimenTypeDto,
  SampleTypeCategoryDto,
  CreateUpdateSampleTypeCategoryDto,
} from "../../../../services/masterDataService";

export interface SpecimenTypesTabProps {
  onDataChange?: () => void;
  refreshKey?: number;
}

export interface SpecimenTypesActions {
  handleCreate: () => void;
  handleDownloadTemplate: () => void;
  handleImport: () => void;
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

export interface SpecimenTypeImportPreviewGroup {
  rowNumber: number;
  categoryName: string;
  categoryId?: string;
  specimenTypeName: string;
  generatedCode?: string;
  isNew: boolean;
  existingId?: string;
  isValid: boolean;
  errors: string[];
}

export interface SpecimenTypeImportPreviewDto {
  validationResult: ImportValidationResult;
  groups: SpecimenTypeImportPreviewGroup[];
  totalSpecimenTypes: number;
  newSpecimenTypes: number;
  updateSpecimenTypes: number;
  errorFileBase64?: string;
  errorFileName?: string;
}

export interface GroupedSpecimenTypeData extends SpecimenTypeWithIndicatorsDto {
  key: string;
}

export type {
  SpecimenTypeDto,
  SpecimenTypeWithIndicatorsDto,
  SpecimenTypeIndicatorDto,
  CreateUpdateSpecimenTypeDto,
  AddIndicatorsToSpecimenTypeDto,
  SampleTypeCategoryDto,
  CreateUpdateSampleTypeCategoryDto,
};
