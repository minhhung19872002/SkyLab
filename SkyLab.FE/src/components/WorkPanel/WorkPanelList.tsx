import React from "react";
import { CaretDownOutlined } from "@ant-design/icons";
import WorkPanelItemRow from "./WorkPanelItemRow";
import { WorkItemView, WorkPanelTab, WorkSection } from "./utils";

export interface WorkPanelListProps {
  sections: WorkSection[];
  tab: WorkPanelTab;
  collapsedKeys: ReadonlySet<string>;
  /** Chưa tải lần nào thành công */
  initialLoading: boolean;
  /** Có việc nhưng bị lọc / tìm kiếm ẩn hết */
  filteredOut: boolean;
  onToggleSection: (key: string) => void;
  onItemClick: (event: React.MouseEvent<HTMLAnchorElement>, item: WorkItemView) => void;
}

const WorkPanelList: React.FC<WorkPanelListProps> = ({
  sections,
  tab,
  collapsedKeys,
  initialLoading,
  filteredOut,
  onToggleSection,
  onItemClick,
}) => {
  if (sections.length === 0) {
    return (
      <div className="work-panel__list">
        <div className="work-panel__empty">
          {initialLoading ? "Đang tải..." : filteredOut ? "Không có việc phù hợp bộ lọc" : "Không có việc cần làm 🎉"}
        </div>
      </div>
    );
  }

  return (
    <div className="work-panel__list">
      {sections.map((section) => {
        const collapsed = collapsedKeys.has(section.key);
        return (
          <div key={section.key} className="work-panel__section">
            <button
              type="button"
              className="work-panel__section-header"
              aria-expanded={!collapsed}
              onClick={() => onToggleSection(section.key)}
            >
              <CaretDownOutlined
                className={`work-panel__section-chevron${collapsed ? " work-panel__section-chevron--collapsed" : ""}`}
              />
              <span className="work-panel__section-label">{section.label}</span>
              <span className="work-panel__section-count">{section.items.length} việc</span>
            </button>
            {!collapsed && (
              <ul className="work-panel__items">
                {section.items.map((item) => (
                  <WorkPanelItemRow
                    key={item.key}
                    item={item}
                    showContract={tab === "type"}
                    onItemClick={onItemClick}
                  />
                ))}
              </ul>
            )}
          </div>
        );
      })}
    </div>
  );
};

export default WorkPanelList;
