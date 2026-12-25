import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { message } from "antd";
import { Dayjs } from "dayjs";
import dashboardService, {
  ContractRevenuePagedResult,
  MoneyBreakdownDto,
} from "../../../services/dashboardService";
import { buildMoneyBreakdownView } from "../components/finance/utils";

const PAGE_SIZE = 10;

/**
 * Phần Tài chính (dưới tab Tổng quan): tiền liên kết nền mẫu → chỉ tiêu → hợp đồng + bảng doanh thu theo hợp đồng.
 * Chỉ gọi API khi tab đang mở; đổi kỳ lọc thì tải lại ở lần mở kế tiếp.
 */
export const useDashboardFinance = (dateRange: [Dayjs, Dayjs], enabled: boolean) => {
  const fromDate = dateRange[0].format("YYYY-MM-DD");
  const toDate = dateRange[1].format("YYYY-MM-DD");
  const rangeKey = `${fromDate}|${toDate}`;

  const [breakdown, setBreakdown] = useState<MoneyBreakdownDto | null>(null);
  const [loadingBreakdown, setLoadingBreakdown] = useState(false);
  const [selectedSpecimenKey, setSelectedSpecimenKey] = useState<string | null>(null);
  const [selectedIndicatorId, setSelectedIndicatorId] = useState<string | null>(null);

  const [contracts, setContracts] = useState<ContractRevenuePagedResult | null>(null);
  const [loadingContracts, setLoadingContracts] = useState(false);
  const [page, setPage] = useState(1);
  const [keyword, setKeyword] = useState("");
  const [appliedKeyword, setAppliedKeyword] = useState("");

  const loadedRangeRef = useRef<string | null>(null);

  const loadBreakdown = useCallback(async () => {
    setLoadingBreakdown(true);
    try {
      setBreakdown(await dashboardService.getMoneyBreakdown(fromDate, toDate));
    } catch (err) {
      console.error("Failed to load money breakdown:", err);
      message.error("Không thể tải số liệu tiền theo nền mẫu");
    } finally {
      setLoadingBreakdown(false);
    }
  }, [fromDate, toDate]);

  const loadContracts = useCallback(
    async (targetPage: number, filter: string) => {
      setLoadingContracts(true);
      try {
        setContracts(
          await dashboardService.getContractRevenue(
            fromDate,
            toDate,
            filter.trim(),
            (targetPage - 1) * PAGE_SIZE,
            PAGE_SIZE
          )
        );
      } catch (err) {
        console.error("Failed to load contract revenue:", err);
        message.error("Không thể tải doanh thu theo hợp đồng");
      } finally {
        setLoadingContracts(false);
      }
    },
    [fromDate, toDate]
  );

  // Đổi kỳ → bỏ chọn + về trang 1 (giữ từ khoá tìm kiếm)
  useEffect(() => {
    if (!enabled || loadedRangeRef.current === rangeKey) return;
    loadedRangeRef.current = rangeKey;
    setSelectedSpecimenKey(null);
    setSelectedIndicatorId(null);
    setPage(1);
    loadBreakdown();
    loadContracts(1, appliedKeyword);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [enabled, rangeKey, loadBreakdown, loadContracts]);

  const refetch = useCallback(() => {
    if (loadedRangeRef.current !== rangeKey) return;
    loadBreakdown();
    loadContracts(page, appliedKeyword);
  }, [rangeKey, loadBreakdown, loadContracts, page, appliedKeyword]);

  const view = useMemo(
    () => buildMoneyBreakdownView(breakdown, selectedSpecimenKey, selectedIndicatorId),
    [breakdown, selectedSpecimenKey, selectedIndicatorId]
  );

  const selectSpecimen = useCallback((key: string | null) => {
    setSelectedSpecimenKey(key);
    setSelectedIndicatorId(null);
  }, []);

  const clearSelection = useCallback(() => {
    setSelectedSpecimenKey(null);
    setSelectedIndicatorId(null);
  }, []);

  const search = useCallback(
    (value: string) => {
      setKeyword(value);
      setAppliedKeyword(value);
      setPage(1);
      loadContracts(1, value);
    },
    [loadContracts]
  );

  const changePage = useCallback(
    (nextPage: number) => {
      setPage(nextPage);
      loadContracts(nextPage, appliedKeyword);
    },
    [loadContracts, appliedKeyword]
  );

  return {
    refetch,
    loading: loadingBreakdown || loadingContracts,
    breakdownProps: {
      loading: loadingBreakdown,
      view,
      selectedSpecimenKey,
      selectedIndicatorId,
      onSelectSpecimen: selectSpecimen,
      onSelectIndicator: setSelectedIndicatorId,
      onClearSelection: clearSelection,
    },
    contractTableProps: {
      loading: loadingContracts,
      data: contracts,
      page,
      pageSize: PAGE_SIZE,
      keyword,
      onKeywordChange: setKeyword,
      onSearch: search,
      onPageChange: changePage,
    },
  };
};
