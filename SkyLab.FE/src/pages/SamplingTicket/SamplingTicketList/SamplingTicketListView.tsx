import React from "react";
import { Button, Card, Space, Tabs } from "antd";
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
  statsOpen: boolean;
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
  onToggleStats: () => void;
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

const SamplingTicketListView: React.FC<SamplingTicketListViewProps> = (p) => {
  const extra = (
    <Space wrap>
      {p.perms.canExport && !p.isMobile && (
        <AsyncButton icon={<FileExcelOutlined />} onClick={p.onExport}>
          Xuất Excel
        </AsyncButton>
      )}
      {p.perms.canCreate && (
        <Button icon={<PlusOutlined />} onClick={p.onCreate}>
          {p.isMobile ? "Thêm" : "Thêm yêu cầu"}
        </Button>
      )}
      <Button icon={<ReloadOutlined />} onClick={p.onReload} aria-label="Tải lại" />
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

  const tabs = (
    <Tabs
      activeKey={p.view}
      onChange={(k) => p.onViewChange(k as ListViewMode)}
      style={{ marginTop: -8 }}
      items={[
        { key: "list", label: <span><UnorderedListOutlined /> Danh sách</span> },
        { key: "calendar", label: <span><CalendarOutlined /> Lịch</span> },
      ]}
    />
  );

  if (p.isMobile) {
    return (
      <Card className="list-card" title="Yêu cầu lấy mẫu" extra={extra}>
        {tabs}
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
      </Card>
    );
  }

  return (
    <div>
      <SamplingStatsCards
        stats={p.stats}
        open={p.statsOpen}
        activeKey={p.activeKey}
        onToggle={p.onToggleStats}
        onSelect={p.onSelectStatusKey}
      />
      <Card className="list-card" title="Danh sách yêu cầu lấy mẫu" extra={extra}>
        {tabs}
        <SamplingListToolbar
          view={p.view}
          searchInput={p.searchInput}
          status={p.status}
          dateRange={p.dateRange}
          sorting={p.sorting}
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
          calendar
        )}
      </Card>
    </div>
  );
};

export default SamplingTicketListView;
