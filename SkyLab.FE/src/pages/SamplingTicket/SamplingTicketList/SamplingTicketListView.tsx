import React from "react";
import { Button, Card, Segmented, Space } from "antd";
import { Dayjs } from "dayjs";
import {
  CalendarOutlined,
  FileExcelOutlined,
  PlusOutlined,
  ReloadOutlined,
  UnorderedListOutlined,
} from "../../../components/common/Icon";
import {
  SamplingTicketDisplayStatus,
  SamplingTicketListItemDto,
  SamplingTicketStatsDto,
} from "../../../types/samplingTicket";
import "../../../styles/ListCard.css";
import "../SamplingTicket.css";
import AsyncButton from "../shared/AsyncButton";
import SamplingStatsCards from "./SamplingStatsCards";
import SamplingListToolbar from "./SamplingListToolbar";
import SamplingTicketTable, { SamplingTicketPermissions } from "./SamplingTicketTable";
import SamplingCalendar from "./SamplingCalendar";
import SamplingMobileList from "./SamplingMobileList";
import { CalendarMode, ListViewMode } from "./utils";

export interface SamplingTicketListViewProps {
  isMobile: boolean;
  perms: SamplingTicketPermissions;
  view: ListViewMode;
  // thống kê
  stats: SamplingTicketStatsDto | null;
  activeKey: string;
  // bộ lọc
  searchInput: string;
  status?: SamplingTicketDisplayStatus;
  dateRange: [Dayjs | null, Dayjs | null] | null;
  sorting: string;
  // danh sách
  data: SamplingTicketListItemDto[];
  loading: boolean;
  page: number;
  pageSize: number;
  total: number;
  // lịch
  calendarMode: CalendarMode;
  calendarAnchor: Dayjs;
  calendarEvents: SamplingTicketListItemDto[];
  calendarLoading: boolean;
  // handlers
  onViewChange: (v: ListViewMode) => void;
  onSelectStatusKey: (key: string) => void;
  onSearchInputChange: (v: string) => void;
  onSearch: () => void;
  onStatusChange: (v?: SamplingTicketDisplayStatus) => void;
  onDateRangeChange: (v: [Dayjs | null, Dayjs | null] | null) => void;
  onSortingChange: (v: string) => void;
  onPageChange: (page: number, pageSize: number) => void;
  onLoadMore: () => void;
  onReload: () => void;
  onExport: () => Promise<void>;
  onCreate: () => void;
  onView: (row: SamplingTicketListItemDto) => void;
  onEdit: (row: SamplingTicketListItemDto) => void;
  onSample: (row: SamplingTicketListItemDto) => void;
  onOpenMobile: (row: SamplingTicketListItemDto) => void;
  onDelete: (id: string) => Promise<void>;
  onCalendarModeChange: (m: CalendarMode) => void;
  onCalendarPrev: () => void;
  onCalendarNext: () => void;
  onCalendarToday: () => void;
  onCalendarOpenDay: (d: Dayjs) => void;
}

const MOBILE_VIEW_OPTIONS = [
  { value: "list" as ListViewMode, label: "Danh sách", icon: <UnorderedListOutlined /> },
  { value: "calendar" as ListViewMode, label: "Lịch", icon: <CalendarOutlined /> },
];

const SamplingTicketListView: React.FC<SamplingTicketListViewProps> = (p) => {
  const extra = (
    <Space wrap>
      <Button icon={<ReloadOutlined />} onClick={p.onReload} title="Tải lại" aria-label="Tải lại" />
      {p.perms.canExport && !p.isMobile && (
        <AsyncButton icon={<FileExcelOutlined />} onClick={p.onExport}>
          Xuất Excel
        </AsyncButton>
      )}
      {p.perms.canCreate && (
        <Button type="primary" icon={<PlusOutlined />} onClick={p.onCreate}>
          {p.isMobile ? "Thêm" : "Thêm yêu cầu"}
        </Button>
      )}
    </Space>
  );

  const calendar = (
    <SamplingCalendar
      mode={p.calendarMode}
      anchor={p.calendarAnchor}
      events={p.calendarEvents}
      loading={p.calendarLoading}
      isMobile={p.isMobile}
      onModeChange={p.onCalendarModeChange}
      onPrev={p.onCalendarPrev}
      onNext={p.onCalendarNext}
      onToday={p.onCalendarToday}
      onOpenDay={p.onCalendarOpenDay}
      onEventClick={p.isMobile ? p.onOpenMobile : p.onView}
    />
  );

  if (p.isMobile) {
    return (
      <Card className="list-card" title="Yêu cầu lấy mẫu" extra={extra}>
        <div className="sampling-card-pad">
          <Segmented<ListViewMode>
            block
            value={p.view}
            onChange={p.onViewChange}
            options={MOBILE_VIEW_OPTIONS}
            style={{ marginBottom: 12 }}
          />
          {p.view === "list" ? (
            <SamplingMobileList
              data={p.data}
              total={p.total}
              loading={p.loading}
              stats={p.stats}
              activeKey={p.activeKey}
              searchInput={p.searchInput}
              hasMore={p.data.length < p.total}
              onSearchInputChange={p.onSearchInputChange}
              onSearch={p.onSearch}
              onSelectStatus={p.onSelectStatusKey}
              onLoadMore={p.onLoadMore}
              onOpen={p.onOpenMobile}
            />
          ) : (
            calendar
          )}
        </div>
      </Card>
    );
  }

  return (
    <div>
      <SamplingStatsCards stats={p.stats} activeKey={p.activeKey} onSelect={p.onSelectStatusKey} />
      <Card className="list-card" title="Danh sách yêu cầu lấy mẫu" extra={extra}>
        <SamplingListToolbar
          view={p.view}
          searchInput={p.searchInput}
          status={p.status}
          dateRange={p.dateRange}
          sorting={p.sorting}
          onViewChange={p.onViewChange}
          onSearchInputChange={p.onSearchInputChange}
          onSearch={p.onSearch}
          onStatusChange={p.onStatusChange}
          onDateRangeChange={p.onDateRangeChange}
          onSortingChange={p.onSortingChange}
        />
        {p.view === "list" ? (
          <SamplingTicketTable
            data={p.data}
            loading={p.loading}
            page={p.page}
            pageSize={p.pageSize}
            total={p.total}
            perms={p.perms}
            onPageChange={p.onPageChange}
            onView={p.onView}
            onEdit={p.onEdit}
            onSample={p.onSample}
            onDelete={p.onDelete}
          />
        ) : (
          <div className="sampling-card-pad">{calendar}</div>
        )}
      </Card>
    </div>
  );
};

export default SamplingTicketListView;
