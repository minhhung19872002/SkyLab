import { api, PagedResultDto } from './api';
import {
  ConfirmSamplingItemsDto,
  CreateUpdateSamplingTicketDto,
  GetSamplingTicketCalendarInput,
  GetSamplingTicketListInput,
  SamplingTestRequestLookupDto,
  SamplingTestRequestPreviewDto,
  SamplingTicketDto,
  SamplingTicketListItemDto,
  SamplingTicketStatsDto,
} from '../types/samplingTicket';
import type { UserLookupDto } from './userService';

const BASE_URL = '/api/v1/sampling-tickets';

export const samplingTicketService = {
  getList: async (params: GetSamplingTicketListInput): Promise<PagedResultDto<SamplingTicketListItemDto>> => {
    const response = await api.get<PagedResultDto<SamplingTicketListItemDto>>(BASE_URL, { params });
    return response.data;
  },

  getStats: async (): Promise<SamplingTicketStatsDto> => {
    const response = await api.get<SamplingTicketStatsDto>(`${BASE_URL}/stats`);
    return response.data;
  },

  getCalendar: async (params: GetSamplingTicketCalendarInput): Promise<SamplingTicketListItemDto[]> => {
    const response = await api.get<{ items: SamplingTicketListItemDto[] } | SamplingTicketListItemDto[]>(
      `${BASE_URL}/calendar`,
      { params }
    );
    const data = response.data;
    return Array.isArray(data) ? data : data.items;
  },

  get: async (id: string): Promise<SamplingTicketDto> => {
    const response = await api.get<SamplingTicketDto>(`${BASE_URL}/${id}`);
    return response.data;
  },

  create: async (data: CreateUpdateSamplingTicketDto): Promise<SamplingTicketDto> => {
    const response = await api.post<SamplingTicketDto>(BASE_URL, data);
    return response.data;
  },

  /** Sửa phiếu (khi chưa có mẫu nào được xác nhận lấy) */
  update: async (id: string, data: CreateUpdateSamplingTicketDto): Promise<SamplingTicketDto> => {
    const response = await api.put<SamplingTicketDto>(`${BASE_URL}/${id}`, data);
    return response.data;
  },

  delete: async (id: string): Promise<void> => {
    await api.delete(`${BASE_URL}/${id}`);
  },

  /** Xác nhận đã lấy 1 hoặc nhiều mẫu (kèm nền mẫu, lượng, tình trạng, hình ảnh) */
  confirmItems: async (id: string, data: ConfirmSamplingItemsDto): Promise<SamplingTicketDto> => {
    const response = await api.post<SamplingTicketDto>(`${BASE_URL}/${id}/items/confirm`, data);
    return response.data;
  },

  /** "Sửa lại" 1 mẫu đã xác nhận → về chưa lấy (giữ dữ liệu đã nhập) */
  revertItem: async (id: string, itemId: string): Promise<SamplingTicketDto> => {
    const response = await api.post<SamplingTicketDto>(`${BASE_URL}/${id}/items/${itemId}/revert`);
    return response.data;
  },

  complete: async (id: string): Promise<SamplingTicketDto> => {
    const response = await api.post<SamplingTicketDto>(`${BASE_URL}/${id}/complete`);
    return response.data;
  },

  /** Danh sách "Người lấy mẫu": nhân viên chi nhánh thuộc phòng ban tick "Phòng lấy mẫu" (chưa tick phòng nào → toàn bộ nhân viên) */
  getSamplers: async (): Promise<UserLookupDto[]> => {
    // BE bọc ListResultDto thành `data: [...]` (wrapper bỏ lớp items) → nhận cả 2 dạng
    const response = await api.get<UserLookupDto[] | { items?: UserLookupDto[] }>(`${BASE_URL}/samplers`);
    const data = response.data;
    return Array.isArray(data) ? data : (data?.items ?? []);
  },

  /** PTN đủ điều kiện tạo phiếu: hình thức "Lấy mẫu tại nhà", chưa có phiếu */
  lookupTestRequests: async (params: {
    search?: string;
    includeTestRequestId?: string;
    maxResultCount?: number;
  }): Promise<SamplingTestRequestLookupDto[]> => {
    const response = await api.get<{ items: SamplingTestRequestLookupDto[] } | SamplingTestRequestLookupDto[]>(
      `${BASE_URL}/test-requests`,
      { params }
    );
    const data = response.data;
    return Array.isArray(data) ? data : data.items;
  },

  previewTestRequest: async (testRequestId: string): Promise<SamplingTestRequestPreviewDto> => {
    const response = await api.get<SamplingTestRequestPreviewDto>(`${BASE_URL}/test-requests/${testRequestId}`);
    return response.data;
  },

  exportExcel: async (params: GetSamplingTicketListInput): Promise<Blob> => {
    const response = await api.download(`${BASE_URL}/export`, { params });
    return response.data;
  },
};

export default samplingTicketService;
