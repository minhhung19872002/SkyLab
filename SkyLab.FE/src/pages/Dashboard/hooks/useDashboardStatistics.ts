import { useCallback, useEffect, useMemo, useState } from "react";
import { message } from "antd";
import { Dayjs } from "dayjs";
import {
  statisticsService,
  StatisticsDataDto,
  DepartmentWorkAssignmentDto,
} from "../../../services/statisticsService";
import type { StatisticsSectionProps } from "../components/statistics/StatisticsSection";
import type { DeptWorkView, StatisticsDetailTab } from "../components/statistics/utils";

/**
 * State + API của phần "Thống kê" (trước là trang /statistics) đã gộp vào Báo cáo tổng quan.
 * `enabled = false` (không có quyền Thống kê) → không gọi API, trả về null.
 */
export const useDashboardStatistics = (dateRange: [Dayjs, Dayjs], enabled: boolean) => {
  const [loading, setLoading] = useState(false);
  const [data, setData] = useState<StatisticsDataDto | null>(null);
  const [activeTab, setActiveTab] = useState<StatisticsDetailTab>("monthly");
  const [showFullscreen, setShowFullscreen] = useState(false);
  const [chartReady, setChartReady] = useState(false);
  const [deptWorkView, setDeptWorkView] = useState<DeptWorkView>("table");
  const [hiddenPieItems, setHiddenPieItems] = useState<Set<string>>(new Set());

  const fetchStatistics = useCallback(async () => {
    if (!enabled) return;
    setLoading(true);
    try {
      const result = await statisticsService.getStatisticsData({
        fromDate: dateRange[0].format("YYYY-MM-DD"),
        toDate: dateRange[1].format("YYYY-MM-DD"),
      });
      setData(result);
    } catch (error) {
      console.error("Error fetching statistics:", error);
      message.error("Không thể tải dữ liệu thống kê");
    } finally {
      setLoading(false);
    }
  }, [dateRange, enabled]);

  useEffect(() => {
    fetchStatistics();
  }, [fetchStatistics]);

  // Đợi modal mở xong mới render chart (chart đo kích thước container lúc mount)
  useEffect(() => {
    if (showFullscreen) {
      setChartReady(false);
      const timer = setTimeout(() => setChartReady(true), 100);
      return () => clearTimeout(timer);
    }
    setChartReady(false);
  }, [showFullscreen]);

  const exportExcel = useCallback(async () => {
    try {
      const blob = await statisticsService.exportSoNhanMau({
        fromDate: dateRange[0].format("YYYY-MM-DD"),
        toDate: dateRange[1].format("YYYY-MM-DD"),
      });
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = `BaoCaoChiTiet_${dateRange[0].format("DDMMYYYY")}_${dateRange[1].format("DDMMYYYY")}.xlsx`;
      a.click();
      window.URL.revokeObjectURL(url);
      message.success("Xuất báo cáo thành công");
    } catch (error) {
      console.error("Error exporting statistics:", error);
      message.error("Không thể xuất báo cáo");
    }
  }, [dateRange]);

  const togglePieItem = useCallback((type: string) => {
    setHiddenPieItems((prev) => {
      const next = new Set(prev);
      if (next.has(type)) next.delete(type);
      else next.add(type);
      return next;
    });
  }, []);

  // BE đã trả đúng phòng của chi nhánh đang chọn → hiện tất cả, không lọc theo tên.
  const labStatistics = useMemo(() => data?.labStatistics || [], [data]);

  // Phòng nào chưa có phân công vẫn hiện panel rỗng
  const departmentWorkAssignments = useMemo<DepartmentWorkAssignmentDto[]>(() => {
    const labIds = new Set(labStatistics.map((l) => l.labId));
    const filtered = (data?.departmentWorkAssignments || []).filter((d) => labIds.has(d.labId));
    for (const lab of labStatistics) {
      if (!filtered.find((d) => d.labId === lab.labId)) {
        filtered.push({ labId: lab.labId, labName: lab.labName, totalIndicators: 0, technicians: [] });
      }
    }
    return filtered.sort((a, b) => b.totalIndicators - a.totalIndicators);
  }, [data, labStatistics]);

  const sectionProps: StatisticsSectionProps | null = enabled
    ? {
        loading,
        overview: data?.overview ?? null,
        monthlyTrends: data?.monthlyTrends || [],
        sampleMatrix: data?.sampleMatrix || [],
        workloadByDepartment: data?.workloadByDepartment || [],
        tatCompliance: data?.tatCompliance || [],
        tatStatus: data?.tatStatus ?? null,
        labStatistics,
        regionalBubbles: data?.regionalBubbles || [],
        departmentWorkAssignments,
        activeTab,
        showFullscreen,
        chartReady,
        deptWorkView,
        hiddenPieItems,
        onActiveTabChange: setActiveTab,
        onShowFullscreenChange: setShowFullscreen,
        onDeptWorkViewChange: setDeptWorkView,
        onTogglePieItem: togglePieItem,
      }
    : null;

  return { sectionProps, loading, refetch: fetchStatistics, exportExcel };
};
