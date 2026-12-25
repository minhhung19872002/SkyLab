import React from "react";
import {
  Card,
  Table,
  Spin,
  Select,
  Typography,
  Alert,
} from "antd";
import Icon from "../../../components/common/Icon";
import { Column } from "@ant-design/charts";
import { Dayjs } from "dayjs";
import {
  DashboardOverviewDto,
  RevenueByCustomerDto,
  RevenueByContactDto,
  MonthlyRevenueDto,
} from "../../../services/dashboardService";
import {
  getRevenueColumns,
  getRevenueByContactColumns,
  formatCurrency,
} from "../columns";
import DashboardToolbar, { FilterPeriod } from "./DashboardToolbar";
import StatisticsSection, { StatisticsSectionProps } from "./statistics/StatisticsSection";
import "../Dashboard.css";

const { Text } = Typography;

export interface DashboardContainerProps {
  // Filter state
  filterPeriod: FilterPeriod;
  dateRange: [Dayjs, Dayjs];
  isCustomDateRange: boolean;
  selectedCustomer: string | null;
  customerNames: string[];

  // Data state
  loading: boolean;
  error: string | null;
  overview: DashboardOverviewDto | null;
  revenueByCustomer: RevenueByCustomerDto[];
  monthlyRevenue: MonthlyRevenueDto[];

  // Revenue by contact data
  revenueByContact: RevenueByContactDto[];
  selectedContact: string | null;
  monthlyRevenueByContact: MonthlyRevenueDto[];
  contactPersonNames: string[];

  // Loading states
  loadingRevenue: boolean;
  loadingMonthlyRevenue: boolean;
  loadingRevenueByContact: boolean;
  loadingMonthlyRevenueByContact: boolean;

  // Chart config
  chartConfig: any;
  contactChartConfig: any;

  // Phần Thống kê (gộp từ /statistics) — null = không có quyền Thống kê → ẩn
  statistics: StatisticsSectionProps | null;
  refreshing: boolean;
  /** undefined = không có quyền xuất Excel thống kê */
  onExportStatistics?: () => Promise<void>;

  // Handlers
  onPeriodChange: (period: FilterPeriod) => void;
  onDateRangeChange: (dates: [Dayjs | null, Dayjs | null] | null) => void;
  onRefresh: () => void;
  onSelectedCustomerChange: (value: string | null) => void;
  onSelectedContactChange: (value: string | null) => void;
}

// Stats data configuration - all stats in one grid
const getAllStats = (overview: DashboardOverviewDto | null) => {
  const total = (overview?.onTimeTests || 0) + (overview?.lateTests || 0);
  const onTimePercent =
    total > 0 ? Math.round(((overview?.onTimeTests || 0) / total) * 100) : 0;
  const latePercent =
    total > 0 ? Math.round(((overview?.lateTests || 0) / total) * 100) : 0;

  return [
    {
      title: "Tổng số hợp đồng",
      value: overview?.totalContracts || 0,
      iconBg: "contract",
      icon: <Icon name="file-text" />,
    },
    {
      title: "Tổng số mẫu",
      value: (overview?.totalSamples || 0).toLocaleString(),
      iconBg: "sample",
      icon: <Icon name="flask" />,
      valueColor: "#722ED1",
    },
    {
      title: "Tổng doanh thu (Thực thu)",
      value: formatCurrency(overview?.totalRevenue || 0),
      iconBg: "revenue",
      icon: <Icon name="currency-dollar" />,
      valueColor: "#FAAD14",
    },
    {
      title: "Tổng doanh thu thuần",
      value: formatCurrency(overview?.totalGrossRevenue || 0),
      iconBg: "gross-revenue",
      icon: <Icon name="cash-stack" />,
    },
    {
      title: "TN Đúng hạn",
      value: `${onTimePercent}%`,
      iconBg: "ontime",
      icon: <Icon name="check2-circle" />,
    },
    {
      title: "TN Trễ hạn",
      value: `${latePercent}%`,
      iconBg: "late",
      icon: <Icon name="clock" />,
    },
    {
      title: "Chờ phê duyệt",
      value: overview?.pendingApproval || 0,
      iconBg: "pending",
      icon: <Icon name="pencil-square" />,
    },
    {
      title: "Đang thực hiện",
      value: total,
      iconBg: "inprogress",
      icon: <Icon name="flask-florence" />,
    },
  ];
};

const DashboardContainer: React.FC<DashboardContainerProps> = ({
  filterPeriod,
  dateRange,
  isCustomDateRange,
  selectedCustomer,
  customerNames,
  loading,
  error,
  overview,
  revenueByCustomer,
  monthlyRevenue,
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
  statistics,
  refreshing,
  onExportStatistics,
  onPeriodChange,
  onDateRangeChange,
  onRefresh,
  onSelectedCustomerChange,
  onSelectedContactChange,
}) => {
  const revenueColumns = getRevenueColumns();
  const revenueByContactColumns = getRevenueByContactColumns();

  const allStats = getAllStats(overview);

  if (error) {
    return (
      <div>
        <Alert message="Lỗi" description={error} type="error" showIcon />
      </div>
    );
  }

  return (
    <div>
      <DashboardToolbar
        filterPeriod={filterPeriod}
        dateRange={dateRange}
        isCustomDateRange={isCustomDateRange}
        refreshing={refreshing}
        onExport={onExportStatistics}
        onPeriodChange={onPeriodChange}
        onDateRangeChange={onDateRangeChange}
        onRefresh={onRefresh}
      />

      <Spin spinning={loading}>
        {/* Stats Cards Grid */}
        <div className="dashboard-stats-grid">
          {allStats.map((stat, index) => (
            <Card key={index} className="dashboard-stat-card" bordered={false}>
              <div className="dashboard-stat-content">
                <div className="dashboard-stat-info">
                  <Text className="dashboard-stat-title">{stat.title}</Text>
                  <div
                    className="dashboard-stat-value"
                    style={stat.valueColor ? {
                      background: stat.valueColor,
                      WebkitBackgroundClip: 'text',
                      WebkitTextFillColor: 'transparent',
                      backgroundClip: 'text'
                    } : undefined}
                  >
                    {stat.value}
                  </div>
                </div>
                <div className={`dashboard-stat-icon ${stat.iconBg}`}>
                  {stat.icon}
                </div>
              </div>
            </Card>
          ))}
        </div>
      </Spin>

      {/* Revenue Report Section */}
      <Card
        className="dashboard-revenue-card"
        bordered={false}
        title={
          <div className="dashboard-revenue-header">
            <span className="dashboard-revenue-title">
              Báo cáo chi tiết doanh thu
            </span>
            <span className="dashboard-revenue-subtitle">
              Tổng doanh thu theo tháng trong năm {new Date().getFullYear()}
            </span>
          </div>
        }
      >
        <div className="dashboard-revenue-content">
          {/* Revenue Table - Left */}
          <div className="dashboard-revenue-table">
            <Spin spinning={loadingRevenue}>
              <Table
                dataSource={revenueByCustomer}
                columns={revenueColumns}
                rowKey="customerName"
                size="small"
                pagination={false}
                scroll={{ x: 280 }}
                onRow={(record) => ({
                  onClick: () => onSelectedCustomerChange(record.customerName),
                  style: {
                    cursor: "pointer",
                  },
                })}
                rowClassName={(record) =>
                  selectedCustomer === record.customerName ? "selected-row" : ""
                }
              />
            </Spin>
          </div>

          {/* Revenue Chart - Right */}
          <div className="dashboard-revenue-chart">
            <div className="dashboard-revenue-chart-header">
              <Select
                placeholder="Chọn Cơ sở/DN"
                style={{ width: 280 }}
                value={selectedCustomer}
                onChange={onSelectedCustomerChange}
                options={customerNames.map((name) => ({
                  label: name,
                  value: name,
                }))}
                showSearch
                filterOption={(input, option) =>
                  (option?.label ?? "")
                    .toLowerCase()
                    .includes(input.toLowerCase())
                }
              />
            </div>
            <Spin spinning={loadingMonthlyRevenue}>
              {monthlyRevenue.length > 0 ? (
                <Column {...chartConfig} height={300} />
              ) : (
                <div
                  style={{
                    height: 300,
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    color: "#999",
                  }}
                >
                  {selectedCustomer
                    ? "Không có dữ liệu doanh thu cho doanh nghiệp này"
                    : "Chọn một doanh nghiệp để xem biểu đồ"}
                </div>
              )}
            </Spin>
          </div>
        </div>
      </Card>

      {/* Revenue by Contact Person Section */}
      <Card
        className="dashboard-revenue-card"
        bordered={false}
        title={
          <div className="dashboard-revenue-header">
            <span className="dashboard-revenue-title">
              Báo cáo doanh thu theo Người liên hệ
            </span>
            <span className="dashboard-revenue-subtitle">
              Top 10 người liên hệ có doanh thu cao nhất trong năm {new Date().getFullYear()}
            </span>
          </div>
        }
      >
        <div className="dashboard-revenue-content">
          {/* Contact Revenue Table - Left */}
          <div className="dashboard-revenue-table">
            <Spin spinning={loadingRevenueByContact}>
              <Table
                dataSource={revenueByContact}
                columns={revenueByContactColumns}
                rowKey="contactPerson"
                size="small"
                pagination={false}
                scroll={{ x: 280 }}
                onRow={(record) => ({
                  onClick: () => onSelectedContactChange(record.contactPerson),
                  style: {
                    cursor: "pointer",
                  },
                })}
                rowClassName={(record) =>
                  selectedContact === record.contactPerson ? "selected-row" : ""
                }
              />
            </Spin>
          </div>

          {/* Contact Revenue Chart - Right */}
          <div className="dashboard-revenue-chart">
            <div className="dashboard-revenue-chart-header">
              <Select
                placeholder="Chọn Người liên hệ"
                style={{ width: 280 }}
                value={selectedContact}
                onChange={onSelectedContactChange}
                options={contactPersonNames.map((name) => ({
                  label: name,
                  value: name,
                }))}
                showSearch
                filterOption={(input, option) =>
                  (option?.label ?? "")
                    .toLowerCase()
                    .includes(input.toLowerCase())
                }
              />
            </div>
            <Spin spinning={loadingMonthlyRevenueByContact}>
              {monthlyRevenueByContact.length > 0 ? (
                <Column {...contactChartConfig} height={300} />
              ) : (
                <div
                  style={{
                    height: 300,
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    color: "#999",
                  }}
                >
                  {selectedContact
                    ? "Không có dữ liệu doanh thu cho người liên hệ này"
                    : "Chọn một người liên hệ để xem biểu đồ"}
                </div>
              )}
            </Spin>
          </div>
        </div>
      </Card>

      {statistics && <StatisticsSection {...statistics} />}
    </div>
  );
};

export default DashboardContainer;
