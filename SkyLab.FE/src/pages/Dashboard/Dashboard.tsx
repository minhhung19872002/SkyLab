import React, { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { Dayjs } from "dayjs";
import dashboardService, {
  DashboardOverviewDto,
  SampleCategorySummaryDto,
} from "../../services/dashboardService";
import DashboardContainer from "./components/DashboardContainer";
import type { FilterPeriod, PeriodOption } from "./components/DashboardToolbar";
import { useDashboardStatistics } from "./hooks/useDashboardStatistics";
import { useDashboardFinance } from "./hooks/useDashboardFinance";
import { useRevenueReports } from "./hooks/useRevenueReports";
import { authService } from "../../services/authService";
import { PERMISSIONS } from "../../constants/permissionMapping";
import { PATH_ROUTES } from "../../constants/routes";
import {
  DASHBOARD_TABS,
  DashboardTab,
  getDateRangeForPeriod,
  getPeriodLabel,
  lowerFirst,
} from "./utils";

const Dashboard: React.FC = () => {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();

  // Tab Xu hướng (phần Thống kê cũ) chỉ hiện khi có quyền Thống kê
  const canViewStatistics = authService.hasPermission(PERMISSIONS.Statistics.Default);
  const canExportStatistics = authService.hasPermission(PERMISSIONS.Statistics.Export);

  const tabParam = searchParams.get("tab") as DashboardTab | null;
  const activeTab: DashboardTab =
    tabParam && DASHBOARD_TABS.includes(tabParam) && (tabParam !== "xuhuong" || canViewStatistics)
      ? tabParam
      : "tongquan";

  // Bộ lọc kỳ
  const [filterPeriod, setFilterPeriod] = useState<FilterPeriod>("month");
  const [periodOffset, setPeriodOffset] = useState(0);
  const [isCustomDateRange, setIsCustomDateRange] = useState(false);
  const [dateRange, setDateRange] = useState<[Dayjs, Dayjs]>(() => getDateRangeForPeriod("month"));

  // Tab Tổng quan
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [overview, setOverview] = useState<DashboardOverviewDto | null>(null);
  const [sampleCategories, setSampleCategories] = useState<SampleCategorySummaryDto[]>([]);
  const [loadingCategories, setLoadingCategories] = useState(false);
  const categoriesRangeRef = useRef<string | null>(null);

  const fromDate = dateRange[0].format("YYYY-MM-DD");
  const toDate = dateRange[1].format("YYYY-MM-DD");
  const rangeKey = `${fromDate}|${toDate}`;

  const statistics = useDashboardStatistics(dateRange, canViewStatistics, activeTab === "xuhuong");
  const finance = useDashboardFinance(dateRange, activeTab === "taichinh");
  const revenueReports = useRevenueReports(activeTab === "taichinh");

  const loadOverview = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setOverview(await dashboardService.getDashboardOverview(fromDate, toDate));
    } catch (err: any) {
      console.error("Failed to load overview:", err);
      setError(err?.response?.data?.error?.message || "Không thể tải dữ liệu tổng quan");
    } finally {
      setLoading(false);
    }
  }, [fromDate, toDate]);

  const loadSampleCategories = useCallback(async () => {
    categoriesRangeRef.current = `${fromDate}|${toDate}`;
    setLoadingCategories(true);
    try {
      setSampleCategories(await dashboardService.getSampleCategorySummary(fromDate, toDate));
    } catch (err) {
      console.error("Failed to load sample categories:", err);
    } finally {
      setLoadingCategories(false);
    }
  }, [fromDate, toDate]);

  useEffect(() => {
    loadOverview();
  }, [loadOverview]);

  useEffect(() => {
    if (activeTab === "tongquan" && categoriesRangeRef.current !== rangeKey) {
      loadSampleCategories();
    }
  }, [activeTab, rangeKey, loadSampleCategories]);

  const handleTabChange = useCallback(
    (tab: DashboardTab) => {
      setSearchParams(
        (prev) => {
          const next = new URLSearchParams(prev);
          if (tab === "tongquan") next.delete("tab");
          else next.set("tab", tab);
          return next;
        },
        { replace: true }
      );
    },
    [setSearchParams]
  );

  const handlePeriodChange = (period: PeriodOption) => {
    if (period === "custom") {
      // Giữ khoảng ngày đang xem, mở bộ chọn ngày
      setIsCustomDateRange(true);
      return;
    }
    setFilterPeriod(period);
    setPeriodOffset(0);
    setIsCustomDateRange(false);
    setDateRange(getDateRangeForPeriod(period, 0));
  };

  const handlePeriodShift = (step: -1 | 1) => {
    const next = Math.min(0, periodOffset + step);
    setPeriodOffset(next);
    setDateRange(getDateRangeForPeriod(filterPeriod, next));
  };

  const handleDateRangeChange = (dates: [Dayjs | null, Dayjs | null] | null) => {
    if (dates && dates[0] && dates[1]) {
      setDateRange([dates[0], dates[1]]);
      setIsCustomDateRange(true);
    }
  };

  const handleRefresh = () => {
    loadOverview();
    if (activeTab === "tongquan") loadSampleCategories();
    if (activeTab === "xuhuong") statistics.refetch();
    if (activeTab === "taichinh") {
      finance.refetch();
      revenueReports.refetch();
    }
  };

  const openContract = useCallback(
    (id: string) => navigate(PATH_ROUTES.testRequests.detail(id)),
    [navigate]
  );
  const openFinance = useCallback(() => handleTabChange("taichinh"), [handleTabChange]);

  const periodLabel = getPeriodLabel(filterPeriod, dateRange, isCustomDateRange);
  const periodText = lowerFirst(periodLabel);

  const refreshing =
    loading ||
    (activeTab === "tongquan" && loadingCategories) ||
    (activeTab === "xuhuong" && statistics.loading) ||
    (activeTab === "taichinh" && finance.loading);

  return (
    <DashboardContainer
      error={error}
      activeTab={activeTab}
      onTabChange={handleTabChange}
      toolbar={{
        filterPeriod,
        dateRange,
        isCustomDateRange,
        periodLabel,
        canGoNext: periodOffset < 0,
        refreshing,
        onExport: canExportStatistics ? statistics.exportExcel : undefined,
        onPeriodChange: handlePeriodChange,
        onPeriodShift: handlePeriodShift,
        onDateRangeChange: handleDateRangeChange,
        onRefresh: handleRefresh,
      }}
      overviewTab={{
        loading,
        overview,
        loadingCategories,
        sampleCategories,
        periodLabel: periodText,
        onOpenFinance: openFinance,
      }}
      statistics={statistics.sectionProps}
      financeTab={{
        periodLabel: periodText,
        breakdown: finance.breakdownProps,
        contractTable: finance.contractTableProps,
        revenueReports: revenueReports.props,
        onOpenContract: openContract,
      }}
    />
  );
};

export default Dashboard;
