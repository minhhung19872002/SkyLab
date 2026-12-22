import { STORAGE_KEYS } from "../constants";
import { BACKGROUND_REQUEST } from "../services/api";
import { settingsService } from "../services/settingsService";

/**
 * Tần suất hiện popup nhắc việc (Cài đặt → Thông báo → "Tần suất hiển thị thông báo").
 *
 * Cài đặt cá nhân của tài khoản đang đăng nhập, lấy từ API một lần rồi giữ trong bộ nhớ
 * cho cả 4 popup nhắc việc dùng chung. Lưu cài đặt xong thì gọi {@link setReminderIntervalMinutes}
 * để các popup lên lịch lại ngay, không cần tải lại trang.
 */

export const DEFAULT_REMINDER_INTERVAL_MINUTES = 60;
export const MIN_REMINDER_INTERVAL_MINUTES = 1;

const MINUTE_MS = 60 * 1000;

type Listener = () => void;

const listeners = new Set<Listener>();
let cached: { userId: string | null; minutes: number } | null = null;
let pending: { userId: string | null; promise: Promise<number> } | null = null;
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

/** Giá trị không hợp lệ (thiếu, lẻ, < 1) → mặc định, tránh popup hiện liên tục */
export const normalizeReminderIntervalMinutes = (value: unknown): number =>
  typeof value === "number" && Number.isSafeInteger(value) && value >= MIN_REMINDER_INTERVAL_MINUTES
    ? value
    : DEFAULT_REMINDER_INTERVAL_MINUTES;

export const reminderMinutesToMs = (minutes: number): number => minutes * MINUTE_MS;

/**
 * Lấy tần suất (phút) của tài khoản đang đăng nhập.
 * @param refresh true = bỏ qua bộ nhớ, đọc lại từ API (bắt thay đổi từ tab/máy khác)
 *
 * Gọi API lỗi → dùng giá trị đang nhớ (hoặc mặc định) và không ghi nhớ lỗi, lần sau gọi lại.
 */
export const getReminderIntervalMinutes = (refresh = false): Promise<number> => {
  const userId = getCurrentUserId();
  const cachedMinutes = cached && cached.userId === userId ? cached.minutes : null;

  if (!refresh && cachedMinutes !== null) return Promise.resolve(cachedMinutes);
  if (pending && pending.userId === userId) return pending.promise;

  const startRevision = revision;
  const promise = settingsService
    .getNotificationSettings(BACKGROUND_REQUEST)
    .then((settings) => {
      if (revision !== startRevision && cached?.userId === userId) return cached.minutes;
      const minutes = normalizeReminderIntervalMinutes(settings?.reminderIntervalMinutes);
      const changed = cached?.userId === userId && cached.minutes !== minutes;
      cached = { userId, minutes };
      if (changed) notifyListeners();
      return minutes;
    })
    .catch((error) => {
      console.error("Error fetching reminder interval setting:", error);
      return cachedMinutes ?? DEFAULT_REMINDER_INTERVAL_MINUTES;
    })
    .finally(() => {
      if (pending?.promise === promise) pending = null;
    });

  pending = { userId, promise };
  return promise;
};

/** Ghi nhớ giá trị vừa lưu ở Cài đặt và báo các popup lên lịch lại */
export const setReminderIntervalMinutes = (minutes: number): void => {
  const normalized = normalizeReminderIntervalMinutes(minutes);
  const userId = getCurrentUserId();
  revision++;
  const changed = !(cached && cached.userId === userId && cached.minutes === normalized);
  cached = { userId, minutes: normalized };
  if (changed) notifyListeners();
};

/** Đăng ký nghe đổi tần suất, trả về hàm huỷ đăng ký */
export const onReminderIntervalChange = (listener: Listener): (() => void) => {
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
      console.error("Reminder interval listener error:", error);
    }
  });
}
