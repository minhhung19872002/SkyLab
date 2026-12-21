import React from "react";
import { Button, Checkbox, Select, Space, Table, Tooltip, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import dayjs from "dayjs";
import StatusTag from "../../../../components/common/StatusTag";
import {
  CheckCircleOutlined,
  ClockCircleOutlined,
  HistoryOutlined,
  LockOutlined,
  StopOutlined,
  SyncOutlined,
  WarningOutlined,
} from "../../../../components/common/Icon";
import { IndicatorName } from "../../../../components/common";
import { stripPTags } from "../../../../utils/formatters";
import { MethodLookupDto } from "../../../../types/laboratoryTask";
import {
  IndicatorTestingStatus,
  IndicatorTestingStatusColors,
  IndicatorTestingStatusLabels,
  TestingSampleDto,
} from "../../../../types/testing";
import TrialGrid, { TrialGridProps } from "./TrialGrid";
import { ResultOption } from "./TrialInputs";
import MeasureUnitSelect, { MeasureUnitLabel } from "../../../../components/common/MeasureUnitSelect";
import {
  canBulkEditMethod,
  formatDateOnly,
  getIndicatorApprovalDate,
  getIndicatorResultTrial,
  isIndicatorColumnVisible,
  isTrialSelectable,
  ProcessedIndicator,
  processIndicatorsForDisplay,
  rowTrials,
} from "./utils";
import TrialProgressSummary from "../../../TaskManagement/components/SampleTrials/TrialProgressSummary";
import "./trialTable.css";

const { Text } = Typography;

const STATUS_ICONS: Record<IndicatorTestingStatus, React.ReactNode> = {
  [IndicatorTestingStatus.Todo]: <ClockCircleOutlined />,
  [IndicatorTestingStatus.Testing]: <SyncOutlined spin />,
  [IndicatorTestingStatus.PendingApproval]: <ClockCircleOutlined />,
  [IndicatorTestingStatus.Rejected]: <WarningOutlined />,
  [IndicatorTestingStatus.Done]: <CheckCircleOutlined />,
  [IndicatorTestingStatus.Cancelled]: <StopOutlined />,
  [IndicatorTestingStatus.CannotTest]: <StopOutlined />,
  [IndicatorTestingStatus.AwaitingAssignment]: <ClockCircleOutlined />,
};

/** Trạng thái chỉ tiêu còn báo "Không TN được" */
const CANNOT_TEST_STATUSES = new Set<IndicatorTestingStatus>([
  IndicatorTestingStatus.Todo,
  IndicatorTestingStatus.Testing,
  IndicatorTestingStatus.Rejected,
  IndicatorTestingStatus.PendingApproval,
]);

/** Trạng thái TNV không còn / chưa có việc → không tô màu quá hạn / chưa có KQ */
const FINISHED_STATUSES = new Set<IndicatorTestingStatus>([
  IndicatorTestingStatus.Done,
  IndicatorTestingStatus.PendingApproval,
  IndicatorTestingStatus.Cancelled,
  IndicatorTestingStatus.CannotTest,
  IndicatorTestingStatus.AwaitingAssignment,
]);

export interface TrialIndicatorTableProps
  extends Pick<TrialGridProps, "onSaveTrial" | "onSubmitTrials" | "onReopenTrials" | "onOpenHistory"> {
  /** Mẫu (danh sách chỉ tiêu đã lọc) */
  sample: TestingSampleDto;
  selectedTrialIds: string[];
  reopenedTrialIds: Set<string>;
  isUrgent: boolean;
  canPerformActions: boolean;
  isTestRequestCancelled: boolean;
  methods: MethodLookupDto[];
  savingIndicatorIds: string[];
  visibleColumns: string[];
  getResultOptionsForIndicator: (indicatorId: string, specimenTypeId?: string) => ResultOption[];
  onSelectTrials: (sampleId: string, trialIds: string[], checked: boolean) => void;
  onMethodChange: (indicatorId: string, methodId: string | null) => void;
  onUnitChange: (indicatorId: string, unit: string | null) => void;
  onShowRejectionHistory: (indicatorId: string, indicatorName: string) => void;
  onShowCannotTestModal: (indicatorId: string, indicatorName: string) => void;
}

const dash = <Text type="secondary">-</Text>;

const TrialIndicatorTable: React.FC<TrialIndicatorTableProps> = ({
  sample,
  selectedTrialIds,
  reopenedTrialIds,
  isUrgent,
  canPerformActions,
  isTestRequestCancelled,
  methods,
  savingIndicatorIds,
  visibleColumns,
  getResultOptionsForIndicator,
  onSelectTrials,
  onMethodChange,
  onUnitChange,
  onSaveTrial,
  onSubmitTrials,
  onReopenTrials,
  onOpenHistory,
  onShowRejectionHistory,
  onShowCannotTestModal,
}) => {
  const rows = processIndicatorsForDisplay(sample.indicators);
  const selectedSet = new Set(selectedTrialIds);
  const selectableIdsOf = (row: ProcessedIndicator) =>
    rowTrials(row)
      .filter((t) => isTrialSelectable(t, canPerformActions))
      .map((t) => t.id);
  const allSelectableIds = sample.indicators.flatMap((ind) =>
    (ind.trials ?? []).filter((t) => isTrialSelectable(t, canPerformActions)).map((t) => t.id),
  );
  const allSelectedCount = allSelectableIds.filter((id) => selectedSet.has(id)).length;
  const selectTrials = (ids: string[], checked: boolean) => onSelectTrials(sample.sampleId, ids, checked);

  const methodOptions = methods.map((m) => ({ value: m.id, label: m.name }));
  const isMethodEditable = (row: ProcessedIndicator) =>
    canPerformActions && !row._isParentWithChildren && !row._isSubIndicator && canBulkEditMethod(row);
  const isUnitEditable = (row: ProcessedIndicator) =>
    canPerformActions && !row._isParentWithChildren && canBulkEditMethod(row);

  const columns: ColumnsType<ProcessedIndicator> = [
    {
      title: (
        <Checkbox
          checked={allSelectableIds.length > 0 && allSelectedCount === allSelectableIds.length}
          indeterminate={allSelectedCount > 0 && allSelectedCount < allSelectableIds.length}
          disabled={allSelectableIds.length === 0}
          onChange={(e) => selectTrials(allSelectableIds, e.target.checked)}
        />
      ),
      key: "select",
      width: 44,
      fixed: "left",
      render: (_, row) => {
        // Chỉ tiêu phụ trong nhóm: chọn qua dòng cha (hoặc từng mẫu thử ở lưới mở rộng)
        if (row._parentRowId) return null;
        const ids = selectableIdsOf(row);
        const count = ids.filter((id) => selectedSet.has(id)).length;
        return (
          <Checkbox
            checked={ids.length > 0 && count === ids.length}
            indeterminate={count > 0 && count < ids.length}
            disabled={ids.length === 0}
            onChange={(e) => selectTrials(ids, e.target.checked)}
          />
        );
      },
    },
    {
      title: "Tên chỉ tiêu",
      dataIndex: "indicatorName",
      key: "indicatorName",
      width: 220,
      fixed: "left",
      render: (value: string | undefined, row) => (
        <div
          className={`indicator-name-wrapper ${row._isSubIndicator ? "has-tree-line" : ""} ${row._isLastSubIndicator ? "is-last-sub" : ""}`}
          style={{ paddingLeft: row._isSubIndicator ? 24 : 0 }}
        >
          {value ? <IndicatorName name={value} formattedName={row.indicatorFormattedName} /> : "-"}
          {row.lacksCompetency && (
            <Tooltip title="Bạn chưa được ủy quyền năng lực thử nghiệm (nền mẫu – chỉ tiêu – phương pháp) cho chỉ tiêu này, chỉ được xem">
              <LockOutlined style={{ color: "#faad14", marginLeft: 6 }} />
            </Tooltip>
          )}
        </div>
      ),
    },
    {
      title: "Phương pháp",
      dataIndex: "methodName",
      key: "method",
      width: 180,
      render: (value: string | undefined, row) => {
        // Sub khoá PP: nhóm cha–con ghép theo (chỉ tiêu cha, PP) → đổi PP của sub sẽ tách nhóm
        if (!isMethodEditable(row)) {
          return value ? <IndicatorName name={value} formattedName={row.methodFormattedName} /> : dash;
        }
        const currentOption =
          row.methodId && !methodOptions.some((o) => o.value === row.methodId)
            ? [{ value: row.methodId, label: value || row.methodId }]
            : [];
        return (
          <Select
            style={{ width: "100%" }}
            size="small"
            value={row.methodId}
            placeholder="Chọn PP"
            options={[...currentOption, ...methodOptions]}
            disabled={savingIndicatorIds.includes(row.id)}
            allowClear
            showSearch
            optionFilterProp="label"
            onChange={(val) => onMethodChange(row.id, val ?? null)}
          />
        );
      },
    },
    {
      title: "ĐVT",
      key: "unit",
      width: 110,
      render: (_, row) => {
        if (row._isParentWithChildren) return dash;
        if (!isUnitEditable(row)) return <MeasureUnitLabel value={row.unit} empty={dash} />;
        // Chỉ chọn ĐVT trong danh mục của chi nhánh; ĐVT đang lưu ngoài danh mục vẫn hiện (snapshot)
        return (
          <MeasureUnitSelect
            size="small"
            value={row.unit}
            placeholder="-"
            style={{ width: "100%" }}
            onChange={(unit) => onUnitChange(row.id, unit)}
          />
        );
      },
    },
    {
      title: "So với",
      dataIndex: "standardName",
      key: "standardName",
      width: 150,
      render: (value: string | undefined, row) =>
        row._isParentWithChildren || !value ? (
          dash
        ) : (
          <Tooltip title={value}>
            <Text ellipsis style={{ maxWidth: 140 }}>
              {value}
            </Text>
          </Tooltip>
        ),
    },
    {
      title: "Giới hạn",
      key: "allowedLimit",
      width: 150,
      render: (_, row) => {
        if (row._isParentWithChildren) return dash;
        if (row.lowerLimit && row.upperLimit) {
          return (
            <Text>
              {row.lowerOperator || ">"} <span dangerouslySetInnerHTML={{ __html: stripPTags(row.lowerLimit) }} />
              {" và "}
              {row.upperOperator || "<"} <span dangerouslySetInnerHTML={{ __html: stripPTags(row.upperLimit) }} />
            </Text>
          );
        }
        if (row.comparisonOperator && row.allowedLimit) {
          return (
            <Text>
              {row.comparisonOperator} <span dangerouslySetInnerHTML={{ __html: stripPTags(row.allowedLimit) }} />
            </Text>
          );
        }
        return dash;
      },
    },
    {
      title: "Kết quả",
      key: "result",
      width: 140,
      render: (_, row) => {
        if (row._isParentWithChildren) return dash;
        const trial = getIndicatorResultTrial(row);
        // Có mẫu thử mà chưa đủ KQ → không hiển thị (BA)
        const value = trial ? trial.result : (row.trials?.length ?? 0) > 0 ? undefined : row.result;
        if (!value?.trim()) return dash;
        if (!trial || (row.trials?.length ?? 0) <= 1) return <Text strong>{value}</Text>;
        return (
          <Tooltip title={`Theo ${trial.code}${row.selectedResultTrialId ? " (QLKT chọn)" : " (lớn nhất)"}`}>
            <Text strong>{value}</Text>
          </Tooltip>
        );
      },
    },
    {
      title: "Thực hiện",
      key: "progress",
      width: 200,
      // Cùng 4 trạng thái với cột "Thực hiện" ở QLCV (BE tính progress, mẫu thử chưa phân công = "Chưa phân công")
      render: (_, row) => <TrialProgressSummary trials={rowTrials(row)} />,
    },
    {
      title: "Ngày duyệt",
      key: "approvalDate",
      width: 110,
      render: (_, row) => (row._isParentWithChildren ? dash : formatDateOnly(getIndicatorApprovalDate(row)) || dash),
    },
    {
      title: "Trạng thái",
      dataIndex: "testingStatus",
      key: "testingStatus",
      width: 150,
      // Chỉ tiêu cha (có chỉ tiêu phụ) không hiện trạng thái — trạng thái nằm ở từng con
      render: (status: IndicatorTestingStatus, row) =>
        row._isParentWithChildren ? (
          dash
        ) : isTestRequestCancelled ? (
          <StatusTag color="error">Hủy bỏ</StatusTag>
        ) : (
          <StatusTag color={IndicatorTestingStatusColors[status]} icon={STATUS_ICONS[status]}>
            {IndicatorTestingStatusLabels[status]}
          </StatusTag>
        ),
    },
    {
      title: "Thao tác",
      key: "actions",
      width: 110,
      fixed: "right",
      render: (_, row) => {
        if (row._isParentWithChildren) return null;
        const name = row.indicatorName || "";
        return (
          <Space size={2}>
            {canPerformActions &&
              CANNOT_TEST_STATUSES.has(row.testingStatus) &&
              !row.lacksCompetency &&
              // TNV được giao mẫu thử / QLKT – hỗ trợ (BE chặn tương tự)
              (row.trials ?? []).some((t) => t.isMine || t.canEdit || t.canApprove || t.canReject) && (
              <Tooltip title="Báo không thể thử nghiệm">
                <Button
                  type="text"
                  size="small"
                  danger
                  icon={<StopOutlined />}
                  onClick={() => onShowCannotTestModal(row.id, name)}
                />
              </Tooltip>
            )}
            {row.rejectionHistoryCount > 0 && (
              <Tooltip title={`Lịch sử từ chối chỉ tiêu (${row.rejectionHistoryCount})`}>
                <Button
                  type="text"
                  size="small"
                  icon={<HistoryOutlined />}
                  onClick={() => onShowRejectionHistory(row.id, name)}
                />
              </Tooltip>
            )}
          </Space>
        );
      },
    },
  ];

  const visibleColumnDefs = columns.filter((c) => isIndicatorColumnVisible(String(c.key), visibleColumns));
  // Bề rộng cuộn ngang = tổng cột đang hiện (+ cột mở rộng), tránh cột cố định phải che cột cuối khi ẩn bớt cột
  const scrollX = visibleColumnDefs.reduce((sum, c) => sum + (typeof c.width === "number" ? c.width : 120), 48);

  const rowClassName = (row: ProcessedIndicator) => {
    if (row._isParentWithChildren) return "parent-indicator-row";
    const classes: string[] = row._isSubIndicator ? ["sub-indicator-row"] : [];
    const open = !FINISHED_STATUSES.has(row.testingStatus);
    // Quá hạn = giao từ 2 ngày lịch trở lên (giống bảng cũ IndicatorEditTable: so theo đầu ngày)
    const overdue =
      open && !!row.assignedDate && dayjs().startOf("day").diff(dayjs(row.assignedDate).startOf("day"), "day") > 1;
    const noResult = open && !(row.trials ?? []).some((t) => t.result?.trim());
    if (overdue) classes.push("overdue-indicator-row");
    else if (noResult) classes.push("no-result-indicator-row");
    else if (
      isUrgent &&
      row.testingStatus !== IndicatorTestingStatus.Done &&
      // Chờ KH đồng ý đổi PP: TNV chưa làm được → không tô như việc gấp
      row.testingStatus !== IndicatorTestingStatus.AwaitingAssignment
    ) {
      classes.push("urgent-indicator-row");
    }
    return classes.join(" ");
  };

  return (
    <Table<ProcessedIndicator>
      className="trial-indicator-table"
      columns={visibleColumnDefs}
      dataSource={rows}
      rowKey="id"
      size="small"
      pagination={false}
      scroll={{ x: scrollX }}
      rowClassName={rowClassName}
      expandable={{
        fixed: "left",
        rowExpandable: (row) => !row._isParentWithChildren && (row.trials?.length ?? 0) > 0,
        // Mở sẵn chỉ tiêu còn mẫu thử TNV thao tác được
        defaultExpandedRowKeys: rows
          .filter((row) => (row.trials ?? []).some((t) => isTrialSelectable(t, canPerformActions)))
          .map((row) => row.id),
        expandedRowRender: (row) => (
          <TrialGrid
            indicator={row}
            canPerformActions={canPerformActions}
            selectedTrialIds={selectedTrialIds}
            reopenedTrialIds={reopenedTrialIds}
            resultOptions={getResultOptionsForIndicator(row.indicatorId, row.specimenTypeId)}
            onSelectTrials={selectTrials}
            onSaveTrial={onSaveTrial}
            onSubmitTrials={onSubmitTrials}
            onReopenTrials={onReopenTrials}
            onOpenHistory={onOpenHistory}
          />
        ),
      }}
    />
  );
};

export default TrialIndicatorTable;
