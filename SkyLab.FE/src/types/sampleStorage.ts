import type { SpecimenStatus } from "./specimenHistory";

/**
 * Trạng thái quản lý mẫu lưu kho.
 * Bug #62: theo dòng Lịch sử lưu mẫu mới nhất của mẫu đi chậm nhất trong HĐ.
 */
export enum SampleStorageStatus {
  /** Đã nhận mẫu */
  Received = 0,
  /** Cần hủy mẫu (HĐ hoàn thành + 5 ngày, chưa có bước "Chuẩn bị hủy mẫu") */
  PendingDisposal = 1,
  /** Đã hủy (tất cả mẫu đã hủy, hoặc lịch sử "Đã hủy") */
  Disposed = 2,
  /** Lưu kho */
  Storage = 3,
  /** Đang thử nghiệm */
  Testing = 4,
  /** Chờ hủy (lịch sử "Chuẩn bị hủy mẫu") */
  AwaitingDisposal = 5,
  /** Đã trả khách */
  ReturnedToCustomer = 6,
}

/** Thứ tự hiển thị trong bộ lọc trạng thái */
export const SAMPLE_STORAGE_STATUS_OPTIONS: SampleStorageStatus[] = [
  SampleStorageStatus.Received,
  SampleStorageStatus.Testing,
  SampleStorageStatus.Storage,
  SampleStorageStatus.PendingDisposal,
  SampleStorageStatus.AwaitingDisposal,
  SampleStorageStatus.Disposed,
  SampleStorageStatus.ReturnedToCustomer,
];

/** Trạng thái cho phép "Xác nhận hủy mẫu" / "Hủy tất cả mẫu" */
export const canConfirmDisposal = (status: SampleStorageStatus | undefined): boolean =>
  status === SampleStorageStatus.PendingDisposal || status === SampleStorageStatus.AwaitingDisposal;

/**
 * Labels cho SampleStorageStatus
 */
export const SampleStorageStatusLabels: Record<SampleStorageStatus, string> = {
  [SampleStorageStatus.Received]: "Đã nhận",
  [SampleStorageStatus.PendingDisposal]: "Cần hủy mẫu",
  [SampleStorageStatus.Disposed]: "Đã hủy",
  [SampleStorageStatus.Storage]: "Lưu kho",
  [SampleStorageStatus.Testing]: "Đang thử nghiệm",
  [SampleStorageStatus.AwaitingDisposal]: "Chờ hủy",
  [SampleStorageStatus.ReturnedToCustomer]: "Đã trả khách",
};

/**
 * Colors cho SampleStorageStatus (Ant Design Tag)
 */
export const SampleStorageStatusColors: Record<SampleStorageStatus, string> = {
  [SampleStorageStatus.Received]: "blue",
  [SampleStorageStatus.PendingDisposal]: "warning",
  [SampleStorageStatus.Disposed]: "default",
  [SampleStorageStatus.Storage]: "cyan",
  [SampleStorageStatus.Testing]: "processing",
  [SampleStorageStatus.AwaitingDisposal]: "orange",
  [SampleStorageStatus.ReturnedToCustomer]: "success",
};

/**
 * DTO cho danh sách quản lý mẫu (hiển thị theo HĐ/phiếu yêu cầu)
 */
export interface SampleStorageDto {
  id: string;
  contractNumber: string;
  customerName: string;
  totalSampleCount: number;
  storageDate: string | null;
  status: SampleStorageStatus;
  cancelledCount: number;
}

/**
 * DTO cho từng mẫu trong chi tiết quản lý mẫu
 */
export interface SampleStorageItemDto {
  id: string;
  sampleCode: string;
  sampleName: string;
  specimenTypeName: string | null;
  storageDate: string | null;
  sampleQuantity: string | null;
  statusText: string | null;
  isCancelled: boolean;
  cancelledDate: string | null;
  /** Cần hủy mẫu (được set bởi cronjob khi HĐ hoàn thành + 5 ngày) */
  needDisposal: boolean;
  /** Ngày được đánh dấu cần hủy */
  needDisposalDate: string | null;
  /** Đang lưu kho (dòng lịch sử mới nhất là "Lưu kho") */
  isStored: boolean;
  /** Vị trí theo dòng lịch sử mới nhất */
  currentLocation: string | null;
  /** Trạng thái theo dòng lịch sử mới nhất (null = chưa có lịch sử) */
  historyStatus: SpecimenStatus | null;
  /** Lịch sử lưu mẫu, mới nhất trước */
  histories: SampleStorageHistoryItemDto[];
}

/**
 * Một dòng Lịch sử lưu mẫu trong popup Quản lý mẫu
 */
export interface SampleStorageHistoryItemDto {
  id: string;
  time: string;
  action: string;
  location: string;
  status: SpecimenStatus;
  temperature: number | null;
  humidity: number | null;
  notes: string | null;
  performedByName: string | null;
}

/**
 * DTO chi tiết quản lý mẫu (HĐ + danh sách mẫu)
 */
export interface SampleStorageDetailDto {
  id: string;
  contractNumber: string;
  customerName: string;
  totalSampleCount: number;
  storageDate: string | null;
  status: SampleStorageStatus;
  samples: SampleStorageItemDto[];
}

/**
 * Input DTO cho lấy danh sách quản lý mẫu
 */
export interface GetSampleStorageListDto {
  skipCount?: number;
  maxResultCount?: number;
  sorting?: string;
  search?: string;
  status?: SampleStorageStatus;
}

/**
 * Input DTO để cập nhật thông tin mẫu
 */
export interface UpdateSampleDto {
  sampleName?: string;
  storageDate?: string;
  sampleQuantity?: string;
  statusText?: string;
}
