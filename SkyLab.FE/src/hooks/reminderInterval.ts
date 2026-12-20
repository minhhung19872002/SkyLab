import { STORAGE_KEYS } from "../constants";
import { BACKGROUND_REQUEST } from "../services/api";
import { settingsService } from "../services/settingsService";

/**
 * Tần suất hiện popup nhắc việc (Cài đặt → Thông báo → "Tần suất hiển thị thông báo").
 *
 * Cài đặt cá nhân của tài khoản đang đăng nhập, lấy từ API một lần rồi giữ trong bộ nhớ
 * cho cả 4 popup nhắc việc dùng chung. Lưu cài đặt xong thì gọi {@link setReminderIntervalHours}
 * để các popup lên lịch lại ngay, không cần tải lại trang.
 */

export const DEFAULT_REMINDER_INTERVAL_HOURS = 1;
export const MIN_REMINDER_INTERVAL_HOURS = 1;

const HOUR_MS = 60 * 60 * 1000;

type Listener = () => void;

const listeners = new Set<Listener>();
let cached: { userId: string | null; hours: number } | null = null;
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
export const normalizeReminderIntervalHours = (value: unknown): number =>
  typeof value === "number" && Number.isSafeInteger(value) && value >= MIN_REMINDER_INTERVAL_HOURS
    ? value
    : DEFAULT_REMINDER_INTERVAL_HOURS;

export const reminderHoursToMs = (hours: number): number => hours * HOUR_MS;

/**
 * Lấy tần suất (giờ) của tài khoản đang đăng nhập.
 * @param refresh true = bỏ qua bộ nhớ, đọc lại từ API (bắt thay đổi từ tab/máy khác)
 *
 * Gọi API lỗi → dùng giá trị đang nhớ (hoặc mặc định) và không ghi nhớ lỗi, lần sau gọi lại.
 */
export const getReminderIntervalHours = (refresh = false): Promise<number> => {
  const userId = getCurrentUserId();
  const cachedHours = cached && cached.userId === userId ? cached.hours : null;

  if (!refresh && cachedHours !== null) return Promise.resolve(cachedHours);
  if (pending && pending.userId === userId) return pending.promise;

  const startRevision = revision;
  const promise = settingsService
    .getNotificationSettings(BACKGROUND_REQUEST)
    .then((settings) => {
      if (revision !== startRevision && cached?.userId === userId) return cached.hours;
      const hours = normalizeReminderIntervalHours(settings?.reminderIntervalHours);
      const changed = cached?.userId === userId && cached.hours !== hours;
      cached = { userId, hours };
      if (changed) notifyListeners();
      return hours;
    })
    .catch((error) => {
      console.error("Error fetching reminder interval setting:", error);
      return cachedHours ?? DEFAULT_REMINDER_INTERVAL_HOURS;
    })
    .finally(() => {
      if (pending?.promise === promise) pending = null;
    });

  pending = { userId, promise };
  return promise;
};

/** Ghi nhớ giá trị vừa lưu ở Cài đặt và báo các popup lên lịch lại */
export const setReminderIntervalHours = (hours: number): void => {
  const normalized = normalizeReminderIntervalHours(hours);
  const userId = getCurrentUserId();
  revision++;
  const changed = !(cached && cached.userId === userId && cached.hours === normalized);
  cached = { userId, hours: normalized };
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
