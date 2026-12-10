import React from "react";
import { DatePicker, Input, Select } from "antd";
import { Dayjs } from "dayjs";
import { SortAscendingOutlined } from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus } from "../../../types/samplingTicket";
import { SORT_OPTIONS, STATUS_OPTIONS } from "../shared/utils";
import { ListViewMode } from "./utils";

export interface SamplingListToolbarProps {
  view: ListViewMode;
  searchInput: string;
  status?: SamplingTicketDisplayStatus;
  dateRange: [Dayjs | null, Dayjs | null] | null;
  sorting: string;
  onSearchInputChange: (v: string) => void;
  onSearch: () => void;
  onStatusChange: (v?: SamplingTicketDisplayStatus) => void;
  onDateRangeChange: (v: [Dayjs | null, Dayjs | null] | null) => void;
  onSortingChange: (v: string) => void;
}

/**
 * Thanh lọc theo mock BA: Tìm kiếm | Trạng thái | Ngày hẹn lấy mẫu | Sắp xếp (dồn phải).
 * Chế độ Lịch tự giới hạn theo khoảng ngày đang xem nên ẩn lọc ngày + sắp xếp.
 */
const SamplingListToolbar: React.FC<SamplingListToolbarProps> = ({
  view,
  searchInput,
  status,
  dateRange,
  sorting,
  onSearchInputChange,
  onSearch,
  onStatusChange,
  onDateRangeChange,
  onSortingChange,
}) => (
  <div className="sampling-toolbar">
    <Input.Search
      className="sampling-toolbar-search"
      placeholder="Tìm kiếm theo tên khách hàng hoặc số phiếu thử nghiệm..."
      value={searchInput}
      onChange={(e) => onSearchInputChange(e.target.value)}
      onSearch={onSearch}
      allowClear
      enterButton
    />
    <Select
      className="sampling-toolbar-status"
      placeholder="Tất cả trạng thái"
      allowClear
      value={status}
      onChange={(v) => onStatusChange(v)}
      options={STATUS_OPTIONS}
    />
    {view === "list" && (
      <div className="sampling-toolbar-date">
        <span>Ngày hẹn lấy mẫu:</span>
        <DatePicker.RangePicker
          format="DD/MM/YYYY"
          placeholder={["Từ ngày", "Đến ngày"]}
          value={dateRange as [Dayjs, Dayjs] | null}
          onChange={(v) => onDateRangeChange(v as [Dayjs | null, Dayjs | null] | null)}
          allowEmpty={[true, true]}
        />
      </div>
    )}
    {view === "list" && (
      <Select
        className="sampling-toolbar-sort"
        value={sorting}
        onChange={onSortingChange}
        options={SORT_OPTIONS}
        prefix={<SortAscendingOutlined />}
      />
    )}
  </div>
);

export default React.memo(SamplingListToolbar);
