import { useReminderPopup, ReminderPopupResult, ROLES } from "./useReminderPopup";
import { testRequestService } from "../services/testRequestService";
import { SampleReceiverPendingTaskDto } from "../types/testRequest";
import { STORAGE_KEYS } from "../constants";

/**
 * Hook để quản lý popup nhắc nhở công việc cho SampleReceiver
 *
 * Logic:
 * - Khi login: hiển thị popup ngay nếu có task
 * - Định kỳ: mỗi N giờ theo "Tần suất hiển thị thông báo" (Cài đặt → Thông báo), tính từ lúc đóng popup.
 *   Dùng chung N cho mọi loại việc (trước đây Chờ xử lý 1h / Gửi khách hàng 2h).
 *
 * Tên công việc:
 * - Pending → "Cần chuyển mẫu thử nghiệm"
 * - ResultSent → "Cần trả kết quả cho khách hàng"
 */
export const useWorkReminderPopup = (): ReminderPopupResult<SampleReceiverPendingTaskDto> => {
  return useReminderPopup<SampleReceiverPendingTaskDto>({
    storageKey: STORAGE_KEYS.WORK_REMINDER_LAST_SHOWN,
    requiredRole: ROLES.SAMPLE_RECEIVER,
    fetchTasks: () => testRequestService.getSampleReceiverPendingTasks(),
    errorLogPrefix: "Error fetching sample receiver pending tasks",
  });
};

export default useWorkReminderPopup;
