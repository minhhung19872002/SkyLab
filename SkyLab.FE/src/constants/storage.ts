// LocalStorage keys constants
export const STORAGE_KEYS = {
  ACCESS_TOKEN: "access_token",
  REFRESH_TOKEN: "refresh_token",
  USER_INFO: "user_info",
  // Chi nhánh đang chọn: guid hoặc "all" (gửi lên BE qua header X-Branch-Id)
  CURRENT_BRANCH_ID: "current_branch_id",
  // Chi nhánh dùng lần trước của từng tài khoản trên máy này: JSON { [username/email viết thường]: guid | "all" }.
  // Giữ lại khi đăng xuất để lần đăng nhập sau vào lại đúng chi nhánh.
  LAST_BRANCH_BY_USER: "last_branch_by_user",
  // Tín hiệu đổi chi nhánh xong → các tab khác reload (giá trị = timestamp)
  BRANCH_SWITCH_SIGNAL: "branch_switch_signal",
  // Work reminder popup state keys
  WORK_REMINDER_LAST_SHOWN: "workReminderLastShownTime",
  LAB_TECH_MANAGER_REMINDER_LAST_SHOWN: "labTechManagerReminderLastShownTime",
  LAB_TECHNICIAN_REMINDER_LAST_SHOWN: "labTechnicianReminderLastShownTime",
  QUALITY_MANAGER_REMINDER_LAST_SHOWN: "qualityManagerReminderLastShownTime",
  // Offline authentication keys
  OFFLINE_AUTH_CREDENTIALS: "offline_auth_credentials", // Cached credentials for offline login
  TESTING_SAL_VISIBLE_COLUMNS: "testing_sal_visible_columns",
  TESTING_INDICATOR_VISIBLE_COLUMNS: "testing_indicator_visible_columns",
  // Kiểu menu chính: "side" (menu dọc) | "top" (menu ngang)
  NAV_MODE: "nav_mode",
  // Menu dọc đang thu gọn thành dải icon (màn rộng): "1" | "0"
  SIDEBAR_COLLAPSED: "sidebar_collapsed",
  // Các nhóm menu dọc đang mở (accordion): JSON string[] key nhóm
  SIDEBAR_OPEN_GROUPS: "sidebar_open_groups",
} as const;

export type StorageKeyType = (typeof STORAGE_KEYS)[keyof typeof STORAGE_KEYS];
