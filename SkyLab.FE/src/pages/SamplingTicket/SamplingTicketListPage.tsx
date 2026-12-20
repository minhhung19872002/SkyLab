import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { App } from "antd";
import dayjs, { Dayjs } from "dayjs";
import { useNavigate, useSearchParams } from "react-router-dom";
import { PATH_ROUTES } from "../../constants/routes";
import { downloadBlobAsFile } from "../../services/importService";
import { samplingTicketService } from "../../services/samplingTicketService";
import { MOBILE_QUERY, useMediaQuery } from "../../hooks/useNavLayout";
import {
  GetSamplingTicketListInput,
  SamplingTicketDisplayStatus,
  SamplingTicketListItemDto,
  SamplingTicketStatsDto,
} from "../../types/samplingTicket";
import SamplingTicketListView from "./SamplingTicketList/SamplingTicketListView";
import type { SamplingImagePreviewState } from "./SamplingTicketList/SamplingImagePreviewModal";
import { CalendarMode, calendarRange, ListViewMode, MOBILE_PAGE_SIZE, shiftAnchor } from "./SamplingTicketList/utils";
import { apiErrorMessage, STATUS_FILTERS, TOUCH_TABLET_QUERY, toApiDate, getSamplingPermissions } from "./shared/utils";

const keyOfStatus = (s?: SamplingTicketDisplayStatus) => STATUS_FILTERS.find((f) => f.status === s)?.key ?? "all";

const SamplingTicketListPage: React.FC = () => {
  const { message } = App.useApp();
  const navigate = useNavigate();
  const isMobile = useMediaQuery(MOBILE_QUERY);
  const isTouchTablet = useMediaQuery(TOUCH_TABLET_QUERY);
  /** Mobile + iPad: danh sách dạng thẻ, "Xem thêm" nối trang (theo mock BA) */
  const cardList = isMobile || isTouchTablet;
  const [searchParams, setSearchParams] = useSearchParams();
  const view: ListViewMode = searchParams.get("view") === "calendar" ? "calendar" : "list";

  const perms = useMemo(getSamplingPermissions, []);

  // ── thống kê ──
  const [stats, setStats] = useState<SamplingTicketStatsDto | null>(null);
  const [statsOpen, setStatsOpen] = useState(true);

  // ── bộ lọc ──
  const [status, setStatus] = useState<SamplingTicketDisplayStatus | undefined>();
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [dateRange, setDateRange] = useState<[Dayjs | null, Dayjs | null] | null>(null);
  const [sorting, setSorting] = useState("");

  // ── danh sách ──
  const [data, setData] = useState<SamplingTicketListItemDto[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(false);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(50);
  const [reloadTick, setReloadTick] = useState(0);
  const requestSeq = useRef(0);

  // ── lịch ──
  const [calendarMode, setCalendarMode] = useState<CalendarMode>("month");
  const [calendarAnchor, setCalendarAnchor] = useState<Dayjs>(() => dayjs().startOf("day"));
  const [calendarEvents, setCalendarEvents] = useState<SamplingTicketListItemDto[]>([]);
  const [calendarLoading, setCalendarLoading] = useState(false);

  const effectivePageSize = cardList ? MOBILE_PAGE_SIZE : pageSize;

  const buildFilter = useCallback((): GetSamplingTicketListInput => {
    const [from, to] = dateRange ?? [null, null];
    return {
      search: search || undefined,
      status,
      fromDate: from ? toApiDate(from) : undefined,
      toDate: to ? toApiDate(to) : undefined,
      sorting: sorting || undefined,
    };
  }, [search, status, dateRange, sorting]);

  const loadStats = useCallback(async () => {
    try {
      setStats(await samplingTicketService.getStats());
    } catch {
      // thống kê lỗi không chặn danh sách
    }
  }, []);

  useEffect(() => {
    loadStats();
  }, [loadStats, reloadTick]);

  // Danh sách (mobile: "Xem thêm" nối trang)
  useEffect(() => {
    if (view !== "list") return;
    const seq = ++requestSeq.current;
    const append = cardList && page > 1;
    setLoading(true);
    samplingTicketService
      .getList({
        ...buildFilter(),
        skipCount: (page - 1) * effectivePageSize,
        maxResultCount: effectivePageSize,
      })
      .then((res) => {
        if (seq !== requestSeq.current) return;
        // trang hiện tại trống (vd: vừa xoá dòng cuối của trang) → lùi về trang trước
        if (!append && page > 1 && res.items.length === 0 && res.totalCount > 0) {
          setPage(Math.ceil(res.totalCount / effectivePageSize));
          return;
        }
        setData((prev) => (append ? [...prev, ...res.items] : res.items));
        setTotal(res.totalCount);
      })
      .catch((err) => {
        if (seq === requestSeq.current) message.error(apiErrorMessage(err, "Không tải được danh sách phiếu lấy mẫu"));
      })
      .finally(() => {
        if (seq === requestSeq.current) setLoading(false);
      });
  }, [view, cardList, page, effectivePageSize, buildFilter, reloadTick, message]);

  // Đổi qua lại mobile/desktop: kích thước trang khác nhau → về trang 1
  const prevCardList = useRef(cardList);
  useEffect(() => {
    if (prevCardList.current === cardList) return;
    prevCardList.current = cardList;
    setPage(1);
  }, [cardList]);

  // Lịch
  useEffect(() => {
    if (view !== "calendar") return;
    let cancelled = false;
    const [from, to] = calendarRange(calendarMode, calendarAnchor);
    setCalendarLoading(true);
    samplingTicketService
      .getCalendar({
        fromDate: toApiDate(from),
        toDate: toApiDate(to),
        search: search || undefined,
        status,
      })
      .then((items) => {
        if (!cancelled) setCalendarEvents(items);
      })
      .catch((err) => {
        if (!cancelled) message.error(apiErrorMessage(err, "Không tải được lịch lấy mẫu"));
      })
      .finally(() => {
        if (!cancelled) setCalendarLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [view, calendarMode, calendarAnchor, search, status, reloadTick, message]);

  // ── handlers ──
  const handleViewChange = useCallback(
    (v: ListViewMode) => {
      const next = new URLSearchParams(searchParams);
      if (v === "calendar") next.set("view", "calendar");
      else next.delete("view");
      setSearchParams(next, { replace: true });
    },
    [searchParams, setSearchParams]
  );

  const handleStatusChange = useCallback((v?: SamplingTicketDisplayStatus) => {
    setStatus(v);
    setPage(1);
  }, []);

  const handleSelectStatusKey = useCallback(
    (key: string) => {
      const f = STATUS_FILTERS.find((x) => x.key === key);
      // bấm lại thẻ đang chọn → bỏ lọc
      handleStatusChange(f?.status === status ? undefined : f?.status);
    },
    [status, handleStatusChange]
  );

  const handleSearch = useCallback(() => {
    setSearch(searchInput.trim());
    setPage(1);
  }, [searchInput]);

  const handleDateRangeChange = useCallback((v: [Dayjs | null, Dayjs | null] | null) => {
    setDateRange(v);
    setPage(1);
  }, []);

  const handleSortingChange = useCallback((v: string) => {
    setSorting(v);
    setPage(1);
  }, []);

  const handlePageChange = useCallback((p: number, ps: number) => {
    setPage(p);
    setPageSize(ps);
  }, []);

  const handleLoadMore = useCallback(() => setPage((p) => p + 1), []);

  const handleReload = useCallback(() => {
    setPage(1);
    setReloadTick((t) => t + 1);
  }, []);

  const handleExport = useCallback(async () => {
    try {
      const blob = await samplingTicketService.exportExcel(buildFilter());
      downloadBlobAsFile(blob, `PhieuLayMau_${dayjs().format("YYYYMMDD_HHmm")}.xlsx`);
    } catch (err) {
      message.error(apiErrorMessage(err, "Xuất Excel thất bại"));
    }
  }, [buildFilter, message]);

  const handleDelete = useCallback(
    async (id: string) => {
      try {
        await samplingTicketService.delete(id);
        message.success("Đã xoá phiếu lấy mẫu");
        // mobile nối trang: tải lại từ đầu để không bị trùng dòng
        if (cardList) setPage(1);
        setReloadTick((t) => t + 1);
      } catch (err) {
        message.error(apiErrorMessage(err, "Xoá phiếu thất bại"));
      }
    },
    [cardList, message]
  );

  const handleView = useCallback(
    (row: SamplingTicketListItemDto) => navigate(PATH_ROUTES.samplingTickets.detail(row.id)),
    [navigate]
  );
  const handleOpenTestRequest = useCallback(
    (row: SamplingTicketListItemDto) => navigate(PATH_ROUTES.testRequests.detail(row.testRequestId)),
    [navigate]
  );
  const handleToggleStats = useCallback(() => setStatsOpen((o) => !o), []);

  /** Modal xem nhanh hình ảnh của phiếu (bấm "N ảnh" ở bảng) */
  const [imagePreview, setImagePreview] = useState<SamplingImagePreviewState | null>(null);
  const imagePreviewSeq = useRef(0);
  const handleOpenImages = useCallback(async (row: SamplingTicketListItemDto) => {
    const seq = ++imagePreviewSeq.current;
    setImagePreview({ open: true, row, ticket: null, loading: true, error: null });
    try {
      const ticket = await samplingTicketService.get(row.id);
      if (seq === imagePreviewSeq.current) setImagePreview((p) => p && { ...p, ticket, loading: false });
    } catch (err) {
      if (seq === imagePreviewSeq.current)
        setImagePreview((p) => p && { ...p, loading: false, error: apiErrorMessage(err, "Không tải được hình ảnh") });
    }
  }, []);
  const handleCloseImages = useCallback(() => {
    imagePreviewSeq.current++;
    setImagePreview((p) => p && { ...p, open: false });
  }, []);
  const handleRetryImages = useCallback(() => {
    if (imagePreview) handleOpenImages(imagePreview.row);
  }, [imagePreview, handleOpenImages]);
  const handleImagesViewDetail = useCallback(() => {
    if (imagePreview) navigate(PATH_ROUTES.samplingTickets.detail(imagePreview.row.id));
  }, [imagePreview, navigate]);
  const handleEdit = useCallback(
    (row: SamplingTicketListItemDto) => navigate(PATH_ROUTES.samplingTickets.edit(row.id)),
    [navigate]
  );
  const handleSample = useCallback(
    (row: SamplingTicketListItemDto) => navigate(PATH_ROUTES.samplingTickets.sampling(row.id)),
    [navigate]
  );

  /** Mobile: phiếu chưa lấy / trễ hạn mở thẳng màn lấy mẫu, còn lại mở xem phiếu */
  const handleOpenMobile = useCallback(
    (row: SamplingTicketListItemDto) => {
      const canGoSampling =
        perms.canSample &&
        (row.displayStatus === SamplingTicketDisplayStatus.NotSampled ||
          row.displayStatus === SamplingTicketDisplayStatus.Overdue);
      navigate(
        canGoSampling ? PATH_ROUTES.samplingTickets.sampling(row.id) : PATH_ROUTES.samplingTickets.detail(row.id)
      );
    },
    [navigate, perms.canSample]
  );

  const handleCalendarPrev = useCallback(
    () => setCalendarAnchor((a) => shiftAnchor(calendarMode, a, -1)),
    [calendarMode]
  );
  const handleCalendarNext = useCallback(
    () => setCalendarAnchor((a) => shiftAnchor(calendarMode, a, 1)),
    [calendarMode]
  );
  const handleCalendarToday = useCallback(() => setCalendarAnchor(dayjs().startOf("day")), []);
  const handleCalendarOpenDay = useCallback((d: Dayjs) => {
    setCalendarAnchor(d.startOf("day"));
    setCalendarMode("day");
  }, []);

  return (
    <SamplingTicketListView
      isMobile={isMobile}
      cardList={cardList}
      perms={perms}
      view={view}
      stats={stats}
      activeKey={keyOfStatus(status)}
      statsOpen={statsOpen}
      onToggleStats={handleToggleStats}
      searchInput={searchInput}
      status={status}
      dateRange={dateRange}
      sorting={sorting}
      data={data}
      loading={loading}
      page={page}
      pageSize={pageSize}
      total={total}
      calendarMode={calendarMode}
      calendarAnchor={calendarAnchor}
      calendarEvents={calendarEvents}
      calendarLoading={calendarLoading}
      onViewChange={handleViewChange}
      onSelectStatusKey={handleSelectStatusKey}
      onSearchInputChange={setSearchInput}
      onSearch={handleSearch}
      onStatusChange={handleStatusChange}
      onDateRangeChange={handleDateRangeChange}
      onSortingChange={handleSortingChange}
      onPageChange={handlePageChange}
      onLoadMore={handleLoadMore}
      onReload={handleReload}
      onExport={handleExport}
      onCreate={() => navigate(PATH_ROUTES.samplingTickets.create)}
      onView={handleView}
      onOpenTestRequest={handleOpenTestRequest}
      imagePreview={imagePreview}
      onOpenImages={handleOpenImages}
      onCloseImages={handleCloseImages}
      onRetryImages={handleRetryImages}
      onImagesViewDetail={handleImagesViewDetail}
      onEdit={handleEdit}
      onSample={handleSample}
      onOpenMobile={handleOpenMobile}
      onDelete={handleDelete}
      onCalendarModeChange={setCalendarMode}
      onCalendarPrev={handleCalendarPrev}
      onCalendarNext={handleCalendarNext}
      onCalendarToday={handleCalendarToday}
      onCalendarOpenDay={handleCalendarOpenDay}
    />
  );
};

export default SamplingTicketListPage;
