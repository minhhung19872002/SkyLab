import { useCallback, useEffect, useState } from "react";
import { STORAGE_KEYS } from "../constants";

/** Kiểu menu chính: "side" = menu dọc bên trái (mặc định, theo BA), "top" = menu ngang trên header */
export type NavMode = "side" | "top";

export const DEFAULT_NAV_MODE: NavMode = "side";

/** < 768px: cả 2 kiểu đều dùng nút ☰ mở ngăn kéo menu */
export const MOBILE_QUERY = "(max-width: 767px)";
/** 768–1279px: menu dọc thu thành dải icon, bấm nút để mở nổi đè lên nội dung */
export const RAIL_QUERY = "(min-width: 768px) and (max-width: 1279px)";

const readStorage = (key: string): string | null => {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
};

const writeStorage = (key: string, value: string) => {
  try {
    localStorage.setItem(key, value);
  } catch {
    // Trình duyệt chặn storage → chỉ mất ghi nhớ, không ảnh hưởng chức năng
  }
};

const matches = (query: string) =>
  typeof window !== "undefined" && !!window.matchMedia?.(query).matches;

export const useMediaQuery = (query: string): boolean => {
  const [isMatch, setIsMatch] = useState<boolean>(() => matches(query));

  useEffect(() => {
    const mql = window.matchMedia?.(query);
    if (!mql) return;
    setIsMatch(mql.matches);
    const onChange = (e: MediaQueryListEvent) => setIsMatch(e.matches);
    mql.addEventListener("change", onChange);
    return () => mql.removeEventListener("change", onChange);
  }, [query]);

  return isMatch;
};

const readNavMode = (): NavMode => {
  const stored = readStorage(STORAGE_KEYS.NAV_MODE);
  return stored === "top" || stored === "side" ? stored : DEFAULT_NAV_MODE;
};

/**
 * Bố cục menu chính (ghi nhớ theo trình duyệt):
 * - navMode: menu dọc / menu ngang
 * - Màn rộng (≥1280): menu dọc mở đủ, người dùng tự thu gọn được
 * - Màn vừa (768–1279): menu dọc là dải icon, mở ra thì nổi đè (không đẩy nội dung)
 * - Màn hẹp (<768): ngăn kéo menu
 */
export const useNavLayout = () => {
  const [navMode, setNavModeState] = useState<NavMode>(readNavMode);
  const [preferCollapsed, setPreferCollapsed] = useState<boolean>(
    () => readStorage(STORAGE_KEYS.SIDEBAR_COLLAPSED) === "1",
  );
  const [overlayOpen, setOverlayOpen] = useState(false);
  const isMobile = useMediaQuery(MOBILE_QUERY);
  const isRail = useMediaQuery(RAIL_QUERY);

  // Rời màn vừa → đóng bảng menu đang nổi
  useEffect(() => {
    if (!isRail) setOverlayOpen(false);
  }, [isRail]);

  const setNavMode = useCallback((mode: NavMode) => {
    setNavModeState(mode);
    writeStorage(STORAGE_KEYS.NAV_MODE, mode);
  }, []);

  const toggleSidebar = useCallback(() => {
    if (isRail) {
      setOverlayOpen((open) => !open);
      return;
    }
    setPreferCollapsed((prev) => {
      writeStorage(STORAGE_KEYS.SIDEBAR_COLLAPSED, prev ? "0" : "1");
      return !prev;
    });
  }, [isRail]);

  const closeOverlay = useCallback(() => setOverlayOpen(false), []);

  const showSidebar = navMode === "side" && !isMobile;
  const collapsed = isRail ? !overlayOpen : preferCollapsed;

  return {
    navMode,
    setNavMode,
    isMobile,
    showSidebar,
    collapsed,
    /** Màn vừa + đang mở: menu nổi đè lên nội dung */
    overlay: showSidebar && isRail && overlayOpen,
    toggleSidebar,
    closeOverlay,
  };
};
