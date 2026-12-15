import React, { useCallback, useEffect, useRef, useState } from "react";
import { message } from "antd";
import { Dayjs } from "dayjs";
import {
  auditLogService,
  AuditLogDto,
  AuditLogStatisticsDto,
} from "../../services/auditLogService";
import AuditLogView from "./AuditLog/AuditLogView";
import type { AuditLogTableChange } from "./AuditLog/AuditLogTable";
import {
  AuditLogQuery,
  DEFAULT_QUERY,
  HttpMethodFilter,
  ResultFilter,
  SEARCH_DEBOUNCE_MS,
  hasActiveFilters,
  toListParams,
} from "./AuditLog/utils";

/**
 * Lịch sử thay đổi (audit log). Tìm kiếm, lọc, sắp xếp, phân trang đều gọi server
 * → tổng số / số trang luôn khớp kết quả. Dữ liệu theo chi nhánh đang chọn (header X-Branch-Id).
 */
const AuditLogPage: React.FC = () => {
  const [searchText, setSearchText] = useState("");
  const [query, setQuery] = useState<AuditLogQuery>(DEFAULT_QUERY);
  const [data, setData] = useState<AuditLogDto[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(false);
  const [stats, setStats] = useState<AuditLogStatisticsDto | null>(null);
  const [statsLoading, setStatsLoading] = useState(false);
  const [detailOpen, setDetailOpen] = useState(false);
  const [detail, setDetail] = useState<AuditLogDto | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // Chỉ nhận kết quả của lần gọi mới nhất (gõ tìm nhanh / đổi trang liên tục).
  const listRequestRef = useRef(0);
  const detailIdRef = useRef<string | null>(null);

  const loadData = useCallback(async () => {
    const requestId = ++listRequestRef.current;
    setLoading(true);
    try {
      const result = await auditLogService.getList(toListParams(query));
      if (requestId !== listRequestRef.current) return;

      const items = result.items ?? [];
      const totalCount = result.totalCount ?? 0;
      // Trang hiện tại vượt quá số trang (dữ liệu ít đi) → về trang cuối.
      if (items.length === 0 && totalCount > 0 && query.page > 1) {
        const lastPage = Math.ceil(totalCount / query.pageSize);
        setQuery((q) => ({ ...q, page: lastPage }));
        return;
      }
      setData(items);
      setTotal(totalCount);
    } catch (error) {
      if (requestId !== listRequestRef.current) return;
      console.error("Error loading audit logs:", error);
      message.error("Không thể tải lịch sử thay đổi. Vui lòng thử lại.");
      setData([]);
      setTotal(0);
    } finally {
      if (requestId === listRequestRef.current) setLoading(false);
    }
  }, [query]);

  const loadStatistics = useCallback(async () => {
    setStatsLoading(true);
    try {
      setStats(await auditLogService.getStatistics());
    } catch (error) {
      console.error("Error loading audit log statistics:", error);
    } finally {
      setStatsLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  useEffect(() => {
    loadStatistics();
  }, [loadStatistics]);

  // Gõ tới đâu tìm tới đó (debounce), về trang 1.
  useEffect(() => {
    const keyword = searchText.trim();
    if (keyword === query.keyword) return;
    const timer = setTimeout(() => {
      setQuery((q) => ({ ...q, keyword, page: 1 }));
    }, SEARCH_DEBOUNCE_MS);
    return () => clearTimeout(timer);
  }, [searchText, query.keyword]);

  const handleSearch = useCallback((value: string) => {
    setSearchText(value);
    setQuery((q) => ({ ...q, keyword: value.trim(), page: 1 }));
  }, []);

  const handleMethodChange = useCallback((method: HttpMethodFilter) => {
    setQuery((q) => ({ ...q, method, page: 1 }));
  }, []);

  const handleResultChange = useCallback((result: ResultFilter) => {
    setQuery((q) => ({ ...q, result, page: 1 }));
  }, []);

  const handleDateRangeChange = useCallback((dateRange: [Dayjs, Dayjs] | null) => {
    setQuery((q) => ({ ...q, dateRange, page: 1 }));
  }, []);

  const handleResetFilters = useCallback(() => {
    setSearchText("");
    setQuery((q) => ({ ...DEFAULT_QUERY, pageSize: q.pageSize }));
  }, []);

  const handleRefresh = useCallback(async () => {
    await Promise.all([loadData(), loadStatistics()]);
  }, [loadData, loadStatistics]);

  const handleTableChange = useCallback((change: AuditLogTableChange) => {
    setQuery((q) => {
      const resetPage = change.isSortChange || change.pageSize !== q.pageSize;
      return {
        ...q,
        sortField: change.sortField ?? DEFAULT_QUERY.sortField,
        sortOrder: change.sortOrder ?? DEFAULT_QUERY.sortOrder,
        pageSize: change.pageSize,
        page: resetPage ? 1 : change.page,
      };
    });
  }, []);

  const handleViewDetail = useCallback(async (record: AuditLogDto) => {
    detailIdRef.current = record.id;
    setDetail(record);
    setDetailOpen(true);
    setDetailLoading(true);
    try {
      const full = await auditLogService.get(record.id);
      if (detailIdRef.current === record.id) setDetail(full);
    } catch (error) {
      if (detailIdRef.current !== record.id) return;
      console.error("Error loading audit log detail:", error);
      message.error("Không thể tải chi tiết lịch sử thay đổi.");
    } finally {
      if (detailIdRef.current === record.id) setDetailLoading(false);
    }
  }, []);

  const handleCloseDetail = useCallback(() => {
    detailIdRef.current = null;
    setDetailOpen(false);
    setDetailLoading(false);
  }, []);

  return (
    <AuditLogView
      stats={stats}
      statsLoading={statsLoading}
      searchText={searchText}
      query={query}
      isFiltering={hasActiveFilters(query)}
      data={data}
      total={total}
      loading={loading}
      detailOpen={detailOpen}
      detail={detail}
      detailLoading={detailLoading}
      onSearchTextChange={setSearchText}
      onSearch={handleSearch}
      onMethodChange={handleMethodChange}
      onResultChange={handleResultChange}
      onDateRangeChange={handleDateRangeChange}
      onResetFilters={handleResetFilters}
      onRefresh={handleRefresh}
      onTableChange={handleTableChange}
      onViewDetail={handleViewDetail}
      onCloseDetail={handleCloseDetail}
    />
  );
};

export default AuditLogPage;
