import React, { useState, useMemo, useEffect } from "react";
import {
  Table,
  Select,
  Button,
  Space,
  Modal,
  Form,
  Typography,
  Input,
  InputNumber,
  Tooltip,
} from "antd";
import StatusTag from "../../../components/common/StatusTag";
import type { TableRowSelection } from "antd/es/table/interface";
import { CheckOutlined, CloseOutlined, TeamOutlined } from "../../../components/common/Icon";
import {
  formatDate,
  stripPTags,
  evaluatePassFail,
} from "../../../utils/formatters";
import {
  LaboratoryTaskIndicatorDto,
  IndicatorApprovalStatus,
  IndicatorApprovalStatusLabels,
  IndicatorApprovalStatusColors,
  INDICATOR_TESTING_COLOR,
  INDICATOR_TESTING_LABEL,
  isIndicatorTesting,
  MethodLookupDto,
  UserLookupDto,
  SampleStatus,
  SampleTrialProgress,
  UpdateSubContractMethodInput,
} from "../../../types/laboratoryTask";
import IndicatorImageCell from "../../../components/common/IndicatorImageCell";
import { IndicatorName } from "../../../components/common";
import MeasureUnitSelect, { MeasureUnitLabel } from "../../../components/common/MeasureUnitSelect";
import {
  standardService,
  StandardWithIndicatorsDto,
} from "../../../services/masterDataService";
import { getIndicatorSelectionMode, isIndicatorSelectable } from "../utils";
import { buildSubParentIndex } from "../../../utils/subIndicatorParent";
import AsyncSubmitButton from "../../../components/common/AsyncSubmitButton";
import ResultTrialSelect from "./SampleTrials/ResultTrialSelect";
import TrialProgressSummary from "./SampleTrials/TrialProgressSummary";
import SampleTrialPanel, { SampleTrialPanelProps } from "./SampleTrials/SampleTrialPanel";
import {
  getLatestTrialApprovalDate,
  isTrialApprovable,
  isTrialAssignable,
  isTrialRejectable,
  isTrialResendable,
  isTrialSelectable,
} from "./SampleTrials/utils";
import "./IndicatorTable.css";

const { Text } = Typography;

const renderEllipsizedRichText = (
  name: string,
  formattedName?: string | null,
) => (
  <Tooltip
    title={<IndicatorName name={name} formattedName={formattedName} />}
  >
    <span
      style={{
        display: "block",
        overflow: "hidden",
        textOverflow: "ellipsis",
        whiteSpace: "nowrap",
      }}
    >
      <IndicatorName name={name} formattedName={formattedName} />
    </span>
  </Tooltip>
);

// Extended type with position flags for tree line rendering
interface IndicatorWithPosition extends LaboratoryTaskIndicatorDto {
  _isFirstSub?: boolean;
  _isLastSub?: boolean;
  _isParentWithSubs?: boolean;
}

/**
 * Chế độ mẫu thử (QLCV): mỗi chỉ tiêu tách thành N mẫu thử theo "Số mẫu lấy".
 * Bật → cột Kết quả chọn mẫu thử hiển thị, cột "Thực hiện" tóm tắt tiến độ, dòng mở rộng là
 * danh sách mẫu thử, checkbox chọn theo mẫu thử, duyệt / từ chối theo mẫu thử.
 */
export interface IndicatorTrialModeProps
  extends Pick<
    SampleTrialPanelProps,
    | "canAssign"
    | "canApprove"
    | "selectedTrialIds"
    | "onSelectTrials"
    | "onAssignUser"
    | "onApproveTrials"
    | "onRejectTrials"
    | "onOpenBulkAssign"
    | "onOpenHistory"
  > {
  /** Chọn mẫu thử có KQ hiển thị ở dòng chỉ tiêu (null = MAX). Handler tự try/catch */
  onSelectResultTrial: (indicatorId: string, trialId: string | null) => Promise<void>;
}

interface IndicatorTableProps {
  indicators: LaboratoryTaskIndicatorDto[];
  methods: MethodLookupDto[];
  technicians: UserLookupDto[];
  isAssigned: boolean; // true khi đã giao việc (lưu DB thành công)
  canEdit: boolean; // true khi task status cho phép edit (NotAssignedTechnician hoặc AssignedTechnician)
  /** Permission theo Permission Matrix - chỉ QLKT có quyền giao KTV */
  canAssignTechnician?: boolean;
  sampleStatus?: SampleStatus; // Sample status to determine selection mode
  /** Sample ID - dùng cho NoteModal callback */
  sampleId?: string;
  onMethodChange: (
    indicatorId: string,
    methodId: string | null,
  ) => Promise<void> | void;
  onUpdateSubContractMethod?: (
    indicatorId: string,
    input: UpdateSubContractMethodInput,
  ) => Promise<void> | void;
  onTechnicianChange: (indicatorId: string, technicianId: string) => void;
  onApprove: (
    indicatorId: string,
    approve: boolean,
    reason?: string,
    standardId?: string | null,
  ) => void;
  onUpdateNote?: (indicatorId: string, note: string | null) => Promise<void>;
  /** Callback để mở NoteModal cho single indicator */
  onOpenNoteModal?: (
    indicatorId: string,
    currentNote: string,
    sampleId: string,
  ) => void;
  /** Callback để cập nhật đơn vị tính (auto-save on blur) */
  onUnitChange?: (indicatorId: string, unit: string | null) => void;
  loading?: boolean;
  // Bulk selection props
  showCheckbox?: boolean;
  selectedIndicatorIds?: string[];
  onSelectionChange?: (ids: string[]) => void;
  // Callback để lấy standardIds cho bulk approve
  onGetStandardIds?: () => Record<string, string | null>;
  // Callback để set standardIds từ parent
  standardSelections?: Record<string, string | null>;
  onStandardChange?: (indicatorId: string, standardId: string | null) => void;
  // Force disable tất cả input/select (khi phiếu yêu cầu bị hủy)
  forceDisableAll?: boolean;
  // Danh sách chỉ tiêu đang lưu phương pháp xuống DB
  savingMethodIndicatorIds?: string[];
  /** Bật chế độ mẫu thử (QLCV). Không truyền = hành vi cũ */
  trialMode?: IndicatorTrialModeProps;
}

const IndicatorTable: React.FC<IndicatorTableProps> = ({
  indicators,
  methods,
  technicians,
  isAssigned: _isAssigned,
  canEdit: _canEdit,
  canAssignTechnician = true, // Default true để không break existing usage
  sampleStatus,
  sampleId = "",
  onMethodChange,
  onUpdateSubContractMethod,
  onTechnicianChange,
  onApprove,
  onUpdateNote: _onUpdateNote,
  onOpenNoteModal,
  onUnitChange,
  loading = false,
  showCheckbox = false,
  selectedIndicatorIds = [],
  onSelectionChange,
  standardSelections = {},
  onStandardChange,
  forceDisableAll = false,
  savingMethodIndicatorIds = [],
  trialMode,
}) => {
  const selectionMode = getIndicatorSelectionMode(sampleStatus);
  const trialPerms = useMemo(
    () => ({
      canAssign: !!trialMode?.canAssign && !forceDisableAll,
      canApprove: !!trialMode?.canApprove && !forceDisableAll,
    }),
    [trialMode?.canAssign, trialMode?.canApprove, forceDisableAll],
  );

  // State for standards
  const [standardsWithIndicators, setStandardsWithIndicators] = useState<
    StandardWithIndicatorsDto[]
  >([]);
  const [loadingStandards, setLoadingStandards] = useState(false);

  // State for reject modal
  const [rejectModal, setRejectModal] = useState<{
    visible: boolean;
    indicatorId?: string;
  }>({
    visible: false,
  });
  const [rejectForm] = Form.useForm();

  // State for subcontract method modal
  const [subContractModal, setSubContractModal] = useState<{
    visible: boolean;
    indicator?: IndicatorWithPosition;
  }>({
    visible: false,
  });
  const [subContractSubmitting, setSubContractSubmitting] = useState(false);
  const [subContractForm] = Form.useForm<UpdateSubContractMethodInput>();

  // Load standards on mount
  useEffect(() => {
    loadStandards();
  }, []);

  const loadStandards = async () => {
    setLoadingStandards(true);
    try {
      const result = await standardService.getWithIndicators();
      setStandardsWithIndicators(result);
    } catch (error) {
      console.error("Error loading standards:", error);
    } finally {
      setLoadingStandards(false);
    }
  };

  // Get standards that contain a specific indicator AND method AND specimenType (if available)
  // Fallback: if no standards match all conditions, return full list
  const getStandardsForIndicator = useMemo(() => {
    return (
      indicatorId: string,
      methodId?: string,
      specimenTypeId?: string,
    ) => {
      const filtered = standardsWithIndicators.filter((standard) =>
        standard.indicators.some(
          (si) =>
            si.indicatorId === indicatorId &&
            (!methodId || si.testMethodId === methodId) &&
            (!specimenTypeId ||
              !si.specimenTypeId ||
              si.specimenTypeId === specimenTypeId),
        ),
      );
      return filtered.length > 0 ? filtered : standardsWithIndicators;
    };
  }, [standardsWithIndicators]);

  // Get standard indicator info (comparison operator, allowed limit)
  const getStandardIndicatorInfo = (
    standardId: string,
    indicatorId: string,
    methodId?: string,
    specimenTypeId?: string,
  ) => {
    const standard = standardsWithIndicators.find((s) => s.id === standardId);
    if (!standard) return null;
    return standard.indicators.find(
      (si) =>
        si.indicatorId === indicatorId &&
        (!methodId || si.testMethodId === methodId) &&
        (!specimenTypeId ||
          !si.specimenTypeId ||
          si.specimenTypeId === specimenTypeId),
    );
  };

  // Handle standard change - chỉ lưu local state, không gọi API
  const handleStandardChange = (
    indicatorId: string,
    standardId: string | undefined,
  ) => {
    onStandardChange?.(indicatorId, standardId || null);
  };

  // Calculate pass/fail status
  const handleReject = async () => {
    try {
      const values = await rejectForm.validateFields();
      if (rejectModal.indicatorId) {
        // Lấy standardId từ local state hoặc từ indicator
        const indicator = indicators.find(
          (i) => i.id === rejectModal.indicatorId,
        );
        const selectedStandardId =
          standardSelections[rejectModal.indicatorId] !== undefined
            ? standardSelections[rejectModal.indicatorId]
            : indicator?.standardId;
        onApprove(
          rejectModal.indicatorId,
          false,
          values.reason,
          selectedStandardId,
        );
        setRejectModal({ visible: false });
        rejectForm.resetFields();
      }
    } catch (error) {
      // Validation failed
    }
  };

  const handleSubmitSubContractMethod = async () => {
    if (!subContractModal.indicator || !onUpdateSubContractMethod) {
      return;
    }

    try {
      const values = await subContractForm.validateFields();
      setSubContractSubmitting(true);

      await onUpdateSubContractMethod(subContractModal.indicator.id, {
        subContractMethodName: values.subContractMethodName.trim(),
        subContractNumber: values.subContractNumber.trim(),
        subContractCost:
          values.subContractCost === null ||
          values.subContractCost === undefined
            ? undefined
            : Number(values.subContractCost),
      });

      setSubContractModal({ visible: false });
      subContractForm.resetFields();
    } finally {
      setSubContractSubmitting(false);
    }
  };

  // sub.id -> id dòng cha ("" = mồ côi). Bảng theo từng mẫu → không so sampleId (như cũ);
  // nhiều dòng cha cùng chỉ tiêu + PP → ưu tiên dòng cùng nền mẫu, không khớp thì chia đều như cũ
  const subToParentMapping = useMemo(
    () =>
      buildSubParentIndex(indicators, { matchSample: false })
        .displayParentBySubId,
    [indicators],
  );

  // Check if a specific parent (by unique id) has sub-indicators
  const hasSubIndicatorsInList = useMemo(() => {
    const parentIdsWithSubs = new Set<string>();
    Object.values(subToParentMapping).forEach((parentId) => {
      if (parentId) {
        parentIdsWithSubs.add(parentId);
      }
    });
    return (parentUniqueId: string) => parentIdsWithSubs.has(parentUniqueId);
  }, [subToParentMapping]);

  // Sort indicators to group parent/sub together and add position flags
  const sortedIndicators = useMemo((): IndicatorWithPosition[] => {
    const sorted = [...indicators].sort((a, b) => {
      // Use parent's unique id for grouping (handles multiple parents with same indicatorId+methodId)
      const aParentUniqueId = a.parentIndicatorId
        ? subToParentMapping[a.id] || ""
        : a.id;
      const bParentUniqueId = b.parentIndicatorId
        ? subToParentMapping[b.id] || ""
        : b.id;

      if (aParentUniqueId !== bParentUniqueId) {
        return aParentUniqueId.localeCompare(bParentUniqueId);
      }

      // Same parent group: parent first, then sub-indicators
      if (!a.parentIndicatorId && b.parentIndicatorId) return -1;
      if (a.parentIndicatorId && !b.parentIndicatorId) return 1;

      return 0;
    });

    // Add position flags for tree line rendering
    return sorted.map((item, _index, arr): IndicatorWithPosition => {
      // Check using parent's unique id
      const isParentWithSubs =
        !item.parentIndicatorId && hasSubIndicatorsInList(item.id);

      if (!item.parentIndicatorId) {
        return { ...item, _isParentWithSubs: isParentWithSubs };
      }

      // Find siblings - subs that belong to the same parent (by unique id mapping)
      const myParentUniqueId = subToParentMapping[item.id];
      const siblings = arr.filter(
        (i) =>
          i.parentIndicatorId && subToParentMapping[i.id] === myParentUniqueId,
      );
      const siblingIndex = siblings.findIndex((s) => s.id === item.id);

      return {
        ...item,
        _isFirstSub: siblingIndex === 0,
        _isLastSub: siblingIndex === siblings.length - 1,
      };
    });
  }, [indicators, hasSubIndicatorsInList, subToParentMapping]);

  /**
   * Cột Trạng thái ở chế độ mẫu thử: tag theo tiến độ mẫu thử + nút Từ chối / Duyệt / Gửi QLCL
   * áp lên các mẫu thử đủ điều kiện của dòng (đã qua các nhánh Hủy bỏ / KH hủy / Chờ mẫu chung).
   */
  const renderTrialModeStatus = (
    record: IndicatorWithPosition,
    statusTag: React.ReactNode,
    extraAction: React.ReactNode,
  ) => {
    if (!trialMode) return null;
    const trials = record.trials ?? [];
    const status = record.approvalStatus;

    let tag = statusTag;
    const nobodyAssigned = trials.every((t) => t.assignees.length === 0);
    if (
      nobodyAssigned &&
      (status === IndicatorApprovalStatus.Pending ||
        status === IndicatorApprovalStatus.AcceptedForTesting ||
        status === IndicatorApprovalStatus.MethodChanged)
    ) {
      tag = <StatusTag color="orange">Chưa phân công</StatusTag>;
    } else if (
      trials.some((t) => t.progress === SampleTrialProgress.InProgress) &&
      status !== IndicatorApprovalStatus.Entered &&
      status !== IndicatorApprovalStatus.Approved
    ) {
      tag = <StatusTag color={INDICATOR_TESTING_COLOR}>{INDICATOR_TESTING_LABEL}</StatusTag>;
    }

    const canAct = trialPerms.canApprove;
    const rejectIds = canAct ? trials.filter(isTrialRejectable).map((t) => t.id) : [];
    const approveIds = canAct ? trials.filter(isTrialApprovable).map((t) => t.id) : [];
    const resendIds = canAct ? trials.filter(isTrialResendable).map((t) => t.id) : [];
    const multi = trials.length > 1;
    const withCount = (label: string, n: number) => (multi ? `${label} (${n})` : label);

    return (
      <Space size={4} wrap>
        {tag}
        {rejectIds.length > 0 && (
          <Button
            danger
            size="small"
            icon={<CloseOutlined />}
            onClick={() => trialMode.onRejectTrials(rejectIds)}
          >
            {withCount("Từ chối", rejectIds.length)}
          </Button>
        )}
        {approveIds.length > 0 && (
          <AsyncSubmitButton
            size="small"
            icon={<CheckOutlined />}
            label={withCount("Duyệt", approveIds.length)}
            onSubmit={() => trialMode.onApproveTrials(approveIds)}
          />
        )}
        {resendIds.length > 0 && (
          <AsyncSubmitButton
            size="small"
            label={withCount("Gửi QLCL", resendIds.length)}
            onSubmit={() => trialMode.onApproveTrials(resendIds)}
          />
        )}
        {extraAction}
      </Space>
    );
  };

  // Chế độ mẫu thử: mỗi dòng ↔ các mẫu thử còn phân công được (cha combo = gộp mẫu thử của con)
  const assignableTrialIdsByRow = useMemo(() => {
    const result: Record<string, string[]> = {};
    if (!trialMode || !trialPerms.canAssign) return result;
    sortedIndicators.forEach((ind) => {
      result[ind.id] = (ind.trials ?? [])
        .filter((t) => isTrialAssignable(ind, t))
        .map((t) => t.id);
    });
    sortedIndicators.forEach((ind) => {
      const parentId = ind.parentIndicatorId ? subToParentMapping[ind.id] : "";
      if (parentId && result[parentId]) result[parentId].push(...(result[ind.id] ?? []));
    });
    return result;
  }, [trialMode, trialPerms.canAssign, sortedIndicators, subToParentMapping]);

  const showAssignColumn = Object.values(assignableTrialIdsByRow).some((ids) => ids.length > 0);

  // Cột "Thao tác": nút "Phân công" theo từng dòng chỉ tiêu (dòng cha = phân công hết chỉ tiêu phụ)
  const assignColumn = {
    title: "Thao tác",
    key: "trialAssign",
    width: 130,
    fixed: "right" as const,
    render: (_: unknown, record: IndicatorWithPosition) => {
      const ids = assignableTrialIdsByRow[record.id] ?? [];
      if (!trialMode || ids.length === 0) return null;
      return (
        <Button
          size="small"
          icon={<TeamOutlined />}
          onClick={() => trialMode.onOpenBulkAssign(ids)}
        >
          {ids.length > 1 ? `Phân công (${ids.length})` : "Phân công"}
        </Button>
      );
    },
  };

  const columns = [
    {
      title: "Tên chỉ tiêu",
      dataIndex: "indicatorName",
      key: "indicatorName",
      width: 200,
      fixed: "left" as const,
      render: (value: string, record: IndicatorWithPosition) => {
        const isSubIndicator = !!record.parentIndicatorId;
        const isFirstSub = record._isFirstSub || false;
        const isLastSub = record._isLastSub || false;

        return (
          <div
            className={`indicator-table-name-wrapper ${isSubIndicator ? "has-tree-line" : ""} ${isFirstSub ? "is-first-sub" : ""} ${isLastSub ? "is-last-sub" : ""}`}
            style={{
              paddingLeft: isSubIndicator ? 24 : 0,
              display: "flex",
              alignItems: "center",
            }}
          >
            <div>
              <IndicatorName
                name={value}
                formattedName={record.indicatorFormattedName}
              />
              {record.indicatorGroupName && !isSubIndicator && (
                <div style={{ marginTop: 2 }}>
                  <Text type="secondary" style={{ fontSize: 12 }}>
                    {record.indicatorGroupName}
                  </Text>
                </div>
              )}
            </div>
          </div>
        );
      },
    },
    {
      title: "Phương pháp",
      dataIndex: "methodId",
      key: "methodId",
      width: 200,
      render: (
        value: string | undefined,
        record: LaboratoryTaskIndicatorDto,
      ) => {
        if (record.subContractMethodName?.trim()) {
          return renderEllipsizedRichText(record.subContractMethodName);
        }

        const isMethodReadOnly =
          forceDisableAll ||
          record.approvalStatus === IndicatorApprovalStatus.Approved ||
          record.isSentToQuality ||
          record.approvalStatus === IndicatorApprovalStatus.CustomerCancelled ||
          record.approvalStatus === IndicatorApprovalStatus.TestingRejected;

        if (isMethodReadOnly) {
          return value || record.methodName || record.methodFormattedName ? (
            renderEllipsizedRichText(
              record.methodName || String(value),
              record.methodFormattedName,
            )
          ) : (
            <Text>-</Text>
          );
        }

        const canEditMethod = !savingMethodIndicatorIds.includes(record.id);

        const methodOptions = (methods || []).map((m) => ({
          value: m.id,
          label: m.name,
        }));

        const currentOption = value
          ? [
              {
                value,
                label:
                  record.subContractMethodName ||
                  record.methodName ||
                  String(value),
              },
            ]
          : [];

        const dedupedMethodOptions = methodOptions.filter(
          (opt) => opt.value !== value,
        );

        return (
          <Select
            style={{ width: "100%" }}
            size="small"
            value={value}
            placeholder="Chọn PP"
            onChange={(val) => onMethodChange(record.id, val ?? null)}
            options={[...currentOption, ...dedupedMethodOptions]}
            disabled={!canEditMethod}
            allowClear
            showSearch
            optionFilterProp="label"
          />
        );
      },
    },
    {
      title: "ĐVT",
      dataIndex: "unit",
      key: "unit",
      width: 120,
      render: (value: string, record: IndicatorWithPosition) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        // Khóa sau khi duyệt/gửi QLCL, khi bị hủy, từ chối TN hoặc forceDisable
        const canEditUnit =
          !forceDisableAll &&
          record.approvalStatus !== IndicatorApprovalStatus.Approved &&
          !record.isSentToQuality &&
          record.approvalStatus !== IndicatorApprovalStatus.CustomerCancelled &&
          record.approvalStatus !== IndicatorApprovalStatus.TestingRejected &&
          onUnitChange;

        if (!canEditUnit) {
          return <MeasureUnitLabel value={value} empty={<Text>-</Text>} />;
        }

        // Chỉ chọn ĐVT trong danh mục của chi nhánh; ĐVT đang lưu ngoài danh mục vẫn hiện (snapshot)
        return (
          <MeasureUnitSelect
            size="small"
            value={value}
            placeholder="-"
            style={{ width: "100%" }}
            onChange={(name) => onUnitChange(record.id, name)}
          />
        );
      },
    },
    {
      title: "Kết quả",
      dataIndex: "result",
      key: "result",
      width: 200,
      render: (value: string, record: IndicatorWithPosition) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        if (trialMode && (record.trials?.length ?? 0) > 0) {
          return (
            <ResultTrialSelect
              indicator={record}
              disabled={
                !trialPerms.canApprove ||
                record.approvalStatus === IndicatorApprovalStatus.Approved ||
                !!record.isSentToQuality
              }
              onChange={trialMode.onSelectResultTrial}
            />
          );
        }

        return <Text>{value || "-"}</Text>;
      },
    },
    {
      title: "Ghi chú",
      key: "note",
      width: 40,
      render: (_: unknown, record: IndicatorWithPosition) => {
        if (record._isParentWithSubs) return null;

        const noteParts: string[] = [];
        const masterDataNoteContents = record.masterDataNoteContents ?? [];
        if (record.freeTextNote)
          noteParts.push(stripPTags(record.freeTextNote));
        if (masterDataNoteContents.length > 0) {
          noteParts.push(...masterDataNoteContents);
        }
        const displayNoteHtml = noteParts.join("<br/>");
        const displayNotePlain = noteParts
          .join("")
          .replace(/<[^>]*>/g, "")
          .trim();

        const isApproved =
          record.approvalStatus === IndicatorApprovalStatus.Approved;
        const isCancelled =
          record.approvalStatus === IndicatorApprovalStatus.CustomerCancelled;
        const canEditNote =
          !forceDisableAll && !isApproved && !isCancelled && onOpenNoteModal;

        const hasNote = displayNotePlain.length > 0;
        const iconColor = hasNote ? "#1890ff" : "#555";

        return (
          <Tooltip
            title={
              hasNote ? (
                <div dangerouslySetInnerHTML={{ __html: displayNoteHtml }} />
              ) : undefined
            }
          >
            <div
              style={{
                height: 32,
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
              }}
            >
              <i
                className="bi bi-chat-left-text"
                style={{
                  fontSize: 14,
                  color: iconColor,
                  cursor: canEditNote ? "pointer" : "default",
                }}
                onClick={(e) => {
                  e.stopPropagation();
                  if (canEditNote) {
                    onOpenNoteModal(record.id, displayNoteHtml, sampleId);
                  }
                }}
              />
            </div>
          </Tooltip>
        );
      },
    },
    {
      title: "Hình ảnh",
      key: "images",
      width: 80,
      render: (_: unknown, record: IndicatorWithPosition) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        return (
          <IndicatorImageCell
            images={record.images || []}
            canUpload={false}
            maxImages={5}
          />
        );
      },
    },
    {
      title: "So với",
      dataIndex: "standardId",
      key: "standardId",
      width: 180,
      render: (_: unknown, record: IndicatorWithPosition) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        // Ưu tiên lấy từ local state, nếu không có thì lấy từ DB
        const selectedStandardId =
          standardSelections[record.id] !== undefined
            ? standardSelections[record.id]
            : record.standardId;

        // Lấy danh sách tiêu chuẩn phù hợp với chỉ tiêu, phương pháp và nền mẫu
        const availableStandards = getStandardsForIndicator(
          record.indicatorId,
          record.methodId,
          record.specimenTypeId,
        );

        // Nếu standardId hiện tại không nằm trong danh sách options (ví dụ: PP đã đổi), không hiển thị
        const isStandardAvailable = selectedStandardId
          ? availableStandards.some((s) => s.id === selectedStandardId)
          : false;
        const displayStandardId = isStandardAvailable
          ? selectedStandardId
          : undefined;

        // Cho phép chọn tiêu chuẩn ở tất cả trạng thái trừ các trạng thái sau
        const canSelectStandard =
          !forceDisableAll &&
          record.approvalStatus !== IndicatorApprovalStatus.Approved &&
          record.approvalStatus !== IndicatorApprovalStatus.CustomerCancelled &&
          record.approvalStatus !==
            IndicatorApprovalStatus.MethodChangeRequested &&
          record.approvalStatus !== IndicatorApprovalStatus.TestingRejected;

        return (
          <div style={{ minHeight: 32, display: "flex", alignItems: "center" }}>
            <Select
              style={{ width: "100%" }}
              placeholder="Chọn tiêu chuẩn"
              allowClear
              value={displayStandardId}
              onChange={(value) => handleStandardChange(record.id, value)}
              loading={loadingStandards}
              disabled={!canSelectStandard}
              size="small"
            >
              {availableStandards.map((s) => (
                <Select.Option key={s.id} value={s.id}>
                  {s.name}
                </Select.Option>
              ))}
            </Select>
          </div>
        );
      },
    },
    {
      title: "Giới hạn",
      key: "allowedLimit",
      width: 80,
      render: (_: unknown, record: IndicatorWithPosition) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        // Ưu tiên lấy từ local state, nếu không có thì lấy từ DB
        const selectedStandardId =
          standardSelections[record.id] !== undefined
            ? standardSelections[record.id]
            : record.standardId;

        // Nếu đã có standardId được chọn, lấy thông tin từ standardIndicator
        if (selectedStandardId) {
          const standardInfo = getStandardIndicatorInfo(
            selectedStandardId,
            record.indicatorId,
            record.methodId,
            record.specimenTypeId,
          );
          if (standardInfo) {
            const {
              comparisonOperator,
              allowedLimit,
              lowerOperator,
              lowerLimit,
              upperOperator,
              upperLimit,
            } = standardInfo;
            // Range case: both lowerLimit and upperLimit have values
            if (lowerLimit && upperLimit) {
              const lower = lowerOperator || ">";
              const upper = upperOperator || "<";
              const lowerHtml = stripPTags(lowerLimit);
              const upperHtml = stripPTags(upperLimit);
              return (
                <Text>
                  {lower}{" "}
                  <span dangerouslySetInnerHTML={{ __html: lowerHtml }} />
                  {" và "}
                  {upper}{" "}
                  <span dangerouslySetInnerHTML={{ __html: upperHtml }} />
                </Text>
              );
            }
            // Single limit case
            if (comparisonOperator && allowedLimit) {
              const limitHtml = stripPTags(allowedLimit);
              return (
                <Text>
                  {comparisonOperator}{" "}
                  <span dangerouslySetInnerHTML={{ __html: limitHtml }} />
                </Text>
              );
            }
          }
          // Fallback to data from API if available (chỉ khi dùng standardId từ DB)
          if (selectedStandardId === record.standardId) {
            // Range case from API
            if (record.lowerLimit && record.upperLimit) {
              const lower = record.lowerOperator || ">";
              const upper = record.upperOperator || "<";
              const lowerHtml = stripPTags(record.lowerLimit);
              const upperHtml = stripPTags(record.upperLimit);
              return (
                <Text>
                  {lower}{" "}
                  <span dangerouslySetInnerHTML={{ __html: lowerHtml }} />
                  {" và "}
                  {upper}{" "}
                  <span dangerouslySetInnerHTML={{ __html: upperHtml }} />
                </Text>
              );
            }
            // Single limit case from API
            if (record.comparisonOperator && record.allowedLimit) {
              const limitHtml = stripPTags(record.allowedLimit);
              return (
                <Text>
                  {record.comparisonOperator}{" "}
                  <span dangerouslySetInnerHTML={{ __html: limitHtml }} />
                </Text>
              );
            }
          }
        }
        return "-";
      },
    },
    {
      title: "Đạt/Không đạt",
      key: "passFailStatus",
      width: 90,
      render: (_: unknown, record: IndicatorWithPosition) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        // Ưu tiên lấy từ local state, nếu không có thì lấy từ DB
        const selectedStandardId =
          standardSelections[record.id] !== undefined
            ? standardSelections[record.id]
            : record.standardId;

        // Cần có standardId, kết quả, và thông tin giới hạn
        if (!selectedStandardId || !record.result) return null;

        let comparisonOperator = record.comparisonOperator;
        let allowedLimit = record.allowedLimit;
        let lowerOperator = record.lowerOperator;
        let lowerLimit = record.lowerLimit;
        let upperOperator = record.upperOperator;
        let upperLimit = record.upperLimit;

        // Lấy từ standardIndicator
        const standardInfo = getStandardIndicatorInfo(
          selectedStandardId,
          record.indicatorId,
          record.methodId,
          record.specimenTypeId,
        );
        if (standardInfo) {
          comparisonOperator = standardInfo.comparisonOperator;
          allowedLimit = standardInfo.allowedLimit;
          lowerOperator = standardInfo.lowerOperator;
          lowerLimit = standardInfo.lowerLimit;
          upperOperator = standardInfo.upperOperator;
          upperLimit = standardInfo.upperLimit;
        }

        const passFailStatus = evaluatePassFail(
          record.result,
          comparisonOperator,
          allowedLimit,
          lowerOperator,
          lowerLimit,
          upperOperator,
          upperLimit,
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
    },
    trialMode
      ? {
          title: "Thực hiện",
          key: "trialProgress",
          width: 180,
          // Dòng cha combo không có mẫu thử (mẫu thử nằm ở chỉ tiêu phụ)
          render: (_: unknown, record: IndicatorWithPosition) =>
            record._isParentWithSubs ? null : <TrialProgressSummary trials={record.trials} />,
        }
      : {
      title: "Thử nghiệm viên",
      dataIndex: "technicianId",
      key: "technicianId",
      width: 150,
      render: (value: string, record: IndicatorWithPosition) => {
        // For parent with subs: show Select at parent level, hide at sub level
        if (record.parentIndicatorId) return null;

        // For parent with subs: check assignable based on any sub's status
        let isAssignableStatus = false;
        if (record._isParentWithSubs) {
          const subIds = Object.entries(subToParentMapping)
            .filter(([, parentId]) => parentId === record.id)
            .map(([subId]) => subId);
          const subIndicators = indicators.filter((ind) =>
            subIds.includes(ind.id),
          );
          isAssignableStatus = subIndicators.some(
            (sub) =>
              sub.approvalStatus ===
                IndicatorApprovalStatus.AcceptedForTesting ||
              sub.approvalStatus === IndicatorApprovalStatus.Entered ||
              sub.approvalStatus === IndicatorApprovalStatus.Rejected ||
              sub.approvalStatus === IndicatorApprovalStatus.CannotTest ||
              sub.approvalStatus === IndicatorApprovalStatus.MethodChanged,
          );
        } else {
          isAssignableStatus =
            record.approvalStatus ===
              IndicatorApprovalStatus.AcceptedForTesting ||
            record.approvalStatus === IndicatorApprovalStatus.Entered ||
            record.approvalStatus === IndicatorApprovalStatus.Rejected ||
            record.approvalStatus === IndicatorApprovalStatus.CannotTest ||
            record.approvalStatus === IndicatorApprovalStatus.MethodChanged;
        }

        const canEditIndicator =
          !forceDisableAll && isAssignableStatus && canAssignTechnician;

        // For parent with subs: show technician from first sub
        let displayValue = value;
        let displayName = record.technicianName;
        if (record._isParentWithSubs) {
          const firstSubId = Object.entries(subToParentMapping).find(
            ([, parentId]) => parentId === record.id,
          )?.[0];
          if (firstSubId) {
            const firstSub = indicators.find((ind) => ind.id === firstSubId);
            if (firstSub?.technicianId) {
              displayValue = firstSub.technicianId;
              displayName = firstSub.technicianName;
            }
          }
        }

        const technicianOptions: { value: string; label: string; disabled?: boolean }[] =
          (technicians || []).map((t) => ({
            value: t.id,
            label: t.displayName || t.userName,
          }));
        // TNV đã gán nhưng không còn trong danh sách TNV (vd: bị bỏ role TNV) → vẫn hiện tên, không cho chọn lại
        if (
          displayValue &&
          !technicianOptions.some((o) => o.value === displayValue)
        ) {
          technicianOptions.push({
            value: displayValue,
            label: displayName || "(Không xác định)",
            disabled: true,
          });
        }

        return (
          <div style={{ minHeight: 32, display: "flex", alignItems: "center" }}>
            <Select
              style={{ width: "100%" }}
              size="small"
              value={displayValue}
              placeholder="Chọn TNV"
              onChange={(val) => onTechnicianChange(record.id, val)}
              options={technicianOptions}
              disabled={!canEditIndicator}
              allowClear
            />
          </div>
        );
      },
    },
    // Chế độ mẫu thử: ngày nhập nằm ở từng mẫu thử → bỏ cột
    ...(trialMode
      ? []
      : [
          {
            title: "Ngày nhập",
            dataIndex: "entryDate",
            key: "entryDate",
            width: 100,
            render: (date: string, record: IndicatorWithPosition) => {
              // Hide for parent indicators that have sub-indicators
              if (record._isParentWithSubs) return null;

              return formatDate(date);
            },
          },
        ]),
    {
      title: "Ngày duyệt",
      dataIndex: "approvalDate",
      key: "approvalDate",
      width: 100,
      render: (date: string, record: IndicatorWithPosition) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        // Chế độ mẫu thử: ngày duyệt mẫu thử mới nhất
        return formatDate(trialMode ? getLatestTrialApprovalDate(record) : date);
      },
    },
    {
      title: "Trạng thái",
      dataIndex: "approvalStatus",
      key: "approvalStatus",
      width: 260,
      fixed: "right" as const,
      render: (
        status: IndicatorApprovalStatus,
        record: IndicatorWithPosition,
      ) => {
        // Hide for parent indicators that have sub-indicators
        if (record._isParentWithSubs) return null;

        if (forceDisableAll) {
          return (
            <StatusTag color="error">Hủy bỏ</StatusTag>
          );
        }

        const canShowSubContractAction =
          !!record.isSubContractMethod && !!onUpdateSubContractMethod;

        const updateSubContractButton = canShowSubContractAction ? (
          <Button
            size="small"
            onClick={() => {
              setSubContractModal({ visible: true, indicator: record });
              subContractForm.setFieldsValue({
                subContractMethodName:
                  record.subContractMethodName || record.methodName || "",
                subContractNumber: record.subContractNumber || "",
                subContractCost: record.subContractCost,
              });
            }}
            disabled={status === IndicatorApprovalStatus.CustomerCancelled || forceDisableAll}
          >
            Cập nhật PP
          </Button>
        ) : null;

        // KTV đã bắt đầu TN nhưng chưa gửi KQ → "Đang TN" (đồng bộ trang Quản lý thử nghiệm)
        const statusTag = isIndicatorTesting(record) ? (
          <StatusTag color={INDICATOR_TESTING_COLOR}>{INDICATOR_TESTING_LABEL}</StatusTag>
        ) : (
          <StatusTag color={IndicatorApprovalStatusColors[status]}>
            {IndicatorApprovalStatusLabels[status]}
          </StatusTag>
        );

        // Ưu tiên hiển thị "KH hủy" trước - bất kể đã giao việc hay chưa
        if (status === IndicatorApprovalStatus.CustomerCancelled) {
          return updateSubContractButton ? (
            <Space size="small" wrap>
              {statusTag}
              {updateSubContractButton}
            </Space>
          ) : (
            statusTag
          );
        }

        // Hiển thị "Chờ mẫu chung" nếu chỉ tiêu đang đợi mẫu từ Lab Vi Sinh
        if (record.isWaitingForSharedSample) {
          return (
            <Space size="small" wrap>
              <Tooltip title="Chỉ tiêu này thuộc mẫu chung, đang chờ Lab Vi Sinh hoàn thành">
                <StatusTag color="gold">Chờ mẫu chung</StatusTag>
              </Tooltip>
              {updateSubContractButton}
            </Space>
          );
        }

        if (trialMode) {
          return renderTrialModeStatus(record, statusTag, updateSubContractButton);
        }

        // Kiểm tra indicator đã được giao việc (lưu vào DB) chưa
        // Dựa vào assignedDate - chỉ có khi đã lưu DB thành công
        const indicatorAssigned = !!record.assignedDate;

        // Chưa giao việc thì hiển thị tag "Chưa giao việc"
        if (!indicatorAssigned) {
          return (
            <Space size="small" wrap>
              <StatusTag color="default">Chưa giao việc</StatusTag>
              {updateSubContractButton}
            </Space>
          );
        }

        switch (status) {
          case IndicatorApprovalStatus.Pending:
            return updateSubContractButton ? (
              <Space size="small" wrap>
                {statusTag}
                {updateSubContractButton}
              </Space>
            ) : (
              statusTag
            );

          case IndicatorApprovalStatus.Entered: {
            // Khi phiếu yêu cầu bị hủy, chỉ hiển thị status tag
            if (forceDisableAll) {
              return updateSubContractButton ? (
                <Space size="small" wrap>
                  {statusTag}
                  {updateSubContractButton}
                </Space>
              ) : (
                statusTag
              );
            }
            // Lấy standardId từ local state hoặc DB
            const selectedStandardIdForApprove =
              standardSelections[record.id] !== undefined
                ? standardSelections[record.id]
                : record.standardId;
            return (
              <Space size="small">
                <Button
                  danger
                  size="small"
                  icon={<CloseOutlined />}
                  onClick={() =>
                    setRejectModal({ visible: true, indicatorId: record.id })
                  }
                >
                  Từ chối
                </Button>
                <Button
                  type="primary"
                  size="small"
                  icon={<CheckOutlined />}
                  onClick={() =>
                    onApprove(
                      record.id,
                      true,
                      undefined,
                      selectedStandardIdForApprove,
                    )
                  }
                >
                  Duyệt
                </Button>
                {updateSubContractButton}
              </Space>
            );
          }

          case IndicatorApprovalStatus.Approved:
            return updateSubContractButton ? (
              <Space size="small" wrap>
                {statusTag}
                {updateSubContractButton}
              </Space>
            ) : (
              statusTag
            );

          case IndicatorApprovalStatus.Rejected: {
            if (record.isRejectedByQuality && !forceDisableAll) {
              const selectedStandardIdForReapprove =
                standardSelections[record.id] !== undefined
                  ? standardSelections[record.id]
                  : record.standardId;
              return (
                <Space size="small">
                  {statusTag}
                  <Button
                    type="primary"
                    size="small"
                    icon={<CheckOutlined />}
                    onClick={() =>
                      onApprove(
                        record.id,
                        true,
                        undefined,
                        selectedStandardIdForReapprove,
                      )
                    }
                  >
                    Duyệt
                  </Button>
                  {updateSubContractButton}
                </Space>
              );
            }
            return updateSubContractButton ? (
              <Space size="small" wrap>
                {statusTag}
                {updateSubContractButton}
              </Space>
            ) : (
              statusTag
            );
          }

          // CustomerCancelled đã xử lý ở đầu function

          default:
            return updateSubContractButton ? (
              <Space size="small" wrap>
                {statusTag}
                {updateSubContractButton}
              </Space>
            ) : (
              statusTag
            );
        }
      },
    },
    ...(showAssignColumn ? [assignColumn] : []),
  ];

  // Chỉ tiêu phụ không có checkbox riêng: tick chỉ tiêu cha = chọn tất cả chỉ tiêu phụ chọn được
  // bên dưới. Id chỉ tiêu cha (có con) không bao giờ nằm trong selection vì BE coi nó là dòng
  // gom nhóm — mọi thao tác hàng loạt (giao việc, chọn TNV, duyệt...) chỉ áp lên chỉ tiêu phụ.
  const selectableSubIdsByParent = useMemo(() => {
    const result: Record<string, string[]> = {};
    sortedIndicators.forEach((ind) => {
      if (ind._isParentWithSubs) result[ind.id] = [];
    });
    sortedIndicators.forEach((ind) => {
      const parentId = ind.parentIndicatorId ? subToParentMapping[ind.id] : "";
      if (parentId && result[parentId] && isIndicatorSelectable(ind, selectionMode)) {
        result[parentId].push(ind.id);
      }
    });
    return result;
  }, [sortedIndicators, subToParentMapping, selectionMode]);

  // Chế độ mẫu thử: mỗi dòng ↔ các mẫu thử chọn được của dòng (cha combo = gộp mẫu thử của con)
  const selectableTrialIdsByRow = useMemo(() => {
    const result: Record<string, string[]> = {};
    if (!trialMode) return result;
    sortedIndicators.forEach((ind) => {
      result[ind.id] = (ind.trials ?? [])
        .filter((t) => isTrialSelectable(ind, t, trialPerms))
        .map((t) => t.id);
    });
    sortedIndicators.forEach((ind) => {
      const parentId = ind.parentIndicatorId ? subToParentMapping[ind.id] : "";
      if (parentId && result[parentId]) result[parentId].push(...(result[ind.id] ?? []));
    });
    return result;
  }, [trialMode, sortedIndicators, subToParentMapping, trialPerms]);

  const trialRowSelection: TableRowSelection<IndicatorWithPosition> | undefined =
    useMemo(() => {
      if (!trialMode || !showCheckbox) return undefined;
      const selectedSet = new Set(trialMode.selectedTrialIds);
      // Chỉ tiêu phụ có cha trong bảng: ẩn checkbox, chọn qua dòng cha
      const isHiddenSub = (r: IndicatorWithPosition) =>
        !!r.parentIndicatorId && !!subToParentMapping[r.id];
      const rowIds = (r: IndicatorWithPosition) =>
        isHiddenSub(r) ? [] : (selectableTrialIdsByRow[r.id] ?? []);

      const checkedKeys = sortedIndicators
        .filter((r) => {
          const ids = rowIds(r);
          return ids.length > 0 && ids.every((id) => selectedSet.has(id));
        })
        .map((r) => r.id);

      return {
        selectedRowKeys: checkedKeys,
        onSelect: (record: IndicatorWithPosition, selected: boolean) => {
          trialMode.onSelectTrials(rowIds(record), selected);
        },
        onSelectAll: (selected: boolean) => {
          trialMode.onSelectTrials(sortedIndicators.flatMap(rowIds), selected);
        },
        getCheckboxProps: (record: IndicatorWithPosition) => {
          const ids = rowIds(record);
          const n = ids.filter((id) => selectedSet.has(id)).length;
          return {
            disabled: ids.length === 0,
            indeterminate: n > 0 && n < ids.length,
            name: record.id,
          };
        },
        renderCell: (_checked, record, _index, originNode) =>
          isHiddenSub(record) ? null : originNode,
      };
    }, [
      trialMode,
      showCheckbox,
      sortedIndicators,
      selectableTrialIdsByRow,
      subToParentMapping,
    ]);

  const rowSelection: TableRowSelection<IndicatorWithPosition> | undefined =
    useMemo(() => {
      if (trialMode || !showCheckbox || !onSelectionChange) return undefined;

      const selectedSet = new Set(
        selectedIndicatorIds.filter((id) => !(id in selectableSubIdsByParent)),
      );
      // Cha hiển thị "đã tick" khi mọi chỉ tiêu phụ chọn được đều đã chọn
      const checkedParentIds = Object.entries(selectableSubIdsByParent)
        .filter(([, subIds]) => subIds.length > 0 && subIds.every((id) => selectedSet.has(id)))
        .map(([parentId]) => parentId);
      const displayedKeys = [...selectedSet, ...checkedParentIds];
      const checkedParentSet = new Set(checkedParentIds);

      return {
        selectedRowKeys: displayedKeys,
        onChange: (selectedRowKeys: React.Key[]) => {
          const nextKeys = new Set(selectedRowKeys as string[]);
          const result = new Set(
            [...nextKeys].filter((id) => !(id in selectableSubIdsByParent)),
          );

          Object.entries(selectableSubIdsByParent).forEach(([parentId, subIds]) => {
            const nowChecked = nextKeys.has(parentId);
            const wasChecked = checkedParentSet.has(parentId);
            if (nowChecked && !wasChecked) subIds.forEach((id) => result.add(id));
            if (!nowChecked && wasChecked) subIds.forEach((id) => result.delete(id));
          });

          onSelectionChange([...result]);
        },
        getCheckboxProps: (record: IndicatorWithPosition) => {
          const subIds = selectableSubIdsByParent[record.id];
          if (subIds) {
            const selectedCount = subIds.filter((id) => selectedSet.has(id)).length;
            return {
              disabled: subIds.length === 0,
              indeterminate: selectedCount > 0 && selectedCount < subIds.length,
              name: record.id,
            };
          }
          return {
            disabled: !isIndicatorSelectable(record, selectionMode),
            name: record.id,
          };
        },
        // Ẩn checkbox ở chỉ tiêu phụ có cha trong bảng (sub mồ côi vẫn giữ để còn chọn được)
        renderCell: (_checked, record, _index, originNode) =>
          record.parentIndicatorId && subToParentMapping[record.id] ? null : originNode,
      };
    }, [
      trialMode,
      showCheckbox,
      selectedIndicatorIds,
      onSelectionChange,
      selectionMode,
      selectableSubIdsByParent,
      subToParentMapping,
    ]);

  return (
    <>
      <Table
        columns={columns}
        dataSource={sortedIndicators}
        rowKey="id"
        pagination={false}
        size="small"
        scroll={{ x: showAssignColumn ? 2300 : 2170 }}
        loading={loading}
        rowSelection={trialRowSelection ?? rowSelection}
        expandable={
          trialMode
            ? {
                rowExpandable: (record: IndicatorWithPosition) =>
                  !record._isParentWithSubs && (record.trials?.length ?? 0) > 0,
                expandedRowRender: (record: IndicatorWithPosition) => (
                  <SampleTrialPanel
                    indicator={record}
                    technicians={technicians}
                    canAssign={trialMode.canAssign}
                    canApprove={trialMode.canApprove}
                    disabled={forceDisableAll}
                    selectedTrialIds={trialMode.selectedTrialIds}
                    onSelectTrials={trialMode.onSelectTrials}
                    onAssignUser={trialMode.onAssignUser}
                    onApproveTrials={trialMode.onApproveTrials}
                    onRejectTrials={trialMode.onRejectTrials}
                    onOpenBulkAssign={trialMode.onOpenBulkAssign}
                    onOpenHistory={trialMode.onOpenHistory}
                  />
                ),
              }
            : undefined
        }
        rowClassName={(record: IndicatorWithPosition) =>
          record.parentIndicatorId ? "sub-indicator-row" : ""
        }
      />

      <style>{`
        .note-tooltip-content p { margin: 0; }
        .note-tooltip-content ol { margin: 4px 0; padding-left: 24px; list-style-type: decimal; }
        .note-tooltip-content ul { margin: 4px 0; padding-left: 24px; list-style-type: disc; }
        .note-tooltip-content li { line-height: 22px; }
      `}</style>

      {/* Reject Reason Modal */}
      <Modal
        title="Lý do từ chối"
        open={rejectModal.visible}
        onOk={handleReject}
        onCancel={() => {
          setRejectModal({ visible: false });
          rejectForm.resetFields();
        }}
        okText="Xác nhận"
        cancelText="Hủy"
        width={600}
        centered
        getContainer={false}
      >
        <Form form={rejectForm} layout="vertical">
          <Form.Item
            name="reason"
            label="Lý do"
            rules={[
              { required: true, message: "Vui lòng nhập lý do từ chối" },
              { whitespace: true, message: "Vui lòng nhập lý do từ chối" },
            ]}
          >
            <Input.TextArea
              rows={3}
              placeholder="Nhập lý do từ chối kết quả..."
            />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title="Cập nhật phương pháp"
        className="subcontract-method-modal"
        open={subContractModal.visible}
        onOk={handleSubmitSubContractMethod}
        onCancel={() => {
          setSubContractModal({ visible: false });
          subContractForm.resetFields();
        }}
        okText="Lưu"
        cancelText="Hủy"
        width={560}
        centered
        getContainer={false}
        confirmLoading={subContractSubmitting}
        destroyOnHidden
      >
        <Form form={subContractForm} layout="vertical">
          <Form.Item label="Tên chỉ tiêu">
            <Input
              value={subContractModal.indicator?.indicatorName || "-"}
              readOnly
              disabled
            />
          </Form.Item>
          <Form.Item
            name="subContractMethodName"
            label="Tên phương pháp"
            rules={[
              { required: true, message: "Vui lòng nhập tên phương pháp" },
              { whitespace: true, message: "Vui lòng nhập tên phương pháp" },
            ]}
          >
            <Input placeholder="Nhập tên phương pháp" maxLength={500} />
          </Form.Item>
          <Form.Item
            name="subContractNumber"
            label="Số HĐ phụ"
            rules={[
              { required: true, message: "Vui lòng nhập số HĐ phụ" },
              { whitespace: true, message: "Vui lòng nhập số HĐ phụ" },
            ]}
          >
            <Input placeholder="Nhập số hợp đồng phụ" maxLength={200} />
          </Form.Item>
          <Form.Item name="subContractCost" label="Chi phí">
            <InputNumber<number>
              className="subcontract-cost-input"
              style={{ width: "100%" }}
              min={0}
              precision={0}
              controls={false}
              formatter={(value) =>
                `${value}`.replace(/\B(?=(\d{3})+(?!\d))/g, ",")
              }
              parser={(value) => {
                const parsed = parseInt(
                  value?.replace(/[^\d]/g, "") || "0",
                  10,
                );
                return Math.max(0, parsed);
              }}
              placeholder="Nhập chi phí (không bắt buộc)"
              addonAfter="đ"
            />
          </Form.Item>
        </Form>
      </Modal>
    </>
  );
};

export default IndicatorTable;
