import React, { useMemo, useCallback, useState, useEffect } from "react";
import { Table, Input, Select, Tag, Pagination, DatePicker } from "antd";
import { SearchOutlined, SortAscendingOutlined } from "@ant-design/icons";
import ResponsiveSelect from "../../../components/common/ResponsiveSelect";
import { EllipsisTooltip } from "../../../components/common";
import type { ColumnsType } from "antd/es/table";
import dayjs from "dayjs";

const { RangePicker } = DatePicker;
import { useSampleAssignmentLog } from "../hooks/useSampleAssignmentLog";
import {
  SampleAssignmentLogDto,
  QLCLDisplayStatus,
  QLCLDisplayStatusLabels,
  QLCLDisplayStatusColors,
} from "../../../types/qualityManagement";

import { IndicatorApprovalStatus } from "../../../types/laboratoryTask";
import { useHeaderHeight } from "../../../hooks";
import {
  getSampleLogDeadlineDays,
  nearestDeadlineByGroup,
} from "../../../utils/requestDeadline";
import { DeadlineGroupText, SampleLogColorLegend } from "./SampleLogDeadline";
import {
  buildIndicatorColumns,
  calcParentIndicatorSpans,
  type ParentIndicatorSpanFields,
} from "./SampleLogIndicatorColumns";

import "../../../styles/ListCard.css";
import {
  SAMPLE_LOG_DATE_PLACEHOLDER,
  SAMPLE_LOG_SEARCH_PLACEHOLDER,
  renderOmittedTags,
} from "./sampleLogToolbar";
import "./SampleAssignmentLogTab.css";

// Helper to format date
const formatDate = (date?: string) => {
  if (!date) return "-";
  return dayjs(date).format("DD/MM/YYYY");
};

// Helper to get date string for comparison (only date part, not time)
const getDateKey = (date?: string): string => {
  if (!date) return "";
  return dayjs(date).format("YYYY-MM-DD");
};

// Process data to add rowSpan info for contract, sample-level columns, date columns, and personnel columns
interface ProcessedLogItem extends SampleAssignmentLogDto, ParentIndicatorSpanFields {
  contractRowSpan: number;
  sampleRowSpan: number;
  transferDateRowSpan: number;
  requestCompletionDateRowSpan: number;
  testDateRowSpan: number;
  technicalManagerRowSpan: number;
  technicianRowSpan: number;
  entryDateRowSpan: number;
  qlktApprovalDateRowSpan: number;
  /** Số ngày tới hạn của dòng nếu đang trong vùng cảnh báo, ngược lại null */
  _deadlineDays: number | null;
  /** Hạn gần nhất trong Số HĐ / trong mẫu (undefined = không cảnh báo) */
  _contractDeadlineDays?: number;
  _sampleDeadlineDays?: number;
  _rowKey: string;
  _rowIndex: number;
  _contractGroupStart: number;
  _contractGroupEnd: number;
}

// Trang QLCL: dòng đã xong (đã/chờ phát hành, hủy yêu cầu) → không tô màu, không cảnh báo hạn
const isQlclRowDone = (record: SampleAssignmentLogDto): boolean =>
  record.isReportPublished ||
  record.qlclDisplayStatus === QLCLDisplayStatus.Published ||
  record.qlclDisplayStatus === QLCLDisplayStatus.WaitingForPublishing ||
  record.qlclDisplayStatus === QLCLDisplayStatus.RequestCancelled;

const processDataForRowSpan = (
  data: SampleAssignmentLogDto[],
): ProcessedLogItem[] => {
  if (data.length === 0) return [];

  const result: ProcessedLogItem[] = new Array(data.length);

  // Calculate contract groups (start and end indices for each contract group)
  const contractGroups: { start: number; end: number }[] = [];
  let i = 0;
  while (i < data.length) {
    const currentContract = data[i].contractNumber || "";
    let j = i + 1;
    while (
      j < data.length &&
      (data[j].contractNumber || "") === currentContract
    ) {
      j++;
    }
    contractGroups.push({ start: i, end: j - 1 });
    i = j;
  }

  const deadlineDays = data.map((item) =>
    getSampleLogDeadlineDays(item, isQlclRowDone(item)),
  );
  const contractDeadlines = nearestDeadlineByGroup(
    data,
    (_, idx) => deadlineDays[idx],
    (item) => item.contractNumber || "",
  );
  const sampleDeadlines = nearestDeadlineByGroup(
    data,
    (_, idx) => deadlineDays[idx],
    (item) => String(item.sampleId),
  );

  // Helper: calculate consecutive spans for a field within contract boundaries
  const calculateFieldSpansWithinContract = (
    fieldGetter: (item: SampleAssignmentLogDto) => string,
  ): number[] => {
    const spans: number[] = new Array(data.length).fill(1);
    for (const group of contractGroups) {
      let idx = group.start;
      while (idx <= group.end) {
        const currentValue = fieldGetter(data[idx]);
        let spanCount = 1;
        while (
          idx + spanCount <= group.end &&
          fieldGetter(data[idx + spanCount]) === currentValue
        ) {
          spanCount++;
        }
        spans[idx] = spanCount;
        for (let k = idx + 1; k < idx + spanCount; k++) {
          spans[k] = 0;
        }
        idx += spanCount;
      }
    }
    return spans;
  };

  // Calculate sample spans within each contract group
  const sampleSpans: number[] = new Array(data.length).fill(0);
  for (const group of contractGroups) {
    let si = group.start;
    while (si <= group.end) {
      const currentSampleId = data[si].sampleId;
      let count = 1;
      while (
        si + count <= group.end &&
        data[si + count].sampleId === currentSampleId
      ) {
        count++;
      }
      sampleSpans[si] = count;
      si += count;
    }
  }

  // Calculate personnel spans within contract
  const technicalManagerSpans = calculateFieldSpansWithinContract(
    (item) => item.technicalManagerName || "",
  );
  const technicianSpans = calculateFieldSpansWithinContract(
    (item) => item.technicianName || "",
  );
  const parentIndicatorSpans = calcParentIndicatorSpans(data);

  // Process each row within its contract group
  for (const group of contractGroups) {
    const contractSpan = group.end - group.start + 1;

    for (let idx = group.start; idx <= group.end; idx++) {
      const currentItem = data[idx];

      // Date forward-looking: within same sample AND same contract group
      const calcDateSpan = (
        dateGetter: (item: SampleAssignmentLogDto) => string,
      ): number => {
        const currentDate = dateGetter(currentItem);
        let span = 1;
        for (
          let k = idx + 1;
          k <= group.end && data[k].sampleId === currentItem.sampleId;
          k++
        ) {
          if (dateGetter(data[k]) === currentDate) span++;
          else break;
        }
        return span;
      };

      let transferDateSpan = calcDateSpan((d) => getDateKey(d.transferDate));
      let requestDateSpan = calcDateSpan((d) =>
        getDateKey(d.requestCompletionDate),
      );
      let testDateSpan = calcDateSpan((d) => getDateKey(d.testDate));
      let entryDateSpan = calcDateSpan((d) => getDateKey(d.entryDate));
      let qlktApprovalDateSpan = calcDateSpan((d) =>
        getDateKey(d.qlktApprovalDate),
      );

      // Zero-out if previous row in same sample AND same contract has same date
      const isPrevSameSample =
        idx > group.start &&
        data[idx - 1].sampleId === currentItem.sampleId;

      if (isPrevSameSample) {
        const prev = data[idx - 1];
        if (getDateKey(currentItem.transferDate) === getDateKey(prev.transferDate))
          transferDateSpan = 0;
        if (getDateKey(currentItem.requestCompletionDate) === getDateKey(prev.requestCompletionDate))
          requestDateSpan = 0;
        if (getDateKey(currentItem.testDate) === getDateKey(prev.testDate))
          testDateSpan = 0;
        if (getDateKey(currentItem.entryDate) === getDateKey(prev.entryDate))
          entryDateSpan = 0;
        if (getDateKey(currentItem.qlktApprovalDate) === getDateKey(prev.qlktApprovalDate))
          qlktApprovalDateSpan = 0;
      }

      result[idx] = {
        ...currentItem,
        contractRowSpan: idx === group.start ? contractSpan : 0,
        sampleRowSpan: sampleSpans[idx],
        transferDateRowSpan: transferDateSpan,
        requestCompletionDateRowSpan: requestDateSpan,
        testDateRowSpan: testDateSpan,
        technicalManagerRowSpan: technicalManagerSpans[idx],
        technicianRowSpan: technicianSpans[idx],
        entryDateRowSpan: entryDateSpan,
        qlktApprovalDateRowSpan: qlktApprovalDateSpan,
        _parentIndicatorRowSpan: parentIndicatorSpans[idx],
        _deadlineDays: deadlineDays[idx],
        _contractDeadlineDays: contractDeadlines.get(currentItem.contractNumber || ""),
        _sampleDeadlineDays: sampleDeadlines.get(String(currentItem.sampleId)),
        _rowKey:`${currentItem.indicatorId}_${idx}`,
        _rowIndex: idx,
        _contractGroupStart: group.start,
        _contractGroupEnd: group.end,
      };
    }
  }

  return result;
};

// Determine row color class based on highlighting rules (QLCL page)
const getRowColorClass = (record: ProcessedLogItem): string => {
  // Skip if report published or completed
  if (isQlclRowDone(record)) {
    return "";
  }

  // Red: sắp tới hạn / trễ hạn (≤ 14 ngày tới Ngày YC xong) — ưu tiên hơn vàng/tím (BA TIHE_3011)
  if (record._deadlineDays !== null) {
    return "row-red";
  }

  // Purple: Chờ QLCL duyệt
  if (record.qlclDisplayStatus === QLCLDisplayStatus.WaitingQLCLApproval) {
    return "row-purple";
  }

  // Yellow: Chờ QLKT duyệt hoặc đã nhập KQ chờ duyệt
  if (
    record.qlclDisplayStatus === QLCLDisplayStatus.WaitingQLKTApproval ||
    record.indicatorApprovalStatus === IndicatorApprovalStatus.Entered
  ) {
    return "row-yellow";
  }

  // Red: Đang TN hoặc cần làm
  if (
    record.qlclDisplayStatus === QLCLDisplayStatus.ToDo ||
    record.qlclDisplayStatus === QLCLDisplayStatus.Testing
  ) {
    return "row-red";
  }

  return "";
};

export interface AssignmentLogControls {
  reload: () => void;
  statistics: import("../../../types/qualityManagement").QLCLSampleAssignmentLogStatisticsDto | null;
  qlclDisplayStatuses: number[] | undefined;
  handleQlclStatusFilter: (statuses: number[] | undefined) => void;
  dateRange: [dayjs.Dayjs, dayjs.Dayjs] | null;
  laboratoryIds: string[];
  laboratories: import("../../../services/masterDataService").LaboratoryDto[];
  handleDateRangeChange: (dates: [dayjs.Dayjs | null, dayjs.Dayjs | null] | null) => void;
  handleLaboratoryChange: (values: string[]) => void;
  /** Xuất Excel theo filter đang chọn (Promise luôn resolve, lỗi đã báo trong hook) */
  exportExcel: () => Promise<void>;
}

interface SampleAssignmentLogTabProps {
  onRegisterControls?: (controls: AssignmentLogControls) => void;
}

const SampleAssignmentLogTab: React.FC<SampleAssignmentLogTabProps> = ({ onRegisterControls }) => {
  const headerHeight = useHeaderHeight();
  const {
    loading,
    data,
    statistics,
    sorting,
    pagination,
    qlclDisplayStatuses,
    dateRange,
    laboratoryIds,
    laboratories,
    indicatorIds,
    indicators,
    methodIds,
    methods,
    handleSearch,
    handleSortChange,
    handleQlclStatusFilter,
    handleDateRangeChange,
    handleLaboratoryChange,
    handleIndicatorChange,
    handleMethodChange,
    handleExportExcel,
    handleTableChange,
    handleRowDoubleClick,
    handleReload,
  } = useSampleAssignmentLog();

  // Register controls to parent
  useEffect(() => {
    onRegisterControls?.({
      reload: handleReload,
      statistics,
      qlclDisplayStatuses,
      handleQlclStatusFilter,
      dateRange,
      laboratoryIds,
      laboratories,
      handleDateRangeChange,
      handleLaboratoryChange,
      exportExcel: handleExportExcel,
    });
  }, [onRegisterControls, handleReload, statistics, qlclDisplayStatuses, handleQlclStatusFilter, dateRange, laboratoryIds, laboratories, handleDateRangeChange, handleLaboratoryChange, handleExportExcel]);

  // Dropdown lọc: tất cả chỉ tiêu / phương pháp, mục ngừng có ghi chú
  const indicatorOptions = useMemo(
    () => indicators.map((ind) => ({
      value: ind.id,
      label: ind.isActive ? ind.name : `${ind.name} (ngừng)`,
    })),
    [indicators],
  );
  const methodOptions = useMemo(
    () => methods.map((m) => ({
      value: m.id,
      label: m.isActive ? m.name : `${m.name} (ngừng)`,
    })),
    [methods],
  );

  // Process data for row spanning
  const processedData = useMemo(() => processDataForRowSpan(data), [data]);

  // Count unique contracts in current page for display
  const uniqueContractCount = useMemo(() => {
    const contracts = new Set(data.map((item) => item.contractNumber));
    return contracts.size;
  }, [data]);

  // State for hover - track which row index is being hovered
  const [hoveredRowIndex, setHoveredRowIndex] = useState<number | null>(null);

  // Check if a cell with rowSpan should be highlighted
  // A cell at rowIndex with rowSpan N covers rows [rowIndex, rowIndex + N - 1]
  // It should be highlighted if hoveredRowIndex is within that range
  const isCellHovered = useCallback(
    (cellRowIndex: number, rowSpan: number): boolean => {
      if (hoveredRowIndex === null) return false;
      if (rowSpan <= 1) return false;
      // Cell covers rows from cellRowIndex to cellRowIndex + rowSpan - 1
      return (
        hoveredRowIndex >= cellRowIndex &&
        hoveredRowIndex < cellRowIndex + rowSpan
      );
    },
    [hoveredRowIndex],
  );

  const handleRowMouseEnter = useCallback((record: ProcessedLogItem) => {
    setHoveredRowIndex(record._rowIndex);
  }, []);

  const handleRowMouseLeave = useCallback(() => {
    setHoveredRowIndex(null);
  }, []);

  // Build columns with rowSpan support
  const columns: ColumnsType<ProcessedLogItem> = useMemo(
    () => [
      {
        title: "Số hợp đồng",
        dataIndex: "contractNumber",
        key: "contractNumber",
        width: 130,
        fixed: "left",
        onCell: (record) => ({
          rowSpan: record.contractRowSpan,
          className: isCellHovered(record._rowIndex, record.contractRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (text: string, record) => (
          <DeadlineGroupText text={text} deadlineDays={record._contractDeadlineDays} />
        ),
      },
      {
        title: "Mã số mẫu",
        dataIndex: "sampleCode",
        key: "sampleCode",
        width: 120,
        onCell: (record) => ({
          rowSpan: record.sampleRowSpan,
          className: isCellHovered(record._rowIndex, record.sampleRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (text: string, record) => (
          <DeadlineGroupText text={text} deadlineDays={record._sampleDeadlineDays} />
        ),
      },
      {
        title: "Tên mẫu",
        dataIndex: "sampleName",
        key: "sampleName",
        width: 150,
        onCell: (record) => ({
          rowSpan: record.sampleRowSpan,
          className: isCellHovered(record._rowIndex, record.sampleRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (text: string) => (
          <EllipsisTooltip title={text || "-"}>{text || "-"}</EllipsisTooltip>
        ),
      },
      {
        title: "Lượng mẫu gửi",
        dataIndex: "sampleQuantity",
        key: "sampleQuantity",
        width: 100,
        onCell: (record) => ({
          rowSpan: record.sampleRowSpan,
          className: isCellHovered(record._rowIndex, record.sampleRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (text: string) => (
          <EllipsisTooltip title={text || "-"}>{text || "-"}</EllipsisTooltip>
        ),
      },
      {
        title: "Tình trạng mẫu",
        dataIndex: "sampleStatusText",
        key: "sampleStatusText",
        width: 120,
        onCell: (record) => ({
          rowSpan: record.sampleRowSpan,
          className: isCellHovered(record._rowIndex, record.sampleRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (text: string) => (
          <EllipsisTooltip title={text || "-"}>{text || "-"}</EllipsisTooltip>
        ),
      },
      {
        title: "Ngày nhận mẫu",
        dataIndex: "transferDate",
        key: "transferDate",
        width: 100,
        onCell: (record) => ({
          rowSpan: record.transferDateRowSpan,
          className: isCellHovered(record._rowIndex, record.transferDateRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (date: string) => {
          const formatted = formatDate(date);
          return <EllipsisTooltip title={formatted}>{formatted}</EllipsisTooltip>;
        },
      },
      {
        title: "Ngày YC xong",
        dataIndex: "requestCompletionDate",
        key: "requestCompletionDate",
        width: 100,
        onCell: (record) => ({
          rowSpan: record.requestCompletionDateRowSpan,
          className: isCellHovered(
            record._rowIndex,
            record.requestCompletionDateRowSpan,
          )
            ? "cell-hover"
            : undefined,
        }),
        render: (date: string) => {
          const formatted = formatDate(date);
          return <EllipsisTooltip title={formatted}>{formatted}</EllipsisTooltip>;
        },
      },
      {
        title: "Thời gian TN",
        dataIndex: "testDate",
        key: "testDate",
        width: 100,
        onCell: (record) => ({
          rowSpan: record.testDateRowSpan,
          className: isCellHovered(record._rowIndex, record.testDateRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (date: string) => {
          const formatted = formatDate(date);
          return <EllipsisTooltip title={formatted}>{formatted}</EllipsisTooltip>;
        },
      },
      ...buildIndicatorColumns<ProcessedLogItem>({
        mergedCellProps: (record, rowSpan) => ({
          rowSpan,
          className: isCellHovered(record._rowIndex, rowSpan) ? "cell-hover" : undefined,
        }),
      }),
      {
        title: "Phương pháp",
        dataIndex: "methodName",
        key: "methodName",
        width: 150,
        render: (text: string, record) =>
          record.methodFormattedName ? (
            <EllipsisTooltip title={text || "-"} html={record.methodFormattedName} />
          ) : (
            text || "-"
          ),
      },
      {
        title: "ĐVT",
        dataIndex: "unit",
        key: "unit",
        width: 80,
        render: (text: string) =>
          text ? (
            <EllipsisTooltip title={text} html={text} />
          ) : "-",
      },
      {
        title: "Kết quả",
        dataIndex: "result",
        key: "result",
        width: 200,
        render: (text: string) => (
          <EllipsisTooltip title={text || "-"}><strong>{text || "-"}</strong></EllipsisTooltip>
        ),
      },
      {
        title: "QL kỹ thuật",
        dataIndex: "technicalManagerName",
        key: "technicalManagerName",
        width: 130,
        onCell: (record) => ({
          rowSpan: record.technicalManagerRowSpan,
          className: isCellHovered(
            record._rowIndex,
            record.technicalManagerRowSpan,
          )
            ? "cell-hover"
            : undefined,
        }),
        render: (text: string) => (
          <EllipsisTooltip title={text || "-"}>{text || "-"}</EllipsisTooltip>
        ),
      },
      {
        title: "Kỹ thuật viên",
        dataIndex: "technicianName",
        key: "technicianName",
        width: 130,
        onCell: (record) => ({
          rowSpan: record.technicianRowSpan,
          className: isCellHovered(record._rowIndex, record.technicianRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (text: string) => (
          <EllipsisTooltip title={text || "-"}>{text || "-"}</EllipsisTooltip>
        ),
      },
      {
        title: "Ngày nhập",
        dataIndex: "entryDate",
        key: "entryDate",
        width: 100,
        onCell: (record) => ({
          rowSpan: record.entryDateRowSpan,
          className: isCellHovered(record._rowIndex, record.entryDateRowSpan)
            ? "cell-hover"
            : undefined,
        }),
        render: (date: string) => {
          const formatted = formatDate(date);
          return <EllipsisTooltip title={formatted}>{formatted}</EllipsisTooltip>;
        },
      },
      {
        title: "Ngày QL duyệt",
        dataIndex: "qlktApprovalDate",
        key: "qlktApprovalDate",
        width: 100,
        onCell: (record) => ({
          rowSpan: record.qlktApprovalDateRowSpan,
          className: isCellHovered(
            record._rowIndex,
            record.qlktApprovalDateRowSpan,
          )
            ? "cell-hover"
            : undefined,
        }),
        render: (date: string) => {
          const formatted = formatDate(date);
          return <EllipsisTooltip title={formatted}>{formatted}</EllipsisTooltip>;
        },
      },
      {
        title: "Tình trạng",
        dataIndex: "qlclDisplayStatus",
        key: "qlclDisplayStatus",
        width: 150,
        fixed: "right",
        render: (status: QLCLDisplayStatus | null | undefined) => {
          // Default to New if null/undefined
          const effectiveStatus = status ?? QLCLDisplayStatus.New;
          return (
            <Tag color={QLCLDisplayStatusColors[effectiveStatus] || "default"}>
              {QLCLDisplayStatusLabels[effectiveStatus] || "Không xác định"}
            </Tag>
          );
        },
      },
    ],
    [isCellHovered],
  );

  return (
    <div className="sample-assignment-log-tab">
      {/* Toolbar: dòng 1 tìm kiếm + ngày + sắp xếp, dòng 2 các ô chọn — hết chỗ thì xuống dòng, không cắt placeholder */}
      <div className="sal-toolbar">
        <div className="sal-toolbar-row">
          <div className="sal-f-search-button">
            <Input.Search
              placeholder={SAMPLE_LOG_SEARCH_PLACEHOLDER}
              title={SAMPLE_LOG_SEARCH_PLACEHOLDER}
              prefix={<SearchOutlined />}
              allowClear
              onSearch={handleSearch}
              enterButton
            />
          </div>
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
          <div className="sal-f-sort">
            <Select
              value={sorting}
              onChange={handleSortChange}
              prefix={<SortAscendingOutlined />}
              popupMatchSelectWidth={false}
            >
              <Select.Option value="ContractDate desc">Ngày hợp đồng mới nhất</Select.Option>
              <Select.Option value="RequestCompletionDate desc">Ngày yêu cầu xong mới nhất</Select.Option>
              <Select.Option value="RequestCompletionDate">Ngày yêu cầu xong cũ nhất</Select.Option>
            </Select>
          </div>
        </div>
        <div className="sal-toolbar-row">
          <div className="sal-f-select">
            <ResponsiveSelect
              mode="multiple"
              style={{ width: "100%" }}
              placeholder="Chọn phòng lab"
              value={laboratoryIds}
              onChange={handleLaboratoryChange}
              showSearch
              filterOption={(input, option) =>
                ((option?.label as string) ?? "")
                  .toLowerCase()
                  .includes(input.toLowerCase())
              }
              options={laboratories.map((lab) => ({
                value: lab.id,
                label: lab.name,
              }))}
              maxTagCount="responsive"
              maxTagPlaceholder={renderOmittedTags}
              allowClear
            />
          </div>
          <div className="sal-f-select">
            <ResponsiveSelect
              mode="multiple"
              style={{ width: "100%" }}
              placeholder="Chọn chỉ tiêu"
              value={indicatorIds}
              onChange={handleIndicatorChange}
              showSearch
              filterOption={(input, option) =>
                ((option?.label as string) ?? "")
                  .toLowerCase()
                  .includes(input.toLowerCase())
              }
              options={indicatorOptions}
              maxTagCount="responsive"
              maxTagPlaceholder={renderOmittedTags}
              allowClear
            />
          </div>
          <div className="sal-f-select">
            <ResponsiveSelect
              mode="multiple"
              style={{ width: "100%" }}
              placeholder="Chọn phương pháp"
              value={methodIds}
              onChange={handleMethodChange}
              showSearch
              filterOption={(input, option) =>
                ((option?.label as string) ?? "")
                  .toLowerCase()
                  .includes(input.toLowerCase())
              }
              options={methodOptions}
              maxTagCount="responsive"
              maxTagPlaceholder={renderOmittedTags}
              allowClear
            />
          </div>
        </div>
      </div>

      <SampleLogColorLegend showQlclPending />

      {/* Table - pagination disabled because we do server-side contract pagination */}
      <Table<ProcessedLogItem>
        columns={columns}
        dataSource={processedData}
        loading={loading}
        rowKey="_rowKey"
        rowClassName={(record) => {
          const colorClass = getRowColorClass(record);
          const hoverClass =
            hoveredRowIndex === record._rowIndex ? "row-hover" : "";
          // Add row-green class for rows without color (completed/published)
          const normalClass = !colorClass ? "row-green" : "";
          // Add row-in-hover-group for rows in same contract group when another row is hovered
          // This forces base colors to override Ant Design's inherit hover
          const inHoverGroupClass =
            hoveredRowIndex !== null &&
            hoveredRowIndex !== record._rowIndex &&
            record._contractGroupStart <= hoveredRowIndex &&
            hoveredRowIndex <= record._contractGroupEnd
              ? "row-in-hover-group"
              : "";
          return `${colorClass} ${normalClass} ${hoverClass} ${inHoverGroupClass}`.trim();
        }}
        onRow={(record) => ({
          onDoubleClick: () => handleRowDoubleClick(record),
          onMouseEnter: () => handleRowMouseEnter(record),
          onMouseLeave: handleRowMouseLeave,
          style: { cursor: "pointer" },
        })}
        pagination={false}
        sticky={{ offsetHeader: headerHeight }}
        scroll={{ x: 2340 }}
        size="small"
        bordered
      />

      {/* Pagination - server-side contract pagination */}
      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          padding: "16px 8px",
        }}
      >
        <div style={{ display: "flex", alignItems: "center", gap: "16px" }}>
          <span>
            Hiển thị{" "}
            <b>
              {uniqueContractCount}/{pagination.total}
            </b>{" "}
            hợp đồng
          </span>
          <Select
            value={pagination.pageSize}
            onChange={(value) =>
              handleTableChange({ current: 1, pageSize: value })
            }
            options={[
              { value: 20, label: "20 / trang" },
              { value: 50, label: "50 / trang" },
              { value: 100, label: "100 / trang" },
            ]}
            style={{ width: 110 }}
          />
        </div>
        <Pagination
          current={pagination.current}
          pageSize={pagination.pageSize}
          total={pagination.total}
          showSizeChanger={false}
          onChange={(page) =>
            handleTableChange({ current: page, pageSize: pagination.pageSize })
          }
        />
      </div>
    </div>
  );
};

export default SampleAssignmentLogTab;
