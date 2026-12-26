import { api } from "./api";

// ===================== L2 — Dịch vụ & Bảng giá =====================

/** 1 dịch vụ = Phương pháp + Chỉ tiêu + Nền mẫu */
export interface ServiceCatalogItemDto {
  id: string;
  serviceCode?: string | null;
  testMethodId: string;
  testMethodCode: string;
  testMethodName: string;
  testMethodFormattedName?: string | null;
  indicatorId: string;
  indicatorCode: string;
  indicatorName: string;
  indicatorFormattedName?: string | null;
  parentIndicatorId?: string | null;
  indicatorGroupId?: string | null;
  indicatorGroupName?: string | null;
  /** Tên dịch vụ chính (cấp 1). null = dịch vụ cũ "Chưa thuộc dịch vụ" */
  serviceGroupId?: string | null;
  serviceGroupCode?: string | null;
  serviceGroupName?: string | null;
  /** BA 07/12: các tên dịch vụ khác cũng chứa bộ này (dùng chung ĐVT / giá / HĐ phụ). Không gồm tên chính. */
  extraServiceGroups?: ServiceGroupDto[];
  /** Chỉ dùng ở FE (API không trả): thẻ tên dịch vụ đang hiển thị dòng này khi bộ thuộc nhiều tên */
  cardGroupId?: string | null;
  /**
   * Chỉ dùng ở FE (API không trả): dòng chỉ tiêu phụ có dòng chỉ tiêu cha cùng phương pháp + nền mẫu
   * → id dòng cha. Dòng này đi theo cha (giá chỉ ở cha), Bảng giá hiện dạng cây dưới cha, không nhập giá.
   */
  parentRowId?: string;
  specimenTypeId?: string | null;
  specimenTypeCode?: string | null;
  specimenTypeName?: string | null;
  unit?: string | null;
  formattedUnit?: string | null;
  isActive: boolean;
  isSubcontract: boolean;
  /** Đơn vị nhận thầu (Nhà thầu phụ) khi là HĐ phụ — không bắt buộc */
  subcontractorId?: string | null;
  subcontractorName?: string | null;
  /** Giá đang áp dụng hôm nay. null = Chờ định giá */
  unitPrice: number | null;
  turnaroundDays?: number | null;
  /** Giá / TAT tại ngày đang xem. null = Chờ định giá */
  priceAtDate: number | null;
  turnaroundDaysAtDate?: number | null;
  effectiveDateAtDate?: string | null;
  upcomingPrice?: number | null;
  upcomingEffectiveDate?: string | null;
  versionCount: number;
}

export interface GetServiceCatalogParams {
  testMethodId?: string;
  indicatorGroupId?: string;
  keyword?: string;
  /** YYYY-MM-DD */
  priceDate?: string;
  isActive?: boolean;
}

export enum ServicePriceVersionStatus {
  Current = 0,
  Upcoming = 1,
  Replaced = 2,
}

export interface ServicePriceVersionDto {
  id: string;
  testMethodIndicatorId: string;
  unitPrice: number;
  turnaroundDays?: number | null;
  /** null = giá gốc */
  effectiveDate?: string | null;
  note?: string | null;
  status: ServicePriceVersionStatus;
  creationTime: string;
  creatorName?: string | null;
}

/** 1 ô của Phiếu khai báo dịch vụ = 1 dịch vụ (chỉ tiêu × nền mẫu) */
export interface BulkCreateServiceItemInput {
  indicatorId: string;
  /** null = Mọi nền mẫu */
  specimenTypeId: string | null;
  /** null = Chờ định giá */
  unitPrice: number | null;
  /** ĐVT (tiêu hao) — trống = theo đơn vị của phương pháp */
  unit: string | null;
  isSubcontract: boolean;
  /** Đơn vị nhận thầu — không bắt buộc (đang ẩn trên UI theo BA) */
  subcontractorId?: string | null;
}

/** Giá có hiệu lực ngay (hôm nay), không có TAT — sửa sau trên Ma trận giá */
export interface BulkCreateServicesInput {
  testMethodId: string;
  /** Dịch vụ có sẵn; bỏ trống thì gửi serviceGroupName để tạo mới */
  serviceGroupId?: string | null;
  serviceGroupName?: string | null;
  items: BulkCreateServiceItemInput[];
}

/** Dịch vụ cấp 1 (vd "Kiểm nghiệm thực phẩm") */
export interface ServiceGroupDto {
  id: string;
  code: string;
  name: string;
  isActive: boolean;
}

/** Chuyển dịch vụ sang tên dịch vụ khác / đổi HĐ phụ (không đổi ĐVT, giá) */
export interface AssignServicesInput {
  serviceIds: string[];
  /** null = "Chưa thuộc dịch vụ" */
  serviceGroupId?: string | null;
  /** Thẻ tên dịch vụ đang thao tác: chỉ đổi tên này, các tên khác của bộ giữ nguyên. null = thẻ "Chưa thuộc dịch vụ" */
  fromServiceGroupId?: string | null;
  /** false = giữ nguyên nhóm */
  changeServiceGroup: boolean;
  /** null/undefined = giữ nguyên HĐ phụ */
  isSubcontract?: boolean | null;
}

export interface BulkCreateServicesResultDto {
  serviceGroupId?: string | null;
  createdCount: number;
  skippedCount: number;
}

/** 1 dòng giá trên phiếu khai báo / chỉnh sửa dịch vụ = chỉ tiêu × nền mẫu × phương pháp */
export interface SaveServiceDeclarationItemInput {
  /** Dòng đã có của dịch vụ đang sửa — null = tạo dòng mới */
  id?: string | null;
  testMethodId: string;
  indicatorId: string;
  /** null = Mọi nền mẫu (chỉ còn ở dòng cũ) */
  specimenTypeId: string | null;
  /** null = Chờ định giá (dòng đã có giá thì không được để trống) */
  unitPrice: number | null;
  unit: string | null;
  isSubcontract: boolean;
  subcontractorId?: string | null;
}

/** Lưu phiếu khai báo (serviceGroupId trống) / chỉnh sửa dịch vụ trong 1 lần */
export interface SaveServiceDeclarationInput {
  serviceGroupId?: string | null;
  serviceGroupName: string;
  items: SaveServiceDeclarationItemInput[];
  /** Dòng của dịch vụ bị bỏ → xóa mềm */
  deleteIds: string[];
}

export interface SaveServiceDeclarationResultDto {
  serviceGroupId?: string | null;
  createdCount: number;
  updatedCount: number;
  /** Bộ không còn tên nào → xóa (mềm) */
  deletedCount: number;
  /** BA 07/12: bộ đã có ở dịch vụ khác → thêm tên dịch vụ này */
  linkedCount: number;
  /** Bộ còn thuộc dịch vụ khác → chỉ gỡ tên dịch vụ này */
  unlinkedCount: number;
  /** Đã có trong dịch vụ này / gửi trùng */
  skippedCount: number;
  skippedMessages: string[];
}

export interface SetServicePriceInput {
  unitPrice: number;
  turnaroundDays?: number | null;
  effectiveDate?: string;
  note?: string;
}

export enum BulkPriceAdjustMode {
  Percent = 0,
  Amount = 1,
}

export interface BulkUpdatePriceInput {
  serviceIds: string[];
  mode: BulkPriceAdjustMode;
  increase: boolean;
  value: number;
  effectiveDate: string;
  turnaroundDays?: number | null;
}

export interface ImportServicePriceRowInput {
  line: number;
  serviceCode?: string;
  unitPrice?: number | null;
  turnaroundDays?: number | null;
  effectiveDate?: string | null;
}

export enum ImportServicePriceRowResult {
  Update = 0,
  Same = 1,
  Error = 2,
}

export interface ImportServicePriceRowDto {
  line: number;
  serviceCode?: string | null;
  serviceName?: string | null;
  oldPrice?: number | null;
  newPrice?: number | null;
  oldTurnaroundDays?: number | null;
  newTurnaroundDays?: number | null;
  effectiveDate?: string | null;
  result: ImportServicePriceRowResult;
  message?: string | null;
}

export interface ImportServicePricesResultDto {
  rows: ImportServicePriceRowDto[];
  updateCount: number;
  sameCount: number;
  errorCount: number;
  applied: boolean;
}

// ----- Nhập / xuất Excel Template_BangGiaDichVu (mẫu BA + cột Thao tác A / U / D) -----

/** 1 dòng sheet "Data" — gửi nguyên văn ô, BE kiểm tra */
export interface ServiceImportRowInput {
  /** Số dòng Excel */
  line: number;
  action?: string | null;
  serviceGroupName?: string | null;
  testMethodName?: string | null;
  specimenTypeName?: string | null;
  indicatorName?: string | null;
  /** Chỉ tiêu phụ (con của Chỉ tiêu) — trống = chính Chỉ tiêu */
  subIndicatorName?: string | null;
  unit?: string | null;
  unitPrice?: string | null;
  subcontract?: string | null;
}

export enum ServiceImportRowResult {
  Create = 0,
  Update = 1,
  Same = 2,
  Delete = 3,
  Skip = 4,
  Error = 5,
  /** A: bộ PP + Nền + CT đã có (ở tên khác / dòng khác) → thêm tên dịch vụ trên dòng (BA 07/12) */
  AddGroup = 6,
  /** D: bộ còn thuộc tên dịch vụ khác → chỉ gỡ tên trên dòng */
  RemoveGroup = 7,
}

export interface ServiceImportRowDto {
  line: number;
  action?: string | null;
  serviceGroupName?: string | null;
  testMethodName?: string | null;
  specimenTypeName?: string | null;
  indicatorName?: string | null;
  subIndicatorName?: string | null;
  unit?: string | null;
  oldUnit?: string | null;
  unitPrice?: number | null;
  oldPrice?: number | null;
  isSubcontract?: boolean | null;
  oldIsSubcontract?: boolean | null;
  serviceCode?: string | null;
  newServiceGroup: boolean;
  /** Các tên dịch vụ bộ đang thuộc (nối bằng ", ") — bộ đã có */
  currentServiceGroupNames?: string | null;
  result: ServiceImportRowResult;
  message?: string | null;
  errors: string[];
}

export interface ServiceImportPreviewDto {
  fileError?: string | null;
  rows: ServiceImportRowDto[];
  createCount: number;
  updateCount: number;
  /** Số dòng thêm tên dịch vụ cho bộ đã có */
  addGroupCount: number;
  /** Số dòng gỡ tên dịch vụ khỏi bộ (bộ vẫn còn ở tên khác) */
  removeGroupCount: number;
  sameCount: number;
  deleteCount: number;
  skipCount: number;
  errorCount: number;
  newServiceGroupNames: string[];
  /** Tên dịch vụ sẽ không còn bộ nào (gỡ / xóa hết) — tên vẫn giữ */
  emptiedServiceGroupNames: string[];
}

export interface ServiceImportResultDto {
  createdCount: number;
  updatedCount: number;
  addedGroupCount: number;
  removedGroupCount: number;
  deletedCount: number;
  skippedCount: number;
  sameCount: number;
  newServiceGroupCount: number;
}

/** BE ApiResponseWrapperFilter làm phẳng ListResultDto thành mảng trần — chấp nhận cả 2 dạng */
function toList<T>(data: T[] | { items?: T[] } | null | undefined): T[] {
  return Array.isArray(data) ? data : data?.items ?? [];
}

const SERVICE_URL = "/api/v1/service-catalog";

export const serviceCatalogService = {
  getList: async (params: GetServiceCatalogParams = {}): Promise<ServiceCatalogItemDto[]> => {
    const response = await api.get<ServiceCatalogItemDto[] | { items: ServiceCatalogItemDto[] }>(SERVICE_URL, { params });
    return toList(response.data);
  },
  bulkCreate: async (input: BulkCreateServicesInput): Promise<BulkCreateServicesResultDto> => {
    const response = await api.post<BulkCreateServicesResultDto>(`${SERVICE_URL}/bulk-create`, input);
    return response.data;
  },
  saveDeclaration: async (input: SaveServiceDeclarationInput): Promise<SaveServiceDeclarationResultDto> => {
    const response = await api.post<SaveServiceDeclarationResultDto>(`${SERVICE_URL}/declare`, input);
    return response.data;
  },
  getServiceGroups: async (): Promise<ServiceGroupDto[]> => {
    const response = await api.get<ServiceGroupDto[] | { items: ServiceGroupDto[] }>(`${SERVICE_URL}/service-groups`);
    return toList(response.data);
  },
  createServiceGroup: async (name: string): Promise<ServiceGroupDto> => {
    const response = await api.post<ServiceGroupDto>(`${SERVICE_URL}/service-groups`, { name });
    return response.data;
  },
  updateServiceGroup: async (id: string, name: string): Promise<ServiceGroupDto> => {
    const response = await api.put<ServiceGroupDto>(`${SERVICE_URL}/service-groups/${id}`, { name });
    return response.data;
  },
  /** Trả về số dòng chuyển về "Chưa thuộc dịch vụ" */
  deleteServiceGroup: async (id: string): Promise<number> => {
    const response = await api.delete<number>(`${SERVICE_URL}/service-groups/${id}`);
    return response.data;
  },
  /** Trả về số dòng thay đổi */
  assignServices: async (input: AssignServicesInput): Promise<number> => {
    const response = await api.post<number>(`${SERVICE_URL}/assign`, input);
    return response.data;
  },
  update: async (
    id: string,
    input: {
      unit?: string | null;
      formattedUnit?: string | null;
      isSubcontract: boolean;
      subcontractorId?: string | null;
    }
  ): Promise<ServiceCatalogItemDto> => {
    const response = await api.put<ServiceCatalogItemDto>(`${SERVICE_URL}/${id}`, input);
    return response.data;
  },
  getPriceVersions: async (id: string): Promise<ServicePriceVersionDto[]> => {
    const response = await api.get<ServicePriceVersionDto[] | { items: ServicePriceVersionDto[] }>(`${SERVICE_URL}/${id}/price-versions`);
    return toList(response.data);
  },
  setPrice: async (id: string, input: SetServicePriceInput): Promise<ServiceCatalogItemDto> => {
    const response = await api.post<ServiceCatalogItemDto>(`${SERVICE_URL}/${id}/prices`, input);
    return response.data;
  },
  deletePriceVersion: async (versionId: string): Promise<void> => {
    await api.delete(`${SERVICE_URL}/price-versions/${versionId}`);
  },
  bulkUpdatePrice: async (input: BulkUpdatePriceInput): Promise<{ updatedCount: number }> => {
    const response = await api.post<{ updatedCount: number }>(`${SERVICE_URL}/bulk-price`, input);
    return response.data;
  },
  importPrices: async (rows: ImportServicePriceRowInput[], dryRun: boolean): Promise<ImportServicePricesResultDto> => {
    const response = await api.post<ImportServicePricesResultDto>(`${SERVICE_URL}/import-prices`, { rows, dryRun });
    return response.data;
  },
  /** Template_BangGiaDichVu — điền sẵn toàn bộ dịch vụ đang có, cột Thao tác trống */
  downloadImportTemplate: async (): Promise<Blob> => {
    const response = await api.download(`${SERVICE_URL}/import-template`);
    return response.data;
  },
  /** Xuất Excel: dịch vụ đang hiển thị đổ vào Template_BangGiaDichVu (sửa rồi nhập lại được) */
  exportExcel: async (serviceIds: string[]): Promise<Blob> => {
    const response = await api.post<Blob>(`${SERVICE_URL}/export`, { serviceIds }, { responseType: "blob" });
    return response.data;
  },
  previewImport: async (rows: ServiceImportRowInput[]): Promise<ServiceImportPreviewDto> => {
    const response = await api.post<ServiceImportPreviewDto>(`${SERVICE_URL}/import/preview`, { rows }, { timeout: 120000 });
    const d = response.data;
    return {
      ...d,
      addGroupCount: d?.addGroupCount ?? 0,
      removeGroupCount: d?.removeGroupCount ?? 0,
      rows: d?.rows ?? [],
      newServiceGroupNames: d?.newServiceGroupNames ?? [],
      emptiedServiceGroupNames: d?.emptiedServiceGroupNames ?? [],
    };
  },
  /** Thêm / cập nhật / xóa theo cột Thao tác — còn lỗi thì không nhập dòng nào */
  importServices: async (rows: ServiceImportRowInput[]): Promise<ServiceImportResultDto> => {
    const response = await api.post<ServiceImportResultDto>(`${SERVICE_URL}/import`, { rows }, { timeout: 300000 });
    return response.data;
  },
  toggleActive: async (id: string): Promise<void> => {
    await api.post(`${SERVICE_URL}/${id}/toggle-active`);
  },
  /** serviceGroupId = thẻ tên dịch vụ đang xóa: bộ còn tên khác → chỉ gỡ tên này; không truyền / tên cuối → xóa bộ */
  delete: async (id: string, serviceGroupId?: string | null): Promise<void> => {
    await api.delete(`${SERVICE_URL}/${id}`, { params: serviceGroupId ? { serviceGroupId } : undefined });
  },
  deleteMany: async (ids: string[]): Promise<number> => {
    const response = await api.post<number>(`${SERVICE_URL}/delete-many`, ids);
    return response.data;
  },
};
