import React from "react";
import { Button, Card, Radio, Space } from "antd";
import { Dayjs } from "dayjs";
import {
  CalendarOutlined,
  ExperimentOutlined,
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
import SamplingImagePreviewModal, { SamplingImagePreviewState } from "./SamplingImagePreviewModal";
import { CalendarMode, ListViewMode } from "./utils";

export interface SamplingTicketListViewProps {
  isMobile: boolean;
  /** Mobile + iPad cảm ứng: danh sách dạng thẻ thay cho bảng */
  cardList: boolean;
  perms: SamplingTicketPermissions;
  view: ListViewMode;
  // thống kê
  stats: SamplingTicketStatsDto | null;
  activeKey: string;
  statsOpen: boolean;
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
  onOpenTestRequest: (row: SamplingTicketListItemDto) => void;
  imagePreview: SamplingImagePreviewState | null;
  onOpenImages: (row: SamplingTicketListItemDto) => void;
  onCloseImages: () => void;
  onRetryImages: () => void;
  onImagesViewDetail: () => void;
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

/** Tab Danh sách / Lịch — cùng kiểu tab các trang khác (Quản lý công việc khoa phòng, Nhân viên...) */
const ViewTabs: React.FC<{ view: ListViewMode; onChange: (v: ListViewMode) => void }> = ({ view, onChange }) => (
  <>
    <div className="statistics-detail-tabs sampling-view-tabs">
      <Radio.Group value={view} onChange={(e) => onChange(e.target.value as ListViewMode)} optionType="button">
        <Radio.Button value="list">
          <UnorderedListOutlined /> Danh sách
        </Radio.Button>
        <Radio.Button value="calendar">
          <CalendarOutlined /> Lịch
        </Radio.Button>
      </Radio.Group>
    </div>
    <div className="sampling-view-tabs-line" />
  </>
);

const SamplingTicketListView: React.FC<SamplingTicketListViewProps> = (p) => {
  const extra = (
    <Space wrap>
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
      <Button icon={<ReloadOutlined />} onClick={p.onReload} title="Tải lại" aria-label="Tải lại" />
    </Space>
  );

  const title = (
    <Space>
      <ExperimentOutlined />
      {p.isMobile ? "Yêu cầu lấy mẫu" : "Danh sách yêu cầu lấy mẫu"}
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
      onEventClick={p.cardList ? p.onOpenMobile : p.onView}
    />
  );

  if (p.cardList) {
    return (
      <Card className="list-card sampling-list-card" title={title} extra={extra} styles={{ body: { padding: 0 } }}>
        <ViewTabs view={p.view} onChange={p.onViewChange} />
        <div className="sampling-card-body">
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
    <div className="sampling-list-page">
      <SamplingStatsCards
        stats={p.stats}
        activeKey={p.activeKey}
        open={p.statsOpen}
        onToggle={p.onToggleStats}
        onSelect={p.onSelectStatusKey}
      />
      <Card className="list-card sampling-list-card" title={title} extra={extra} styles={{ body: { padding: 0 } }}>
        <ViewTabs view={p.view} onChange={p.onViewChange} />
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
            onOpenTestRequest={p.onOpenTestRequest}
            onOpenImages={p.onOpenImages}
            onEdit={p.onEdit}
            onSample={p.onSample}
            onDelete={p.onDelete}
          />
        ) : (
          <div className="sampling-card-pad">{calendar}</div>
        )}
      </Card>
      <SamplingImagePreviewModal
        state={p.imagePreview}
        onClose={p.onCloseImages}
        onRetry={p.onRetryImages}
        onViewDetail={p.onImagesViewDetail}
      />
    </div>
  );
};

export default SamplingTicketListView;
