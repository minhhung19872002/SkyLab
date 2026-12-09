import { useCallback, useEffect, useState } from "react";
import { ALL_CATEGORY_GROUP_IDS, getCategoryGroupId } from "../constants/categoryGroups";

const STATS_OPEN_KEY = "masterData.statsOpen";
const SIDEBAR_PREF_KEY = "masterData.sidebarOpen";
const GROUPS_OPEN_KEY = "masterData.sidebarGroupsOpen";
/** Từ độ rộng này sidebar mới đứng cố định bên trái; hẹp hơn → dải icon nhóm */
const WIDE_QUERY = "(min-width: 1360px)";

const readJson = <T>(key: string, fallback: T): T => {
  try {
    const raw = localStorage.getItem(key);
    return raw === null ? fallback : (JSON.parse(raw) as T);
  } catch {
    return fallback;
  }
};

const writeJson = (key: string, value: unknown) => {
  try {
    localStorage.setItem(key, JSON.stringify(value));
  } catch {
    // Bỏ qua: trình duyệt chặn storage thì chỉ mất ghi nhớ, không ảnh hưởng chức năng
  }
};

const matchWide = () => typeof window !== "undefined" && !!window.matchMedia?.(WIDE_QUERY).matches;

const allGroups = (open: boolean) => Object.fromEntries(ALL_CATEGORY_GROUP_IDS.map((id) => [id, open]));

/** State UI của thanh danh mục bên trái + khối thống kê (ghi nhớ theo trình duyệt). */
export const useMasterDataSidebar = (activeKey: string) => {
  const [filterText, setFilterText] = useState("");
  const [statsOpen, setStatsOpen] = useState<boolean>(() => readJson<boolean>(STATS_OPEN_KEY, false));
  // Người dùng muốn sidebar mở (chỉ có tác dụng khi màn rộng)
  const [preferOpen, setPreferOpen] = useState<boolean>(() => readJson<boolean>(SIDEBAR_PREF_KEY, true));
  const [isWide, setIsWide] = useState<boolean>(matchWide);
  const [openGroups, setOpenGroups] = useState<Record<string, boolean>>(() =>
    readJson<Record<string, boolean>>(GROUPS_OPEN_KEY, {}),
  );
  /** Màn hẹp: bảng danh mục đầy đủ nổi đè lên nội dung */
  const [overlayOpen, setOverlayOpen] = useState(false);
  /** Dải icon: nhóm đang bung danh sách bên phải */
  const [flyGroup, setFlyGroup] = useState<string | null>(null);

  useEffect(() => {
    const mql = window.matchMedia?.(WIDE_QUERY);
    if (!mql) return;
    const onChange = (e: MediaQueryListEvent) => setIsWide(e.matches);
    mql.addEventListener("change", onChange);
    return () => mql.removeEventListener("change", onChange);
  }, []);

  const saveOpenGroups = useCallback((updater: (prev: Record<string, boolean>) => Record<string, boolean>) => {
    setOpenGroups((prev) => {
      const next = updater(prev);
      writeJson(GROUPS_OPEN_KEY, next);
      return next;
    });
  }, []);

  // Đổi danh mục đang xem (kể cả từ ?tab=) → mở sẵn nhóm chứa nó
  useEffect(() => {
    if (!activeKey) return;
    const groupId = getCategoryGroupId(activeKey);
    saveOpenGroups((prev) => (prev[groupId] ? prev : { ...prev, [groupId]: true }));
  }, [activeKey, saveOpenGroups]);

  const savePreferOpen = useCallback((open: boolean) => {
    setPreferOpen(open);
    writeJson(SIDEBAR_PREF_KEY, open);
  }, []);

  const inline = isWide && preferOpen;

  const closeFloating = useCallback(() => {
    setOverlayOpen(false);
    setFlyGroup(null);
  }, []);

  /** Nút « : màn rộng → thu thành dải icon; màn hẹp → đóng bảng nổi */
  const collapse = useCallback(() => {
    if (isWide) savePreferOpen(false);
    closeFloating();
  }, [isWide, savePreferOpen, closeFloating]);

  /** Nút » trên dải icon: màn rộng → mở cố định; màn hẹp → bảng nổi */
  const expand = useCallback(() => {
    setFlyGroup(null);
    if (isWide) {
      savePreferOpen(true);
      setOverlayOpen(false);
    } else {
      setOverlayOpen(true);
    }
  }, [isWide, savePreferOpen]);

  const toggleFlyGroup = useCallback((groupId: string) => {
    setOverlayOpen(false);
    setFlyGroup((prev) => (prev === groupId ? null : groupId));
  }, []);

  const toggleGroup = useCallback(
    (groupId: string) => saveOpenGroups((prev) => ({ ...prev, [groupId]: !prev[groupId] })),
    [saveOpenGroups],
  );

  const expandAllGroups = useCallback(() => saveOpenGroups(() => allGroups(true)), [saveOpenGroups]);
  const collapseAllGroups = useCallback(() => saveOpenGroups(() => allGroups(false)), [saveOpenGroups]);

  const toggleStats = useCallback(() => {
    setStatsOpen((prev) => {
      writeJson(STATS_OPEN_KEY, !prev);
      return !prev;
    });
  }, []);

  return {
    filterText,
    setFilterText,
    statsOpen,
    toggleStats,
    rail: !inline,
    overlayOpen: !inline && overlayOpen,
    flyGroup: inline ? null : flyGroup,
    openGroups,
    toggleGroup,
    expandAllGroups,
    collapseAllGroups,
    collapse,
    expand,
    toggleFlyGroup,
    closeFloating,
  };
};
