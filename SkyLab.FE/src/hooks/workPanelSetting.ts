import { STORAGE_KEYS } from "../constants";
import { BACKGROUND_REQUEST } from "../services/api";
import { settingsService } from "../services/settingsService";

/**
 * Công tắc hiện khung nổi "Việc cần làm" (Cài đặt → Thông báo → "Hiển thị khung Việc cần làm").
 *
 * Cài đặt cá nhân của tài khoản đang đăng nhập, mặc định BẬT. Độc lập với 4 popup nhắc việc
 * (popup vẫn theo "Tần suất hiển thị thông báo"). Lưu cài đặt xong thì gọi
 * {@link setWorkPanelEnabled} để khung ẩn/hiện ngay, không cần tải lại trang.
 */

export const DEFAULT_WORK_PANEL_ENABLED = true;

type Listener = () => void;

const listeners = new Set<Listener>();
let cached: { userId: string | null; enabled: boolean } | null = null;
let pending: { userId: string | null; promise: Promise<boolean> } | null = null;
// Tăng mỗi lần đặt giá trị mới, để kết quả API về muộn không ghi đè giá trị vừa lưu
let revision = 0;

const getCurrentUserId = (): string | null => {
  try {
    const userInfoStr = localStorage.getItem(STORAGE_KEYS.USER_INFO);
    return userInfoStr ? (JSON.parse(userInfoStr)?.id ?? null) : null;
  } catch {
    return null;
  }
};

/** Thiếu giá trị (BE cũ / chưa đặt) → mặc định bật */
export const normalizeWorkPanelEnabled = (value: unknown): boolean =>
  typeof value === "boolean" ? value : DEFAULT_WORK_PANEL_ENABLED;

/** Giá trị đang nhớ của tài khoản hiện tại, null nếu chưa đọc từ API */
export const peekWorkPanelEnabled = (): boolean | null => {
  const userId = getCurrentUserId();
  return cached && cached.userId === userId ? cached.enabled : null;
};

/**
 * Lấy công tắc của tài khoản đang đăng nhập.
 * Gọi API lỗi → dùng giá trị đang nhớ (hoặc mặc định) và không ghi nhớ lỗi, lần sau gọi lại.
 */
export const getWorkPanelEnabled = (refresh = false): Promise<boolean> => {
  const userId = getCurrentUserId();
  const cachedEnabled = peekWorkPanelEnabled();

  if (!refresh && cachedEnabled !== null) return Promise.resolve(cachedEnabled);
  if (pending && pending.userId === userId) return pending.promise;

  const startRevision = revision;
  const promise = settingsService
    .getNotificationSettings(BACKGROUND_REQUEST)
    .then((settings) => {
      if (revision !== startRevision && cached?.userId === userId) return cached.enabled;
      const enabled = normalizeWorkPanelEnabled(settings?.workPanelEnabled);
      const changed = !(cached?.userId === userId && cached.enabled === enabled);
      cached = { userId, enabled };
      if (changed) notifyListeners();
      return enabled;
    })
    .catch((error) => {
      console.error("Error fetching work panel setting:", error);
      return cachedEnabled ?? DEFAULT_WORK_PANEL_ENABLED;
    })
    .finally(() => {
      if (pending?.promise === promise) pending = null;
    });

  pending = { userId, promise };
  return promise;
};

/** Ghi nhớ giá trị vừa lưu ở Cài đặt và báo khung ẩn/hiện ngay */
export const setWorkPanelEnabled = (enabled: boolean): void => {
  const normalized = normalizeWorkPanelEnabled(enabled);
  const userId = getCurrentUserId();
  revision++;
  const changed = !(cached && cached.userId === userId && cached.enabled === normalized);
  cached = { userId, enabled: normalized };
  if (changed) notifyListeners();
};

/** Đăng ký nghe đổi công tắc, trả về hàm huỷ đăng ký */
export const onWorkPanelEnabledChange = (listener: Listener): (() => void) => {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
};

function notifyListeners() {
  listeners.forEach((listener) => {
    try {
      listener();
    } catch (error) {
      console.error("Work panel setting listener error:", error);
    }
  });
}
