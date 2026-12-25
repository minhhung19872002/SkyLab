import React from "react";
import { getRevenueByContactColumns, getRevenueColumns } from "../../columns";
import type { RevenueReportsProps } from "../../hooks/useRevenueReports";
import MoneyBreakdownSection, { MoneyBreakdownSectionProps } from "./MoneyBreakdownSection";
import ContractRevenueTable, { ContractRevenueTableProps } from "./ContractRevenueTable";
import MonthlyRevenueCard from "./MonthlyRevenueCard";

export interface FinanceTabProps {
  periodLabel: string;
  breakdown: Omit<MoneyBreakdownSectionProps, "periodLabel" | "onOpenContract">;
  contractTable: Omit<ContractRevenueTableProps, "periodLabel" | "onOpenContract">;
  revenueReports: RevenueReportsProps;
  onOpenContract: (id: string) => void;
}

const FinanceTab: React.FC<FinanceTabProps> = ({
  periodLabel,
  breakdown,
  contractTable,
  revenueReports: r,
  onOpenContract,
}) => {
  const year = new Date().getFullYear();
  return (
    <>
      <MoneyBreakdownSection {...breakdown} periodLabel={periodLabel} onOpenContract={onOpenContract} />
      <ContractRevenueTable {...contractTable} periodLabel={periodLabel} onOpenContract={onOpenContract} />

      <MonthlyRevenueCard
        title="Báo cáo chi tiết doanh thu"
        subtitle={`Tổng doanh thu theo tháng trong năm ${year}`}
        columns={getRevenueColumns()}
        rows={r.revenueByCustomer}
        rowKey="customerName"
        selected={r.selectedCustomer}
        names={r.customerNames}
        selectPlaceholder="Chọn Cơ sở/DN"
        noDataText="Không có dữ liệu doanh thu cho doanh nghiệp này"
        noSelectionText="Chọn một doanh nghiệp để xem biểu đồ"
        loadingTable={r.loadingRevenue}
        loadingChart={r.loadingMonthlyRevenue}
        chartConfig={r.chartConfig}
        hasChartData={r.monthlyRevenue.length > 0}
        onSelect={r.onSelectedCustomerChange}
      />

      <MonthlyRevenueCard
        title="Báo cáo doanh thu theo Người liên hệ"
        subtitle={`Top 10 người liên hệ có doanh thu cao nhất trong năm ${year}`}
        columns={getRevenueByContactColumns()}
        rows={r.revenueByContact}
        rowKey="contactPerson"
        selected={r.selectedContact}
        names={r.contactPersonNames}
        selectPlaceholder="Chọn Người liên hệ"
        noDataText="Không có dữ liệu doanh thu cho người liên hệ này"
        noSelectionText="Chọn một người liên hệ để xem biểu đồ"
        loadingTable={r.loadingRevenueByContact}
        loadingChart={r.loadingMonthlyRevenueByContact}
        chartConfig={r.contactChartConfig}
        hasChartData={r.monthlyRevenueByContact.length > 0}
        onSelect={r.onSelectedContactChange}
      />
    </>
  );
};

export default FinanceTab;
