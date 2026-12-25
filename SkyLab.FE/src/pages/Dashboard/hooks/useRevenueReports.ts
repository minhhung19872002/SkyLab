import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import dayjs from "dayjs";
import dashboardService, {
  MonthlyRevenueDto,
  RevenueByContactDto,
  RevenueByCustomerDto,
} from "../../../services/dashboardService";
import { formatCurrency } from "../columns";
import { formatCurrencyShort } from "../columns/dashboardColumns";

/** Cấu hình cột doanh thu theo tháng (dùng chung cho 2 báo cáo) */
const buildMonthlyChartConfig = (data: MonthlyRevenueDto[], color: string) => ({
  // BE trả nhãn rút gọn "Th1" → hiện đầy đủ "Tháng 1"
  data: data.map((item) => ({ month: `Tháng ${item.month}`, revenue: item.revenue })),
  xField: "month",
  yField: "revenue",
  color,
  columnStyle: { radius: [4, 4, 0, 0] },
  axis: {
    // Nhãn "Tháng 1…12" dài → tự xoay khi thẻ hẹp (2 thẻ chung 1 hàng)
    x: { labelAutoRotate: true, label: { style: { fill: "#8C8C8C", fontSize: 12 } } },
    y: {
      labelFormatter: (v: number) => formatCurrencyShort(v),
      label: { style: { fill: "#8C8C8C", fontSize: 12 } },
    },
  },
  label: false,
  tooltip: {
    items: [{ channel: "y", name: "Doanh thu", valueFormatter: (v: number) => formatCurrency(v) }],
  },
});

/**
 * "Báo cáo chi tiết doanh thu" + "Báo cáo doanh thu theo Người liên hệ" (phần Tài chính dưới tab Tổng quan).
 * Không phụ thuộc kỳ lọc (theo năm hiện tại, như trước) → chỉ tải 1 lần khi tab mở lần đầu.
 */
export const useRevenueReports = (enabled: boolean) => {
  const [revenueByCustomer, setRevenueByCustomer] = useState<RevenueByCustomerDto[]>([]);
  const [selectedCustomer, setSelectedCustomer] = useState<string | null>(null);
  const [monthlyRevenue, setMonthlyRevenue] = useState<MonthlyRevenueDto[]>([]);
  const [customerNames, setCustomerNames] = useState<string[]>([]);

  const [revenueByContact, setRevenueByContact] = useState<RevenueByContactDto[]>([]);
  const [selectedContact, setSelectedContact] = useState<string | null>(null);
  const [monthlyRevenueByContact, setMonthlyRevenueByContact] = useState<MonthlyRevenueDto[]>([]);
  const [contactPersonNames, setContactPersonNames] = useState<string[]>([]);

  const [loadingRevenue, setLoadingRevenue] = useState(false);
  const [loadingMonthlyRevenue, setLoadingMonthlyRevenue] = useState(false);
  const [loadingRevenueByContact, setLoadingRevenueByContact] = useState(false);
  const [loadingMonthlyRevenueByContact, setLoadingMonthlyRevenueByContact] = useState(false);

  const loadedRef = useRef(false);

  const load = useCallback(async () => {
    setLoadingRevenue(true);
    setLoadingRevenueByContact(true);
    const [customers, customerList, contacts, contactList] = await Promise.allSettled([
      dashboardService.getRevenueByCustomer(0, 10),
      dashboardService.getCustomerNames(),
      dashboardService.getRevenueByContact(0, 10),
      dashboardService.getContactPersonNames(),
    ]);
    if (customers.status === "fulfilled") {
      const items = customers.value.items || [];
      setRevenueByCustomer(items);
      setSelectedCustomer((prev) => prev ?? items[0]?.customerName ?? null);
    } else console.error("Failed to load revenue by customer:", customers.reason);
    if (customerList.status === "fulfilled") setCustomerNames(customerList.value);
    if (contacts.status === "fulfilled") {
      const items = contacts.value.items || [];
      setRevenueByContact(items);
      setSelectedContact((prev) => prev ?? items[0]?.contactPerson ?? null);
    } else console.error("Failed to load revenue by contact:", contacts.reason);
    if (contactList.status === "fulfilled") setContactPersonNames(contactList.value);
    setLoadingRevenue(false);
    setLoadingRevenueByContact(false);
  }, []);

  useEffect(() => {
    if (!enabled || loadedRef.current) return;
    loadedRef.current = true;
    load();
  }, [enabled, load]);

  useEffect(() => {
    if (!selectedCustomer) return;
    let cancelled = false;
    setLoadingMonthlyRevenue(true);
    dashboardService
      .getMonthlyRevenue(selectedCustomer, dayjs().year())
      .then((data) => !cancelled && setMonthlyRevenue(data))
      .catch((err) => console.error("Failed to load monthly revenue:", err))
      .finally(() => !cancelled && setLoadingMonthlyRevenue(false));
    return () => {
      cancelled = true;
    };
  }, [selectedCustomer]);

  useEffect(() => {
    if (!selectedContact) return;
    let cancelled = false;
    setLoadingMonthlyRevenueByContact(true);
    dashboardService
      .getMonthlyRevenueByContact(selectedContact, dayjs().year())
      .then((data) => !cancelled && setMonthlyRevenueByContact(data))
      .catch((err) => console.error("Failed to load monthly revenue by contact:", err))
      .finally(() => !cancelled && setLoadingMonthlyRevenueByContact(false));
    return () => {
      cancelled = true;
    };
  }, [selectedContact]);

  const chartConfig = useMemo(() => buildMonthlyChartConfig(monthlyRevenue, "#597EF7"), [monthlyRevenue]);
  const contactChartConfig = useMemo(
    () => buildMonthlyChartConfig(monthlyRevenueByContact, "#36CFC9"),
    [monthlyRevenueByContact]
  );

  const refetch = useCallback(() => {
    if (loadedRef.current) load();
  }, [load]);

  return {
    refetch,
    props: {
      revenueByCustomer,
      selectedCustomer,
      monthlyRevenue,
      customerNames,
      revenueByContact,
      selectedContact,
      monthlyRevenueByContact,
      contactPersonNames,
      loadingRevenue,
      loadingMonthlyRevenue,
      loadingRevenueByContact,
      loadingMonthlyRevenueByContact,
      chartConfig,
      contactChartConfig,
      onSelectedCustomerChange: setSelectedCustomer,
      onSelectedContactChange: setSelectedContact,
    },
  };
};

export type RevenueReportsProps = ReturnType<typeof useRevenueReports>["props"];
