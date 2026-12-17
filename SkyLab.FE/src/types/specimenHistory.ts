export enum SpecimenStatus {
  Received = 0,
  Testing = 1,
  Storage = 2,
  Disposal = 3,
  Destroyed = 4,
  ReturnedToCustomer = 5,
}

/** Nhãn + màu tag trạng thái mẫu (Lịch sử lưu mẫu, Quản lý mẫu) */
export const SPECIMEN_STATUS_CONFIG: Record<SpecimenStatus, { color: string; label: string }> = {
  [SpecimenStatus.Received]: { color: "blue", label: "Đã nhận" },
  [SpecimenStatus.Testing]: { color: "processing", label: "Đang thử nghiệm" },
  [SpecimenStatus.Storage]: { color: "cyan", label: "Lưu kho" },
  [SpecimenStatus.Disposal]: { color: "warning", label: "Chờ hủy" },
  [SpecimenStatus.Destroyed]: { color: "error", label: "Đã hủy" },
  [SpecimenStatus.ReturnedToCustomer]: { color: "success", label: "Đã trả khách" },
};

export interface SpecimenHistoryDto {
  id: string;
  specimenId: string;
  action: string;
  location: string;
  status: SpecimenStatus;
  notes?: string;
  temperature?: number;
  humidity?: number;
  timestamp?: string;
  performedById?: string;
  performedByName?: string;
  specimenCode?: string;
  creatorId?: string;
  creationTime: string;
}

export interface CreateSpecimenHistoryDto {
  specimenId: string;
  action: string;
  location: string;
  status: SpecimenStatus;
  notes?: string;
  temperature?: number;
  humidity?: number;
  timestamp?: string;
  performedById?: string;
}

export interface UpdateSpecimenHistoryDto {
  action: string;
  location: string;
  status: SpecimenStatus;
  notes?: string;
  temperature?: number;
  humidity?: number;
  timestamp?: string;
  performedById?: string;
}
