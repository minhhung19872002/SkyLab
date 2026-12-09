import api from './api';
import type { BranchSummary } from './branchContext';

export interface BranchDto {
  id: string;
  code: string;
  name: string;
  address?: string | null;
  phone?: string | null;
  email?: string | null;
  description?: string | null;
  isActive: boolean;
  sortOrder: number;
  creationTime?: string;
  creatorId?: string | null;
  lastModificationTime?: string | null;
}

export interface CreateUpdateBranchDto {
  code: string;
  name: string;
  address?: string | null;
  phone?: string | null;
  email?: string | null;
  description?: string | null;
  isActive: boolean;
  sortOrder: number;
}

export interface BranchListParams {
  page: number;
  limit: number;
  filter?: string;
  isActive?: boolean;
}

const BASE_URL = '/api/v1/branches';

export const branchService = {
  /** Chi nhánh của user hiện tại (không cần quyền) */
  getMy: async (): Promise<BranchSummary[]> => {
    const response = await api.get<BranchSummary[]>(`${BASE_URL}/my`);
    return response.data || [];
  },
  getList: async (params: BranchListParams): Promise<{ items: BranchDto[]; totalCount: number }> => {
    const response = await api.get<{ items: BranchDto[]; totalCount: number }>(BASE_URL, { params });
    return {
      items: response.data?.items || [],
      totalCount: response.data?.totalCount || 0,
    };
  },
  get: async (id: string): Promise<BranchDto> => {
    const response = await api.get<BranchDto>(`${BASE_URL}/${id}`);
    return response.data;
  },
  create: async (data: CreateUpdateBranchDto): Promise<BranchDto> => {
    const response = await api.post<BranchDto>(BASE_URL, data);
    return response.data;
  },
  update: async (id: string, data: CreateUpdateBranchDto): Promise<BranchDto> => {
    const response = await api.put<BranchDto>(`${BASE_URL}/${id}`, data);
    return response.data;
  },
  delete: async (id: string): Promise<void> => {
    await api.delete(`${BASE_URL}/${id}`);
  },
};

export default branchService;
