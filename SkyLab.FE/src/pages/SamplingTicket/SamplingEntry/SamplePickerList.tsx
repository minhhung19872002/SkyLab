import React from "react";
import { Checkbox, Input, Typography } from "antd";
import { CheckCircleOutlined, SearchOutlined } from "../../../components/common/Icon";
import { SamplingTicketItemDto } from "../../../types/samplingTicket";
import { PickerFilter, filterItems } from "./utils";

const { Text } = Typography;

export interface SamplePickerListProps {
  items: SamplingTicketItemDto[];
  currentId?: string;
  filter: PickerFilter;
  search: string;
  /** Chế độ chọn nhiều (iPad "Chọn nhiều") */
  multi?: boolean;
  selectedIds?: string[];
  maxHeight?: number | string;
  onFilterChange: (f: PickerFilter) => void;
  onSearchChange: (v: string) => void;
  onPick: (id: string) => void;
  onToggleSelect?: (id: string) => void;
}

/** Danh sách mẫu để chọn nhanh (popup "Mẫu k/N" trên mobile, cột trái trên iPad) */
const SamplePickerList: React.FC<SamplePickerListProps> = ({
  items,
  currentId,
  filter,
  search,
  multi,
  selectedIds = [],
  maxHeight,
  onFilterChange,
  onSearchChange,
  onPick,
  onToggleSelect,
}) => {
  const takenCount = items.filter((i) => i.isTaken).length;
  const list = filterItems(items, filter, search);
  const indexOf = new Map(items.map((it, i) => [it.id, i + 1]));
  const chips: { key: PickerFilter; label: string }[] = [
    { key: "all", label: `Tất cả · ${items.length}` },
    { key: "todo", label: `Chưa lấy · ${items.length - takenCount}` },
    { key: "done", label: `Đã lấy · ${takenCount}` },
  ];

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 10, minHeight: 0 }}>
      <Input
        allowClear
        prefix={<SearchOutlined />}
        placeholder="Nhập số thứ tự hoặc mã mẫu"
        value={search}
        onChange={(e) => onSearchChange(e.target.value)}
      />
      <div className="sampling-chip-row">
        {chips.map((c) => (
          <button
            key={c.key}
            type="button"
            className={`sampling-chip${filter === c.key ? " is-active" : ""}`}
            onClick={() => onFilterChange(c.key)}
          >
            {c.label}
          </button>
        ))}
      </div>
      <div style={{ display: "flex", flexDirection: "column", gap: 8, overflowY: "auto", maxHeight }}>
        {list.length === 0 && (
          <Text type="secondary" style={{ textAlign: "center", padding: 16 }}>
            Không có mẫu phù hợp
          </Text>
        )}
        {list.map((it) => {
          const checked = selectedIds.includes(it.id);
          const selectable = multi && !it.isTaken;
          return (
            <button
              key={it.id}
              type="button"
              className={`sampling-sample-pick${!multi && it.id === currentId ? " is-current" : ""}`}
              onClick={() => (multi ? selectable && onToggleSelect?.(it.id) : onPick(it.id))}
              style={multi && it.isTaken ? { opacity: 0.55, cursor: "default" } : undefined}
            >
              {multi && <Checkbox checked={checked} disabled={!selectable} />}
              <Text type="secondary" style={{ width: 28, flex: "none" }}>
                {indexOf.get(it.id)}
              </Text>
              <div style={{ flex: 1, minWidth: 0 }}>
                <div style={{ fontWeight: 500 }}>{it.sampleCode}</div>
                <Text type="secondary" ellipsis style={{ fontSize: 12, display: "block" }}>
                  {it.sampleName}
                </Text>
              </div>
              {it.isTaken && (
                <span style={{ color: "#389e0d", fontSize: 12, whiteSpace: "nowrap" }}>
                  <CheckCircleOutlined /> Đã lấy
                </span>
              )}
            </button>
          );
        })}
      </div>
    </div>
  );
};

export default SamplePickerList;
