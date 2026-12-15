import { STORAGE_KEYS } from '../constants/storage';

/**
 * Chi nhánh đang làm việc của phiên đăng nhập (lưu ở localStorage, dùng chung mọi tab).
 * Giá trị: id chi nhánh (guid) hoặc ALL_BRANCHES. Không có giá trị → BE dùng chi nhánh mặc định của user.
 */

export const BRANCH_HEADER = 'X-Branch-Id';
export const ALL_BRANCHES = 'all';

/**
 * Cho phép chọn "Tất cả chi nhánh" ở header. Đang tắt (BA chốt 15/12/2026: chi nhánh nào xem chi nhánh đó,
 * báo cáo gộp toàn hệ thống làm riêng). BE vẫn hỗ trợ đầy đủ → khách cần lại thì chỉ đổi thành true.
 * Khi tắt: không lưu/nhớ lựa chọn "all", và phiên đang ở "Tất cả" (BE mặc định cho admin lúc đăng nhập)
 * được chuyển sang 1 chi nhánh cụ thể (xem needsConcreteBranch / pickConcreteBranch).
 */
export const ENABLE_ALL_BRANCHES_VIEW = false;

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export interface BranchSummary {
  id: string;
  code: string;
  name: string;
}

/** Phần thông tin chi nhánh trong user (login / auth/current-user) */
export interface UserBranchContext {
  branches?: BranchSummary[];
  canViewAllBranches?: boolean;
  isSystemAdmin?: boolean;
  currentBranchId?: string | null;
  isAllBranches?: boolean;
  /** Dùng làm khoá nhớ chi nhánh dùng lần trước trên máy này */
  userName?: string;
  email?: string;
}

const isValidSelection = (value: string | null): value is string =>
  !!value && ((ENABLE_ALL_BRANCHES_VIEW && value === ALL_BRANCHES) || GUID_PATTERN.test(value));

/** Chi nhánh đang chọn; giá trị hỏng (bị sửa tay) coi như chưa chọn */
export const getStoredBranch = (): string | null => {
  const value = localStorage.getItem(STORAGE_KEYS.CURRENT_BRANCH_ID);
  return isValidSelection(value) ? value : null;
};

export const setStoredBranch = (value: string | null): void => {
  if (isValidSelection(value)) {
    localStorage.setItem(STORAGE_KEYS.CURRENT_BRANCH_ID, value);
  } else {
    localStorage.removeItem(STORAGE_KEYS.CURRENT_BRANCH_ID);
  }
};

export const clearStoredBranch = (): void => {
  localStorage.removeItem(STORAGE_KEYS.CURRENT_BRANCH_ID);
};

/** Lựa chọn chi nhánh mà BE đã áp dụng cho user (null = chưa có chi nhánh nào) */
export const branchSelectionFromUser = (user: UserBranchContext | null | undefined): string | null => {
  if (!user) return null;
  if (user.isAllBranches) return ALL_BRANCHES;
  return user.currentBranchId ?? null;
};

/** Đang ở chế độ "Tất cả chi nhánh" (đổi chi nhánh luôn tải lại trang nên đọc 1 lần lúc render là đủ) */
export const isAllBranchesSelected = (user: UserBranchContext | null | undefined): boolean =>
  (getStoredBranch() ?? branchSelectionFromUser(user)) === ALL_BRANCHES;

/** Số tài khoản tối đa được nhớ chi nhánh trên một máy */
const MAX_REMEMBERED_ACCOUNTS = 20;

const normalizeLogin = (login: string | null | undefined): string => (login ?? '').trim().toLowerCase();

/** Dùng Map (không dùng object) để tên đăng nhập như "constructor" / "__proto__" không đụng prototype */
const readLastBranchMap = (): Map<string, string> => {
  try {
    const raw = localStorage.getItem(STORAGE_KEYS.LAST_BRANCH_BY_USER);
    const parsed: unknown = raw ? JSON.parse(raw) : null;
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return new Map();
    return new Map(
      Object.entries(parsed as Record<string, unknown>).filter(
        (entry): entry is [string, string] => typeof entry[1] === 'string' && isValidSelection(entry[1])
      )
    );
  } catch {
    return new Map();
  }
};

/**
 * Chi nhánh tài khoản này dùng lần trước trên máy này (theo tên đăng nhập hoặc email).
 * Gửi kèm khi đăng nhập; BE chỉ dùng nếu tài khoản vẫn còn quyền ở chi nhánh đó.
 */
export const getLastBranchFor = (login: string | null | undefined): string | null => {
  const key = normalizeLogin(login);
  if (!key) return null;
  return readLastBranchMap().get(key) ?? null;
};

/** Nhớ chi nhánh đang dùng của tài khoản (giữ lại cả khi đăng xuất) */
export const rememberLastBranch = (user: UserBranchContext | null | undefined): void => {
  const selection = branchSelectionFromUser(user);
  const keys = [normalizeLogin(user?.userName), normalizeLogin(user?.email)].filter(Boolean);
  // "all" khi chế độ Tất cả chi nhánh đang tắt → không nhớ (giữ chi nhánh cụ thể đã nhớ trước đó)
  if (!isValidSelection(selection) || keys.length === 0) return;

  const map = readLastBranchMap();
  // Tài khoản vừa dùng đứng cuối → khi vượt giới hạn thì bỏ các tài khoản cũ nhất ở đầu
  keys.forEach((key) => {
    map.delete(key);
    map.set(key, selection);
  });
  const entries = [...map.entries()].slice(-MAX_REMEMBERED_ACCOUNTS * 2);
  try {
    localStorage.setItem(STORAGE_KEYS.LAST_BRANCH_BY_USER, JSON.stringify(Object.fromEntries(entries)));
  } catch {
    // localStorage đầy / bị chặn: chỉ mất tính năng nhớ chi nhánh
  }
};

/** Đồng bộ chi nhánh lưu trên máy theo kết quả BE trả về, đồng thời nhớ cho lần đăng nhập sau */
export const syncStoredBranchFromUser = (user: UserBranchContext | null | undefined): void => {
  setStoredBranch(branchSelectionFromUser(user));
  rememberLastBranch(user);
};

/** BE đang cho user ở "Tất cả chi nhánh" trong khi chế độ này bị tắt → cần chuyển sang 1 chi nhánh cụ thể */
export const needsConcreteBranch = (user: UserBranchContext | null | undefined): boolean =>
  !ENABLE_ALL_BRANCHES_VIEW && !!user?.isAllBranches;

/** Chi nhánh cụ thể để chuyển tới: chi nhánh tài khoản dùng lần trước trên máy này, không có thì chi nhánh đầu tiên */
export const pickConcreteBranch = (user: UserBranchContext | null | undefined): string | null => {
  const branches = user?.branches ?? [];
  const remembered = [user?.userName, user?.email]
    .map(getLastBranchFor)
    .find((id) => !!id && branches.some((b) => b.id === id));
  return remembered ?? branches[0]?.id ?? null;
};

/** Header chi nhánh cho các lời gọi fetch thô (không đi qua axios) */
export const getBranchHeaders = (): Record<string, string> => {
  const branch = getStoredBranch();
  return branch ? { [BRANCH_HEADER]: branch } : {};
};

/** Báo các tab khác (qua sự kiện storage) rằng chi nhánh vừa đổi xong → reload */
export const broadcastBranchSwitched = (): void => {
  localStorage.setItem(STORAGE_KEYS.BRANCH_SWITCH_SIGNAL, String(Date.now()));
};

/** Tên hiển thị của lựa chọn hiện tại */
export const getBranchLabel = (user: UserBranchContext | null | undefined): string => {
  const selection = branchSelectionFromUser(user);
  if (!selection) return 'Chưa được phân công chi nhánh';
  if (selection === ALL_BRANCHES) return 'Tất cả chi nhánh';
  return user?.branches?.find((b) => b.id === selection)?.name ?? 'Chi nhánh';
};

/** Sự kiện trong cùng tab: user lưu trên máy vừa được cập nhật (header cần vẽ lại chi nhánh) */
export const USER_INFO_UPDATED_EVENT = 'skylab:user-info-updated';

export const notifyUserInfoUpdated = (): void => {
  window.dispatchEvent(new Event(USER_INFO_UPDATED_EVENT));
};
