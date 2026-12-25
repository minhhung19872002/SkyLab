import React, { useState } from "react";
import { Button, DatePicker, Radio, Tooltip } from "antd";
import { Dayjs } from "dayjs";
import {
  DownloadOutlined,
  LeftOutlined,
  ReloadOutlined,
  RightOutlined,
} from "../../../components/common/Icon";

const { RangePicker } = DatePicker;

export type FilterPeriod = "month" | "quarter" | "half_year" | "year";
/** Lựa chọn trên thanh lọc: 4 kỳ cố định + Tùy chọn (chọn khoảng ngày) */
export type PeriodOption = FilterPeriod | "custom";

/** Nút Xuất Excel tự quản loading (xem CLAUDE.md — Async Button) */
const ExportExcelButton = React.memo<{ onExport: () => Promise<void> }>(function ExportExcelButton({
  onExport,
}) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="primary"
      icon={<DownloadOutlined />}
      loading={loading}
      disabled={loading}
      onClick={async () => {
        setLoading(true);
        try {
          await onExport();
        } finally {
          setLoading(false);
        }
      }}
    >
      Xuất Excel
    </Button>
  );
});

export interface DashboardToolbarProps {
  filterPeriod: FilterPeriod;
  dateRange: [Dayjs, Dayjs];
  isCustomDateRange: boolean;
  /** Nhãn kỳ đang xem, vd "Tháng 12/2026" */
  periodLabel: string;
  /** Không cho sang kỳ sau kỳ hiện tại */
  canGoNext: boolean;
  refreshing: boolean;
  /** undefined = không có quyền xuất → ẩn nút */
  onExport?: () => Promise<void>;
  onPeriodChange: (period: PeriodOption) => void;
  onPeriodShift: (step: -1 | 1) => void;
  onDateRangeChange: (dates: [Dayjs | null, Dayjs | null] | null) => void;
  onRefresh: () => void;
}

const DashboardToolbar: React.FC<DashboardToolbarProps> = ({
  filterPeriod,
  dateRange,
  isCustomDateRange,
  periodLabel,
  canGoNext,
  refreshing,
  onExport,
  onPeriodChange,
  onPeriodShift,
  onDateRangeChange,
  onRefresh,
}) => (
  <div className="dashboard-filter-bar">
    <div className="dashboard-filter-controls">
      <div className="dashboard-period-tabs">
        <Radio.Group
          value={isCustomDateRange ? "custom" : filterPeriod}
          onChange={(e) => onPeriodChange(e.target.value)}
          optionType="button"
          buttonStyle="solid"
        >
          <Radio.Button value="month">Tháng</Radio.Button>
          <Radio.Button value="quarter">Quý</Radio.Button>
          <Radio.Button value="half_year">Nửa năm</Radio.Button>
          <Radio.Button value="year">Năm</Radio.Button>
          <Radio.Button value="custom">Tùy chọn</Radio.Button>
        </Radio.Group>
      </div>
      {isCustomDateRange ? (
        <RangePicker
          value={dateRange}
          onChange={(dates) => {
            if (dates && dates[0] && dates[1]) {
              onDateRangeChange(dates as [Dayjs | null, Dayjs | null]);
            }
          }}
          format="DD/MM/YYYY"
          allowClear={false}
          style={{ width: 240 }}
        />
      ) : (
        <div className="dashboard-period-nav">
          <Tooltip title="Kỳ trước">
            <Button icon={<LeftOutlined />} onClick={() => onPeriodShift(-1)} aria-label="Kỳ trước" />
          </Tooltip>
          <span className="dashboard-period-label">{periodLabel}</span>
          <Tooltip title="Kỳ sau">
            <Button
              icon={<RightOutlined />}
              onClick={() => onPeriodShift(1)}
              disabled={!canGoNext}
              aria-label="Kỳ sau"
            />
          </Tooltip>
        </div>
      )}
    </div>
    <div className="dashboard-filter-actions">
      <Tooltip title="Tải lại">
        <Button icon={<ReloadOutlined />} onClick={onRefresh} loading={refreshing} />
      </Tooltip>
      {onExport && <ExportExcelButton onExport={onExport} />}
    </div>
  </div>
);

export default DashboardToolbar;
