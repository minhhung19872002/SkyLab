import { authService, type UserInfo } from './authService';
import { broadcastBranchSwitched, getStoredBranch } from './branchContext';
import { getDB } from './offline/db';
import { clearSupporterCache } from '../hooks/useSupporterStatus';
import { hasAnyAccessAtCurrentBranch, hasRoutePermission } from '../constants/permissions';

/**
 * Đổi chi nhánh đang làm việc.
 * Dữ liệu cache trên máy (IndexedDB, Workbox, localStorage) đều thuộc chi nhánh cũ → phải xoá rồi reload toàn trang.
 */

const API_RUNTIME_CACHE = 'api-cache';
const TEST_REQUEST_DRAFT_PREFIX = 'test_request_draft_';
/** Các key syncMetadata thuộc dữ liệu chi nhánh (giữ lại deviceId và idMap:* của hàng đợi đồng bộ) */
const BRANCH_SCOPED_METADATA_PREFIXES = ['lastPrefetchTime', 'lastSyncTimestamp'];

export interface UnsyncedWork {
  syncItems: number;
  fileUploads: number;
}

/** Số thao tác offline chưa đẩy lên server (pending / đang sync / lỗi) */
export async function getUnsyncedWork(): Promise<UnsyncedWork> {
  try {
    const db = await getDB();
    const [queue, uploads] = await Promise.all([
      db.getAll('syncQueue'),
      db.getAll('pendingFileUploads'),
    ]);
    return {
      syncItems: queue.filter((item) => item.status !== 'synced').length,
      fileUploads: uploads.filter((item) => item.status !== 'uploaded').length,
    };
  } catch {
    // IndexedDB không dùng được (private mode...) → không có gì bị kẹt
    return { syncItems: 0, fileUploads: 0 };
  }
}

/** Còn bản nháp phiếu yêu cầu chưa lưu? */
export function hasTestRequestDrafts(): boolean {
  for (let i = 0; i < localStorage.length; i++) {
    if (localStorage.key(i)?.startsWith(TEST_REQUEST_DRAFT_PREFIX)) return true;
  }
  return false;
}

async function clearIndexedDbBranchData(): Promise<void> {
  const db = await getDB();
  await Promise.all([
    db.clear('entityCache'),
    db.clear('testRequests'),
    db.clear('documentTemplates'),
  ]);
  const metadataKeys = await db.getAllKeys('syncMetadata');
  const scopedKeys = metadataKeys.filter((key) =>
    BRANCH_SCOPED_METADATA_PREFIXES.some((prefix) => key === prefix || key.startsWith(`${prefix}:`))
  );
  await Promise.all(scopedKeys.map((key) => db.delete('syncMetadata', key)));
}

function clearLocalBranchData(): void {
  const draftKeys: string[] = [];
  for (let i = 0; i < localStorage.length; i++) {
    const key = localStorage.key(i);
    if (key?.startsWith(TEST_REQUEST_DRAFT_PREFIX)) draftKeys.push(key);
  }
  draftKeys.forEach((key) => localStorage.removeItem(key));
  clearSupporterCache();
  sessionStorage.removeItem('user_is_supporter');
}

/** Xoá mọi cache gắn với chi nhánh. Lỗi từng phần chỉ log, không chặn việc đổi chi nhánh. */
export async function clearBranchScopedCaches(): Promise<void> {
  clearLocalBranchData();
  try {
    await clearIndexedDbBranchData();
  } catch (error) {
    console.warn('[branch] Không xoá được cache IndexedDB', error);
  }
  try {
    if ('caches' in window) await caches.delete(API_RUNTIME_CACHE);
  } catch (error) {
    console.warn('[branch] Không xoá được cache API của service worker', error);
  }
}

export function isCurrentSelection(target: string): boolean {
  return getStoredBranch() === target;
}

/** Trang ngoài khung chính (403, 401...) — đổi chi nhánh xong thì về trang chủ */
const NON_MODULE_SEGMENTS = new Set(['403', '401', 'login', 'document-editor']);

/**
 * Trang mở lại sau khi đổi chi nhánh (đọc quyền của user đã lưu cho chi nhánh mới):
 * ở lại mục đang mở — trang chi tiết / tạo / sửa về danh sách của mục đó (bản ghi chi nhánh cũ không mở được ở chi nhánh mới).
 * Không có quyền vào mục đó ở chi nhánh mới → "/" (DefaultRouteRedirect chọn trang đầu tiên được vào).
 */
export function getPathAfterBranchSwitch(pathname: string = window.location.pathname): string {
  const segment = pathname.split('/').find(Boolean);
  if (!segment || NON_MODULE_SEGMENTS.has(segment)) return '/';

  // Chưa có nhóm quyền nào ở chi nhánh mới → để "/" xử lý (ra 403 như cũ), kể cả trang ai đăng nhập cũng vào được
  if (!hasAnyAccessAtCurrentBranch()) return '/';

  const modulePath = `/${segment}`;
  return hasRoutePermission(modulePath, authService.getUserRoles()) ? modulePath : '/';
}

/**
 * Hỏi BE quyền/vai trò của user ở chi nhánh đích. Thành công mới lưu lựa chọn, xoá cache, báo tab khác và tải lại trang (xem getPathAfterBranchSwitch).
 * Lỗi (không có quyền ở chi nhánh đích, mất mạng...) → ném lỗi, giữ nguyên chi nhánh hiện tại.
 */
export async function switchBranch(target: string): Promise<UserInfo> {
  const user = await authService.getCurrentUserForBranch(target);
  // Xoá cache chi nhánh cũ trước khi lưu user mới (storeUserInfo phát sự kiện → giao diện vẽ lại theo chi nhánh mới)
  await clearBranchScopedCaches();
  authService.storeUserInfo(user);
  broadcastBranchSwitched();
  // Gán href (kể cả cùng đường dẫn) = tải lại toàn trang → không còn state / cache chi nhánh cũ trong bộ nhớ
  window.location.href = getPathAfterBranchSwitch();
  return user;
}
