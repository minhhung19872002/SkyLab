import React from "react";
import { Button, Input, Select } from "antd";
import { ReloadOutlined, SearchOutlined } from "../../../components/common/Icon";
import { BranchStatusFilter, STATUS_FILTER_OPTIONS } from "./utils";

export interface BranchesToolbarProps {
  searchText: string;
  status: BranchStatusFilter;
  loading: boolean;
  onSearchTextChange: (value: string) => void;
  onStatusChange: (value: BranchStatusFilter) => void;
  onReload: () => void;
}

const BranchesToolbar: React.FC<BranchesToolbarProps> = ({
  searchText,
  status,
  loading,
  onSearchTextChange,
  onStatusChange,
  onReload,
}) => (
  <div className="branches-toolbar">
    <Input
      className="branches-toolbar-search"
      prefix={<SearchOutlined />}
      placeholder="Tìm theo tên, mã chi nhánh..."
      value={searchText}
      onChange={(e) => onSearchTextChange(e.target.value)}
      allowClear
    />
    <Select
      value={status}
      onChange={onStatusChange}
      options={STATUS_FILTER_OPTIONS}
      className="branches-toolbar-status"
    />
    <Button icon={<ReloadOutlined />} onClick={onReload} loading={loading} aria-label="Làm mới" />
  </div>
);

export default BranchesToolbar;
