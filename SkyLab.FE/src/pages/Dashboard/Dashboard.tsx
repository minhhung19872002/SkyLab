import React, { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { Dayjs } from "dayjs";
import dashboardService, {
  DashboardOverviewDto,
  SampleCategorySummaryDto,
} from "../../services/dashboardService";
import DashboardContainer from "./components/DashboardContainer";
import type { FilterPeriod } from "./components/DashboardToolbar";
import { useDashboardStatistics } from "./hooks/useDashboardStatistics";
import { useDashboardFinance } from "./hooks/useDashboardFinance";
import { useRevenueReports } from "./hooks/useRevenueReports";
import { authService } from "../../services/authService";
import { PERMISSIONS } from "../../constants/permissionMapping";
import { PATH_ROUTES } from "../../constants/routes";
import { useHeaderHeight } from "../../hooks";
import {
  DASHBOARD_TABS,
  DashboardTab,
  FINANCE_SECTION_ID,
  getDateRangeForPeriod,
  getPeriodLabel,
  lowerFirst,
} from "./utils";

const Dashboard: React.FC = () => {
  const navigate = useNavigate();
  const headerHeight = useHeaderHeight();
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
  // Phần Tài chính nằm dưới tab Tổng quan
  const finance = useDashboardFinance(dateRange, activeTab === "tongquan");
  const revenueReports = useRevenueReports(activeTab === "tongquan");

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

  const handlePeriodChange = (period: FilterPeriod) => {
    setFilterPeriod(period);
    setIsCustomDateRange(false);
    setDateRange(getDateRangeForPeriod(period));
  };

  const handleDateRangeChange = (dates: [Dayjs | null, Dayjs | null] | null) => {
    if (dates && dates[0] && dates[1]) {
      setDateRange([dates[0], dates[1]]);
      setIsCustomDateRange(true);
    }
  };

  const handleRefresh = () => {
    loadOverview();
    if (activeTab === "tongquan") {
      loadSampleCategories();
      finance.refetch();
      revenueReports.refetch();
    }
    if (activeTab === "xuhuong") statistics.refetch();
  };

  const openContract = useCallback(
    (id: string) => navigate(PATH_ROUTES.testRequests.detail(id)),
    [navigate]
  );
  const openFinance = useCallback(() => {
    document.getElementById(FINANCE_SECTION_ID)?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, []);

  const periodLabel = getPeriodLabel(filterPeriod, dateRange, isCustomDateRange);
  const periodText = lowerFirst(periodLabel);

  const refreshing =
    loading ||
    (activeTab === "tongquan" && (loadingCategories || finance.loading)) ||
    (activeTab === "xuhuong" && statistics.loading);

  return (
    <DashboardContainer
      error={error}
      activeTab={activeTab}
      tabsStickyTop={headerHeight}
      onTabChange={handleTabChange}
      toolbar={{
        filterPeriod,
        dateRange,
        isCustomDateRange,
        refreshing,
        onExport: canExportStatistics ? statistics.exportExcel : undefined,
        onPeriodChange: handlePeriodChange,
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
      finance={{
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
