import { STORAGE_KEYS } from '../constants/storage';

/**
 * Chi nhánh đang làm việc của phiên đăng nhập (lưu ở localStorage, dùng chung mọi tab).
 * Giá trị: id chi nhánh (guid) hoặc ALL_BRANCHES. Không có giá trị → BE dùng chi nhánh mặc định của user.
 */

export const BRANCH_HEADER = 'X-Branch-Id';
export const ALL_BRANCHES = 'all';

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
}

const isValidSelection = (value: string | null): value is string =>
  !!value && (value === ALL_BRANCHES || GUID_PATTERN.test(value));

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

/** Đồng bộ chi nhánh lưu trên máy theo kết quả BE trả về */
export const syncStoredBranchFromUser = (user: UserBranchContext | null | undefined): void => {
  setStoredBranch(branchSelectionFromUser(user));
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
