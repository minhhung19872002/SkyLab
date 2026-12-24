import { api, BACKGROUND_REQUEST } from "./api";
import {
  PendingDestructionSummaryDto,
  ReportVersionDto,
  ReportVersionHistoryDto,
  ReportVersionListDto,
  ReportVersionReprintResult,
} from "../types/reportVersion";

const BASE_URL = "/api/v1/report-versions";

export const reportVersionService = {
  getListByTask: async (qualityTaskId: string): Promise<ReportVersionListDto> => {
    const response = await api.get<ReportVersionListDto>(`${BASE_URL}/by-task/${qualityTaskId}`);
    return response.data;
  },

  getHistory: async (id: string): Promise<ReportVersionHistoryDto> => {
    const response = await api.get<ReportVersionHistoryDto>(`${BASE_URL}/${id}/history`);
    return response.data;
  },

  /** Khung "Việc cần làm": phiếu còn phiên bản Chờ tiêu hủy (cần quyền In báo cáo) */
  getPendingDestructionSummary: async (): Promise<PendingDestructionSummaryDto[]> => {
    const response = await api.get<PendingDestructionSummaryDto[]>(
      `${BASE_URL}/pending-destruction`,
      BACKGROUND_REQUEST
    );
    return response.data;
  },

  destroy: async (id: string): Promise<ReportVersionDto> => {
    const response = await api.post<ReportVersionDto>(`${BASE_URL}/${id}/destroy`);
    return response.data;
  },

  /** In lại y chang file đã lưu của phiên bản. sampleIds rỗng = in lại toàn bộ. Không tạo phiên bản mới. */
  reprint: async (id: string, sampleIds: string[]): Promise<ReportVersionReprintResult> => {
    const response = await api.post<ReportVersionReprintResult>(`${BASE_URL}/${id}/reprint`, { sampleIds });
    return response.data;
  },
};
