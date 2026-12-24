import React from "react";
import { Input } from "antd";
import { SearchOutlined } from "@ant-design/icons";
import { PRIORITY_LABELS, PriorityCounts, WorkPanelTab, WorkPriorityFilter } from "./utils";

export interface WorkPanelToolbarProps {
  tab: WorkPanelTab;
  priorityFilter: WorkPriorityFilter;
  counts: PriorityCounts;
  search: string;
  onTabChange: (tab: WorkPanelTab) => void;
  onPriorityFilterChange: (filter: WorkPriorityFilter) => void;
  onSearchChange: (value: string) => void;
}

const TABS: { key: WorkPanelTab; label: string }[] = [
  { key: "type", label: "Theo loại việc" },
  { key: "contract", label: "Theo hợp đồng" },
];

const FILTERS: { key: WorkPriorityFilter; label: string }[] = [
  { key: "all", label: "Tất cả" },
  { key: "urgent", label: PRIORITY_LABELS.urgent },
  { key: "high", label: PRIORITY_LABELS.high },
  { key: "normal", label: PRIORITY_LABELS.normal },
];

const WorkPanelToolbar: React.FC<WorkPanelToolbarProps> = ({
  tab,
  priorityFilter,
  counts,
  search,
  onTabChange,
  onPriorityFilterChange,
  onSearchChange,
}) => (
  <div className="work-panel__toolbar">
    <div className="work-panel__tabs" role="tablist">
      {TABS.map((item) => (
        <button
          key={item.key}
          type="button"
          role="tab"
          aria-selected={tab === item.key}
          className={`work-panel__tab${tab === item.key ? " work-panel__tab--active" : ""}`}
          onClick={() => onTabChange(item.key)}
        >
          {item.label}
        </button>
      ))}
    </div>

    <div className="work-panel__filters">
      {FILTERS.map((item) => (
        <button
          key={item.key}
          type="button"
          aria-pressed={priorityFilter === item.key}
          className={`work-panel__filter work-panel__filter--${item.key}${
            priorityFilter === item.key ? " work-panel__filter--active" : ""
          }`}
          onClick={() => onPriorityFilterChange(item.key)}
        >
          {item.label}
          <span className="work-panel__filter-count">{counts[item.key]}</span>
        </button>
      ))}
    </div>

    <Input
      allowClear
      size="small"
      prefix={<SearchOutlined style={{ color: "var(--text-muted)" }} />}
      placeholder="Tìm số HĐ, khách hàng, công việc..."
      value={search}
      onChange={(e) => onSearchChange(e.target.value)}
    />
  </div>
);

export default WorkPanelToolbar;
