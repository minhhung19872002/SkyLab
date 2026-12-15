import React from "react";
import { Button, Col, DatePicker, Input, Row, Select } from "antd";
import { Dayjs } from "dayjs";
import { ClearOutlined, ReloadOutlined } from "../../../components/common/Icon";
import AsyncSubmitButton from "../../../components/common/AsyncSubmitButton";
import {
  HTTP_METHOD_OPTIONS,
  HttpMethodFilter,
  RESULT_OPTIONS,
  ResultFilter,
} from "./utils";

const { RangePicker } = DatePicker;

export interface AuditLogToolbarProps {
  searchText: string;
  method: HttpMethodFilter;
  result: ResultFilter;
  dateRange: [Dayjs, Dayjs] | null;
  canResetFilters: boolean;
  onSearchTextChange: (value: string) => void;
  /** Enter / bấm nút tìm / bấm xoá: tìm ngay (không chờ debounce) */
  onSearch: (value: string) => void;
  onMethodChange: (value: HttpMethodFilter) => void;
  onResultChange: (value: ResultFilter) => void;
  onDateRangeChange: (value: [Dayjs, Dayjs] | null) => void;
  onResetFilters: () => void;
  /** Tải lại danh sách + thống kê, giữ nguyên bộ lọc. Không ném lỗi. */
  onRefresh: () => Promise<void>;
}

const AuditLogToolbar: React.FC<AuditLogToolbarProps> = ({
  searchText,
  method,
  result,
  dateRange,
  canResetFilters,
  onSearchTextChange,
  onSearch,
  onMethodChange,
  onResultChange,
  onDateRangeChange,
  onResetFilters,
  onRefresh,
}) => (
  <Row gutter={[12, 12]} style={{ marginBottom: 16 }} align="middle">
    <Col xs={24} md={8}>
      <Input.Search
        placeholder="Tìm theo URL, người dùng..."
        value={searchText}
        onChange={(e) => onSearchTextChange(e.target.value)}
        onSearch={(value) => onSearch(value)}
        allowClear
        enterButton
        maxLength={200}
      />
    </Col>
    <Col xs={12} md={3}>
      <Select
        style={{ width: "100%" }}
        value={method}
        onChange={onMethodChange}
        options={HTTP_METHOD_OPTIONS}
      />
    </Col>
    <Col xs={12} md={3}>
      <Select
        style={{ width: "100%" }}
        value={result}
        onChange={onResultChange}
        options={RESULT_OPTIONS}
      />
    </Col>
    <Col xs={24} md={6}>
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
    <Col xs={24} md={4} style={{ display: "flex", gap: 8, justifyContent: "flex-end" }}>
      {canResetFilters && (
        <Button icon={<ClearOutlined />} onClick={onResetFilters}>
          Xoá lọc
        </Button>
      )}
      <AsyncSubmitButton type="default" icon={<ReloadOutlined />} label="Tải lại" onSubmit={onRefresh} />
    </Col>
  </Row>
);

export default AuditLogToolbar;
