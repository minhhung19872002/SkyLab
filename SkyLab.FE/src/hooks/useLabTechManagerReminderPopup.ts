import { useReminderPopup, ReminderPopupResult, ROLES } from "./useReminderPopup";
import { laboratoryTaskService } from "../services/laboratoryTaskService";
import { LabTechManagerPendingTaskDto } from "../types/laboratoryTask";

// Storage key
const STORAGE_KEY = "labTechManagerReminderLastShownTime";

/**
 * Hook để quản lý popup nhắc nhở công việc cho Lab Technical Manager (QLKT)
 *
 * Logic:
 * - Khi login: hiển thị popup ngay nếu có task
 * - Định kỳ: mỗi N giờ theo "Tần suất hiển thị thông báo" (Cài đặt → Thông báo), tính từ lúc đóng popup
 *
 * Tên công việc (theo priority):
 * - "Cần duyệt kết quả" (PendingApproval)
 * - "Cần phân công công việc" (NotAssigned)
 * - "Sắp tới ngày trả kết quả thử nghiệm" (deadline <= 5 ngày)
 */
export const useLabTechManagerReminderPopup = (): ReminderPopupResult<LabTechManagerPendingTaskDto> => {
  return useReminderPopup<LabTechManagerPendingTaskDto>({
    storageKey: STORAGE_KEY,
    requiredRole: ROLES.LAB_TECHNICAL_MANAGER,
    fetchTasks: () => laboratoryTaskService.getLabTechManagerPendingTasks(),
    errorLogPrefix: "Error fetching lab tech manager pending tasks",
  });
};

export default useLabTechManagerReminderPopup;