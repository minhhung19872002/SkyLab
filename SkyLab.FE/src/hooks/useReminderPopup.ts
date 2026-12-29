import { useState, useEffect, useCallback, useRef } from "react";
import { STORAGE_KEYS } from "../constants";
import { getStoredBranch } from "../services/branchContext";
import {
  getReminderIntervalMinutes,
  onReminderIntervalChange,
  reminderMinutesToMs,
} from "./reminderInterval";
import { hasWorkRole, WorkRole } from "./workRoles";

/**
 * Configuration for reminder popup hook
 */
export interface ReminderPopupConfig<T> {
  /** Key gốc lưu mốc hiện popup gần nhất (localStorage), tự thêm hậu tố tài khoản + chi nhánh */
  storageKey: string;
  /** Vai trò công việc — xét theo quyền, không theo tên nhóm quyền (khách hàng tự đặt tên nhóm) */
  workRole: WorkRole;
  /** Function to fetch pending tasks */
  fetchTasks: () => Promise<T[]>;
  /** Error log message prefix */
  errorLogPrefix: string;
}

/**
 * Result type for reminder popup hook
 */
export interface ReminderPopupResult<T> {
  open: boolean;
  tasks: T[];
  closePopup: () => void;
}

// setTimeout chỉ nhận tối đa 2^31-1 ms (~24,8 ngày), quá mức này sẽ chạy ngay lập tức
const MAX_TIMEOUT_MS = 2_147_483_647;

/**
 * Còn bao lâu (ms) mới tới lượt hiện popup; 0 = tới lượt rồi.
 * Chưa hiện lần nào / mốc thời gian hỏng / mốc ở tương lai (đổi giờ máy) → tới lượt luôn.
 */
const getRemainingMs = (storageKey: string, intervalMs: number): number => {
  const lastShown = Number(localStorage.getItem(storageKey) ?? NaN);
  if (!Number.isFinite(lastShown)) return 0;

  const elapsed = Date.now() - lastShown;
  if (elapsed < 0) return 0;

  return Math.max(intervalMs - elapsed, 0);
};

const markShown = (storageKey: string) => {
  localStorage.setItem(storageKey, Date.now().toString());
};

/**
 * Mốc hiện popup tách theo tài khoản + chi nhánh: đổi chi nhánh / đăng nhập tài khoản khác trên cùng máy
 * thì kiểm tra việc ngay, không bị chặn bởi lần hiện của tài khoản / chi nhánh trước.
 * Các tab cùng tài khoản + chi nhánh vẫn dùng chung mốc (tab này vừa hiện thì tab kia không hiện lại).
 */
const getScopedStorageKey = (baseKey: string): string => {
  let userId = "anonymous";
  try {
    const userInfoStr = localStorage.getItem(STORAGE_KEYS.USER_INFO);
    userId = (userInfoStr ? JSON.parse(userInfoStr)?.id : null) ?? userId;
  } catch {
    // dữ liệu hỏng → giữ "anonymous"
  }
  return `${baseKey}:${userId}:${getStoredBranch() ?? "none"}`;
};

/**
 * Generic hook quản lý popup nhắc nhở công việc theo vai trò
 *
 * Logic:
 * - Vào app / đăng nhập: hiện popup ngay nếu có việc (lần đầu, hoặc đã quá N phút)
 * - Sau đó cứ N phút hiện lại, N = "Tần suất hiển thị thông báo" ở Cài đặt → Thông báo
 *   (cài đặt riêng từng tài khoản), tính từ lúc người dùng đóng popup
 * - Không có việc → không hiện, N phút sau kiểm tra lại
 * - Đổi tần suất ở Cài đặt → lên lịch lại ngay theo giá trị mới
 */
export function useReminderPopup<T>(
  config: ReminderPopupConfig<T>
): ReminderPopupResult<T> {
  const { storageKey: baseStorageKey, workRole, fetchTasks, errorLogPrefix } = config;

  const [open, setOpen] = useState(false);
  const [tasks, setTasks] = useState<T[]>([]);
  // Gán trong effect: closePopup gọi để lên lịch lần kế tiếp tính từ lúc đóng
  const onClosedRef = useRef<(() => void) | null>(null);
  // Giữ hàm lấy việc mới nhất mà không phải chạy lại effect
  const fetchTasksRef = useRef(fetchTasks);
  fetchTasksRef.current = fetchTasks;

  const closePopup = useCallback(() => {
    setOpen(false);
    onClosedRef.current?.();
  }, []);

  useEffect(() => {
    // Quyền / chi nhánh chỉ đổi khi đăng nhập lại hoặc đổi chi nhánh — cả hai đều dựng lại layout
    if (!hasWorkRole(workRole)) return;
    const storageKey = getScopedStorageKey(baseStorageKey);

    let disposed = false;
    let isOpen = false;
    let timer: ReturnType<typeof setTimeout> | null = null;
    // Mỗi lần kiểm tra mới thay lần đang chạy dở (vd. vừa đổi tần suất) → chỉ lần mới nhất được hiện popup
    let runId = 0;

    const clearTimer = () => {
      if (timer) {
        clearTimeout(timer);
        timer = null;
      }
    };

    const schedule = (delayMs: number, refreshInterval: boolean) => {
      clearTimer();
      timer = setTimeout(
        () => void check(refreshInterval),
        Math.min(Math.max(delayMs, 0), MAX_TIMEOUT_MS)
      );
    };

    const doFetchTasks = async (): Promise<T[]> => {
      try {
        return (await fetchTasksRef.current()) ?? [];
      } catch (error) {
        console.error(`${errorLogPrefix}:`, error);
        return [];
      }
    };

    const check = async (refreshInterval: boolean) => {
      clearTimer();
      if (disposed || isOpen) return;
      const myRun = ++runId;
      const isStale = () => disposed || isOpen || myRun !== runId;

      const intervalMs = reminderMinutesToMs(await getReminderIntervalMinutes(refreshInterval));
      if (isStale()) return;

      // Chưa tới lượt (vd. vừa F5, tab khác vừa hiện, hoặc hẹn giờ bị cắt ngắn) → hẹn tiếp
      const remaining = getRemainingMs(storageKey, intervalMs);
      if (remaining > 0) {
        schedule(remaining, true);
        return;
      }

      const taskList = await doFetchTasks();
      if (isStale()) return;

      // Không có việc (hoặc lỗi) vẫn đánh dấu để không gọi API liên tục, N phút sau kiểm tra lại
      markShown(storageKey);
      if (taskList.length === 0) {
        schedule(intervalMs, true);
        return;
      }

      // Đang hiện thì không hẹn giờ; đóng popup mới bắt đầu đếm N phút
      isOpen = true;
      setTasks(taskList);
      setOpen(true);
    };

    onClosedRef.current = () => {
      if (disposed || !isOpen) return;
      isOpen = false;
      markShown(storageKey);
      void check(false);
    };

    const unsubscribe = onReminderIntervalChange(() => {
      if (!isOpen) void check(false);
    });

    void check(false);

    return () => {
      disposed = true;
      clearTimer();
      unsubscribe();
      onClosedRef.current = null;
    };
  }, [baseStorageKey, workRole, errorLogPrefix]);

  return {
    open,
    tasks,
    closePopup,
  };
}
