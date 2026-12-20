import api from './api';

const BASE_URL = '/api/v1/technician-competencies';

/** Hành động trong lịch sử (khớp enum TechnicianCompetencyAction ở BE) */
export const CompetencyAction = {
  Added: 1,
  Reevaluated: 2,
  Revoked: 3,
} as const;
export type CompetencyActionValue = (typeof CompetencyAction)[keyof typeof CompetencyAction];

/** Một dòng "Được ủy quyền thực hiện" */
export interface TechnicianCompetencyDto {
  id: string;
  specimenTypeId: string | null;
  specimenTypeName: string;
  indicatorId: string;
  indicatorName: string;
  testMethodId: string;
  testMethodName: string;
  evaluatedDate: string;
  /** null = Không thời hạn */
  expiryDate: string | null;
  isExpired: boolean;
  evidenceFileId: string | null;
  evidenceFileName: string | null;
}

export interface TechnicianCompetencyProfileDto {
  qualification: string | null;
  experience: string | null;
  training: string | null;
}

export interface TechnicianCompetencyOverviewDto {
  isTechnician: boolean;
  items: TechnicianCompetencyDto[];
  profile: TechnicianCompetencyProfileDto;
}

/** Một mục có thể ủy quyền (= 1 dịch vụ đang hoạt động) */
export interface CompetencyCatalogItemDto {
  specimenTypeId: string | null;
  specimenTypeName: string;
  indicatorId: string;
  indicatorName: string;
  testMethodId: string;
  testMethodName: string;
  isAuthorized: boolean;
}

export interface CompetencyItemKeyDto {
  specimenTypeId: string | null;
  indicatorId: string;
  testMethodId: string;
}

export interface CompetencyEvidence {
  fileId: string;
  fileName: string;
}

export interface CreateTechnicianCompetenciesInput {
  items: CompetencyItemKeyDto[];
  /** YYYY-MM-DD */
  evaluatedDate: string;
  /** YYYY-MM-DD; null = Không thời hạn */
  expiryDate: string | null;
  evidenceFileId: string | null;
  evidenceFileName: string | null;
}

export type ReevaluateTechnicianCompetencyInput = Omit<CreateTechnicianCompetenciesInput, 'items'>;

export interface TechnicianCompetencyHistoryDto {
  id: string;
  creationTime: string;
  creatorName: string | null;
  action: CompetencyActionValue;
  itemName: string;
  detail: string;
  reason: string | null;
  evidenceFileId: string | null;
  evidenceFileName: string | null;
}

export interface CompetencyEvidenceUploadResultDto {
  fileId: string;
  fileName: string;
  fileSize: number;
}

export const technicianCompetencyService = {
  getOverview: async (userId: string): Promise<TechnicianCompetencyOverviewDto> => {
    const response = await api.get<TechnicianCompetencyOverviewDto>(`${BASE_URL}/users/${userId}`);
    return response.data;
  },

  getCatalog: async (userId: string): Promise<CompetencyCatalogItemDto[]> => {
    const response = await api.get<CompetencyCatalogItemDto[]>(`${BASE_URL}/users/${userId}/catalog`);
    return response.data ?? [];
  },

  createMany: async (userId: string, input: CreateTechnicianCompetenciesInput): Promise<TechnicianCompetencyDto[]> => {
    const response = await api.post<TechnicianCompetencyDto[]>(`${BASE_URL}/users/${userId}`, input);
    return response.data ?? [];
  },

  reevaluate: async (id: string, input: ReevaluateTechnicianCompetencyInput): Promise<TechnicianCompetencyDto> => {
    const response = await api.put<TechnicianCompetencyDto>(`${BASE_URL}/${id}/reevaluate`, input);
    return response.data;
  },

  revoke: async (id: string, reason: string): Promise<void> => {
    await api.post(`${BASE_URL}/${id}/revoke`, { reason });
  },

  getHistory: async (userId: string, competencyId?: string | null): Promise<TechnicianCompetencyHistoryDto[]> => {
    const response = await api.get<TechnicianCompetencyHistoryDto[]>(`${BASE_URL}/users/${userId}/history`, {
      params: competencyId ? { competencyId } : undefined,
    });
    return response.data ?? [];
  },

  updateProfile: async (userId: string, input: TechnicianCompetencyProfileDto): Promise<TechnicianCompetencyProfileDto> => {
    const response = await api.put<TechnicianCompetencyProfileDto>(`${BASE_URL}/users/${userId}/profile`, input);
    return response.data;
  },

  uploadEvidence: async (file: File): Promise<CompetencyEvidenceUploadResultDto> => {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.post<CompetencyEvidenceUploadResultDto>(`${BASE_URL}/evidence`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return response.data;
  },

  downloadEvidence: async (fileId: string): Promise<Blob> => {
    const response = await api.get<Blob>(`${BASE_URL}/evidence/${fileId}`, { responseType: 'blob' });
    return response.data;
  },
};

export default technicianCompetencyService;
