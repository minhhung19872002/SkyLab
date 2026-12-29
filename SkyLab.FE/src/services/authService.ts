import { api, BACKGROUND_REQUEST } from './api';
import { STORAGE_KEYS } from '../constants';
import { OFFLINE_ENABLED } from '../config/features';
import { VIRTUAL_PERMISSIONS } from '../constants/permissionMapping';
import {
  BRANCH_HEADER,
  BranchSummary,
  clearStoredBranch,
  getLastBranchFor,
  getStoredBranch,
  needsConcreteBranch,
  pickConcreteBranch,
  notifyUserInfoUpdated,
  syncStoredBranchFromUser,
} from './branchContext';

const AUTH_URL = '/api/v1/auth';

/** Cache cờ "là người hỗ trợ" (useSupporterStatus) — thuộc phiên đăng nhập, không được dùng lại cho user khác */
const SUPPORTER_CACHE_KEY = 'user_is_supporter';

/** Key gốc mốc hiện 4 popup nhắc việc — key thật có hậu tố ":{userId}:{chi nhánh}" (useReminderPopup) */
const REMINDER_LAST_SHOWN_KEYS = [
  STORAGE_KEYS.WORK_REMINDER_LAST_SHOWN,
  STORAGE_KEYS.LAB_TECH_MANAGER_REMINDER_LAST_SHOWN,
  STORAGE_KEYS.LAB_TECHNICIAN_REMINDER_LAST_SHOWN,
  STORAGE_KEYS.QUALITY_MANAGER_REMINDER_LAST_SHOWN,
];

/** Xoá mốc hiện popup nhắc việc của mọi tài khoản / chi nhánh (kể cả key cũ không hậu tố) */
const clearReminderLastShown = (): void => {
  const keys: string[] = [];
  for (let i = 0; i < localStorage.length; i++) {
    const key = localStorage.key(i);
    if (key && REMINDER_LAST_SHOWN_KEYS.some((base) => key === base || key.startsWith(`${base}:`))) {
      keys.push(key);
    }
  }
  keys.forEach((key) => localStorage.removeItem(key));
};

/** Lần cuối tab này nhận user (roles/permissions) mới từ BE — để không gọi lại current-user dồn dập */
let lastUserSyncAt = 0;
/** Lời gọi lấy lại user đang chạy (gộp các lời gọi trùng nhau) */
let userRefreshInFlight: Promise<UserInfo | null> | null = null;

/**
 * Cached credentials structure for offline login
 */
interface OfflineCredentials {
  userNameOrEmail: string;
  passwordHash: string; // Hash of the password
  hashMethod: 'sha256' | 'simple'; // Which hash method was used
  accessToken: string;
  refreshToken: string;
  user: UserInfo;
  cachedAt: string; // ISO timestamp
}

/**
 * Simple hash function as fallback when Web Crypto API is not available
 * Uses a basic string hashing algorithm (djb2 variant with multiple passes)
 * Note: This is less secure than SHA-256 but works in all contexts
 */
function simpleHash(str: string): string {
  let hash1 = 5381;
  let hash2 = 52711;

  for (let i = 0; i < str.length; i++) {
    const char = str.charCodeAt(i);
    hash1 = ((hash1 << 5) + hash1) ^ char;
    hash2 = ((hash2 << 5) + hash2) ^ char;
  }

  // Combine hashes and convert to hex string
  const combined = (hash1 >>> 0).toString(16).padStart(8, '0') +
                   (hash2 >>> 0).toString(16).padStart(8, '0');

  // Additional passes for more entropy
  let result = combined;
  for (let i = 0; i < 3; i++) {
    let h = 0;
    for (let j = 0; j < result.length; j++) {
      h = ((h << 5) - h) + result.charCodeAt(j);
      h = h & h;
    }
    result = (h >>> 0).toString(16).padStart(8, '0') + result;
  }

  return result.slice(0, 64); // Return 64 char hash similar to SHA-256
}

/**
 * Hash a password using SHA-256 (Web Crypto API) with fallback
 * Web Crypto API requires secure context (HTTPS or localhost)
 * Returns both the hash and the method used for consistent validation
 */
async function hashPassword(password: string): Promise<{ hash: string; method: 'sha256' | 'simple' }> {
  // Check if Web Crypto API is available (requires secure context)
  if (typeof crypto !== 'undefined' && crypto.subtle) {
    try {
      const encoder = new TextEncoder();
      const data = encoder.encode(password);
      const hashBuffer = await crypto.subtle.digest('SHA-256', data);
      const hashArray = Array.from(new Uint8Array(hashBuffer));
      const hash = hashArray.map(b => b.toString(16).padStart(2, '0')).join('');
      return { hash, method: 'sha256' };
    } catch (error) {
      console.warn('Web Crypto API failed, using fallback hash:', error);
    }
  } else {
    console.warn('Web Crypto API not available (requires HTTPS), using fallback hash');
  }

  // Fallback to simple hash
  return { hash: simpleHash(password), method: 'simple' };
}

/**
 * Hash a password using a specific method (for validation against cached credentials)
 */
async function hashPasswordWithMethod(password: string, method: 'sha256' | 'simple'): Promise<string> {
  if (method === 'sha256') {
    // Try SHA-256, but fall back to simple if not available
    if (typeof crypto !== 'undefined' && crypto.subtle) {
      try {
        const encoder = new TextEncoder();
        const data = encoder.encode(password);
        const hashBuffer = await crypto.subtle.digest('SHA-256', data);
        const hashArray = Array.from(new Uint8Array(hashBuffer));
        return hashArray.map(b => b.toString(16).padStart(2, '0')).join('');
      } catch (error) {
        console.warn('Web Crypto API failed during validation:', error);
        // Can't validate SHA-256 hash without crypto API
        throw new Error('CRYPTO_UNAVAILABLE');
      }
    } else {
      throw new Error('CRYPTO_UNAVAILABLE');
    }
  }

  // Simple hash method
  return simpleHash(password);
}

/**
 * Cache credentials for offline login after successful online login
 */
async function cacheCredentialsForOffline(
  userNameOrEmail: string,
  password: string,
  accessToken: string,
  refreshToken: string,
  user: UserInfo
): Promise<void> {
  if (!OFFLINE_ENABLED) return;
  try {
    const { hash: passwordHash, method: hashMethod } = await hashPassword(password);
    const credentials: OfflineCredentials = {
      userNameOrEmail: userNameOrEmail.toLowerCase(), // Normalize for comparison
      passwordHash,
      hashMethod,
      accessToken,
      refreshToken,
      user,
      cachedAt: new Date().toISOString(),
    };
    localStorage.setItem(STORAGE_KEYS.OFFLINE_AUTH_CREDENTIALS, JSON.stringify(credentials));
    console.log('[Offline Auth] Credentials cached successfully using', hashMethod, 'hash method');
  } catch (error) {
    console.error('[Offline Auth] Failed to cache credentials:', error);
  }
}

/**
 * Get cached offline credentials
 */
function getOfflineCredentials(): OfflineCredentials | null {
  // Tắt offline: không cho đăng nhập offline + xoá bản lưu cũ (token, hash mật khẩu) còn trên máy
  if (!OFFLINE_ENABLED) {
    localStorage.removeItem(STORAGE_KEYS.OFFLINE_AUTH_CREDENTIALS);
    return null;
  }
  try {
    const stored = localStorage.getItem(STORAGE_KEYS.OFFLINE_AUTH_CREDENTIALS);
    if (!stored) return null;
    return JSON.parse(stored) as OfflineCredentials;
  } catch {
    return null;
  }
}

/**
 * Validate credentials offline against cached credentials
 */
async function validateOfflineCredentials(
  userNameOrEmail: string,
  password: string
): Promise<OfflineCredentials | null> {
  const cached = getOfflineCredentials();
  if (!cached) {
    console.log('[Offline Auth] No cached credentials found');
    return null;
  }

  // Check if username matches (case-insensitive)
  if (cached.userNameOrEmail !== userNameOrEmail.toLowerCase()) {
    console.log('[Offline Auth] Username does not match cached credentials');
    return null;
  }

  // Verify password hash using the same method that was used to cache
  const hashMethod = cached.hashMethod || 'simple'; // Default to simple for old cached data
  try {
    const passwordHash = await hashPasswordWithMethod(password, hashMethod);
    if (cached.passwordHash !== passwordHash) {
      console.log('[Offline Auth] Password hash does not match');
      return null;
    }
  } catch (error) {
    // If crypto is unavailable and the cached hash was SHA-256, we can't validate
    if ((error as Error).message === 'CRYPTO_UNAVAILABLE') {
      console.warn('[Offline Auth] Cannot validate SHA-256 hash without crypto API. User needs to re-login online.');
      return null;
    }
    throw error;
  }

  console.log('[Offline Auth] Credentials validated successfully');
  return cached;
}

export interface LoginRequest {
  userNameOrEmail: string;
  password: string;
  rememberMe?: boolean;
  /** Chi nhánh dùng lần trước (guid hoặc "all"); BE bỏ qua nếu không còn hợp lệ */
  branchId?: string;
}

export interface LoginResponse {
  success: boolean;
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
  tokenType: string;
  errorMessage?: string | null;
  user: UserInfo;
}

export interface UserInfo {
  id: string;
  userName: string;
  email: string;
  name?: string;
  surname?: string;
  fullName: string;
  phoneNumber?: string;
  isActive: boolean;
  emailConfirmed?: boolean;
  phoneNumberConfirmed?: boolean;
  tenantId?: string | null;
  departmentId?: string;
  departmentName?: string;
  position?: string;
  userRole?: number;
  /** Nhóm quyền / quyền tính theo chi nhánh đang chọn */
  roles: string[];
  permissions: string[];
  /** Các chi nhánh user được phân công (rỗng nếu chỉ có dòng "Tất cả chi nhánh") */
  branches?: BranchSummary[];
  /** Được chọn "Tất cả chi nhánh" ở header */
  canViewAllBranches?: boolean;
  /** Quản trị toàn hệ thống (thấy nhóm "Toàn hệ thống", gán được role admin) */
  isSystemAdmin?: boolean;
  /** Chi nhánh BE đang áp dụng (null khi xem tất cả hoặc chưa được phân công) */
  currentBranchId?: string | null;
  isAllBranches?: boolean;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export const authService = {
  // Login
  login: async (credentials: LoginRequest): Promise<LoginResponse> => {
    // Bỏ chi nhánh + cờ người hỗ trợ của phiên cũ (có thể của user khác) trước khi đăng nhập
    clearStoredBranch();
    localStorage.removeItem(SUPPORTER_CACHE_KEY);
    const lastBranch = getLastBranchFor(credentials.userNameOrEmail);
    const response = await api.post<LoginResponse>(`${AUTH_URL}/login`, {
      ...credentials,
      ...(lastBranch ? { branchId: lastBranch } : {}),
    });

    // response.data is already unwrapped by axios interceptor
    const data = response.data;

    // Store tokens - check both possible response structures
    const accessToken = data.accessToken;
    const refreshToken = data.refreshToken;

    if (accessToken) {
      localStorage.setItem(STORAGE_KEYS.ACCESS_TOKEN, accessToken);
    }
    if (refreshToken) {
      localStorage.setItem(STORAGE_KEYS.REFRESH_TOKEN, refreshToken);
    }

    // Chế độ "Tất cả chi nhánh" đang tắt mà BE vẫn mặc định cho admin vào đó → lấy user theo 1 chi nhánh cụ thể
    if (data.success && accessToken && data.user && needsConcreteBranch(data.user)) {
      const target = pickConcreteBranch(data.user);
      if (target) {
        try {
          data.user = await authService.getCurrentUserForBranch(target);
        } catch (error) {
          // Giữ user của BE; MainLayout (useBranchSwitch) sẽ thử chuyển lại khi vào trang
          console.warn('[auth] Không chuyển được sang chi nhánh cụ thể khi đăng nhập', error);
        }
      }
    }

    // Cache credentials for offline login on successful login
    if (data.success && accessToken && refreshToken && data.user) {
      await cacheCredentialsForOffline(
        credentials.userNameOrEmail,
        credentials.password,
        accessToken,
        refreshToken,
        data.user
      );
    }

    // Chi nhánh BE chọn lúc đăng nhập (lần trước nếu còn hợp lệ, không thì mặc định của user)
    if (data.success && accessToken && data.user) {
      syncStoredBranchFromUser(data.user);
      lastUserSyncAt = Date.now(); // user vừa lấy lúc đăng nhập → không cần lấy lại ngay khi vào trang
    }

    return data;
  },

  /**
   * Login offline using cached credentials
   * Returns LoginResponse if credentials match cached data
   * Throws error if no cached credentials or credentials don't match
   */
  loginOffline: async (credentials: LoginRequest): Promise<LoginResponse> => {
    const cached = await validateOfflineCredentials(
      credentials.userNameOrEmail,
      credentials.password
    );

    if (!cached) {
      throw new Error('OFFLINE_AUTH_FAILED');
    }

    // Restore session from cached data
    localStorage.setItem(STORAGE_KEYS.ACCESS_TOKEN, cached.accessToken);
    localStorage.setItem(STORAGE_KEYS.REFRESH_TOKEN, cached.refreshToken);
    localStorage.setItem(STORAGE_KEYS.USER_INFO, JSON.stringify(cached.user));
    syncStoredBranchFromUser(cached.user);

    return {
      success: true,
      accessToken: cached.accessToken,
      refreshToken: cached.refreshToken,
      expiresIn: 0, // Unknown in offline mode
      tokenType: 'Bearer',
      user: cached.user,
    };
  },

  /**
   * Check if offline login is available (has cached credentials)
   */
  hasOfflineCredentials: (): boolean => {
    return getOfflineCredentials() !== null;
  },

  /**
   * Get the cached offline username (for display purposes)
   */
  getOfflineUsername: (): string | null => {
    const cached = getOfflineCredentials();
    return cached?.userNameOrEmail || null;
  },

  // Logout
  logout: async (): Promise<void> => {
    try {
      await api.post(`${AUTH_URL}/logout`);
    } catch {
      // Ignore errors during logout
    }
    localStorage.removeItem(STORAGE_KEYS.ACCESS_TOKEN);
    localStorage.removeItem(STORAGE_KEYS.REFRESH_TOKEN);
    localStorage.removeItem(STORAGE_KEYS.USER_INFO);
    clearStoredBranch(); // Chi nhánh đang chọn thuộc phiên này
    localStorage.removeItem(STORAGE_KEYS.OFFLINE_AUTH_CREDENTIALS); // Clear cached offline credentials on logout
    clearReminderLastShown(); // Đăng nhập lại → 4 popup nhắc việc kiểm tra việc ngay
    window.location.href = '/login';
  },

  // Refresh token
  refreshToken: async (): Promise<LoginResponse> => {
    const refreshToken = localStorage.getItem(STORAGE_KEYS.REFRESH_TOKEN);
    if (!refreshToken) {
      throw new Error('No refresh token available');
    }
    const response = await api.post<LoginResponse>(`${AUTH_URL}/refresh-token`, { refreshToken });

    // Store new tokens
    if (response.data.accessToken) {
      localStorage.setItem(STORAGE_KEYS.ACCESS_TOKEN, response.data.accessToken);
    }
    if (response.data.refreshToken) {
      localStorage.setItem(STORAGE_KEYS.REFRESH_TOKEN, response.data.refreshToken);
    }

    return response.data;
  },

  // Get current user info (chạy ngầm: 403 không đẩy cả app sang /403)
  getCurrentUser: async (): Promise<UserInfo> => {
    const response = await api.get<UserInfo>(`${AUTH_URL}/current-user`, BACKGROUND_REQUEST);
    return response.data;
  },

  /**
   * Lấy user theo một chi nhánh cụ thể (guid hoặc "all") mà chưa đổi chi nhánh đang lưu.
   * Dùng để kiểm tra trước khi đổi chi nhánh: lỗi 403 ở đây không kích hoạt xử lý tự động của interceptor.
   */
  getCurrentUserForBranch: async (branch: string): Promise<UserInfo> => {
    const response = await api.get<UserInfo>(`${AUTH_URL}/current-user`, {
      headers: { [BRANCH_HEADER]: branch },
    });
    return response.data;
  },

  /** Lưu user mới (roles/permissions theo chi nhánh) + chi nhánh BE áp dụng, kể cả bản lưu cho đăng nhập offline */
  storeUserInfo: (user: UserInfo): void => {
    lastUserSyncAt = Date.now();
    localStorage.setItem(STORAGE_KEYS.USER_INFO, JSON.stringify(user));
    syncStoredBranchFromUser(user);
    const cached = getOfflineCredentials();
    if (cached) {
      localStorage.setItem(
        STORAGE_KEYS.OFFLINE_AUTH_CREDENTIALS,
        JSON.stringify({ ...cached, user })
      );
    }
    notifyUserInfoUpdated();
  },

  /**
   * Lấy lại user từ BE (theo chi nhánh đang chọn) và lưu; lỗi thì giữ nguyên bản cũ.
   * Bỏ kết quả nếu trong lúc chờ đã đổi chi nhánh / đăng xuất / đổi tài khoản, để không ghi đè user mới hơn.
   */
  refreshUserInfo: async (): Promise<UserInfo | null> => {
    const branchAtStart = getStoredBranch();
    const userIdAtStart = authService.getUserInfo()?.id;
    try {
      const user = await authService.getCurrentUser();
      const changedMeanwhile =
        !authService.isAuthenticated() ||
        getStoredBranch() !== branchAtStart ||
        authService.getUserInfo()?.id !== userIdAtStart ||
        (userIdAtStart !== undefined && user?.id !== userIdAtStart);
      if (changedMeanwhile || !user) return null;
      if (JSON.stringify(user) === localStorage.getItem(STORAGE_KEYS.USER_INFO)) {
        // Không có gì đổi → khỏi phát sự kiện (tránh vẽ lại cả layout mỗi lần quay lại tab)
        lastUserSyncAt = Date.now();
        return user;
      }
      authService.storeUserInfo(user);
      return user;
    } catch (error) {
      console.warn('[auth] Không lấy lại được thông tin người dùng', error);
      return null;
    }
  },

  /**
   * Lấy lại user nếu bản trên máy đã cũ hơn maxAgeMs (vào app / quay lại tab), để menu & quyền
   * theo kịp thay đổi phân quyền mà không phải đăng nhập lại. Offline / chưa đăng nhập thì bỏ qua;
   * đang có lời gọi chạy thì dùng chung, không gọi thêm.
   */
  refreshUserInfoIfStale: (maxAgeMs: number): Promise<UserInfo | null> => {
    if (userRefreshInFlight) return userRefreshInFlight;
    if (!authService.isAuthenticated() || !navigator.onLine) return Promise.resolve(null);
    if (Date.now() - lastUserSyncAt < maxAgeMs) return Promise.resolve(null);

    userRefreshInFlight = authService.refreshUserInfo().finally(() => {
      userRefreshInFlight = null;
    });
    return userRefreshInFlight;
  },

  // Change password
  changePassword: async (data: ChangePasswordRequest): Promise<void> => {
    await api.post(`${AUTH_URL}/change-password`, data);
  },

  // Check if user is authenticated
  isAuthenticated: (): boolean => {
    return !!localStorage.getItem(STORAGE_KEYS.ACCESS_TOKEN);
  },

  // Get stored token
  getToken: (): string | null => {
    return localStorage.getItem(STORAGE_KEYS.ACCESS_TOKEN);
  },

  // Get refresh token
  getRefreshToken: (): string | null => {
    return localStorage.getItem(STORAGE_KEYS.REFRESH_TOKEN);
  },

  // Get stored user info
  getUserInfo: (): UserInfo | null => {
    const stored = localStorage.getItem(STORAGE_KEYS.USER_INFO);
    if (!stored) return null;
    try {
      return JSON.parse(stored) as UserInfo;
    } catch {
      return null;
    }
  },

  // Get user permissions from stored user info
  getUserPermissions: (): string[] => {
    const userInfo = authService.getUserInfo();
    return userInfo?.permissions || [];
  },

  // Get user roles from stored user info
  getUserRoles: (): string[] => {
    const userInfo = authService.getUserInfo();
    return userInfo?.roles || [];
  },

  // Check if user has a specific permission
  hasPermission: (permissionName: string): boolean => {
    const permissions = authService.getUserPermissions();
    // Admin có tất cả quyền
    if (permissions.includes('Role:admin')) {
      return true;
    }
    return permissions.includes(permissionName);
  },

  // Check if user has ANY of the specified permissions
  hasAnyPermission: (permissionNames: string[]): boolean => {
    if (!permissionNames || permissionNames.length === 0) {
      return true;
    }
    // Virtual permission: any authenticated user passes (no backend grant needed)
    if (permissionNames.includes(VIRTUAL_PERMISSIONS.AnyAuthenticated)) {
      return authService.isAuthenticated();
    }
    const permissions = authService.getUserPermissions();
    // Admin có tất cả quyền
    if (permissions.includes('Role:admin')) {
      return true;
    }
    return permissionNames.some(name => permissions.includes(name));
  },

  // Check if user has ALL of the specified permissions
  hasAllPermissions: (permissionNames: string[]): boolean => {
    if (!permissionNames || permissionNames.length === 0) {
      return true;
    }
    const permissions = authService.getUserPermissions();
    // Admin có tất cả quyền
    if (permissions.includes('Role:admin')) {
      return true;
    }
    return permissionNames.every(name => permissions.includes(name));
  },

  // Check if user is admin
  isAdmin: (): boolean => {
    const roles = authService.getUserRoles();
    return roles.includes('admin');
  },
};

export default authService;
