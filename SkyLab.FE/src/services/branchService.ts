import api from './api';
import type { BranchSummary } from './branchContext';
import type { CreateEmployeeDto } from './employeeService';

export interface BranchDto {
  id: string;
  code: string;
  name: string;
  address?: string | null;
  province?: string | null;
  phone?: string | null;
  email?: string | null;
  taxCode?: string | null;
  description?: string | null;
  isActive: boolean;
  sortOrder: number;
  /** Giám đốc chi nhánh (người đại diện pháp luật); null = chi nhánh cũ chưa chọn */
  directorUserId?: string | null;
  director?: BranchDirectorDto | null;
  /** Số nhân viên được phân công riêng tại chi nhánh (không tính "Tất cả chi nhánh") */
  employeeCount: number;
  creationTime?: string;
  creatorId?: string | null;
  lastModificationTime?: string | null;
}

export interface BranchDirectorAssignmentDto {
  /** null = Tất cả chi nhánh */
  branchId: string | null;
  branchName: string;
  departmentName?: string | null;
  position?: string | null;
}

/** Nhân viên (giám đốc / ứng viên giám đốc) kèm các phân công hiện tại */
export interface BranchDirectorDto {
  id: string;
  fullName: string;
  userName: string;
  email?: string | null;
  phone?: string | null;
  isActive: boolean;
  isAllBranches: boolean;
  assignments: BranchDirectorAssignmentDto[];
}

export interface BranchStatsDto {
  total: number;
  active: number;
  inactive: number;
  withoutDirector: number;
}

export interface CreateUpdateBranchDto {
  code: string;
  name: string;
  address: string;
  province?: string | null;
  phone?: string | null;
  email?: string | null;
  taxCode?: string | null;
  description?: string | null;
  isActive: boolean;
  sortOrder: number;
  /** Chọn nhân viên có sẵn làm giám đốc — gửi đúng 1 trong 2: directorUserId hoặc newDirector */
  directorUserId?: string | null;
  /** Tạo nhân viên mới làm giám đốc (tạo cùng lúc với lưu chi nhánh) */
  newDirector?: CreateEmployeeDto | null;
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
  getStats: async (): Promise<BranchStatsDto> => {
    const response = await api.get<BranchStatsDto>(`${BASE_URL}/stats`);
    return response.data;
  },
  /** Nhân viên đang hoạt động ở mọi chi nhánh — ứng viên giám đốc */
  getDirectorCandidates: async (): Promise<BranchDirectorDto[]> => {
    const response = await api.get<BranchDirectorDto[]>(`${BASE_URL}/director-candidates`);
    return response.data || [];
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
