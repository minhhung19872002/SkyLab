import React from "react";
import {
  CATEGORY_GROUPS,
  OTHER_CATEGORY_GROUP,
  type CategoryGroup,
} from "../constants/categoryGroups";

export interface SidebarCategory {
  key: string;
  label: string;
  /** Không truyền → không hiện số (tab tự quản dữ liệu) */
  count?: number;
}

export interface MasterDataSidebarProps {
  /** Danh mục user được xem (đã lọc quyền), kèm số bản ghi */
  categories: SidebarCategory[];
  activeKey: string;
  filterText: string;
  /** true = dải icon nhóm 72px; false = sidebar mở cố định */
  rail: boolean;
  /** Màn hẹp: bảng danh mục đầy đủ đang nổi đè lên nội dung */
  overlayOpen: boolean;
  /** Dải icon: nhóm đang bung danh sách bên phải */
  flyGroup: string | null;
  openGroups: Record<string, boolean>;
  onFilterChange: (value: string) => void;
  onSelect: (key: string) => void;
  onToggleGroup: (groupId: string) => void;
  onExpandAll: () => void;
  onCollapseAll: () => void;
  onCollapse: () => void;
  onExpand: () => void;
  onToggleFlyGroup: (groupId: string) => void;
  onCloseFloating: () => void;
}

// So khớp không dấu: "vat tu" khớp "vật tư"
const fold = (s: string) =>
  s
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase();

interface ResolvedGroup {
  group: CategoryGroup;
  items: SidebarCategory[];
}

/** Gán danh mục vào nhóm theo cấu hình; nhóm rỗng (không có quyền) bị bỏ */
const resolveGroups = (categories: SidebarCategory[]): ResolvedGroup[] => {
  const byKey = new Map(categories.map((c) => [c.key, c]));
  const grouped = new Set(CATEGORY_GROUPS.flatMap((g) => g.keys));
  const result: ResolvedGroup[] = CATEGORY_GROUPS.map((group) => ({
    group,
    items: group.keys.map((k) => byKey.get(k)).filter((c): c is SidebarCategory => !!c),
  }));
  result.push({ group: OTHER_CATEGORY_GROUP, items: categories.filter((c) => !grouped.has(c.key)) });
  return result.filter((r) => r.items.length > 0);
};

const groupVars = (g: CategoryGroup) =>
  ({ "--g-c": g.color.c, "--g-bg": g.color.bg, "--g-t": g.color.t }) as React.CSSProperties;

const Svg: React.FC<{ d: string; size?: number; strokeWidth?: number }> = ({ d, size = 16, strokeWidth = 1.8 }) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 24 24"
    fill="none"
    stroke="currentColor"
    strokeWidth={strokeWidth}
    strokeLinecap="round"
    strokeLinejoin="round"
    aria-hidden="true"
  >
    <path d={d} />
  </svg>
);

const ICON_COLLAPSE = "m11 17-5-5 5-5M18 17l-5-5 5-5";
const ICON_EXPAND = "m6 17 5-5-5-5M13 17l5-5-5-5";
const ICON_SEARCH = "m21 21-4.3-4.3M11 19a8 8 0 1 0 0-16 8 8 0 0 0 0 16z";
const ICON_CLEAR = "M18 6 6 18M6 6l12 12";
const ICON_OPEN_ALL = "m7 15 5 5 5-5M7 9l5-5 5 5";
const ICON_CLOSE_ALL = "m7 20 5-5 5 5M7 4l5 5 5-5";
const ICON_CHEVRON = "m6 9 6 6 6-6";

/** Tô vàng phần khớp bộ lọc (tên danh mục là NFC → mỗi ký tự gập thành đúng 1 ký tự) */
const Highlight: React.FC<{ text: string; query: string }> = ({ text, query }) => {
  const folded = fold(text);
  const pos = query && folded.length === text.length ? folded.indexOf(query) : -1;
  if (pos < 0) return <>{text}</>;
  return (
    <>
      {text.slice(0, pos)}
      <mark className="md-sb-mark">{text.slice(pos, pos + query.length)}</mark>
      {text.slice(pos + query.length)}
    </>
  );
};

const ItemButton: React.FC<{
  item: SidebarCategory;
  active: boolean;
  query: string;
  onSelect: (key: string) => void;
}> = ({ item, active, query, onSelect }) => (
  <button
    type="button"
    className={`md-sb-row md-sb-item${active ? " is-active" : ""}`}
    aria-current={active ? "page" : undefined}
    onClick={() => onSelect(item.key)}
  >
    <span className="md-sb-item-label" title={item.label}>
      <Highlight text={item.label} query={query} />
    </span>
    <span className="md-sb-item-count">{item.count ?? ""}</span>
  </button>
);

interface FullPanelProps
  extends Pick<
    MasterDataSidebarProps,
    | "activeKey"
    | "filterText"
    | "openGroups"
    | "onFilterChange"
    | "onSelect"
    | "onToggleGroup"
    | "onExpandAll"
    | "onCollapseAll"
    | "onCollapse"
  > {
  groups: ResolvedGroup[];
}

/** Sidebar mở: tiêu đề + ô lọc + các nhóm gập/mở */
const FullPanel: React.FC<FullPanelProps> = ({
  groups,
  activeKey,
  filterText,
  openGroups,
  onFilterChange,
  onSelect,
  onToggleGroup,
  onExpandAll,
  onCollapseAll,
  onCollapse,
}) => {
  const q = fold(filterText.trim());
  const searching = q.length > 0;
  const activeLabel = groups.flatMap((g) => g.items).find((i) => i.key === activeKey)?.label ?? "";

  const shownGroups = groups
    .map((g) => ({ ...g, items: searching ? g.items.filter((i) => fold(i.label).includes(q)) : g.items }))
    .filter((g) => g.items.length > 0);
  const shownCount = shownGroups.reduce((n, g) => n + g.items.length, 0);

  return (
    <div className="md-sb-full">
      <div className="md-sb-head">
        <h2 className="md-sb-title">Danh mục</h2>
        <button
          type="button"
          className="md-sb-ghost md-sb-icon-btn"
          onClick={onCollapse}
          aria-label="Thu gọn thanh danh mục thành dải icon"
          title="Thu gọn thanh danh mục"
        >
          <Svg d={ICON_COLLAPSE} />
        </button>
      </div>

      <label className="md-sb-filter">
        <span className="md-sb-sr-only">Lọc danh mục</span>
        <span className="md-sb-filter-icon">
          <Svg d={ICON_SEARCH} />
        </span>
        <input
          type="text"
          value={filterText}
          onChange={(e) => onFilterChange(e.target.value)}
          placeholder="Lọc danh mục…"
        />
        {filterText.length > 0 && (
          <button type="button" className="md-sb-filter-clear" onClick={() => onFilterChange("")} aria-label="Xóa bộ lọc">
            <Svg d={ICON_CLEAR} size={14} strokeWidth={2} />
          </button>
        )}
      </label>

      <div className="md-sb-tools">
        <span className="md-sb-summary">{searching ? `${shownCount} kết quả` : ""}</span>
        <button type="button" className="md-sb-ghost md-sb-tool-btn" onClick={onExpandAll}>
          <Svg d={ICON_OPEN_ALL} size={14} />
          Mở tất cả
        </button>
        <button type="button" className="md-sb-ghost md-sb-tool-btn" onClick={onCollapseAll}>
          <Svg d={ICON_CLOSE_ALL} size={14} />
          Thu gọn
        </button>
      </div>

      <nav className="md-sb-nav" aria-label="Nhóm danh mục">
        {shownGroups.map(({ group, items }) => {
          // Xét trên toàn nhóm (không chỉ mục khớp lọc) để biết nhóm có đang chứa mục được xem
          const groupHasActive = !!groups
            .find((g) => g.group.id === group.id)
            ?.items.some((i) => i.key === activeKey);
          const isOpen = searching || !!openGroups[group.id];
          const highlighted = groupHasActive && !isOpen;
          return (
            <div key={group.id} className="md-sb-group" style={groupVars(group)}>
              <button
                type="button"
                className={`md-sb-row md-sb-group-head${highlighted ? " is-highlighted" : ""}${
                  groupHasActive ? " has-active" : ""
                }`}
                aria-expanded={isOpen}
                onClick={() => !searching && onToggleGroup(group.id)}
              >
                <span className="md-sb-chip">
                  <Svg d={group.icon} />
                </span>
                <span className="md-sb-group-text">
                  <span className="md-sb-group-name">{group.name}</span>
                  {highlighted && <span className="md-sb-group-caption">Đang xem: {activeLabel}</span>}
                </span>
                <span className="md-sb-badge">{items.length}</span>
                <span className={`md-sb-chevron${isOpen ? " is-open" : ""}`}>
                  <Svg d={ICON_CHEVRON} size={14} strokeWidth={2} />
                </span>
              </button>
              {isOpen && (
                <div className="md-sb-items">
                  {items.map((item) => (
                    <ItemButton
                      key={item.key}
                      item={item}
                      active={item.key === activeKey}
                      query={q}
                      onSelect={onSelect}
                    />
                  ))}
                </div>
              )}
            </div>
          );
        })}
        {searching && shownGroups.length === 0 && (
          <div className="md-sb-empty">
            Không có danh mục khớp “{filterText}”.
            <div>
              <button type="button" className="md-sb-link" onClick={() => onFilterChange("")}>
                Xóa bộ lọc
              </button>
            </div>
          </div>
        )}
      </nav>
    </div>
  );
};

/**
 * Sidebar danh mục theo mockup BA (01/12/2026): nhóm gập/mở có màu riêng, lọc không dấu.
 * Màn rộng: mở cố định 288px hoặc dải icon 72px (ghi nhớ). Màn hẹp: luôn là dải icon,
 * nút » bật bảng đầy đủ nổi; bấm icon nhóm → danh sách nhóm bung bên phải.
 */
const MasterDataSidebar: React.FC<MasterDataSidebarProps> = (props) => {
  const { categories, activeKey, rail, overlayOpen, flyGroup, onSelect, onExpand, onToggleFlyGroup, onCloseFloating } =
    props;
  const groups = resolveGroups(categories);
  const floating = overlayOpen || flyGroup !== null;

  const panelProps = {
    groups,
    activeKey,
    filterText: props.filterText,
    openGroups: props.openGroups,
    onFilterChange: props.onFilterChange,
    onToggleGroup: props.onToggleGroup,
    onExpandAll: props.onExpandAll,
    onCollapseAll: props.onCollapseAll,
    onCollapse: props.onCollapse,
  };

  if (!rail) {
    return (
      <aside className="md-sb" aria-label="Danh mục">
        <FullPanel {...panelProps} onSelect={onSelect} />
      </aside>
    );
  }

  const pickAndClose = (key: string) => {
    onSelect(key);
    onCloseFloating();
  };

  return (
    <>
      {floating && <div className="md-sb-backdrop" aria-hidden="true" onClick={onCloseFloating} />}
      <aside
        className={`md-sb md-sb-rail${floating ? " is-floating" : ""}`}
        aria-label="Danh mục"
        onKeyDown={(e) => e.key === "Escape" && onCloseFloating()}
      >
        <button
          type="button"
          className="md-sb-ghost md-sb-rail-expand"
          onClick={onExpand}
          aria-label="Mở rộng thanh danh mục"
          title="Mở rộng thanh danh mục"
        >
          <Svg d={ICON_EXPAND} size={18} />
        </button>
        <div className="md-sb-rail-divider" />
        {groups.map(({ group, items }) => {
          const hasActive = items.some((i) => i.key === activeKey);
          const flyOpen = flyGroup === group.id;
          return (
            <div key={group.id} className="md-sb-rail-group" style={groupVars(group)}>
              <button
                type="button"
                className={`md-sb-rail-btn${hasActive || flyOpen ? " is-ringed" : ""}`}
                aria-expanded={flyOpen}
                aria-label={group.name}
                title={group.name}
                onClick={() => onToggleFlyGroup(group.id)}
              >
                <Svg d={group.icon} size={20} />
              </button>
              {flyOpen && (
                <div className="md-sb-fly">
                  <div className="md-sb-fly-title">{group.name}</div>
                  <div className="md-sb-fly-items">
                    {items.map((item) => (
                      <ItemButton
                        key={item.key}
                        item={item}
                        active={item.key === activeKey}
                        query=""
                        onSelect={pickAndClose}
                      />
                    ))}
                  </div>
                </div>
              )}
            </div>
          );
        })}
        {overlayOpen && (
          <div className="md-sb md-sb-overlay">
            <FullPanel {...panelProps} onSelect={pickAndClose} />
          </div>
        )}
      </aside>
    </>
  );
};

export default MasterDataSidebar;
