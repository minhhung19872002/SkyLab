import React from "react";
import { Col, DatePicker, Input, Row, Select, Typography } from "antd";
import { Dayjs } from "dayjs";
import { SamplingTicketDisplayStatus } from "../../../types/samplingTicket";
import { SORT_OPTIONS, STATUS_OPTIONS } from "../shared/utils";
import { ListViewMode } from "./utils";

const { Text } = Typography;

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
  <Row gutter={[12, 12]} align="middle" style={{ marginBottom: 16 }}>
    <Col xs={24} md={12} xl={8}>
      <Input.Search
        placeholder="Tìm kiếm theo tên khách hàng hoặc số phiếu thử nghiệm..."
        value={searchInput}
        onChange={(e) => onSearchInputChange(e.target.value)}
        onSearch={onSearch}
        allowClear
        enterButton
      />
    </Col>
    <Col xs={24} sm={12} md={6} xl={4}>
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
      <>
        <Col xs={24} sm={12} md={12} xl={7}>
          <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
            <Text type="secondary" style={{ whiteSpace: "nowrap" }}>Ngày hẹn lấy mẫu:</Text>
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
        <Col xs={24} sm={12} md={6} xl={5}>
          <Select
            style={{ width: "100%" }}
            value={sorting}
            onChange={onSortingChange}
            options={SORT_OPTIONS}
          />
        </Col>
      </>
    )}
  </Row>
);

export default React.memo(SamplingListToolbar);
