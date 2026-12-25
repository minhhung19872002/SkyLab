import type { ColumnsType } from "antd/es/table";
import {
  RevenueByCustomerDto,
  RevenueByContactDto,
} from "../../../services/dashboardService";

export const formatCurrency = (value: number): string => {
  return new Intl.NumberFormat("vi-VN", {
    style: "currency",
    currency: "VND",
    maximumFractionDigits: 0,
  }).format(value);
};

// Format currency in short form (e.g., 6tr, 1.5tỷ)
export const formatCurrencyShort = (value: number): string => {
  if (value >= 1000000000) {
    const billions = value / 1000000000;
    return `${billions % 1 === 0 ? billions.toFixed(0) : billions.toFixed(1)}tỷ`;
  }
  if (value >= 1000000) {
    const millions = value / 1000000;
    return `${millions % 1 === 0 ? millions.toFixed(0) : millions.toFixed(1)}tr`;
  }
  if (value >= 1000) {
    const thousands = value / 1000;
    return `${thousands % 1 === 0 ? thousands.toFixed(0) : thousands.toFixed(1)}k`;
  }
  return value.toString();
};

export const getRevenueColumns = (): ColumnsType<RevenueByCustomerDto> => [
  {
    title: "Cơ sở/Doanh nghiệp",
    dataIndex: "customerName",
    key: "customerName",
    width: 150,
    ellipsis: true,
  },
  {
    title: "Mẫu",
    dataIndex: "totalSamples",
    key: "totalSamples",
    width: 70,
    align: "center" as const,
  },
  {
    title: "Chỉ tiêu",
    dataIndex: "totalIndicators",
    key: "totalIndicators",
    width: 80,
    align: "center" as const,
  },
  {
    title: "Doanh thu",
    dataIndex: "revenue",
    key: "revenue",
    width: 130,
    align: "right" as const,
    render: (value: number) => formatCurrency(value),
  },
];

export const getRevenueByContactColumns = (): ColumnsType<RevenueByContactDto> => [
  {
    title: "Người liên hệ",
    dataIndex: "contactPerson",
    key: "contactPerson",
    width: 150,
    ellipsis: true,
  },
  {
    title: "Mẫu",
    dataIndex: "totalSamples",
    key: "totalSamples",
    width: 70,
    align: "center" as const,
  },
  {
    title: "Chỉ tiêu",
    dataIndex: "totalIndicators",
    key: "totalIndicators",
    width: 80,
    align: "center" as const,
  },
  {
    title: "Doanh thu",
    dataIndex: "revenue",
    key: "revenue",
    width: 130,
    align: "right" as const,
    render: (value: number) => formatCurrency(value),
  },
];
