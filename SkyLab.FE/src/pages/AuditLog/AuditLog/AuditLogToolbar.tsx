import React from "react";
import { Col, DatePicker, Input, Row, Select } from "antd";
import { Dayjs } from "dayjs";
import { HTTP_METHOD_OPTIONS, HttpMethodFilter } from "./utils";

const { RangePicker } = DatePicker;

export interface AuditLogToolbarProps {
  searchText: string;
  method: HttpMethodFilter;
  dateRange: [Dayjs, Dayjs] | null;
  onSearchTextChange: (value: string) => void;
  /** Enter / bấm nút tìm / bấm xoá: tìm ngay (không chờ debounce) */
  onSearch: (value: string) => void;
  onMethodChange: (value: HttpMethodFilter) => void;
  onDateRangeChange: (value: [Dayjs, Dayjs] | null) => void;
}

const AuditLogToolbar: React.FC<AuditLogToolbarProps> = ({
  searchText,
  method,
  dateRange,
  onSearchTextChange,
  onSearch,
  onMethodChange,
  onDateRangeChange,
}) => (
  <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
    <Col xs={24} sm={12} md={8}>
      <Input.Search
        placeholder="Tìm kiếm URL, người dùng..."
        value={searchText}
        onChange={(e) => onSearchTextChange(e.target.value)}
        onSearch={(value) => onSearch(value)}
        allowClear
        enterButton
        maxLength={200}
      />
    </Col>
    <Col xs={12} sm={6} md={3}>
      <Select
        style={{ width: "100%" }}
        value={method}
        onChange={onMethodChange}
        options={HTTP_METHOD_OPTIONS}
      />
    </Col>
    <Col xs={24} sm={12} md={6}>
      <RangePicker
        style={{ width: "100%" }}
        placeholder={["Từ ngày", "Đến ngày"]}
        value={dateRange}
        onChange={(dates) =>
          onDateRangeChange(dates && dates[0] && dates[1] ? [dates[0], dates[1]] : null)
        }
        format="DD/MM/YYYY"
      />
    </Col>
  </Row>
);

export default AuditLogToolbar;
