import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import dayjs from "dayjs";
import WorkPanelView from "./WorkPanelView";
import {
  WorkItemView,
  WorkPanelTab,
  WorkPriorityFilter,
  buildSections,
  countByPriority,
  matchesSearch,
  normalizeSearchText,
  toWorkItemView,
} from "./utils";
import { useWorkPanelItems } from "../../hooks/useWorkPanelItems";
import { useWorkPanelDrag } from "../../hooks/useWorkPanelDrag";
import {
  DEFAULT_WORK_PANEL_ENABLED,
  getWorkPanelEnabled,
  onWorkPanelEnabledChange,
  peekWorkPanelEnabled,
} from "../../hooks/workPanelSetting";

/**
 * Container khung nổi "Việc cần làm" (góc phải dưới, mọi trang trong MainLayout).
 * Bật/tắt ở Cài đặt → Thông báo; độc lập với 4 popup nhắc việc.
 */

const UI_STORAGE_KEY = "workPanel.ui";
// Đọc lại công tắc khi quay lại tab (đổi ở tab / máy khác), giãn cách để không gọi API dồn dập
const SETTING_RECHECK_MS = 60 * 1000;

interface StoredUi {
  open: boolean;
  pinned: boolean;
  largeText: boolean;
}

const readStoredUi = (): StoredUi => {
  try {
    const parsed = JSON.parse(localStorage.getItem(UI_STORAGE_KEY) ?? "{}");
    const pinned = parsed?.pinned === true;
    // Chưa ghim thì bấm ra ngoài là thu gọn → tải lại trang cũng bắt đầu ở dạng thu gọn
    return { pinned, open: pinned && parsed?.open === true, largeText: parsed?.largeText === true };
  } catch {
    return { open: false, pinned: false, largeText: false };
  }
};

const isModifiedClick = (event: React.MouseEvent) =>
  event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey;

const WorkPanel: React.FC = () => {
  const navigate = useNavigate();
  const location = useLocation();

  const [enabled, setEnabled] = useState<boolean>(() => peekWorkPanelEnabled() ?? false);
  const [ui, setUi] = useState<StoredUi>(readStoredUi);
  const [tab, setTab] = useState<WorkPanelTab>("type");
  const [priorityFilter, setPriorityFilter] = useState<WorkPriorityFilter>("all");
  const [search, setSearch] = useState("");
  const [collapsedKeys, setCollapsedKeys] = useState<ReadonlySet<string>>(() => new Set());
  const panelRef = useRef<HTMLDivElement>(null);

  const { items, hasSources, loading, loadError, lastUpdated, refresh } = useWorkPanelItems(
    enabled,
    ui.open,
    location.pathname
  );

  const dragHandlers = useWorkPanelDrag(panelRef, enabled && hasSources);

  // Công tắc ở Cài đặt: đọc khi vào app, nghe khi lưu Cài đặt, đọc lại khi quay lại tab
  useEffect(() => {
    let disposed = false;
    let lastCheck = Date.now();
    const sync = (refreshFromApi: boolean) => {
      void getWorkPanelEnabled(refreshFromApi).then((value) => {
        if (!disposed) setEnabled(value);
      });
    };
    sync(false);

    const unsubscribe = onWorkPanelEnabledChange(() => {
      setEnabled(peekWorkPanelEnabled() ?? DEFAULT_WORK_PANEL_ENABLED);
    });
    const onVisible = () => {
      if (document.visibilityState !== "visible" || Date.now() - lastCheck < SETTING_RECHECK_MS) return;
      lastCheck = Date.now();
      sync(true);
    };
    document.addEventListener("visibilitychange", onVisible);

    return () => {
      disposed = true;
      unsubscribe();
      document.removeEventListener("visibilitychange", onVisible);
    };
  }, []);

  useEffect(() => {
    try {
      localStorage.setItem(UI_STORAGE_KEY, JSON.stringify(ui));
    } catch {
      // localStorage đầy / bị chặn: bỏ qua, chỉ mất ghi nhớ trạng thái
    }
  }, [ui]);

  const setOpen = useCallback((open: boolean) => setUi((prev) => (prev.open === open ? prev : { ...prev, open })), []);
  const handleOpen = useCallback(() => setOpen(true), [setOpen]);
  const handleCollapse = useCallback(() => setOpen(false), [setOpen]);
  const handleTogglePinned = useCallback(() => setUi((prev) => ({ ...prev, pinned: !prev.pinned })), []);
  const handleToggleLargeText = useCallback(() => setUi((prev) => ({ ...prev, largeText: !prev.largeText })), []);

  // Chưa ghim: bấm ra ngoài khung → thu gọn
  useEffect(() => {
    if (!ui.open || ui.pinned) return;
    const onPointerDown = (event: PointerEvent) => {
      const target = event.target as Node | null;
      if (target && panelRef.current?.contains(target)) return;
      setOpen(false);
    };
    document.addEventListener("pointerdown", onPointerDown, true);
    return () => document.removeEventListener("pointerdown", onPointerDown, true);
  }, [ui.open, ui.pinned, setOpen]);

  const handleToggleSection = useCallback((key: string) => {
    setCollapsedKeys((prev) => {
      const next = new Set(prev);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }, []);

  const pinnedRef = useRef(ui.pinned);
  pinnedRef.current = ui.pinned;
  // Bấm thường → chuyển trang trong tab hiện tại; Ctrl/Shift/chuột giữa → để trình duyệt mở tab mới
  const handleItemClick = useCallback(
    (event: React.MouseEvent<HTMLAnchorElement>, item: WorkItemView) => {
      if (isModifiedClick(event)) return;
      event.preventDefault();
      navigate(item.link);
      if (!pinnedRef.current) setOpen(false);
    },
    [navigate, setOpen]
  );

  // "Hôm nay" tính theo lúc tải dữ liệu (làm mới tối đa 2 phút / lần khi tab đang mở)
  const views = useMemo(() => {
    const now = lastUpdated ? dayjs(lastUpdated) : dayjs();
    return items.map((item) => toWorkItemView(item, now));
  }, [items, lastUpdated]);

  const urgentCount = useMemo(() => views.filter((item) => item.priority === "urgent").length, [views]);

  const searched = useMemo(() => {
    const query = normalizeSearchText(search);
    return query ? views.filter((item) => matchesSearch(item, query)) : views;
  }, [views, search]);

  const counts = useMemo(() => countByPriority(searched), [searched]);

  const sections = useMemo(() => {
    const filtered =
      priorityFilter === "all" ? searched : searched.filter((item) => item.priority === priorityFilter);
    return buildSections(filtered, tab);
  }, [searched, priorityFilter, tab]);

  if (!enabled || !hasSources) return null;

  return (
    <WorkPanelView
      open={ui.open}
      total={views.length}
      urgentCount={urgentCount}
      largeText={ui.largeText}
      panelRef={panelRef}
      onOpen={handleOpen}
      dragHandlers={dragHandlers}
      header={{
        total: views.length,
        lastUpdated,
        loading,
        loadError,
        pinned: ui.pinned,
        largeText: ui.largeText,
        onRefresh: refresh,
        onToggleLargeText: handleToggleLargeText,
        onTogglePinned: handleTogglePinned,
        onCollapse: handleCollapse,
      }}
      toolbar={{
        tab,
        priorityFilter,
        counts,
        search,
        onTabChange: setTab,
        onPriorityFilterChange: setPriorityFilter,
        onSearchChange: setSearch,
      }}
      list={{
        sections,
        tab,
        collapsedKeys,
        initialLoading: loading && lastUpdated === null && views.length === 0,
        filteredOut: views.length > 0,
        onToggleSection: handleToggleSection,
        onItemClick: handleItemClick,
      }}
    />
  );
};

export default WorkPanel;
