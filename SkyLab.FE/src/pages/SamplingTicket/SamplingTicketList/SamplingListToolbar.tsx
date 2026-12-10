import React from "react";
import { Col, DatePicker, Input, Row, Segmented, Select } from "antd";
import { Dayjs } from "dayjs";
import {
  CalendarOutlined,
  SortAscendingOutlined,
  UnorderedListOutlined,
} from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus } from "../../../types/samplingTicket";
import { SORT_OPTIONS, STATUS_OPTIONS } from "../shared/utils";
import { ListViewMode } from "./utils";

export interface SamplingListToolbarProps {
  view: ListViewMode;
  searchInput: string;
  status?: SamplingTicketDisplayStatus;
  dateRange: [Dayjs | null, Dayjs | null] | null;
  sorting: string;
  onViewChange: (v: ListViewMode) => void;
  onSearchInputChange: (v: string) => void;
  onSearch: () => void;
  onStatusChange: (v?: SamplingTicketDisplayStatus) => void;
  onDateRangeChange: (v: [Dayjs | null, Dayjs | null] | null) => void;
  onSortingChange: (v: string) => void;
}

const VIEW_OPTIONS = [
  { value: "list" as ListViewMode, label: "Danh sách", icon: <UnorderedListOutlined /> },
  { value: "calendar" as ListViewMode, label: "Lịch", icon: <CalendarOutlined /> },
];

/** Thanh lọc (giống trang Phiếu thử nghiệm) + nút chuyển Danh sách / Lịch */
const SamplingListToolbar: React.FC<SamplingListToolbarProps> = ({
  view,
  searchInput,
  status,
  dateRange,
  sorting,
  onViewChange,
  onSearchInputChange,
  onSearch,
  onStatusChange,
  onDateRangeChange,
  onSortingChange,
}) => (
  <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
    <Col xs={24} sm={12} xl={7}>
      <Input.Search
        placeholder="Tìm theo số phiếu lấy mẫu, số phiếu thử nghiệm, khách hàng..."
        value={searchInput}
        onChange={(e) => onSearchInputChange(e.target.value)}
        onSearch={onSearch}
        allowClear
        enterButton
      />
    </Col>
    <Col xs={24} sm={12} xl={4}>
      <Select
        style={{ width: "100%" }}
        placeholder="Tất cả trạng thái"
        allowClear
        value={status}
        onChange={(v) => onStatusChange(v)}
        options={STATUS_OPTIONS}
      />
    </Col>
    {view === "list" && (
      <Col xs={24} sm={12} xl={6}>
        <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
          <span style={{ whiteSpace: "nowrap", color: "#666" }}>Ngày hẹn:</span>
          <DatePicker.RangePicker
            style={{ flex: 1, minWidth: 0 }}
            format="DD/MM/YYYY"
            placeholder={["Từ ngày", "Đến ngày"]}
            value={dateRange as [Dayjs, Dayjs] | null}
            onChange={(v) => onDateRangeChange(v as [Dayjs | null, Dayjs | null] | null)}
            allowEmpty={[true, true]}
          />
        </div>
      </Col>
    )}
    <Col flex="auto" className="sampling-toolbar-right">
      {view === "list" && (
        <Select
          value={sorting}
          onChange={onSortingChange}
          options={SORT_OPTIONS}
          prefix={<SortAscendingOutlined />}
          popupMatchSelectWidth={false}
        />
      )}
      <Segmented<ListViewMode> value={view} onChange={onViewChange} options={VIEW_OPTIONS} />
    </Col>
  </Row>
);

export default React.memo(SamplingListToolbar);
