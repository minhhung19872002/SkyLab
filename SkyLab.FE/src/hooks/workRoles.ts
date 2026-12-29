import { PERMISSIONS } from "../constants/permissionMapping";
import { authService } from "../services/authService";

/**
 * Vai trò công việc dùng cho 4 popup nhắc việc + khung "Việc cần làm".
 *
 * Nhóm quyền do khách hàng tự tạo, tên tuỳ ý ("QLKT", "Nhận mẫu - Trả kết quả"...),
 * nên KHÔNG so theo tên nhóm mà theo quyền xem màn hình tương ứng (cùng quyền mở menu).
 * API việc cần làm đã tự lọc theo người dùng (HĐ mình là QLKT, mẫu thử giao cho mình, phiếu mình tạo)
 * và theo chi nhánh đang chọn → có quyền mà không có việc thì không hiện gì.
 *
 * Admin không có popup / nguồn việc theo vai trò (admin có mọi quyền, giữ như trước).
 */
export type WorkRole = "sampleReceiver" | "labTechManager" | "labTechnician" | "qualityManager";

export const WORK_ROLE_PERMISSIONS: Record<WorkRole, string> = {
  // Phiếu yêu cầu
  sampleReceiver: PERMISSIONS.TestRequests.Default,
  // Quản lý công việc
  labTechManager: PERMISSIONS.LaboratoryTasks.Default,
  // Quản lý thử nghiệm
  labTechnician: PERMISSIONS.Tests.Default,
  // Quản lý báo cáo kết quả
  qualityManager: PERMISSIONS.TestResults.Review,
};

/** Quyền của nhóm quyền tại chi nhánh đang chọn (lưu cùng thông tin user khi đăng nhập / đổi chi nhánh) */
export const hasWorkRole = (role: WorkRole): boolean => {
  if (authService.isAdmin()) return false;
  return authService.getUserPermissions().includes(WORK_ROLE_PERMISSIONS[role]);
};

/**
 * Được thấy tên khách hàng ở các màn nghiệp vụ không thuộc Phiếu yêu cầu (khung Việc cần làm, chi tiết QLCL).
 * Trước đây ẩn với nhóm tên "LabTechnicalManager" (QLKT duyệt khách quan) — nay xét theo quyền:
 * ai xem được Phiếu yêu cầu (nơi có đầy đủ thông tin KH) thì thấy tên KH, không thì ẩn. Admin luôn thấy.
 */
export const canSeeCustomerName = (): boolean =>
  authService.isAdmin() || authService.getUserPermissions().includes(PERMISSIONS.TestRequests.Default);
