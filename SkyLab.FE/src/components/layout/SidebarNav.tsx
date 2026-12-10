import React, { useEffect, useMemo, useState } from "react";
import { Menu, MenuProps } from "antd";
import Icon from "../common/Icon";
import { STORAGE_KEYS } from "../../constants";

type MenuItem = Required<MenuProps>["items"][number];

export interface SidebarNavItem {
  key: string;
  icon: React.ReactNode;
  label: React.ReactNode;
  onClick?: () => void;
}

export interface SidebarNavGroup {
  key: string;
  label: React.ReactNode;
  children?: SidebarNavItem[];
}

export interface SidebarNavProps {
  groups: SidebarNavGroup[];
  selectedKey: string;
  /** Dải icon: bỏ accordion, chỉ còn ô icon (tên ở tooltip) */
  collapsed: boolean;
}

/** Chấm màu từng nhóm (theo key nhóm), nhóm lạ dùng màu chữ phụ */
const GROUP_COLORS: Record<string, string> = {
  overview: "var(--sky-600)",
  lab: "var(--chart-green)",
  management: "var(--chart-ochre)",
  admin: "var(--n-600)",
};

const toMenuItems = (items: SidebarNavItem[] = []): MenuItem[] =>
  items.map((item) => ({
    key: item.key,
    icon: item.icon,
    label: item.label,
    onClick: item.onClick,
  }));

const readStoredOpenKeys = (): string[] | null => {
  try {
    const raw = localStorage.getItem(STORAGE_KEYS.SIDEBAR_OPEN_GROUPS);
    const parsed = raw ? JSON.parse(raw) : null;
    return Array.isArray(parsed) ? parsed.filter((k) => typeof k === "string") : null;
  } catch {
    return null;
  }
};

/**
 * Menu dọc dạng accordion: mỗi nhóm đóng/mở riêng (nhiều nhóm mở cùng lúc được),
 * nhóm chứa trang hiện tại luôn được mở ra khi điều hướng tới.
 */
const SidebarNav: React.FC<SidebarNavProps> = ({ groups, selectedKey, collapsed }) => {
  const activeGroupKey = useMemo(
    () => groups.find((g) => g.children?.some((c) => c.key === selectedKey))?.key,
    [groups, selectedKey]
  );

  const [openKeys, setOpenKeys] = useState<string[]>(
    () => readStoredOpenKeys() ?? (activeGroupKey ? [activeGroupKey] : [])
  );

  // Đi tới trang thuộc nhóm đang đóng → mở nhóm đó
  useEffect(() => {
    if (!activeGroupKey) return;
    setOpenKeys((prev) => (prev.includes(activeGroupKey) ? prev : [...prev, activeGroupKey]));
  }, [activeGroupKey]);

  useEffect(() => {
    localStorage.setItem(STORAGE_KEYS.SIDEBAR_OPEN_GROUPS, JSON.stringify(openKeys));
  }, [openKeys]);

  const visibleOpenCount = groups.filter((g) => openKeys.includes(g.key)).length;
  const allOpen = groups.length > 0 && visibleOpenCount === groups.length;

  const toggleGroup = (key: string) =>
    setOpenKeys((prev) => (prev.includes(key) ? prev.filter((k) => k !== key) : [...prev, key]));

  const toggleAll = () =>
    setOpenKeys(allOpen ? (activeGroupKey ? [activeGroupKey] : []) : groups.map((g) => g.key));

  // Dải icon: giữ menu phẳng như cũ (tiêu đề nhóm ẩn bằng CSS, nhóm ngăn bằng gạch)
  if (collapsed) {
    const flatItems: MenuItem[] = groups.map((group) => ({
      type: "group" as const,
      key: group.key,
      label: group.label,
      children: toMenuItems(group.children),
    }));
    return (
      <nav className="sidebar-menu-wrapper" aria-label="Menu chính">
        <Menu mode="inline" inlineCollapsed selectedKeys={[selectedKey]} items={flatItems} />
      </nav>
    );
  }

  return (
    <nav className="sidebar-menu-wrapper sidebar-accordion" aria-label="Menu chính">
      <div className="sidebar-accordion-bar">
        <span>
          Đang mở {visibleOpenCount}/{groups.length} nhóm
        </span>
        <button type="button" className="sidebar-accordion-toggle-all" onClick={toggleAll}>
          {allOpen ? "Thu gọn" : "Mở tất cả"}
        </button>
      </div>

      {groups.map((group) => {
        const open = openKeys.includes(group.key);
        const color = GROUP_COLORS[group.key] ?? "var(--text-muted)";
        const bodyId = `sidebar-group-${group.key}`;
        return (
          <section
            key={group.key}
            className={`sidebar-group${open ? " open" : ""}`}
            style={{ "--group-color": color } as React.CSSProperties}
          >
            <button
              type="button"
              className="sidebar-group-header"
              aria-expanded={open}
              aria-controls={bodyId}
              onClick={() => toggleGroup(group.key)}
            >
              <Icon name="chevron-right" className="sidebar-group-chevron" />
              <span className="sidebar-group-dot" />
              <span className="sidebar-group-label">{group.label}</span>
            </button>
            <div id={bodyId} className="sidebar-group-body" hidden={!open}>
              <Menu mode="inline" selectedKeys={[selectedKey]} items={toMenuItems(group.children)} />
            </div>
          </section>
        );
      })}
    </nav>
  );
};

export default SidebarNav;
