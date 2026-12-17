import React from "react";
import { Button, Select, Space, Typography } from "antd";
import { ClearOutlined, FilterOutlined } from "../../../../components/common/Icon";
import { TNV_STATE_META, TNV_STATE_ORDER, TrialTnvState } from "./utils";

const { Text } = Typography;

export type TrialStatusFilter = TrialTnvState | "all";

const STATUS_OPTIONS: { value: TrialStatusFilter; label: string }[] = [
  { value: "all", label: "Tất cả trạng thái" },
  ...TNV_STATE_ORDER.map((s) => ({ value: s, label: TNV_STATE_META[s].label })),
];

export interface TrialFilterBarProps {
  indicatorFilter: string[];
  indicatorFilterOptions: { value: string; label: string }[];
  onIndicatorFilterChange: (values: string[]) => void;
  statusFilter: TrialStatusFilter;
  onStatusFilterChange: (value: TrialStatusFilter) => void;
  shownIndicatorCount: number;
  totalIndicatorCount: number;
  onClearFilters: () => void;
}

const TrialFilterBar: React.FC<TrialFilterBarProps> = ({
  indicatorFilter,
  indicatorFilterOptions,
  onIndicatorFilterChange,
  statusFilter,
  onStatusFilterChange,
  shownIndicatorCount,
  totalIndicatorCount,
  onClearFilters,
}) => {
  const hasFilter = indicatorFilter.length > 0 || statusFilter !== "all";
  return (
    <Space wrap size={8} style={{ width: "100%" }}>
      <FilterOutlined style={{ color: "#8c8c8c" }} />
      <Select
        mode="multiple"
        allowClear
        placeholder="Chọn chỉ tiêu"
        style={{ width: 300 }}
        options={indicatorFilterOptions}
        value={indicatorFilter}
        onChange={onIndicatorFilterChange}
        optionFilterProp="label"
        maxTagCount="responsive"
      />
      <Select
        style={{ width: 180 }}
        options={STATUS_OPTIONS}
        value={statusFilter}
        onChange={onStatusFilterChange}
      />
      <Text type="secondary" style={{ fontSize: 13 }}>
        Hiển thị {shownIndicatorCount}/{totalIndicatorCount} chỉ tiêu
      </Text>
      {hasFilter && (
        <Button size="small" type="link" icon={<ClearOutlined />} onClick={onClearFilters}>
          Xóa lọc
        </Button>
      )}
    </Space>
  );
};

export default TrialFilterBar;
