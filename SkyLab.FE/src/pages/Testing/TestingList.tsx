import React, { useState, useEffect, useCallback } from "react";
import {
  Card,
  Table,
  Button,
  Space,
  Input,
  Select,
  Radio,
  Typography,
  DatePicker,
} from "antd";
const { RangePicker } = DatePicker;
import Icon, {
  ExperimentOutlined,
  SearchOutlined,
  ReloadOutlined,
  SortAscendingOutlined,
} from "../../components/common/Icon";
import { TestingStatus, TestingTabType } from "../../types/testing";
import { QLKTDisplayStatus } from "../../types/laboratoryTask";
import { SampleAssignmentLogStatisticsDto } from "../../types/qualityManagement";
import { testingService } from "../../services/testingService";
import { useTestingList } from "./hooks";
import { useSampleAssignmentLogForLab } from "./hooks/useSampleAssignmentLogForLab";
import LabSampleAssignmentLogTab, { COLUMN_OPTIONS, ALL_COLUMN_KEYS } from "./components/LabSampleAssignmentLogTab";
import ResponsiveSelect from "../../components/common/ResponsiveSelect";
import { ColumnVisibilitySelector } from "../../components/common";
import { STORAGE_KEYS } from "../../constants/storage";
import { useHeaderHeight } from "../../hooks";
import {
  SAMPLE_LOG_DATE_PLACEHOLDER,
  renderOmittedTags,
} from "../QualityManagement/components/sampleLogToolbar";
import "../../styles/ListCard.css";
import "../Dashboard/Dashboard.css";
import "../QualityManagement/components/SampleAssignmentLogTab.css";
import "./Testing.css";

const { Text } = Typography;

/** Tab "Công việc của Lab": BE (GetListAsync) chỉ tìm theo Số HĐ */
const LAB_TASK_SEARCH_PLACEHOLDER = "Tìm theo Số hợp đồng";

// Extended tab type to include sample assignment log
type ExtendedTabType = TestingTabType | "sample-assignment-log";

const TestingList: React.FC = () => {
  const headerHeight = useHeaderHeight();
  // Tab state - now includes sample-assignment-log
  const [currentTab, setCurrentTab] = useState<ExtendedTabType>(
    "sample-assignment-log",
  );

  const {
    tasks,
    loading,
    searchText,
    sorting,
    selectedStatusCard,
    technicianFilter,
    technicians,
    loadingTechnicians,
    pagination,
    stats,
    columns,
    activeTab,
    dateRange,
    selectedIndicatorIds,
    indicators,
    handleSearch,
    handleSearchInputChange,
    handleSortChange,
    handleStatusFilterChange,
    handleTechnicianFilterChange,
    handleDateRangeChange,
    handleIndicatorChange,
    handleTabChange,
    handleTableChange,
    handleRefresh,
    handleRowDoubleClick,
    getRowClassName,
  } = useTestingList();

  // Determine if showing testing content or sample assignment log
  const isShowingSampleAssignmentLog = currentTab === "sample-assignment-log";

  // Column visibility state for SAL tab (lifted here so gear button lives in Card header)
  const [salVisibleColumns, setSalVisibleColumns] = useState<string[]>(() => {
    const saved = localStorage.getItem(STORAGE_KEYS.TESTING_SAL_VISIBLE_COLUMNS);
    if (saved) {
      try { return JSON.parse(saved); } catch { /* ignore */ }
    }
    return ALL_COLUMN_KEYS;
  });

  const handleSalVisibleColumnsChange = useCallback((keys: string[]) => {
    setSalVisibleColumns(keys);
    localStorage.setItem(STORAGE_KEYS.TESTING_SAL_VISIBLE_COLUMNS, JSON.stringify(keys));
  }, []);

  // Sample assignment log stats & filter
  const [salStats, setSalStats] = useState<SampleAssignmentLogStatisticsDto>({
    total: 0,
    underReview: 0,
    toDo: 0,
    testing: 0,
    waitingApproval: 0,
    resultRejected: 0,
    completed: 0,
  });
  const [salDisplayStatusFilter, setSalDisplayStatusFilter] = useState<
    QLKTDisplayStatus | undefined
  >(undefined);
  // null = no stat card selected (default); tracks which card is active so a card can be toggled off
  const [salSelectedCard, setSalSelectedCard] = useState<string | null>(null);

  const loadSalStats = useCallback(async () => {
    try {
      const result = await testingService.getSampleAssignmentLogStatistics();
      setSalStats(result);
    } catch (error) {
      console.error("Failed to load SAL statistics:", error);
    }
  }, []);

  useEffect(() => {
    if (isShowingSampleAssignmentLog) {
      loadSalStats();
    }
  }, [isShowingSampleAssignmentLog, loadSalStats]);

  // Table data/filters for "Sổ nhận mẫu giao việc" - lifted here so card clicks can
  // drive the status filter and a "mine only" restriction (table defaults to ALL),
  // kept independent from the manually-selectable "Thử nghiệm viên" dropdown.
  const [salFilterMine, setSalFilterMine] = useState(false);
  const salLogData = useSampleAssignmentLogForLab({
    displayStatusFilter: salDisplayStatusFilter,
    restrictToCurrentUser: salFilterMine,
  });
  const { handleTechnicianFilterChange: handleSalTechnicianFilterChangeBase } = salLogData;

  const handleSalDisplayStatusFilterChange = useCallback((value: string) => {
    if (salSelectedCard === value) {
      setSalSelectedCard(null);
      setSalDisplayStatusFilter(undefined);
      setSalFilterMine(false);
    } else {
      setSalSelectedCard(value);
      setSalDisplayStatusFilter(
        value === "all" ? undefined : (Number(value) as QLKTDisplayStatus),
      );
      setSalFilterMine(true);
    }
  }, [salSelectedCard]);

  // Manually changing the technician dropdown exits "mine only" mode
  const handleSalTechnicianFilterChange = useCallback((values: string[]) => {
    setSalFilterMine(false);
    handleSalTechnicianFilterChangeBase(values);
  }, [handleSalTechnicianFilterChangeBase]);

  // Handle tab change - sync with useTestingList for testing tabs
  const handleExtendedTabChange = (value: string) => {
    if (value === "sample-assignment-log") {
      setCurrentTab("sample-assignment-log");
    } else {
      const numericKey = Number(value) as TestingTabType;
      setCurrentTab(numericKey);
      handleTabChange(value);
    }
  };

  // Show extra filters only for "Công việc của Lab" tab
  const isAllTab = activeTab === TestingTabType.All;

  // Override the dropdown's onChange so it resets "mine only" mode (see handleSalTechnicianFilterChange)
  const salLogDataForTab = {
    ...salLogData,
    handleTechnicianFilterChange: handleSalTechnicianFilterChange,
  };

  return (
    <div>
      {/* Statistics Cards */}
      <div className="dashboard-stats-grid testing-stats-grid">
        {(isShowingSampleAssignmentLog
          ? [
              {
                title: "Tổng chỉ tiêu",
                value: salStats.total,
                iconBg: "contract",
                icon: "flask",
                filterValue: "all",
              },
              {
                title: "Đang xem xét",
                value: salStats.underReview,
                iconBg: "pending",
                icon: "search",
                valueColor: "#8C8C8C",
                filterValue: String(QLKTDisplayStatus.UnderReview),
              },
              {
                title: "Cần làm",
                value: salStats.toDo,
                iconBg: "blue",
                icon: "list-task",
                valueColor: "#1890FF",
                filterValue: String(QLKTDisplayStatus.ToDo),
              },
              {
                title: "Đang TN",
                value: salStats.testing,
                iconBg: "late",
                icon: "arrow-repeat",
                valueColor: "#FAAD14",
                filterValue: String(QLKTDisplayStatus.Testing),
              },
              {
                title: "Chờ duyệt",
                value: salStats.waitingApproval,
                iconBg: "red",
                icon: "clock",
                valueColor: "#FA8C16",
                filterValue: String(QLKTDisplayStatus.WaitingQLKTApproval),
              },
              {
                title: "Hoàn thành",
                value: salStats.completed,
                iconBg: "green",
                icon: "check-circle",
                valueColor: "#52C41A",
                filterValue: String(QLKTDisplayStatus.Completed),
              },
            ]
          : [
              {
                title: "Tổng xét nghiệm",
                value: stats.total,
                iconBg: "contract",
                icon: "flask",
                filterValue: "all",
              },
              {
                title: "Chưa bắt đầu",
                value: stats.notStarted,
                iconBg: "pending",
                icon: "hourglass",
                valueColor: "#8C8C8C",
                filterValue: String(TestingStatus.NotStarted),
              },
              {
                title: "Đang thử nghiệm",
                value: stats.inProgress,
                iconBg: "blue",
                icon: "arrow-repeat",
                valueColor: "#1890FF",
                filterValue: String(TestingStatus.InProgress),
              },
              {
                title: "Chờ phê duyệt",
                value: stats.pendingApproval,
                iconBg: "late",
                icon: "clock",
                valueColor: "#FAAD14",
                filterValue: String(TestingStatus.PendingApproval),
              },
              {
                title: "Bị từ chối",
                value: stats.rejected,
                iconBg: "red",
                icon: "x-circle",
                valueColor: "#FF4D4F",
                filterValue: String(TestingStatus.Rejected),
              },
              {
                title: "Hoàn thành",
                value: stats.completed,
                iconBg: "green",
                icon: "check-circle",
                valueColor: "#52C41A",
                filterValue: String(TestingStatus.Completed),
              },
            ]
        ).map((stat, index) => {
          const isActive = isShowingSampleAssignmentLog
            ? salSelectedCard === stat.filterValue
            : selectedStatusCard === stat.filterValue;

          return (
            <Card
              key={index}
              className={`dashboard-stat-card testing-stat-clickable${isActive ? " testing-stat-active" : ""}`}
              bordered={false}
              onClick={() =>
                isShowingSampleAssignmentLog
                  ? handleSalDisplayStatusFilterChange(stat.filterValue)
                  : handleStatusFilterChange(stat.filterValue)
              }
            >
              <div className="dashboard-stat-content">
                <div className="dashboard-stat-info">
                  <Text className="dashboard-stat-title">{stat.title}</Text>
                  <div
                    className="dashboard-stat-value"
                    style={
                      stat.valueColor
                        ? {
                            background: "none",
                            WebkitBackgroundClip: "unset",
                            WebkitTextFillColor: stat.valueColor,
                            backgroundClip: "unset",
                            color: stat.valueColor,
                          }
                        : undefined
                    }
                  >
                    {stat.value}
                  </div>
                </div>
                <div className={`dashboard-stat-icon ${stat.iconBg}`}>
                  <Icon name={stat.icon} />
                </div>
              </div>
            </Card>
          );
        })}
      </div>

      <Card
        className="list-card"
        title={
          <Space>
            <ExperimentOutlined />
            Quản lý thử nghiệm
          </Space>
        }
        extra={
          isShowingSampleAssignmentLog ? (
            <ColumnVisibilitySelector
              options={COLUMN_OPTIONS}
              visibleKeys={salVisibleColumns}
              onChange={handleSalVisibleColumnsChange}
            />
          ) : (
            <Button icon={<ReloadOutlined />} onClick={handleRefresh} />
          )
        }
      >
        {/* Tabs */}
        <div className="statistics-detail-tabs" style={{ padding: "0 16px" }}>
          <Radio.Group
            value={
              currentTab === "sample-assignment-log"
                ? "sample-assignment-log"
                : String(activeTab)
            }
            onChange={(e) => handleExtendedTabChange(e.target.value)}
            optionType="button"
          >
            <Radio.Button value="sample-assignment-log">
              Sổ nhận mẫu giao việc
            </Radio.Button>
            <Radio.Button value={String(TestingTabType.All)}>
              Công việc của Lab
            </Radio.Button>
          </Radio.Group>
        </div>
        <div style={{ borderBottom: "1px solid #f0f0f0" }} />

        {/* Content based on selected tab */}
        {isShowingSampleAssignmentLog ? (
          <LabSampleAssignmentLogTab
            logData={salLogDataForTab}
            visibleColumns={salVisibleColumns}
          />
        ) : (
          <>
            {/* Search & Filter — cùng bố cục 2 dòng với tab Sổ (.sal-toolbar): đủ chỗ hiện trọn placeholder, thiếu thì xuống dòng */}
            <div className="sample-assignment-log-tab">
              <div className="sal-toolbar">
                <div className="sal-toolbar-row">
                  <div className="sal-f-search-button sal-f-search-short">
                    <Input.Search
                      placeholder={LAB_TASK_SEARCH_PLACEHOLDER}
                      title={LAB_TASK_SEARCH_PLACEHOLDER}
                      prefix={<SearchOutlined />}
                      value={searchText}
                      onChange={(e) => handleSearchInputChange(e.target.value)}
                      onSearch={handleSearch}
                      allowClear
                      enterButton
                    />
                  </div>
                  {isAllTab && (
                    <div className="sal-f-date">
                      <RangePicker
                        value={dateRange}
                        onChange={handleDateRangeChange}
                        style={{ width: "100%" }}
                        format="DD/MM/YY"
                        placeholder={SAMPLE_LOG_DATE_PLACEHOLDER}
                        allowClear
                      />
                    </div>
                  )}
                  <div className="sal-f-sort">
                    <Select
                      value={sorting}
                      onChange={handleSortChange}
                      prefix={<SortAscendingOutlined />}
                      popupMatchSelectWidth={false}
                    >
                      <Select.Option value="ContractDate desc">Ngày hợp đồng mới nhất</Select.Option>
                      <Select.Option value="TransferDate desc">Ngày nhận mẫu mới nhất</Select.Option>
                      <Select.Option value="TransferDate">Ngày nhận mẫu cũ nhất</Select.Option>
                      <Select.Option value="RequestCompletionDate desc">Ngày yêu cầu xong mới nhất</Select.Option>
                      <Select.Option value="RequestCompletionDate">Ngày yêu cầu xong cũ nhất</Select.Option>
                    </Select>
                  </div>
                </div>
                <div className="sal-toolbar-row">
                  {isAllTab && (
                    <div className="sal-f-select">
                      <ResponsiveSelect
                        mode="multiple"
                        style={{ width: "100%" }}
                        placeholder="Chọn chỉ tiêu"
                        value={selectedIndicatorIds}
                        onChange={handleIndicatorChange}
                        showSearch
                        filterOption={(input, option) =>
                          ((option?.label as string) ?? "")
                            .toLowerCase()
                            .includes(input.toLowerCase())
                        }
                        options={indicators.map((ind) => ({
                          value: ind.id,
                          label: ind.name,
                        }))}
                        maxTagCount="responsive"
                        maxTagPlaceholder={renderOmittedTags}
                        allowClear
                      />
                    </div>
                  )}
                  <div className="sal-f-select">
                    <Select
                      mode="multiple"
                      style={{ width: "100%" }}
                      placeholder="Chọn thử nghiệm viên"
                      value={technicianFilter}
                      onChange={handleTechnicianFilterChange}
                      allowClear
                      loading={loadingTechnicians}
                      maxTagCount="responsive"
                      maxTagPlaceholder={renderOmittedTags}
                      optionFilterProp="children"
                      showSearch
                    >
                      {technicians.map((tech) => (
                        <Select.Option key={tech.id} value={tech.id}>
                          {tech.displayName || tech.userName}
                        </Select.Option>
                      ))}
                    </Select>
                  </div>
                </div>
              </div>
            </div>

            <Table
              columns={columns}
              dataSource={tasks}
              rowKey="id"
              loading={loading}
              pagination={{
                current: pagination.current,
                pageSize: pagination.pageSize,
                total: pagination.total,
                pageSizeOptions: [50, 100, 150],
                showSizeChanger: true,
                showTotal: (total, range) => (
                  <>
                    Hiển thị{" "}
                    <b>
                      {range[0]}-{range[1]}/{total}
                    </b>
                  </>
                ),
              }}
              onChange={handleTableChange}
              sticky={{ offsetHeader: headerHeight }}
              scroll={{ x: 1000 }}
              onRow={(record) => ({
                onDoubleClick: () => handleRowDoubleClick(record),
                style: { cursor: "pointer" },
              })}
              rowClassName={getRowClassName}
            />
          </>
        )}
      </Card>

      <style>{`
        .urgent-row > td {
          background-color: #fff2f0 !important;
        }
        .urgent-row:hover > td {
          background-color: #ffebe8 !important;
        }
      `}</style>
    </div>
  );
};

export default TestingList;
