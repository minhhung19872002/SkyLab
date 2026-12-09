import React from "react";
import { Input, Segmented, Select } from "antd";
import {
  STATUS_FILTER_OPTIONS,
  VIEW_MODE_OPTIONS,
  type EmployeeStatusFilter,
  type EmployeeViewMode,
} from "./utils";

export interface EmployeesToolbarProps {
  searchInput: string;
  status: EmployeeStatusFilter;
  viewMode: EmployeeViewMode;
  onSearchInputChange: (value: string) => void;
  onSearch: (value: string) => void;
  onStatusChange: (value: EmployeeStatusFilter) => void;
  onViewModeChange: (value: EmployeeViewMode) => void;
}

const EmployeesToolbar: React.FC<EmployeesToolbarProps> = ({
  searchInput,
  status,
  viewMode,
  onSearchInputChange,
  onSearch,
  onStatusChange,
  onViewModeChange,
}) => (
  <div className="employees-toolbar">
    <div className="employees-toolbar-filters">
      <Input.Search
        placeholder="Tìm theo tên, username, email, SĐT..."
        value={searchInput}
        onChange={(e) => onSearchInputChange(e.target.value)}
        onSearch={onSearch}
        allowClear
        enterButton
      />
      <Select<EmployeeStatusFilter>
        style={{ width: 180 }}
        value={status}
        onChange={onStatusChange}
        options={STATUS_FILTER_OPTIONS}
      />
    </div>
    <Segmented<EmployeeViewMode> value={viewMode} onChange={onViewModeChange} options={VIEW_MODE_OPTIONS} />
  </div>
);

export default EmployeesToolbar;
