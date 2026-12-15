/** Trạng thái lưu trong DB của phiếu lấy mẫu hiện trường */
export enum SamplingTicketStatus {
  PendingApproval = 0,
  Rejected = 1,
  NotSampled = 2,
  Sampled = 3,
}

/** Trạng thái hiển thị: thêm "Trễ hạn" (Chưa lấy mẫu + đã qua ngày hẹn), tính khi đọc */
export enum SamplingTicketDisplayStatus {
  PendingApproval = 0,
  Rejected = 1,
  NotSampled = 2,
  Sampled = 3,
  Overdue = 4,
}

export enum SamplingTicketLogAction {
  Created = 0,
  Updated = 1,
  Resubmitted = 2,
  Approved = 3,
  Rejected = 4,
  SampleTaken = 5,
  SampleReverted = 6,
  Completed = 7,
}

export interface SamplingTicketListItemDto {
  id: string;
  ticketNumber: string;
  testRequestId: string;
  /** Số hợp đồng, không có thì số phiếu yêu cầu */
  testRequestCode: string;
  requestNumber: string;
  customerName: string;
  contactPerson?: string;
  phone?: string;
  address?: string;
  appointmentDate: string;
  status: SamplingTicketStatus;
  displayStatus: SamplingTicketDisplayStatus;
  overdueDays: number;
  samplerName?: string;
  totalSamples: number;
  takenSamples: number;
  imageCount: number;
  approvedAt?: string;
  completedAt?: string;
  firstTakenAt?: string;
  rejectionReason?: string;
  creationTime: string;
}

export interface SamplingTicketImageDto {
  id: string;
  fileId: string;
  fileName: string;
  fileSize: number;
  url: string;
}

export interface SamplingTicketItemDto {
  id: string;
  testRequestSampleId: string;
  sortOrder: number;
  sampleCode: string;
  sampleName: string;
  specimenTypeId?: string;
  specimenTypeName?: string;
  quantity?: string;
  condition?: string;
  /** Số mẫu lấy + các mã: đọc thẳng từ mẫu của phiếu thử nghiệm */
  takenSampleCount?: number | null;
  orchardCode?: string | null;
  packingHouseCode?: string | null;
  truckPlateNumber?: string | null;
  trailerNumber?: string | null;
  containerNumber?: string | null;
  isTaken: boolean;
  takenAt?: string;
  takenByName?: string;
  images: SamplingTicketImageDto[];
}

export interface SamplingTicketLogDto {
  id: string;
  action: SamplingTicketLogAction;
  oldStatus?: SamplingTicketStatus;
  newStatus?: SamplingTicketStatus;
  note?: string;
  changedAt: string;
  changedByName: string;
}

export interface SamplingTicketDto extends SamplingTicketListItemDto {
  approvedByName?: string;
  rejectedAt?: string;
  rejectedByName?: string;
  creatorName?: string;
  items: SamplingTicketItemDto[];
  logs: SamplingTicketLogDto[];
}

export interface SamplingTicketStatsDto {
  total: number;
  pendingApproval: number;
  rejected: number;
  notSampled: number;
  overdue: number;
  sampled: number;
}

export interface GetSamplingTicketListInput {
  skipCount?: number;
  maxResultCount?: number;
  sorting?: string;
  search?: string;
  status?: SamplingTicketDisplayStatus;
  fromDate?: string;
  toDate?: string;
}

export interface GetSamplingTicketCalendarInput {
  fromDate: string;
  toDate: string;
  search?: string;
  status?: SamplingTicketDisplayStatus;
}

export interface CreateUpdateSamplingTicketDto {
  testRequestId: string;
  ticketNumber: string;
  appointmentDate: string;
}

export interface SamplingImageInput {
  fileId: string;
  fileName: string;
  fileSize: number;
}

export interface ConfirmSamplingItemInput {
  itemId: string;
  specimenTypeId?: string;
  quantity: string;
  condition: string;
  takenSampleCount: number | null;
  /** Các mã: ghi đè vào mẫu của phiếu thử nghiệm, chuỗi rỗng = xoá */
  orchardCode: string;
  packingHouseCode: string;
  truckPlateNumber: string;
  trailerNumber: string;
  containerNumber: string;
  images: SamplingImageInput[];
}

export interface ConfirmSamplingItemsDto {
  takenAt?: string;
  items: ConfirmSamplingItemInput[];
}

export interface SamplingTestRequestLookupDto {
  id: string;
  testRequestCode: string;
  requestNumber: string;
  customerName: string;
  sampleCount: number;
}

export interface SamplingTestRequestSampleDto {
  id: string;
  sortOrder: number;
  sampleCode: string;
  sampleName: string;
  specimenTypeId?: string;
  specimenTypeName?: string;
  quantity?: string;
  condition?: string;
}

export interface SamplingTestRequestPreviewDto {
  id: string;
  testRequestCode: string;
  requestNumber: string;
  customerName: string;
  contactPerson?: string;
  phone?: string;
  address?: string;
  samples: SamplingTestRequestSampleDto[];
}
