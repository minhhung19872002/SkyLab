import React from "react";
import { Input } from "antd";
import { CheckCircleOutlined, CheckOutlined, SearchOutlined } from "../../../components/common/Icon";
import { SamplingTicketItemDto } from "../../../types/samplingTicket";
import { PickerFilter, filterItems } from "./utils";

export interface SamplePickerListProps {
  items: SamplingTicketItemDto[];
  currentId?: string;
  filter: PickerFilter;
  search: string;
  /** Chế độ chọn nhiều (nhập nhiều mẫu): hiện ô tích, mẫu đã lấy không chọn được */
  multi?: boolean;
  selectedIds?: string[];
  onFilterChange: (f: PickerFilter) => void;
  onSearchChange: (v: string) => void;
  onPick: (id: string) => void;
  onToggleSelect?: (id: string) => void;
}

/**
 * Danh sách mẫu để chọn nhanh: popup "Mẫu k/N" trên mobile, cột trái trên iPad, màn "Chọn mẫu" khi nhập nhiều.
 * Ô tìm + chip lọc cố định, danh sách tự cuộn khi khung cha giới hạn chiều cao (.sampling-picker là flex cột).
 */
const SamplePickerList: React.FC<SamplePickerListProps> = ({
  items,
  currentId,
  filter,
  search,
  multi,
  selectedIds = [],
  onFilterChange,
  onSearchChange,
  onPick,
  onToggleSelect,
}) => {
  const takenCount = items.filter((i) => i.isTaken).length;
  const list = filterItems(items, filter, search);
  const indexOf = new Map(items.map((it, i) => [it.id, i + 1]));
  const selected = new Set(selectedIds);
  const chips: { key: PickerFilter; label: string }[] = [
    { key: "all", label: `Tất cả · ${items.length}` },
    { key: "todo", label: `Chưa lấy · ${items.length - takenCount}` },
    { key: "done", label: `Đã lấy · ${takenCount}` },
  ];

  return (
    <div className="sampling-picker">
      <Input
        size="large"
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
      <div className="sampling-picker-list">
        {list.length === 0 && <div className="sampling-picker-empty">Không có mẫu phù hợp</div>}
        {list.map((it) => {
          const checked = selected.has(it.id);
          const locked = multi && it.isTaken;
          const cls = [
            "sampling-sample-pick",
            !multi && it.id === currentId ? "is-current" : "",
            multi && checked ? "is-checked" : "",
            locked ? "is-locked" : "",
          ]
            .filter(Boolean)
            .join(" ");
          return (
            <button
              key={it.id}
              type="button"
              className={cls}
              disabled={locked}
              aria-pressed={multi ? checked : it.id === currentId}
              onClick={() => (multi ? onToggleSelect?.(it.id) : onPick(it.id))}
            >
              {multi && (
                // ô tích vẽ bằng span: không lồng input trong button
                <span className="sampling-check" aria-hidden>
                  {checked && <CheckOutlined />}
                </span>
              )}
              <span className="sampling-sample-pick-no">{indexOf.get(it.id)}</span>
              <span className="sampling-sample-pick-main">
                <span className="sampling-sample-pick-code">{it.sampleCode}</span>
                <span className="sampling-sample-pick-name">{it.sampleName}</span>
              </span>
              {it.isTaken && (
                <span className="sampling-pill is-success">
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
