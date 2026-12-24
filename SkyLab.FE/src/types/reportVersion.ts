// Phiên bản báo cáo kết quả (tab "Quản lý phiên bản báo cáo" ở chi tiết Quản lý báo cáo kết quả)

export enum ReportVersionStatus {
  Active = 0, // Đang hiệu lực
  PendingDestruction = 1, // Chờ tiêu hủy
  Destroyed = 2, // Đã tiêu hủy
}

export enum ReportVersionSource {
  QualityManagement = 1,
  TestRequest = 2,
  Legacy = 3,
}

export enum ReportVersionLogAction {
  Created = 1,
  LegacyCreated = 2,
  Reprinted = 3,
  MarkedPendingDestruction = 4,
  Destroyed = 5,
  Edited = 6,
}

export interface ReportVersionSampleDto {
  sampleId: string;
  sampleCode: string;
  sampleName?: string;
}

export interface ReportVersionFileDto {
  id: string;
  templateName?: string;
  laboratoryName?: string;
  sampleIds: string[];
  sampleCodes?: string;
}

export interface ReportVersionDto {
  id: string;
  testRequestId: string;
  qualityManagementTaskId: string;
  versionNumber: number;
  code: string;
  status: ReportVersionStatus;
  source: ReportVersionSource;
  isLegacy: boolean;
  printedAt: string;
  printerName?: string;
  pendingDestructionAt?: string;
  destroyedAt?: string;
  destroyedByName?: string;
  templateNames?: string;
  vicePresidentName?: string;
  /** Đang hiệu lực + không phải bản cũ + còn file lưu */
  canReprint: boolean;
  samples: ReportVersionSampleDto[];
  files: ReportVersionFileDto[];
}

export interface ReportVersionListDto {
  items: ReportVersionDto[];
  activeCount: number;
  pendingDestructionCount: number;
  destroyedCount: number;
}

export type ReportVersionChangeType =
  | "SampleAdded"
  | "SampleRemoved"
  | "IndicatorAdded"
  | "IndicatorRemoved"
  | "FieldChanged"
  | "SettingChanged";

export interface ReportVersionChangeDto {
  changeType: ReportVersionChangeType;
  sampleCode?: string;
  sampleName?: string;
  indicatorName?: string;
  fieldName?: string;
  oldValue?: string;
  newValue?: string;
}

export interface ReportVersionLogDto {
  id: string;
  /** Phiên bản mà thao tác thuộc về (nhật ký gộp mọi phiên bản của phiếu) */
  reportVersionId: string;
  versionNumber: number;
  versionCode: string;
  action: ReportVersionLogAction;
  detail?: string;
  creatorName?: string;
  creationTime: string;
}

export interface ReportVersionHistoryDto {
  version: ReportVersionDto;
  previousVersionCode?: string;
  previousIsLegacy: boolean;
  changes: ReportVersionChangeDto[];
  logs: ReportVersionLogDto[];
}

export interface ReportVersionPrintResultItem {
  fileName: string;
  laboratoryId?: string;
  laboratoryName?: string;
  sampleId?: string;
  sampleCode?: string;
  sampleName?: string;
  templateName?: string;
}

export interface ReportVersionReprintResult {
  results: ReportVersionPrintResultItem[];
}

/** Khung "Việc cần làm": 1 phiếu còn phiên bản Chờ tiêu hủy */
export interface PendingDestructionSummaryDto {
  testRequestId: string;
  /** Task QLCL để mở tab "Quản lý phiên bản báo cáo" */
  qualityManagementTaskId: string;
  contractNumber: string;
  customerName?: string | null;
  /** Số phiên bản Chờ tiêu hủy */
  pendingCount: number;
  oldestPendingAt?: string | null;
}
