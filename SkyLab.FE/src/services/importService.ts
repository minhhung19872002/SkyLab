import { api } from './api';

const BASE_URL = '/api/v1/import';

// ==================== DTOs ====================

export interface ImportResultDto {
  success: boolean;
  totalRows: number;
  importedRows: number;
  skippedRows: number;
  failedRows: number;
  errors: ImportErrorDto[];
  message: string;
}

export interface ImportErrorDto {
  row: number;
  column: string;
  field: string;
  errorMessage: string;
  value?: string;
}

export interface PreviewResultDto {
  totalRows: number;
  validRows: number;
  invalidRows: number;
  errors: ImportErrorDto[];
  validData: any[];
}

// ==================== Import Validation ====================

export interface ImportRowError {
  rowNumber: number;
  columnName?: string;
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

// ==================== Location Code Override (FE-resolved) ====================

export interface LocationCodeOverride {
  rowNumber: number;
  provinceCode?: string | null;
  wardCode?: string | null;
}

// ==================== Organization Import (CS/DN) ====================

export interface OrganizationTestRequestPreviewItem {
  rowNumber: number;
  // Organization info
  organizationName: string;
  isNewOrganization: boolean;
  existingOrganizationId?: string;
  contactPerson: string;
  phone?: string;
  secondaryPhone?: string;
  address: string;
  province: string;
  provinceCode?: string;
  ward: string;
  wardCode?: string;
  taxCode: string;
  // Validation
  isValid: boolean;
  errors: string[];
}

export interface OrganizationTestRequestImportPreviewDto {
  validationResult: ImportValidationResult;
  items: OrganizationTestRequestPreviewItem[];
  // Summary
  totalRows: number;
  validRows: number;
  invalidRows: number;
  newOrganizations: number;
  updateOrganizations: number;
  // Error file
  errorFileBase64?: string;
  errorFileName?: string;
}

// ==================== Specimen for TestRequest Import ====================

export interface SpecimenIndicatorImportItem {
  rowNumber: number;
  indicatorName: string;
  indicatorId?: string;
  testMethodId?: string;
  testMethodName?: string;
  specimenTypeId?: string; // Specimen type ID (resolved from master data)
  isValid: boolean;
  errorMessage?: string;
}

export interface SpecimenImportPreviewItem {
  sampleName: string;
  specimenTypeName?: string;
  samplingAddress?: string;
  sampleQuantity?: string;
  statusText?: string;
  /** Số mẫu lấy (BE đã chuẩn hoá: trống trong Excel = 1) */
  takenSampleCount: number;
  orchardCode?: string | null;
  packingHouseCode?: string | null;
  truckPlateNumber?: string | null;
  trailerNumber?: string | null;
  containerNumber?: string | null;
  indicators: SpecimenIndicatorImportItem[];
  isValid: boolean;
  errors: string[];
}

export interface SpecimenForTestRequestImportPreviewDto {
  validationResult: ImportValidationResult;
  specimens: SpecimenImportPreviewItem[];
  // Summary
  totalRows: number;
  totalSpecimens: number;
  validSpecimens: number;
  totalIndicators: number;
  // Error file
  errorFileBase64?: string;
  errorFileName?: string;
}

// ==================== IndicatorGroup + Indicator Import ====================

export interface IndicatorGroupImportPreviewItem {
  rowNumber: number;
  // IndicatorGroup info
  indicatorGroupName: string;
  isNewIndicatorGroup: boolean;
  existingIndicatorGroupId?: string;
  // Department info
  departmentName?: string;
  departmentId?: string;
  isDepartmentInvalid: boolean;
  // Indicator info
  indicatorName: string;
  formattedIndicatorName?: string;
  isNewIndicator: boolean;
  existingIndicatorId?: string;
  // Sub-Indicator info
  subIndicatorName?: string;
  formattedSubIndicatorName?: string;
  isNewSubIndicator: boolean;
  existingSubIndicatorId?: string;
  hasSubIndicator: boolean;
  // Specimen/TestMethod info
  specimenTypeName: string;
  specimenTypeId?: string;
  isSpecimenTypeInvalid: boolean;
  testMethodName: string;
  testMethodId?: string;
  isTestMethodInvalid: boolean;
  unit?: string;
  unitPrice: number;
  isNewMethodLink: boolean;
  isSubcontract: boolean;
  // Change tracking (admin import)
  isGroupChanged: boolean;
  isIndicatorChanged: boolean;
  isSubIndicatorChanged: boolean;
  isMethodLinkChanged: boolean;
  // Validation
  isValid: boolean;
  errors: string[];
}

export interface IndicatorGroupImportPreviewDto {
  validationResult: ImportValidationResult;
  items: IndicatorGroupImportPreviewItem[];
  // Summary
  totalRows: number;
  validRows: number;
  invalidRows: number;
  newIndicatorGroups: number;
  updateIndicatorGroups: number;
  newIndicators: number;
  updateIndicators: number;
  newSubIndicators: number;
  updateSubIndicators: number;
  newMethodLinks: number;
  updateMethodLinks: number;
  // Error file
  errorFileBase64?: string;
  errorFileName?: string;
}

// ==================== Admin Indicator Import (cột Action: A thêm / U sửa / D xóa) ====================

export type AdminIndicatorRowStatus = 'Add' | 'Update' | 'Delete' | 'Unchanged' | 'Skip' | 'Error';

/** 1 dòng có Action trong file admin chỉ tiêu */
export interface AdminIndicatorNamePreviewItem {
  rowNumber: number;
  action: string;
  status: AdminIndicatorRowStatus;
  indicatorId?: string | null;
  code?: string | null;
  isSubIndicator: boolean;
  /** Nhóm hiện tại (U/D) */
  groupName: string;
  /** Nhóm trong file (A/U) */
  newGroupName: string;
  currentFormattedName: string;
  newFormattedName: string;
  currentLaboratoryName: string;
  /** Khoa phòng sau khi import */
  laboratoryName: string;
  /** Số chỉ tiêu phụ bị xóa kèm (D) */
  subIndicatorCount: number;
  note?: string | null;
  isChanged: boolean;
  isValid: boolean;
  errors: string[];
}

export interface AdminIndicatorNamePreviewDto {
  /** Tổng dòng có dữ liệu (kể cả dòng không có Action) */
  totalRows: number;
  addRows: number;
  updateRows: number;
  deleteRows: number;
  /** Số chỉ tiêu phụ bị xóa kèm theo các dòng D */
  deleteSubIndicatorCount: number;
  changedRows: number;
  unchangedRows: number;
  /** Dòng không có Action + dòng A trùng chỉ tiêu đã có */
  skippedRows: number;
  errorRows: number;
  /** Chỉ gồm các dòng có Action */
  items: AdminIndicatorNamePreviewItem[];
  errorFileBase64?: string;
  errorFileName?: string;
}

// ==================== Admin TestMethod Import (ID | Tên phương pháp | Action A/U/D) ====================

/** 1 dòng có Action trong file admin phương pháp */
export interface AdminTestMethodPreviewItem {
  rowNumber: number;
  action: string;
  status: AdminIndicatorRowStatus;
  testMethodId?: string | null;
  code?: string | null;
  currentFormattedName: string;
  newFormattedName: string;
  isInactive: boolean;
  note?: string | null;
  isChanged: boolean;
  isValid: boolean;
  errors: string[];
}

export interface AdminTestMethodPreviewDto {
  /** Tổng dòng có dữ liệu (kể cả dòng không có Action) */
  totalRows: number;
  addRows: number;
  updateRows: number;
  deleteRows: number;
  changedRows: number;
  unchangedRows: number;
  /** Dòng không có Action */
  skippedRows: number;
  errorRows: number;
  /** Chỉ gồm các dòng có Action */
  items: AdminTestMethodPreviewItem[];
}

// ==================== Test Requests ====================

export const importService = {
  /**
   * Preview test requests from Excel file (validate without importing)
   */
  previewTestRequests: async (file: File): Promise<PreviewResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<PreviewResultDto>(`${BASE_URL}/test-requests/preview`, formData);
    return response.data;
  },

  /**
   * Import test requests from Excel file
   */
  importTestRequests: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/test-requests`, formData);
    return response.data;
  },

  /**
   * Download import template for test requests
   */
  downloadTestRequestsTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/test-requests/template`);
    return response.data;
  },

  // ==================== Specimens ====================

  /**
   * Preview specimens from Excel file (validate without importing)
   */
  previewSpecimens: async (file: File): Promise<PreviewResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<PreviewResultDto>(`${BASE_URL}/specimens/preview`, formData);
    return response.data;
  },

  /**
   * Import specimens from Excel file
   */
  importSpecimens: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/specimens`, formData);
    return response.data;
  },

  /**
   * Download import template for specimens
   */
  downloadSpecimensTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/specimens/template`);
    return response.data;
  },

  /**
   * Download import template for specimens in TestRequestForm
   * Template columns: Loại mẫu, Tên mẫu, Lượng mẫu, Chỉ tiêu kiểm nghiệm, Tình trạng mẫu, Phương pháp, Địa chỉ lấy mẫu,
   *   Số mẫu lấy, Mã vùng trồng, Mã đóng gói, Biển số xe, Số rơ-moóc, Số container
   */
  downloadSpecimensForTestRequestTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/specimens-for-test-request/template`);
    return response.data;
  },

  /**
   * Preview specimens for TestRequest from Excel file (validate without importing)
   * Groups rows by SampleName, validates Indicators exist
   */
  previewSpecimensForTestRequest: async (file: File): Promise<SpecimenForTestRequestImportPreviewDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<SpecimenForTestRequestImportPreviewDto>(`${BASE_URL}/specimens-for-test-request/preview`, formData);
    return response.data;
  },

  // ==================== Customers ====================

  /**
   * Preview customers from Excel file (validate without importing)
   */
  previewCustomers: async (file: File): Promise<PreviewResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<PreviewResultDto>(`${BASE_URL}/customers/preview`, formData);
    return response.data;
  },

  /**
   * Import customers from Excel file
   */
  importCustomers: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/customers`, formData);
    return response.data;
  },

  /**
   * Download import template for customers
   */
  downloadCustomersTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/customers/template`);
    return response.data;
  },

  // ==================== Test Methods ====================

  /**
   * Preview test methods from Excel file (validate without importing)
   */
  previewTestMethods: async (file: File): Promise<PreviewResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<PreviewResultDto>(`${BASE_URL}/test-methods/preview`, formData);
    return response.data;
  },

  /**
   * Import test methods from Excel file
   */
  importTestMethods: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/test-methods`, formData);
    return response.data;
  },

  /**
   * Download import template for test methods
   */
  downloadTestMethodsTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/test-methods/template`);
    return response.data;
  },

  // ==================== Organization Import (CS/DN) ====================

  /**
   * Preview Organization import (validate without importing)
   */
  previewOrganizationTestRequests: async (file: File): Promise<OrganizationTestRequestImportPreviewDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<OrganizationTestRequestImportPreviewDto>(`${BASE_URL}/organization-test-requests/preview`, formData);
    return response.data;
  },

  /**
   * Import Organizations from Excel file
   */
  importOrganizationTestRequests: async (file: File, codeOverrides?: LocationCodeOverride[]): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    if (codeOverrides?.length) {
      formData.append('codeOverrides', JSON.stringify(codeOverrides));
    }
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/organization-test-requests`, formData);
    return response.data;
  },

  /**
   * Download import template for Organization (CS/DN)
   */
  downloadOrganizationTestRequestTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/organization-test-requests/template`);
    return response.data;
  },

  // ==================== IndicatorGroup + Indicator ====================

  /**
   * Preview IndicatorGroup + Indicator import (validate without importing)
   */
  previewIndicatorGroups: async (file: File): Promise<IndicatorGroupImportPreviewDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<IndicatorGroupImportPreviewDto>(`${BASE_URL}/indicator-groups/preview`, formData);
    return response.data;
  },

  /**
   * Import IndicatorGroup + Indicator from Excel file
   */
  importIndicatorGroups: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/indicator-groups`, formData);
    return response.data;
  },

  /**
   * Download import template for IndicatorGroup + Indicator
   */
  downloadIndicatorGroupTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/indicator-groups/template`);
    return response.data;
  },

  // ==================== Admin Indicator Name Import (simplified) ====================

  downloadAdminIndicatorGroupTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/indicator-groups/admin-template`);
    return response.data;
  },

  previewAdminIndicatorGroups: async (file: File): Promise<AdminIndicatorNamePreviewDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<AdminIndicatorNamePreviewDto>(`${BASE_URL}/indicator-groups/admin-preview`, formData);
    return response.data;
  },

  importAdminIndicatorGroups: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/indicator-groups/admin`, formData);
    return response.data;
  },

  // ==================== Admin TestMethod Import (A thêm / U sửa tên / D xóa) ====================

  downloadAdminTestMethodTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/test-methods/admin-template`);
    return response.data;
  },

  previewAdminTestMethods: async (file: File): Promise<AdminTestMethodPreviewDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<AdminTestMethodPreviewDto>(`${BASE_URL}/test-methods/admin-preview`, formData);
    return response.data;
  },

  importAdminTestMethods: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/test-methods/admin`, formData);
    return response.data;
  },

  // ==================== Notes ====================

  /**
   * Preview Notes import (validate without importing)
   */
  previewNotes: async (file: File): Promise<any> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<any>(`${BASE_URL}/notes/preview`, formData);
    return response.data;
  },

  /**
   * Import Notes from Excel file
   */
  importNotes: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/notes`, formData);
    return response.data;
  },

  /**
   * Download import template for Notes
   */
  downloadNoteTemplate: () => {
    const url = `${import.meta.env.VITE_API_URL || ''}${BASE_URL}/notes/template`;
    window.open(url, '_blank');
  },

  // ==================== TestResultValues ====================

  /**
   * Preview TestResultValues import (validate without importing)
   */
  previewTestResultValues: async (file: File): Promise<any> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<any>(`${BASE_URL}/test-result-values/preview`, formData);
    return response.data;
  },

  /**
   * Import TestResultValues from Excel file
   */
  importTestResultValues: async (file: File): Promise<ImportResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.upload<ImportResultDto>(`${BASE_URL}/test-result-values`, formData);
    return response.data;
  },

  /**
   * Download import template for TestResultValues
   */
  downloadTestResultValueTemplate: () => {
    const url = `${import.meta.env.VITE_API_URL || ''}${BASE_URL}/test-result-values/template`;
    window.open(url, '_blank');
  },
};

// ==================== Helper Functions ====================

/**
 * Helper function to download blob as file
 */
export const downloadBlobAsFile = (blob: Blob, filename: string) => {
  const url = window.URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.setAttribute('download', filename);
  document.body.appendChild(link);
  link.click();
  link.remove();
  window.URL.revokeObjectURL(url);
};

export default importService;
