import React from "react";
import { Card, Space, Tag } from "antd";
import { Dayjs } from "dayjs";
import { HistoryOutlined, ReloadOutlined } from "../../../components/common/Icon";
import AsyncSubmitButton from "../../../components/common/AsyncSubmitButton";
import type { AuditLogDto, AuditLogStatisticsDto } from "../../../services/auditLogService";
import AuditLogStatsCards from "./AuditLogStatsCards";
import AuditLogToolbar from "./AuditLogToolbar";
import AuditLogTable, { AuditLogTableChange } from "./AuditLogTable";
import AuditLogDetailModal from "./AuditLogDetailModal";
import { AuditLogQuery, HttpMethodFilter } from "./utils";
import "../../../styles/ListCard.css";

export interface AuditLogViewProps {
  // Thống kê
  stats: AuditLogStatisticsDto | null;
  statsLoading: boolean;
  // Bộ lọc + danh sách
  searchText: string;
  query: AuditLogQuery;
  isFiltering: boolean;
  data: AuditLogDto[];
  total: number;
  loading: boolean;
  // Chi tiết
  detailOpen: boolean;
  detail: AuditLogDto | null;
  detailLoading: boolean;
  // Handlers
  onSearchTextChange: (value: string) => void;
  onSearch: (value: string) => void;
  onMethodChange: (value: HttpMethodFilter) => void;
  onDateRangeChange: (value: [Dayjs, Dayjs] | null) => void;
  /** Tải lại danh sách + thống kê, giữ nguyên bộ lọc. Không ném lỗi. */
  onRefresh: () => Promise<void>;
  onTableChange: (change: AuditLogTableChange) => void;
  onViewDetail: (record: AuditLogDto) => void;
  onCloseDetail: () => void;
}

const AuditLogView: React.FC<AuditLogViewProps> = (props) => (
  <div>
    <AuditLogStatsCards stats={props.stats} loading={props.statsLoading} />

    <Card
      className="list-card"
      title={
        <Space>
          <HistoryOutlined />
          Lịch sử thay đổi dữ liệu (Audit Log)
          <Tag
            color="blue"
            style={{
              padding: "2px 8px",
              background: "#FFFFFF",
              borderRadius: 18,
              color: "#1890FF",
              border: "1px solid #1890FF",
            }}
          >
            ISO/IEC 17025:2017 - 7.11
          </Tag>
        </Space>
      }
      extra={
        <AsyncSubmitButton type="default" icon={<ReloadOutlined />} label={null} onSubmit={props.onRefresh} />
      }
    >
      <AuditLogToolbar
        searchText={props.searchText}
        method={props.query.method}
        dateRange={props.query.dateRange}
        onSearchTextChange={props.onSearchTextChange}
        onSearch={props.onSearch}
        onMethodChange={props.onMethodChange}
        onDateRangeChange={props.onDateRangeChange}
      />

      <AuditLogTable
        data={props.data}
        total={props.total}
        loading={props.loading}
        page={props.query.page}
        pageSize={props.query.pageSize}
        sortField={props.query.sortField}
        sortOrder={props.query.sortOrder}
        isFiltering={props.isFiltering}
        onChange={props.onTableChange}
        onViewDetail={props.onViewDetail}
      />
    </Card>

    <AuditLogDetailModal
      open={props.detailOpen}
      log={props.detail}
      loading={props.detailLoading}
      onClose={props.onCloseDetail}
    />
  </div>
);

export default AuditLogView;
