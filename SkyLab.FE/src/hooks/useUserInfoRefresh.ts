import { useEffect } from "react";
import { authService } from "../services/authService";

/** Không lấy lại user nếu bản trên máy mới hơn mức này (tránh gọi dồn khi chuyển tab liên tục) */
const USER_INFO_MAX_AGE_MS = 60_000;

/**
 * Lấy lại roles/permissions của user khi mở app (F5, mở tab mới) và khi quay lại tab,
 * để admin vừa gán / gỡ nhóm quyền thì menu & quyền vào trang cập nhật theo mà không cần đăng nhập lại.
 * Kết quả lưu qua authService.storeUserInfo → phát USER_INFO_UPDATED_EVENT → header/menu và PrivateRoute vẽ lại.
 */
export function useUserInfoRefresh(): void {
  useEffect(() => {
    void authService.refreshUserInfoIfStale(USER_INFO_MAX_AGE_MS);

    const handleVisibility = () => {
      if (document.visibilityState === "visible") {
        void authService.refreshUserInfoIfStale(USER_INFO_MAX_AGE_MS);
      }
    };
    document.addEventListener("visibilitychange", handleVisibility);
    return () => document.removeEventListener("visibilitychange", handleVisibility);
  }, []);
}
