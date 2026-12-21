import React from "react";
import { Table, Tag, Space, Collapse, Typography, Card, Empty } from "antd";
import StatusTag from "../../../components/common/StatusTag";
import type { ColumnsType } from "antd/es/table";
import {
  formatDate,
  stripPTags,
  evaluatePassFail,
} from "../../../utils/formatters";
import { QualityManagementIndicatorDto } from "../../../types/qualityManagement";
import IndicatorImageCell from "../../../components/common/IndicatorImageCell";
import { IndicatorName } from "../../../components/common";
import { useColumnResize } from "../../../hooks";
import { INDICATOR_TABLE_COLUMN_WIDTHS } from "./constants";
import {
  countReportStatuses,
  getReportStatus,
  ReportStatusColors,
  ReportStatusLabels,
} from "./reportStatus";
import {
  buildSubParentIndex,
  orderOrphanSubsByGroup,
} from "../../../utils/subIndicatorParent";

const { Panel } = Collapse;
const { Text } = Typography;

// QLCL không còn duyệt kết quả (QLKT duyệt + gửi là tự động "đã duyệt") →
// bảng chỉ để xem + lịch sử in, không còn checkbox / cột Thao tác / cột Trạng thái.
export interface IndicatorTableProps {
  indicators: QualityManagementIndicatorDto[];
}

// Group indicators by sample
interface SampleGroup {
  sampleId: string;
  sampleCode: string;
  sampleName: string;
  specimenTypeName: string;
  indicators: QualityManagementIndicatorDto[];
}

// Extended indicator with parent-child metadata
interface ProcessedIndicator extends QualityManagementIndicatorDto {
  _isParentWithChildren: boolean; // Parent có children -> chỉ hiển thị tên + PP
  _isSubIndicator: boolean; // Sub-indicator -> hiển thị đầy đủ với thụt lề
  _isLastSubIndicator: boolean; // Last sub-indicator trong group (để vẽ tree line đúng)
  _isFirstSubIndicator: boolean; // First sub-indicator trong group
  _rowKey: string; // Unique row key
  _parentRowId?: string; // id dòng cha (chỉ có ở chỉ tiêu phụ nằm dưới cha, orphan thì không)
}

// Group và flatten indicators theo quan hệ parent-child
// FIX: Xử lý trường hợp có nhiều parents cùng indicatorId+methodId
const processIndicatorsWithHierarchy = (
  indicators: QualityManagementIndicatorDto[],
): ProcessedIndicator[] => {
  const result: ProcessedIndicator[] = [];

  // Separate parents and subs
  const parents = indicators.filter((ind) => !ind.parentIndicatorId);
  const subs = indicators.filter((ind) => ind.parentIndicatorId);

  // sub.id -> parent.id ("" = mồ côi). Theo từng mẫu → không so sampleId (như cũ);
  // nhiều dòng cha cùng chỉ tiêu + PP → ưu tiên cùng nền mẫu, không khớp thì chia đều như cũ
  const subToParentMapping = buildSubParentIndex(indicators, {
    matchSample: false,
  }).displayParentBySubId;
  const orphans = orderOrphanSubsByGroup(
    subs.filter((sub) => !subToParentMapping[sub.id]),
    subs,
  );

  // Build result: for each parent, add it and its assigned children
  parents.forEach((parent) => {
    // Find children assigned to this specific parent
    const children = subs.filter(
      (sub) => subToParentMapping[sub.id] === parent.id,
    );
    const hasChildren = children.length > 0;

    // Add parent
    result.push({
      ...parent,
      _isParentWithChildren: hasChildren,
      _isSubIndicator: false,
      _isLastSubIndicator: false,
      _isFirstSubIndicator: false,
      _rowKey: parent.id,
    });

    // Add children (if any)
    children.forEach((child, idx) => {
      result.push({
        ...child,
        _isParentWithChildren: false,
        _isSubIndicator: true,
        _isFirstSubIndicator: idx === 0,
        _isLastSubIndicator: idx === children.length - 1,
        _rowKey: `${parent.id}_sub_${idx}`,
        _parentRowId: parent.id,
      });
    });
  });

  // Add orphan subs as standalone indicators
  orphans.forEach((ind, idx) => {
    if (!result.some((r) => r.id === ind.id)) {
      result.push({
        ...ind,
        _isParentWithChildren: false,
        _isSubIndicator: true,
        _isFirstSubIndicator: true,
        _isLastSubIndicator: true,
        _rowKey: `orphan_${ind.id}_${idx}`,
      });
    }
  });

  return result;
};

const IndicatorTable: React.FC<IndicatorTableProps> = ({ indicators }) => {
  const getReportStatusTag = (record: QualityManagementIndicatorDto) => {
    const status = getReportStatus(record);
    if (!status) return "-";
    return (
      <StatusTag color={ReportStatusColors[status]}>
        {ReportStatusLabels[status]}
      </StatusTag>
    );
  };

  const { tableComponents, withResize } = useColumnResize(
    INDICATOR_TABLE_COLUMN_WIDTHS,
  );

  // Group indicators by sample
  const groupedData: SampleGroup[] = React.useMemo(() => {
    const groups: Record<string, SampleGroup> = {};
    indicators.forEach((ind) => {
      const key = ind.sampleId;
      if (!groups[key]) {
        groups[key] = {
          sampleId: key,
          sampleCode: ind.sampleCode || "",
          sampleName: ind.sampleName || "",
          specimenTypeName: ind.specimenTypeName || "",
          indicators: [],
        };
      }
      groups[key].indicators.push(ind);
    });
    return Object.values(groups);
  }, [indicators]);

  const getColumns = (): ColumnsType<ProcessedIndicator> => {
    const cols: ColumnsType<ProcessedIndicator> = [];

    // Base columns
    cols.push(
      withResize("indicatorName", {
        title: "Tên chỉ tiêu",
        dataIndex: "indicatorName",
        key: "indicatorName",
        width: 200,
        ellipsis: true,
        render: (value: string, record) => {
          const content = value ? (
            <IndicatorName
              name={value}
              formattedName={record.indicatorFormattedName}
            />
          ) : (
            "-"
          );

          const classNames = ["indicator-name-wrapper"];
          if (record._isSubIndicator) {
            classNames.push("has-tree-line");
            if (record._isFirstSubIndicator) classNames.push("is-first-sub");
            if (record._isLastSubIndicator) classNames.push("is-last-sub");
          }

          return (
            <div
              className={classNames.join(" ")}
              style={{
                paddingLeft: record._isSubIndicator ? 24 : 0,
                position: "relative",
              }}
            >
              {content}
            </div>
          );
        },
      }),
      withResize("methodName", {
        title: "Phương pháp",
        dataIndex: "methodName",
        key: "methodName",
        width: 150,
        ellipsis: true,
        render: (value: string, record) =>
          value ? (
            <IndicatorName
              name={value}
              formattedName={record.methodFormattedName}
            />
          ) : (
            "-"
          ),
      }),
      withResize("unit", {
        title: "ĐVT",
        dataIndex: "unit",
        key: "unit",
        width: 80,
        align: "center" as const,
        render: (text: string, record) => {
          if (record._isParentWithChildren) return "-";
          return text ? <IndicatorName name={text} /> : "-";
        },
      }),
      withResize("result", {
        title: "Kết quả",
        dataIndex: "result",
        key: "result",
        width: 100,
        align: "center" as const,
        render: (text: string, record) => {
          if (record._isParentWithChildren) return "-";
          return <Text strong>{text || "-"}</Text>;
        },
      }),
      withResize("images", {
        title: "Hình ảnh",
        key: "images",
        width: 150,
        render: (_, record) => {
          if (record._isParentWithChildren) return null;
          return (
            <IndicatorImageCell
              images={record.images || []}
              canUpload={false}
              maxImages={5}
            />
          );
        },
      }),
      withResize("lastPrintedDate", {
        title: "Ngày in kết quả",
        key: "lastPrintedDate",
        width: 120,
        render: (_, record) => {
          if (record._isParentWithChildren) return "-";
          // Ngày in gần nhất; dữ liệu cũ chưa có thì lấy ngày in lần đầu; chưa in → "-"
          return formatDate(record.lastPrintedDate ?? record.printedDate);
        },
      }),
      withResize("standardName", {
        title: "So với",
        dataIndex: "standardName",
        key: "standardName",
        width: 150,
        ellipsis: true,
        render: (text: string, record) => {
          if (record._isParentWithChildren) return "-";
          return text || "-";
        },
      }),
      withResize("limit", {
        title: "Giới hạn",
        key: "limit",
        width: 120,
        render: (_, record) => {
          if (record._isParentWithChildren) return "-";
          if (record.lowerLimit && record.upperLimit) {
            const lower = record.lowerOperator || ">";
            const upper = record.upperOperator || "<";
            const lowerHtml = stripPTags(record.lowerLimit);
            const upperHtml = stripPTags(record.upperLimit);
            return (
              <span>
                {lower} <span dangerouslySetInnerHTML={{ __html: lowerHtml }} />
                {" và "}
                {upper} <span dangerouslySetInnerHTML={{ __html: upperHtml }} />
              </span>
            );
          }
          if (record.comparisonOperator && record.allowedLimit) {
            const limitHtml = stripPTags(record.allowedLimit);
            return (
              <span>
                {record.comparisonOperator}{" "}
                <span dangerouslySetInnerHTML={{ __html: limitHtml }} />
              </span>
            );
          }
          if (record.referenceLimit) {
            const refHtml = stripPTags(record.referenceLimit);
            return <span dangerouslySetInnerHTML={{ __html: refHtml }} />;
          }
          return "-";
        },
      }),
      withResize("passFailStatus", {
        title: "Đạt/Không đạt",
        key: "passFailStatus",
        width: 120,
        align: "center" as const,
        render: (_, record) => {
          if (record._isParentWithChildren) return "-";
          if (!record.result) return null;
          const hasSingleLimit =
            record.comparisonOperator && record.allowedLimit;
          const hasRangeLimit = record.lowerLimit && record.upperLimit;
          if (!hasSingleLimit && !hasRangeLimit) return null;

          const passFailStatus = evaluatePassFail(
            record.result,
            record.comparisonOperator,
            record.allowedLimit,
            record.lowerOperator,
            record.lowerLimit,
            record.upperOperator,
            record.upperLimit,
          );

          if (passFailStatus === "pass") {
            return (
              <Text strong style={{ color: "#52c41a" }}>
                Đạt
              </Text>
            );
          } else if (passFailStatus === "fail") {
            return (
              <Text strong style={{ color: "#ff4d4f" }}>
                Không đạt
              </Text>
            );
          }
          return null;
        },
      }),
      withResize("reportStatus", {
        title: "Trạng thái báo cáo",
        key: "reportStatus",
        width: 140,
        render: (_, record) => {
          if (record._isParentWithChildren) return "-";
          return getReportStatusTag(record);
        },
      }),
    );

    return cols;
  };

  // Row class for styling
  const getRowClassName = (record: ProcessedIndicator): string => {
    const classes: string[] = [];
    if (record._isParentWithChildren) {
      classes.push("parent-indicator-row");
    } else if (record._isSubIndicator) {
      classes.push("sub-indicator-row");
    }
    return classes.join(" ");
  };

  if (indicators.length === 0) {
    return (
      <Empty
        image={Empty.PRESENTED_IMAGE_SIMPLE}
        description="Chưa có chỉ tiêu nào chờ duyệt hoặc đã duyệt kết quả"
      />
    );
  }

  return (
    <div className="quality-indicator-table-wrapper">
      <style>
        {`
          /* Tree line styles for sub-indicators */
          .indicator-name-wrapper {
            position: relative;
          }

          /* Vertical line connecting sub-indicators */
          .indicator-name-wrapper.has-tree-line::before {
            content: '';
            position: absolute;
            left: 0;
            top: -100%;
            bottom: -100%;
            width: 1px;
            background-color: #d9d9d9;
          }

          /* Horizontal line from vertical to indicator name */
          .indicator-name-wrapper.has-tree-line::after {
            content: '';
            position: absolute;
            left: 0;
            top: 50%;
            width: 16px;
            height: 1px;
            background-color: #d9d9d9;
          }

          /* For last sub-indicator, vertical line ends at the middle (creates the corner) */
          .indicator-name-wrapper.has-tree-line.is-last-sub::before {
            bottom: 50%;
          }

          /* Parent indicator row - có children, chỉ hiển thị tên + PP */
          .parent-indicator-row > td {
            background-color: #f5f5f5 !important;
            font-weight: 500;
          }
          .parent-indicator-row > td.ant-table-cell-fix-left,
          .parent-indicator-row > td.ant-table-cell-fix-right {
            background-color: #f5f5f5 !important;
          }

          /* Sub-indicator row - hiển thị đầy đủ với thụt lề */
          .sub-indicator-row > td {
            background-color: #fafafa !important;
          }
          .sub-indicator-row > td.ant-table-cell-fix-left,
          .sub-indicator-row > td.ant-table-cell-fix-right {
            background-color: #fafafa !important;
          }

          /* Hover states */
          .parent-indicator-row:hover > td {
            background-color: #e8e8e8 !important;
          }
          .parent-indicator-row:hover > td.ant-table-cell-fix-left,
          .parent-indicator-row:hover > td.ant-table-cell-fix-right {
            background-color: #e8e8e8 !important;
          }

          .sub-indicator-row:hover > td {
            background-color: #f0f0f0 !important;
          }
          .sub-indicator-row:hover > td.ant-table-cell-fix-left,
          .sub-indicator-row:hover > td.ant-table-cell-fix-right {
            background-color: #f0f0f0 !important;
          }

          /* Ensure tree cell overflow is visible */
          .parent-indicator-row > td,
          .sub-indicator-row > td {
            overflow: visible !important;
          }
        `}
      </style>
      <Collapse defaultActiveKey={groupedData.map((g) => g.sampleId)} ghost>
        {groupedData.map((group) => {
          // Process indicators with hierarchy
          const processedIndicators = processIndicatorsWithHierarchy(
            group.indicators,
          );

          // Không đếm dòng cha có chỉ tiêu phụ (chỉ là dòng nhóm) — đếm theo con
          const activeIndicators = processedIndicators.filter(
            (ind) => !ind._isParentWithChildren,
          );
          const { issuedCount, notIssuedCount, waitingApprovalCount } =
            countReportStatuses(activeIndicators);

          // Build sample display name
          const sampleDisplayName = group.sampleName
            ? `${group.sampleCode} - ${group.sampleName}`
            : group.sampleCode;

          return (
            <Panel
              key={group.sampleId}
              header={
                <div style={{ display: "flex", alignItems: "center", gap: 16 }}>
                  <Text strong>{sampleDisplayName}</Text>
                  {group.specimenTypeName && (
                    <Text type="secondary">({group.specimenTypeName})</Text>
                  )}
                  <Space size="small">
                    <Tag color="blue">{activeIndicators.length} chỉ tiêu</Tag>
                    {issuedCount > 0 && (
                      <Tag color="success">{issuedCount} đã phát hành</Tag>
                    )}
                    {notIssuedCount > 0 && (
                      <Tag>{notIssuedCount} chưa phát hành</Tag>
                    )}
                    {waitingApprovalCount > 0 && (
                      <Tag color="warning">
                        {waitingApprovalCount} chờ duyệt KQ
                      </Tag>
                    )}
                  </Space>
                </div>
              }
            >
              <Card
                size="small"
                style={{ margin: 0, boxShadow: "none", overflow: "hidden" }}
                bodyStyle={{ padding: 0 }}
              >
                <Table
                  columns={getColumns()}
                  dataSource={processedIndicators}
                  rowKey="_rowKey"
                  rowClassName={getRowClassName}
                  pagination={false}
                  size="small"
                  scroll={{ x: 1330 }}
                  components={tableComponents}
                />
              </Card>
            </Panel>
          );
        })}
      </Collapse>
    </div>
  );
};

export default IndicatorTable;
