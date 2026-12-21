import React from "react";
import { Button, Select, Space, Typography } from "antd";
import { ClearOutlined, CompressOutlined, ExpandOutlined, FilterOutlined } from "../../../../components/common/Icon";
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
  /** Tất cả mẫu đang hiển thị đều đang mở */
  allExpanded: boolean;
  /** Còn mẫu nào để thu gọn / mở rộng không */
  canToggleExpand: boolean;
  onToggleExpandAll: () => void;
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
  allExpanded,
  canToggleExpand,
  onToggleExpandAll,
}) => {
  const hasFilter = indicatorFilter.length > 0 || statusFilter !== "all";
  return (
    <div style={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: 8 }}>
      <Space wrap size={8}>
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
      {/* Thu gọn / mở rộng tất cả mẫu đang hiển thị — ẩn khi lọc không còn mẫu */}
      {canToggleExpand && (
        <Button
          style={{ marginLeft: "auto" }}
          icon={allExpanded ? <CompressOutlined /> : <ExpandOutlined />}
          onClick={onToggleExpandAll}
        >
          {allExpanded ? "Thu gọn tất cả" : "Mở rộng tất cả"}
        </Button>
      )}
    </div>
  );
};

export default TrialFilterBar;
