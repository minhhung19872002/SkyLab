import React from "react";
import { Button, Input, Select, Space } from "antd";
import { PlusOutlined, ReloadOutlined } from "../../../components/common/Icon";
import { BranchStatusFilter, STATUS_FILTER_OPTIONS } from "./utils";

export interface BranchesToolbarProps {
  searchText: string;
  status: BranchStatusFilter;
  loading: boolean;
  canCreate: boolean;
  onSearchTextChange: (value: string) => void;
  onSearch: (value: string) => void;
  onStatusChange: (value: BranchStatusFilter) => void;
  onReload: () => void;
  onAdd: () => void;
}

const BranchesToolbar: React.FC<BranchesToolbarProps> = ({
  searchText,
  status,
  loading,
  canCreate,
  onSearchTextChange,
  onSearch,
  onStatusChange,
  onReload,
  onAdd,
}) => (
  <div className="branches-toolbar">
    <Space wrap size={12}>
      <Input.Search
        placeholder="Tìm theo mã, tên chi nhánh..."
        value={searchText}
        onChange={(e) => onSearchTextChange(e.target.value)}
        onSearch={onSearch}
        allowClear
        enterButton
        style={{ width: 300 }}
      />
      <Select
        value={status}
        onChange={onStatusChange}
        options={STATUS_FILTER_OPTIONS}
        style={{ width: 190 }}
      />
    </Space>
    <Space wrap size={12}>
      <Button icon={<ReloadOutlined />} onClick={onReload} loading={loading}>
        Làm mới
      </Button>
      {canCreate && (
        <Button type="primary" icon={<PlusOutlined />} onClick={onAdd}>
          Thêm chi nhánh
        </Button>
      )}
    </Space>
  </div>
);

export default BranchesToolbar;
