import React, { useState, useEffect, useMemo, useCallback } from "react";
import { useParams, useNavigate } from "react-router-dom";
import {
  Card,
  Button,
  Space,
  Row,
  Col,
  Typography,
  Tag,
  Collapse,
  message,
  Spin,
  Modal,
  Alert,
  Form,
  Radio,
  Select,
  Tooltip,
  Checkbox,
} from "antd";
import StatusTag from "../../components/common/StatusTag";
import {
  ArrowLeftOutlined,
  CaretRightOutlined,
  CheckOutlined,
  CloseOutlined,
  EditOutlined,
  PictureOutlined,
  SendOutlined,
  SwapOutlined,
  TeamOutlined,
} from "../../components/common/Icon";
import AsyncSubmitButton from "../../components/common/AsyncSubmitButton";
import { laboratoryTaskService } from "../../services/laboratoryTaskService";
import { formatDate, formatDateVN } from "../../utils/formatters";
import { testingService } from "../../services/testingService";
import {
  standardService,
  StandardWithIndicatorsDto,
} from "../../services/masterDataService";
import {
  LaboratoryTaskDto,
  LaboratoryTaskStatus,
  LaboratoryTaskStatusLabels,
  LaboratoryTaskStatusColors,
  LaboratoryTaskIndicatorDto,
  IndicatorApprovalStatus,
  isIndicatorTesting,
  MethodLookupDto,
  UserLookupDto,
  SampleInfo,
  SampleStatus,
  SampleStatusLabels,
  SampleStatusColors,
  UpdateSubContractMethodInput,
  SampleTrialDto,
  SampleTrialAssignMode,
} from "../../types/laboratoryTask";
import { TestRequestStatus } from "../../types/testRequest";
import {
  SampleTestingImageDto,
  SampleTestingImageType,
  SampleAttachmentDto,
} from "../../types/testing";
import IndicatorTable, { IndicatorTrialModeProps } from "./components/IndicatorTable";
import EvaluationIndicatorTable from "./components/EvaluationIndicatorTable";
import SupporterModal from "./components/SupporterModal";
import SampleImagesDisplay from "./components/SampleImagesDisplay";
import NoteModal, { NoteSaveInput } from "./components/NoteModal";
import BulkAssignModal, {
  BulkAssignScopeSample,
} from "./components/SampleTrials/BulkAssignModal";
import TrialRejectModal from "./components/SampleTrials/TrialRejectModal";
import TrialHistoryModal from "./components/SampleTrials/TrialHistoryModal";
import TrialImagesModal from "./components/SampleTrials/TrialImagesModal";
import {
  isTrialApprovable,
  isTrialAssignable,
  isTrialRejectable,
  isTrialResendable,
  isTrialSelectable,
  mergeIndicatorKeepTrials,
  TrialSelectionPermissions,
} from "./components/SampleTrials/utils";
import { buildSubParentIndex } from "../../utils/subIndicatorParent";
import { PATH_ROUTES, STORAGE_KEYS } from "../../constants";
import { useMultipleActionPermissions } from "../../hooks/useActionPermission";
import { getApiErrorMessage } from "../../utils/errorHandler";

const { Title, Text } = Typography;

// Helper to group indicators by sampleId
const groupBy = <T, K extends keyof T>(
  array: T[],
  key: K,
): Record<string, T[]> => {
  return array.reduce(
    (result, item) => {
      const groupKey = String(item[key]);
      if (!result[groupKey]) {
        result[groupKey] = [];
      }
      result[groupKey].push(item);
      return result;
    },
    {} as Record<string, T[]>,
  );
};

const sampleTitleOf = (s: {
  sampleCode?: string | null;
  sampleName?: string | null;
  specimenTypeName?: string | null;
}) => [s.sampleCode, s.sampleName, s.specimenTypeName].filter(Boolean).join(" - ");

// Số mẫu thử của mẫu = số mẫu thử nhiều nhất trong các chỉ tiêu
const getSampleTrialCount = (indicators: LaboratoryTaskIndicatorDto[]) =>
  indicators.reduce((max, ind) => Math.max(max, ind.trials?.length ?? 0), 0);

const TaskManagementDetail: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  // State
  const [task, setTask] = useState<LaboratoryTaskDto | null>(null);
  const [loading, setLoading] = useState(true);

  // Helper function to update indicators optimistically
  const updateIndicatorsOptimistically = useCallback(
    (indicatorIds: string[], updates: Partial<LaboratoryTaskIndicatorDto>) => {
      setTask((prev) => {
        if (!prev) return prev;
        return {
          ...prev,
          indicators: prev.indicators?.map((ind) =>
            indicatorIds.includes(ind.id) ? { ...ind, ...updates } : ind,
          ),
        };
      });
    },
    [],
  );
  const [methods, setMethods] = useState<MethodLookupDto[]>([]);
  const [technicians, setTechnicians] = useState<UserLookupDto[]>([]);
  const [actionLoading, setActionLoading] = useState(false);
  const [savingMethodIndicatorIds, setSavingMethodIndicatorIds] = useState<
    string[]
  >([]);

  // Local state for indicator changes (before saving)
  const [indicatorChanges, setIndicatorChanges] = useState<
    Record<string, Partial<LaboratoryTaskIndicatorDto>>
  >({});

  // Supporter modal state
  const [supporterModalOpen, setSupporterModalOpen] = useState(false);

  // Chọn theo mẫu thử (tab Danh sách mẫu) + các popup mẫu thử
  const [selectedTrialIds, setSelectedTrialIds] = useState<string[]>([]);
  const [bulkAssignTrialIds, setBulkAssignTrialIds] = useState<string[] | null>(null);
  const [rejectTrialIds, setRejectTrialIds] = useState<string[] | null>(null);
  const [historyIndicator, setHistoryIndicator] = useState<LaboratoryTaskIndicatorDto>();
  const [imagesSampleId, setImagesSampleId] = useState<string | null>(null);

  // trialId → mẫu thử + chỉ tiêu chứa nó
  const trialEntryById = useMemo(() => {
    const map = new Map<
      string,
      { indicator: LaboratoryTaskIndicatorDto; trial: SampleTrialDto }
    >();
    task?.indicators?.forEach((indicator) =>
      indicator.trials?.forEach((trial) => map.set(trial.id, { indicator, trial })),
    );
    return map;
  }, [task?.indicators]);

  // Chỉ tiêu có ≥1 mẫu thử đang chọn, gom theo mẫu (Ghi chú / Chọn phương pháp vẫn làm theo chỉ tiêu)
  const selectedIndicators = useMemo(() => {
    const result: Record<string, string[]> = {};
    const seen = new Set<string>();
    selectedTrialIds.forEach((trialId) => {
      const indicator = trialEntryById.get(trialId)?.indicator;
      if (!indicator || seen.has(indicator.id)) return;
      seen.add(indicator.id);
      if (!result[indicator.sampleId]) result[indicator.sampleId] = [];
      result[indicator.sampleId].push(indicator.id);
    });
    return result;
  }, [selectedTrialIds, trialEntryById]);

  // Indicator filter state
  const [indicatorFilter, setIndicatorFilter] = useState<string[]>([]);

  // Standard selections state - lưu trữ local standard selections chưa được save
  const [standardSelections, setStandardSelections] = useState<
    Record<string, string | null>
  >({});

  // Standards data for auto-set feature (use ref to avoid re-renders and infinite loops)
  const standardsDataRef = React.useRef<StandardWithIndicatorsDto[]>([]);

  // Bulk method select modal state
  const [methodSelectModalOpen, setMethodSelectModalOpen] = useState(false);
  const [methodSelectForm] = Form.useForm();

  // Note modal state
  const [noteModal, setNoteModal] = useState<{
    visible: boolean;
    selectedIndicatorIds: string[];
    allIndicatorIds: string[];
    sampleId: string;
    initialFreeTextNote: string;
    selectedIndicatorsMasterData: {
      indicatorId: string;
      masterDataNoteIds: string;
    }[];
  }>({
    visible: false,
    selectedIndicatorIds: [],
    allIndicatorIds: [],
    sampleId: "",
    initialFreeTextNote: "",
    selectedIndicatorsMasterData: [],
  });

  // Tab state for switching between Evaluation and Sample List
  const [activeTab, setActiveTab] = useState<string>("samples");

  // Sample images state (includes sample attachments from TestRequest)
  const [sampleImages, setSampleImages] = useState<
    Record<
      string,
      {
        sampleAttachments: SampleAttachmentDto[];
        beforeTesting: SampleTestingImageDto[];
        afterTesting: SampleTestingImageDto[];
      }
    >
  >({});

  // Sử dụng hook để check permissions cho tất cả actions theo Permission Matrix
  const actionPermissions = useMultipleActionPermissions("tasks", [
    "viewDetail",
    "assignTesting",
    "addSupporter",
    "editMethod",
    "approveResult",
  ]);

  // Check quyền xem chi tiết task từ Permission Matrix
  const hasViewDetailPermission =
    actionPermissions.viewDetail?.canAll ||
    actionPermissions.viewDetail?.canView ||
    false;

  // Check if current user is a supporter of this task
  const isCurrentUserSupporter = useMemo(() => {
    if (!task?.supporters) return false;
    const storedUser = localStorage.getItem(STORAGE_KEYS.USER_INFO);
    if (!storedUser) return false;
    try {
      const userInfo = JSON.parse(storedUser);
      return task.supporters.some((s) => s.userId === userInfo.id);
    } catch {
      return false;
    }
  }, [task?.supporters]);

  // Kiểm tra quyền xem chi tiết task:
  // - Có quyền viewDetail từ Permission Matrix (QLKT, Admin)
  // - Hoặc là supporter của task
  // - Hoặc là department supporter của phòng
  // - Hoặc là QLKT sở hữu task (isCurrentUserTechnicalManager)
  const isCurrentUserDeptSupporter =
    task?.isCurrentUserDepartmentSupporter || false;
  const canViewTaskDetail =
    hasViewDetailPermission ||
    isCurrentUserSupporter ||
    isCurrentUserDeptSupporter ||
    task?.isCurrentUserTechnicalManager;

  // Redirect đến 403 nếu không có quyền xem (sau khi đã load task xong)
  useEffect(() => {
    // Chỉ check sau khi đã load task (loading = false và task !== null hoặc task load thất bại)
    if (!loading && task !== null && !canViewTaskDetail) {
      navigate(PATH_ROUTES.forbidden, { replace: true });
    }
  }, [loading, task, canViewTaskDetail, navigate]);

  // Check quyền từ Permission Matrix + supporter status
  // QLKT (A) = canAll, Admin (V) = canView, Supporter = same as QLKT (except addSupporter)
  // Người hỗ trợ (per-task + department) có quyền: giao KTV, duyệt/từ chối, gửi QLCL
  // Người hỗ trợ KHÔNG có quyền: xóa task, thêm supporter khác
  const isSupporterOrDeptSupporter =
    isCurrentUserSupporter || isCurrentUserDeptSupporter;
  const canAssignTesting =
    actionPermissions.assignTesting?.canAll ||
    isSupporterOrDeptSupporter ||
    false;
  const canAddSupporter = actionPermissions.addSupporter?.canAll || false; // Supporter KHÔNG có quyền thêm supporter khác
  const canEditMethod =
    actionPermissions.editMethod?.canAll || isSupporterOrDeptSupporter || false;
  const canApproveResult =
    actionPermissions.approveResult?.canAll ||
    isSupporterOrDeptSupporter ||
    false;

  // Check if current user can manage supporters (chỉ QLKT của task hoặc có quyền addSupporter)
  // Supporter KHÔNG có quyền này
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const _canManageSupporters = useMemo(() => {
    return canAddSupporter || (task?.isCurrentUserTechnicalManager ?? false);
  }, [canAddSupporter, task?.isCurrentUserTechnicalManager]);
  void _canManageSupporters;

  // Load task data
  const loadTask = useCallback(async () => {
    if (!id) return;

    setLoading(true);
    try {
      const data = await laboratoryTaskService.get(id);
      setTask(data);

      // Load lookups - API returns array directly (not wrapped in { items: [] })
      if (data.laboratoryId) {
        const [methodsResult, techniciansResult] = await Promise.all([
          // Load all methods (indicatorId is optional)
          laboratoryTaskService.getMethodsByIndicator(),
          // Load technicians by task (filter by QLKT's department + role LabTechnician)
          laboratoryTaskService.getTechniciansByTask(id!),
        ]);
        setMethods(methodsResult || []);
        setTechnicians(techniciansResult || []);
      }
    } catch (error: any) {
      console.error("Failed to load task:", error);
      // Nếu API trả về 403 (Forbidden) hoặc 401 (Unauthorized), redirect đến trang 403
      if (error?.response?.status === 403 || error?.response?.status === 401) {
        navigate(PATH_ROUTES.forbidden, { replace: true });
        return;
      }
      message.error("Không thể tải thông tin công việc");
    } finally {
      setLoading(false);
    }
  }, [id, navigate]);

  // Reload full data from server (preserving UI states like selection, activeKeys)
  const reloadData = useCallback(async () => {
    if (!id) return;
    try {
      const result = await laboratoryTaskService.get(id);
      setTask(result);
      // Note: selectedIndicators, activeKeys, indicatorChanges are NOT reset
    } catch (error) {
      console.error("Failed to reload data:", error);
    }
  }, [id]);

  useEffect(() => {
    loadTask();
  }, [loadTask]);

  // Track which indicators have been processed for auto-set standard (to avoid duplicate API calls)
  const processedIndicatorsRef = React.useRef<Set<string>>(new Set());

  // Track if standards have been loaded (to prevent infinite loop)
  const standardsLoadedRef = React.useRef<boolean>(false);

  // Auto-set StandardId for indicators that don't have one
  // Load standards and check which indicators need auto-set
  useEffect(() => {
    const autoSetStandards = async () => {
      if (!task?.indicators || task.indicators.length === 0) return;

      // Load standards if not loaded yet (use ref to prevent infinite loop)
      let standards = standardsDataRef.current;
      if (!standardsLoadedRef.current) {
        try {
          standardsLoadedRef.current = true; // Set flag before API call to prevent duplicate calls
          standards = await standardService.getWithIndicators();
          standardsDataRef.current = standards;
        } catch (error) {
          console.error("Failed to load standards for auto-set:", error);
          standardsLoadedRef.current = false; // Reset flag on error to allow retry
          return;
        }
      }

      // Find indicators without standardId that haven't been processed yet
      // Cũng bao gồm indicators có MethodChanged (PP đã đổi, cần set lại tiêu chuẩn theo PP mới)
      const indicatorsNeedingStandard = task.indicators.filter(
        (ind) =>
          (!ind.standardId ||
            ind.approvalStatus === IndicatorApprovalStatus.MethodChanged) &&
          !processedIndicatorsRef.current.has(ind.id) &&
          ind.approvalStatus !== IndicatorApprovalStatus.Approved &&
          ind.approvalStatus !== IndicatorApprovalStatus.CustomerCancelled,
      );

      if (indicatorsNeedingStandard.length === 0) return;

      // Auto-set first matching standard for each indicator
      for (const indicator of indicatorsNeedingStandard) {
        // Mark as processed immediately to avoid duplicate calls
        processedIndicatorsRef.current.add(indicator.id);

        // Find matching standards for this indicator (and method + specimenType if available)
        const matchingStandards = standards.filter((standard) =>
          standard.indicators.some(
            (si) =>
              si.indicatorId === indicator.indicatorId &&
              (!indicator.methodId || si.testMethodId === indicator.methodId) &&
              (!indicator.specimenTypeId ||
                !si.specimenTypeId ||
                si.specimenTypeId === indicator.specimenTypeId),
          ),
        );

        if (matchingStandards.length > 0) {
          const firstStandard = matchingStandards[0];
          try {
            // Call API to update standardId
            await laboratoryTaskService.updateIndicatorStandard(
              indicator.id,
              firstStandard.id,
            );
            // Update local state
            setStandardSelections((prev) => ({
              ...prev,
              [indicator.id]: firstStandard.id,
            }));
          } catch (error) {
            console.error(
              `Failed to auto-set standard for indicator ${indicator.id}:`,
              error,
            );
            // Remove from processed set so it can be retried
            processedIndicatorsRef.current.delete(indicator.id);
          }
        }
      }
    };

    autoSetStandards();
  }, [task?.indicators]);

  // Set default active tab based on task status
  useEffect(() => {
    if (task) {
      const needsEvaluation =
        task.status === LaboratoryTaskStatus.UnderEvaluation ||
        task.status === LaboratoryTaskStatus.WaitingCustomerResponse;
      setActiveTab(needsEvaluation ? "evaluation" : "samples");
    }
  }, [task?.status]);

  // Group indicators by sample
  const indicatorsBySample = useMemo(() => {
    if (!task?.indicators) return {};
    return groupBy(task.indicators, "sampleId");
  }, [task]);

  // Get sample list for collapse panels với computed status
  const sampleList = useMemo<SampleInfo[]>(() => {
    const samples = Object.entries(indicatorsBySample).map(
      ([sampleId, indicators]) => {
        // Merge local changes with server data for display
        const mergedIndicators = indicators.map((ind) => ({
          ...ind,
          ...indicatorChanges[ind.id],
        }));

        // Filter out CustomerCancelled indicators for status calculation
        const activeIndicators = indicators.filter(
          (i) => i.approvalStatus !== IndicatorApprovalStatus.CustomerCancelled,
        );

        // Check if all indicators are CustomerCancelled
        const allCustomerCancelled =
          indicators.length > 0 &&
          indicators.every(
            (i) =>
              i.approvalStatus === IndicatorApprovalStatus.CustomerCancelled,
          );

        // Compute sample status từ SERVER DATA
        // Logic mới: Ưu tiên trạng thái THẤP NHẤT (phải hoàn thành TẤT CẢ mới lên status cao hơn)
        // Ngoại trừ PendingApproval/Rejected - ưu tiên hiển thị vì cần action
        //
        // Thứ tự kiểm tra:
        // 1. KH hủy (customerCancelled): Tất cả chỉ tiêu đều bị KH hủy
        // 2. Chờ phê duyệt (pendingApproval): Có ≥1 indicator Entered → cần QLKT duyệt
        // 3. Từ chối (rejected): Có ≥1 indicator Rejected (và không có Testing) → cần KTV làm lại
        // 4. Đã duyệt (approved): TẤT CẢ indicators đã được duyệt
        // 5. Đang thử nghiệm (testing): TẤT CẢ đã giao việc + có ≥1 đang test
        // 6. Đã giao việc (assigned): TẤT CẢ indicators đã có method + KTV
        // 7. Chưa giao việc (notStarted): Còn indicator chưa được giao

        // TẤT CẢ chỉ tiêu đã được duyệt
        const allApproved =
          activeIndicators.length > 0 &&
          activeIndicators.every(
            (i) => i.approvalStatus === IndicatorApprovalStatus.Approved,
          );

        // TẤT CẢ chỉ tiêu đã được giao việc (có method + KTV)
        const allAssigned =
          activeIndicators.length > 0 &&
          activeIndicators.every((i) => i.methodId && i.technicianId);

        // Có ≥1 chỉ tiêu đang thử nghiệm (check-in / chọn ngày TN / lưu KQ, chưa gửi) — khớp trang Quản lý thử nghiệm
        const anyTesting = activeIndicators.some(isIndicatorTesting);

        // Có ≥1 chỉ tiêu chờ phê duyệt (Entered) - ưu tiên hiển thị vì cần action
        const anyEntered = activeIndicators.some(
          (i) => i.approvalStatus === IndicatorApprovalStatus.Entered,
        );

        // Có ≥1 chỉ tiêu bị từ chối - ưu tiên hiển thị vì cần action
        const anyRejected = activeIndicators.some(
          (i) => i.approvalStatus === IndicatorApprovalStatus.Rejected,
        );

        let sampleStatus: SampleStatus;
        if (allCustomerCancelled) {
          // Tất cả chỉ tiêu đều bị KH hủy
          sampleStatus = "customerCancelled";
        } else if (anyEntered) {
          // Có ≥1 chỉ tiêu chờ duyệt - ưu tiên hiển thị vì cần QLKT duyệt
          sampleStatus = "pendingApproval";
        } else if (anyRejected && !anyTesting) {
          // Có ≥1 chỉ tiêu bị từ chối và KTV chưa check-in lại - cần KTV làm lại
          sampleStatus = "rejected";
        } else if (allApproved) {
          // TẤT CẢ chỉ tiêu đã được duyệt
          sampleStatus = "approved";
        } else if (allAssigned && anyTesting) {
          // TẤT CẢ đã được giao việc VÀ có ≥1 đang thử nghiệm
          sampleStatus = "testing";
        } else if (allAssigned) {
          // TẤT CẢ đã được giao việc (chưa có ai test)
          sampleStatus = "assigned";
        } else {
          // Còn chỉ tiêu chưa được giao việc
          sampleStatus = "notStarted";
        }

        return {
          sampleId,
          sampleCode: indicators[0]?.sampleCode,
          sampleName: indicators[0]?.sampleName,
          sampleQuantity: indicators[0]?.sampleQuantity,
          sampleStatusText: indicators[0]?.sampleStatusText,
          specimenTypeName: indicators[0]?.specimenTypeName,
          indicatorCount: indicators.length,
          indicators: mergedIndicators as LaboratoryTaskIndicatorDto[],
          sampleStatus,
          isApproved: allApproved,
        };
      },
    );

    return samples.sort((a, b) => (a.sampleCode || "").localeCompare(b.sampleCode || ""));
  }, [indicatorsBySample, indicatorChanges]);

  const indicatorFilterOptions = useMemo(() => {
    const seen = new Map<string, string>();
    sampleList.forEach((sample) => {
      sample.indicators.forEach((ind) => {
        if (ind.indicatorId && ind.indicatorName && !ind.parentIndicatorId && !seen.has(ind.indicatorId)) {
          seen.set(ind.indicatorId, ind.indicatorName);
        }
      });
    });
    return Array.from(seen.entries()).map(([id, name]) => ({ value: id, label: name }));
  }, [sampleList]);

  const filteredSampleList = useMemo(() => {
    if (indicatorFilter.length === 0) return sampleList;
    return sampleList
      .map((sample) => ({
        ...sample,
        indicators: sample.indicators.filter(
          (ind) =>
            indicatorFilter.includes(ind.indicatorId) ||
            (ind.parentIndicatorId && indicatorFilter.includes(ind.parentIndicatorId))
        ),
      }))
      .filter((sample) => sample.indicators.length > 0);
  }, [sampleList, indicatorFilter]);

  // Ghép chỉ tiêu phụ ↔ dòng cha (cùng mẫu + chỉ tiêu + PP; 1 chỉ tiêu + PP nhiều dòng cha → ưu tiên cùng nền mẫu)
  const subParentIndex = useMemo(
    () => buildSubParentIndex(task?.indicators ?? []),
    [task?.indicators],
  );

  // Handlers
  const handleMethodChange = async (
    indicatorId: string,
    methodId: string | null,
  ) => {
    const indicator = task?.indicators?.find((ind) => ind.id === indicatorId);
    if (!indicator) return;

    const selectedMethodName = methods
      .find((m) => m.id === methodId)
      ?.name?.trim();
    const keepSubContractButton = selectedMethodName === "-";

    const affectedIndicatorIds = new Set<string>([indicatorId]);

    if (!indicator.parentIndicatorId) {
      const subIndicators = subParentIndex.subsOf(indicator.id);

      subIndicators.forEach((sub) => affectedIndicatorIds.add(sub.id));
    }

    const idsToUpdate = Array.from(affectedIndicatorIds);
    const nextMethodId = methodId || undefined;
    const previousMethodById = new Map<string, string | undefined>(
      idsToUpdate.map((id) => {
        const localMethodId = indicatorChanges[id]?.methodId;
        const taskMethodId = task?.indicators?.find(
          (ind) => ind.id === id,
        )?.methodId;

        return [id, localMethodId ?? taskMethodId ?? undefined];
      }),
    );

    const clearLocalMethodDrafts = () => {
      setIndicatorChanges((prev) => {
        const updated = { ...prev };
        idsToUpdate.forEach((id) => {
          const existing = updated[id];
          if (!existing) return;

          const {
            methodId: _removed,
            isSubContractMethod: _removedSubContractFlag,
            subContractMethodName: _removedSubContractMethodName,
            subContractNumber: _removedSubContractNumber,
            subContractCost: _removedSubContractCost,
            ...rest
          } = existing;
          if (Object.keys(rest).length === 0) {
            delete updated[id];
          } else {
            updated[id] = rest;
          }
        });
        return updated;
      });
    };

    const restoreLocalMethodDrafts = () => {
      setIndicatorChanges((prev) => {
        const updated = { ...prev };

        idsToUpdate.forEach((id) => {
          const previousMethodId = previousMethodById.get(id);

          if (previousMethodId === undefined) {
            const existing = updated[id];
            if (!existing) return;

            const { methodId: _removed, ...rest } = existing;
            if (Object.keys(rest).length === 0) {
              delete updated[id];
            } else {
              updated[id] = rest;
            }
            return;
          }

          updated[id] = { ...updated[id], methodId: previousMethodId };
        });

        return updated;
      });
    };

    // Optimistic local update để UI phản hồi ngay
    setIndicatorChanges((prev) => {
      const updated = { ...prev };
      idsToUpdate.forEach((id) => {
        updated[id] = { ...updated[id], methodId: nextMethodId };
      });
      return updated;
    });

    setSavingMethodIndicatorIds((prev) =>
      Array.from(new Set([...prev, ...idsToUpdate])),
    );

    try {
      const updatedIndicators = await Promise.all(
        idsToUpdate.map((id) =>
          laboratoryTaskService.updateIndicatorMethod(id, methodId),
        ),
      );

      const normalizedUpdatedIndicators = updatedIndicators.map((ind) => ({
        ...ind,
        isSubContractMethod: keepSubContractButton,
        subContractMethodName: keepSubContractButton
          ? ind.subContractMethodName
          : undefined,
        subContractNumber: keepSubContractButton
          ? ind.subContractNumber
          : undefined,
        subContractCost: keepSubContractButton
          ? ind.subContractCost
          : undefined,
      }));

      const updatedById = new Map(
        normalizedUpdatedIndicators.map((ind) => [ind.id, ind]),
      );
      setTask((prev) => {
        if (!prev?.indicators) return prev;
        return {
          ...prev,
          indicators: prev.indicators.map((ind) =>
            mergeIndicatorKeepTrials(ind, updatedById.get(ind.id)),
          ),
        };
      });

      clearLocalMethodDrafts();
      message.open({
        type: "success",
        content: "Đã lưu phương pháp",
        duration: 1.2,
        key: "task-method-autosave-success",
      });
    } catch (error: any) {
      console.error("Failed to update method:", error);
      message.error(
        getApiErrorMessage(error, "Không thể cập nhật phương pháp"),
      );
      // Revert về giá trị trước khi đổi (snapshot local), không phụ thuộc reload.
      restoreLocalMethodDrafts();
    } finally {
      setSavingMethodIndicatorIds((prev) =>
        prev.filter((id) => !affectedIndicatorIds.has(id)),
      );
    }
  };

  const handleUpdateSubContractMethod = async (
    indicatorId: string,
    input: UpdateSubContractMethodInput,
  ) => {
    try {
      const updated = await laboratoryTaskService.updateSubContractMethod(
        indicatorId,
        input,
      );

      updateIndicatorsOptimistically([indicatorId], {
        methodName: updated.methodName,
        methodFormattedName: updated.methodFormattedName,
        isSubContractMethod: updated.isSubContractMethod,
        subContractMethodName: updated.subContractMethodName,
        subContractNumber: updated.subContractNumber,
        subContractCost: updated.subContractCost,
      });

      setIndicatorChanges((prev) => {
        const updatedChanges = { ...prev };
        const existing = updatedChanges[indicatorId];
        if (!existing) {
          return updatedChanges;
        }

        const {
          methodName: _methodName,
          methodFormattedName: _methodFormattedName,
          isSubContractMethod: _isSubContractMethod,
          subContractMethodName: _subContractMethodName,
          subContractNumber: _subContractNumber,
          subContractCost: _subContractCost,
          ...rest
        } = existing;

        if (Object.keys(rest).length === 0) {
          delete updatedChanges[indicatorId];
        } else {
          updatedChanges[indicatorId] = rest;
        }

        return updatedChanges;
      });

      message.open({
        type: "success",
        content: "Đã cập nhật phương pháp",
        duration: 1.2,
        key: "task-subcontract-method-success",
      });
    } catch (error: any) {
      message.error(
        getApiErrorMessage(error, "Không thể cập nhật phương pháp"),
      );
      throw error;
    }
  };

  const handleTechnicianChange = (
    indicatorId: string,
    technicianId: string,
  ) => {
    // Check if this is a parent with sub-indicators
    const indicator = task?.indicators?.find((ind) => ind.id === indicatorId);
    if (indicator && !indicator.parentIndicatorId) {
      // Find all sub-indicators that belong to this parent
      const subIndicators = subParentIndex.subsOf(indicator.id);
      if (subIndicators.length > 0) {
        // Propagate technician to parent AND all sub-indicators
        setIndicatorChanges((prev) => {
          const updated = { ...prev };
          // Set for parent
          updated[indicatorId] = { ...updated[indicatorId], technicianId };
          // Set for all subs
          subIndicators.forEach((sub) => {
            updated[sub.id] = { ...updated[sub.id], technicianId };
          });
          return updated;
        });
        return;
      }
    }
    // Normal indicator (no subs) - set directly
    setIndicatorChanges((prev) => ({
      ...prev,
      [indicatorId]: {
        ...prev[indicatorId],
        technicianId,
      },
    }));
  };

  const handleApprove = async (
    indicatorId: string,
    approve: boolean,
    reason?: string,
    standardId?: string | null,
  ) => {
    setActionLoading(true);
    try {
      await laboratoryTaskService.approveIndicator(indicatorId, {
        approve,
        rejectionReason: reason,
        standardId: standardId,
      });

      // Optimistic update: cập nhật indicator ngay lập tức
      updateIndicatorsOptimistically([indicatorId], {
        approvalStatus: approve
          ? IndicatorApprovalStatus.Approved
          : IndicatorApprovalStatus.Rejected,
        rejectionReason: approve ? undefined : reason,
        standardId: standardId ?? undefined,
      });

      // Reload full data from server (avoid duplicating BE logic for task status)
      await reloadData();

      message.success(approve ? "Đã duyệt kết quả" : "Đã từ chối kết quả");
      // Xóa standard selection đã lưu cho indicator này
      setStandardSelections((prev) => {
        const newSelections = { ...prev };
        delete newSelections[indicatorId];
        return newSelections;
      });
    } catch (error: any) {
      console.error("Failed to approve:", error);
      message.error(getApiErrorMessage(error, "Không thể xử lý phê duyệt"));
      // Reload để sync lại với server nếu có lỗi
      await loadTask();
    } finally {
      setActionLoading(false);
    }
  };

  // Handle standard change - lưu vào DB và local state
  const handleStandardChange = async (
    indicatorId: string,
    standardId: string | null,
  ) => {
    // Optimistic update: cập nhật local state trước
    setStandardSelections((prev) => ({
      ...prev,
      [indicatorId]: standardId,
    }));

    try {
      // Gọi API để lưu vào database (dùng laboratoryTaskService cho QLKT)
      await laboratoryTaskService.updateIndicatorStandard(
        indicatorId,
        standardId,
      );
    } catch (error: any) {
      console.error("Failed to update standard:", error);
      message.error(getApiErrorMessage(error, "Không thể cập nhật tiêu chuẩn"));
      // Revert local state nếu có lỗi
      setStandardSelections((prev) => {
        const newState = { ...prev };
        delete newState[indicatorId];
        return newState;
      });
    }
  };

  // Handle unit change - lưu silent (không loading, không thông báo)
  const handleUnitChange = async (indicatorId: string, unit: string | null) => {
    try {
      const updatedIndicator = await laboratoryTaskService.updateIndicatorUnit(
        indicatorId,
        unit,
      );
      // Optimistic update
      updateIndicatorsOptimistically([indicatorId], {
        unit: updatedIndicator.unit,
      });
    } catch (error: any) {
      console.error("Failed to update unit:", error);
      // Silent fail - không hiển thị error message theo yêu cầu
    }
  };

  // Handle update note (for single indicator from modal)
  const handleUpdateNote = async (indicatorId: string, note: string | null) => {
    try {
      const updatedIndicator = await laboratoryTaskService.updateIndicatorNote(
        indicatorId,
        note,
      );
      // Optimistic update
      updateIndicatorsOptimistically([indicatorId], {
        freeTextNote: updatedIndicator.freeTextNote,
      });
    } catch (error: any) {
      console.error("Failed to update note:", error);
      message.error(getApiErrorMessage(error, "Không thể cập nhật ghi chú"));
      throw error;
    }
  };

  // Handle open note modal for single indicator (click từ cell)
  const handleOpenNoteModal = (
    indicatorId: string,
    _currentNote: string,
    sampleId: string,
  ) => {
    const sample = sampleList.find((s) => s.sampleId === sampleId);
    const allIds = sample?.indicators.map((i) => i.id) || [];

    // Lấy indicator hiện tại để auto-fill dữ liệu
    const currentIndicator = sample?.indicators.find(
      (i) => i.id === indicatorId,
    );

    setNoteModal({
      visible: true,
      selectedIndicatorIds: [indicatorId],
      allIndicatorIds: allIds,
      sampleId,
      initialFreeTextNote: currentIndicator?.freeTextNote || "",
      selectedIndicatorsMasterData: [
        {
          indicatorId,
          masterDataNoteIds: currentIndicator?.masterDataNoteIds || "",
        },
      ],
    });
  };

  // Handle open note modal for bulk indicators (click button)
  const handleOpenBulkNoteModal = (sampleId: string) => {
    const sample = sampleList.find((s) => s.sampleId === sampleId);
    const allIds = sample?.indicators.map((i) => i.id) || [];
    const selectedIds = selectedIndicators[sampleId] || [];

    if (selectedIds.length === 0) {
      message.warning("Vui lòng chọn ít nhất một chỉ tiêu");
      return;
    }

    // Lấy FreeTextNote từ indicator đầu tiên (vì FreeTextNote chung cho cả sample)
    const firstIndicator = sample?.indicators.find((i) =>
      selectedIds.includes(i.id),
    );

    // Lấy MasterDataNoteIds của tất cả các indicator được chọn để detect mixed data
    const selectedIndicatorsMasterData = selectedIds.map((indicatorId) => {
      const indicator = sample?.indicators.find((i) => i.id === indicatorId);
      return {
        indicatorId,
        masterDataNoteIds: indicator?.masterDataNoteIds || "",
      };
    });

    setNoteModal({
      visible: true,
      selectedIndicatorIds: selectedIds,
      allIndicatorIds: allIds,
      sampleId,
      initialFreeTextNote: firstIndicator?.freeTextNote || "",
      selectedIndicatorsMasterData,
    });
  };

  // Handle save note from modal
  const handleSaveNote = async (input: NoteSaveInput) => {
    if (!id) return;

    try {
      // Gọi API mới với cấu trúc tách biệt FreeTextNote và MasterDataNoteIds
      await laboratoryTaskService.bulkUpdateIndicatorNote(id, {
        allIndicatorIds: noteModal.allIndicatorIds,
        selectedIndicatorIds: noteModal.selectedIndicatorIds,
        freeTextNote: input.freeText,
        masterDataNoteIds: input.skipMasterDataUpdate
          ? null
          : input.masterDataNoteIds.length > 0
            ? input.masterDataNoteIds
            : [],
        appendMode: false, // Replace mode - vì đây là modal nhập mới
        skipMasterDataUpdate: input.skipMasterDataUpdate,
      });

      // Reload task data
      await loadTask();
      message.success("Đã cập nhật ghi chú");
    } catch (error) {
      console.error("Failed to save note:", error);
      message.error("Không thể lưu ghi chú");
      throw error;
    }

    setNoteModal({
      visible: false,
      selectedIndicatorIds: [],
      allIndicatorIds: [],
      sampleId: "",
      initialFreeTextNote: "",
      selectedIndicatorsMasterData: [],
    });
    setSelectedTrialIds([]);
  };

  // ============= Shared Sample Handlers =============

  // Handle send shared sample (Lab Vi Sinh -> Lab Hóa)
  const handleSendSharedSample = async () => {
    if (!task) return;

    setActionLoading(true);
    try {
      await laboratoryTaskService.sendSharedSample(task.id);
      message.success("Đã gửi mẫu chung cho Lab Hóa");
      await reloadData();
    } catch (error: any) {
      console.error("Failed to send shared sample:", error);
      message.error(getApiErrorMessage(error, "Không thể gửi mẫu chung"));
    } finally {
      setActionLoading(false);
    }
  };

  // Handle receive shared sample (Lab Hóa nhận từ Vi Sinh)
  const handleReceiveSharedSample = async () => {
    if (!task) return;

    setActionLoading(true);
    try {
      await laboratoryTaskService.receiveSharedSample(task.id);
      message.success("Đã xác nhận nhận mẫu chung");
      await reloadData();
    } catch (error: any) {
      console.error("Failed to receive shared sample:", error);
      message.error(getApiErrorMessage(error, "Không thể xác nhận nhận mẫu"));
    } finally {
      setActionLoading(false);
    }
  };

  // Check if task can send shared sample (Lab Vi Sinh, all indicators approved, not sent yet)
  // Only Lab Vi Sinh (no priorLabTaskId) can send shared sample
  const canSendSharedSample = useMemo(() => {
    if (!task) return false;
    if (task.testRequestStatus === TestRequestStatus.Cancelled) return false;

    // Must be shared sample task
    if (!task.isSharedSampleTask) return false;

    // Lab Vi Sinh has no priorLabTaskId, Lab Hóa has priorLabTaskId
    if (task.priorLabTaskId) return false;

    // Not sent yet
    if (task.sampleSentToNextLab === true) return false;

    // Check if all indicators are Approved (QLKT đã duyệt hết)
    const allApproved = task.indicators?.every(
      (ind) => ind.approvalStatus === IndicatorApprovalStatus.Approved,
    );
    return allApproved === true;
  }, [task]);

  // Check if task can receive shared sample (Lab Hóa, prior lab sent, not received yet)
  const canReceiveSharedSample = useMemo(() => {
    if (!task) return false;
    if (task.testRequestStatus === TestRequestStatus.Cancelled) return false;

    // Must be shared sample task with priorLabTaskId (Lab Hóa)
    if (!task.isSharedSampleTask || !task.priorLabTaskId) return false;

    // Prior lab must have sent sample
    if (task.priorLabSentSample !== true) return false;

    // Not received yet (check sampleReceivedDate)
    if (task.sampleReceivedDate) return false;

    return true;
  }, [task]);

  // Load sample images (testing images + sample attachments from TestRequest)
  useEffect(() => {
    const loadSampleImages = async () => {
      if (!task || !id) return;

      try {
        // Load testing detail to get all sample images at once
        const testingDetail = await testingService.get(id);

        const newSampleImages: Record<
          string,
          {
            sampleAttachments: SampleAttachmentDto[];
            beforeTesting: SampleTestingImageDto[];
            afterTesting: SampleTestingImageDto[];
          }
        > = {};

        for (const sample of testingDetail.samples) {
          newSampleImages[sample.sampleId] = {
            sampleAttachments: sample.sampleImages || [],
            beforeTesting: sample.beforeTestingImages || [],
            afterTesting: sample.afterTestingImages || [],
          };
        }

        setSampleImages(newSampleImages);
      } catch (error) {
        console.error("Failed to load sample images:", error);
        // Fallback: load images per sample
        const sampleIds = Object.keys(indicatorsBySample);
        for (const sampleId of sampleIds) {
          try {
            const images = await testingService.getSampleTestingImages(
              id,
              sampleId,
            );
            setSampleImages((prev) => ({
              ...prev,
              [sampleId]: {
                sampleAttachments: [],
                beforeTesting: images.filter(
                  (i) => i.imageType === SampleTestingImageType.BeforeTesting,
                ),
                afterTesting: images.filter(
                  (i) => i.imageType === SampleTestingImageType.AfterTesting,
                ),
              },
            }));
          } catch (err) {
            console.error(`Failed to load images for sample ${sampleId}:`, err);
          }
        }
      }
    };

    loadSampleImages();
  }, [task, id, indicatorsBySample]);

  // Popup "Hình ảnh": cập nhật lại hình trước / sau TN của mẫu sau khi upload / xoá
  const handleTrialImagesChanged = useCallback(
    (sampleId: string, images: SampleTestingImageDto[]) => {
      setSampleImages((prev) => ({
        ...prev,
        [sampleId]: {
          sampleAttachments: prev[sampleId]?.sampleAttachments ?? [],
          beforeTesting: images.filter(
            (i) => i.imageType === SampleTestingImageType.BeforeTesting,
          ),
          afterTesting: images.filter(
            (i) => i.imageType === SampleTestingImageType.AfterTesting,
          ),
        },
      }));
    },
    [],
  );

  // Check if task is in evaluation phase (UnderEvaluation or WaitingCustomerResponse)
  // During this phase, cannot assign/edit in Sample List tab
  const isInEvaluationPhase =
    task?.status === LaboratoryTaskStatus.UnderEvaluation ||
    task?.status === LaboratoryTaskStatus.WaitingCustomerResponse;

  // Lab Hóa can now work in parallel with Lab Vi Sinh - no blocking
  // These flags are kept for compatibility but always false
  const isFullyWaitingSharedSample = false;

  // Show alert only when prior lab hasn't sent sample yet (for informational purposes)
  const isWaitingSharedSample =
    task?.isSharedSampleTask === true &&
    task?.priorLabTaskId != null &&
    task?.priorLabSentSample !== true;

  // Check if test request is cancelled - disable all actions
  const isTestRequestCancelled =
    task?.testRequestStatus === TestRequestStatus.Cancelled;

  // Check if task is in completed phase (Approved, Rejected, SentToQuality, TestingRejected)
  // During this phase, cannot assign/edit
  // Also treat cancelled test request as completed phase
  const isCompletedPhase =
    isTestRequestCancelled ||
    task?.status === LaboratoryTaskStatus.Approved ||
    task?.status === LaboratoryTaskStatus.Rejected ||
    task?.status === LaboratoryTaskStatus.SentToQuality ||
    task?.status === LaboratoryTaskStatus.TestingRejected;

  // Check if task has any indicators that have been accepted for testing
  // These indicators can be assigned even during evaluation phase
  const hasAcceptedIndicators = task?.indicators?.some(
    (ind) => ind.approvalStatus === IndicatorApprovalStatus.AcceptedForTesting,
  );

  // Helper function: check if an indicator is a parent with children in the list
  // Parent with children = không có parentIndicatorId VÀ có sub-indicators trong list
  const isParentWithChildren = useCallback(
    (indicator: LaboratoryTaskIndicatorDto): boolean => {
      if (indicator.parentIndicatorId) return false; // Đây là sub-indicator
      // Có chỉ tiêu phụ (cùng mẫu + PP, ưu tiên cùng nền mẫu khi trùng nhiều dòng cha) nhận dòng này làm cha
      return subParentIndex.hasSubs(indicator.id);
    },
    [subParentIndex],
  );

  // Count indicators excluding parent indicators with children (for display purposes)
  const activeIndicatorCount = useMemo(() => {
    if (!task?.indicators) return 0;
    return task.indicators.filter((ind) => !isParentWithChildren(ind)).length;
  }, [task?.indicators, isParentWithChildren]);

  // Check if can assign technician to indicators
  // Allowed when: PartialAccepted, FullyAccepted, Assigned, InProgress, WaitingApproval
  // Also allowed during UnderEvaluation/WaitingCustomerResponse if some indicators are already AcceptedForTesting
  // NOT allowed when: Approved, Rejected, SentToQuality, TestingRejected, WaitingSharedSample (fully)
  // For mixed tasks (isFullyWaitingSharedSample=false), allow assignment - individual indicators will be disabled
  const canAssignToIndicator =
    (!isInEvaluationPhase || hasAcceptedIndicators) &&
    !isCompletedPhase &&
    !isFullyWaitingSharedSample &&
    canAssignTesting;

  // ============= Mẫu thử (tab Danh sách mẫu) =============
  // QLKT phân công / duyệt theo từng mẫu thử. Cờ canApprove / canReject của từng mẫu thử do BE tính.
  const trialPerms = useMemo<TrialSelectionPermissions>(
    () => ({
      canAssign: !!canAssignToIndicator,
      canApprove: canApproveResult && !isTestRequestCancelled,
    }),
    [canAssignToIndicator, canApproveResult, isTestRequestCancelled],
  );

  // Sau reload / đổi trạng thái: bỏ khỏi selection các mẫu thử không còn chọn được
  useEffect(() => {
    setSelectedTrialIds((prev) => {
      const next = prev.filter((trialId) => {
        const entry = trialEntryById.get(trialId);
        return !!entry && isTrialSelectable(entry.indicator, entry.trial, trialPerms);
      });
      return next.length === prev.length ? prev : next;
    });
  }, [trialEntryById, trialPerms]);

  // Toàn bộ mẫu thử chọn được trong các mẫu đang hiển thị (theo bộ lọc chỉ tiêu).
  // Dòng cha combo không có mẫu thử — mẫu thử nằm ở chỉ tiêu phụ.
  const allGlobalSelectableTrialIds = useMemo(() => {
    const ids: string[] = [];
    filteredSampleList.forEach((sample) =>
      sample.indicators.forEach((ind) => {
        if (isParentWithChildren(ind)) return;
        (ind.trials ?? []).forEach((trial) => {
          if (isTrialSelectable(ind, trial, trialPerms)) ids.push(trial.id);
        });
      }),
    );
    return ids;
  }, [filteredSampleList, isParentWithChildren, trialPerms]);

  const selectedTrialSet = new Set(selectedTrialIds);
  const totalGlobalSelectable = allGlobalSelectableTrialIds.length;
  const totalGlobalSelected = selectedTrialIds.length;
  const totalGlobalSelectedIndicators = Object.values(selectedIndicators).flat().length;
  const globalSelectedSampleCount = Object.keys(selectedIndicators).length;
  const isGlobalAllSelected =
    totalGlobalSelectable > 0 &&
    allGlobalSelectableTrialIds.every((trialId) => selectedTrialSet.has(trialId));
  const isGlobalIndeterminate = totalGlobalSelected > 0 && !isGlobalAllSelected;

  const handleGlobalSelectAll = () => {
    setSelectedTrialIds(isGlobalAllSelected ? [] : allGlobalSelectableTrialIds);
  };

  const handleSelectTrials = useCallback((trialIds: string[], checked: boolean) => {
    if (trialIds.length === 0) return;
    setSelectedTrialIds((prev) => {
      if (checked) return Array.from(new Set([...prev, ...trialIds]));
      const removed = new Set(trialIds);
      return prev.filter((trialId) => !removed.has(trialId));
    });
  }, []);

  // Lọc mẫu thử theo thao tác — dùng cho số đếm trên nút và dữ liệu gửi API
  const pickTrialIds = useCallback(
    (trialIds: string[], action: "assign" | "approve" | "resend" | "reject") =>
      trialIds.filter((trialId) => {
        const entry = trialEntryById.get(trialId);
        if (!entry) return false;
        if (action === "assign") {
          return trialPerms.canAssign && isTrialAssignable(entry.indicator, entry.trial);
        }
        if (!trialPerms.canApprove) return false;
        if (action === "approve") return isTrialApprovable(entry.trial);
        if (action === "resend") return isTrialResendable(entry.trial);
        return isTrialRejectable(entry.trial);
      }),
    [trialEntryById, trialPerms],
  );

  const globalAssignIds = pickTrialIds(selectedTrialIds, "assign");
  const globalApproveIds = pickTrialIds(selectedTrialIds, "approve");
  const globalResendIds = pickTrialIds(selectedTrialIds, "resend");
  const globalRejectIds = pickTrialIds(selectedTrialIds, "reject");

  // Tiêu chuẩn gửi kèm khi duyệt: ưu tiên lựa chọn trên màn hình, rồi tới giá trị đã lưu
  const buildTrialStandardIds = useCallback(
    (trialIds: string[]) => {
      const result: Record<string, string | null> = {};
      trialIds.forEach((trialId) => {
        const indicator = trialEntryById.get(trialId)?.indicator;
        if (!indicator || indicator.id in result) return;
        result[indicator.id] =
          standardSelections[indicator.id] !== undefined
            ? standardSelections[indicator.id]
            : indicator.standardId || null;
      });
      return result;
    },
    [trialEntryById, standardSelections],
  );

  const taskId = task?.id;

  // Nút "+" / "×" người thực hiện ở từng mẫu thử. Trả true khi thành công.
  const handleAssignTrialUser = useCallback(
    async (trialId: string, userId: string, add: boolean, reason?: string): Promise<boolean> => {
      if (!taskId) return false;
      try {
        const result = await laboratoryTaskService.assignTrials(taskId, {
          trialIds: [trialId],
          userIds: [userId],
          mode: add ? SampleTrialAssignMode.Add : SampleTrialAssignMode.Remove,
          reason,
        });
        setTask(result);
        return true;
      } catch (error) {
        message.error(
          getApiErrorMessage(error, add ? "Không thể phân công" : "Không thể gỡ người thực hiện"),
        );
        return false;
      }
    },
    [taskId],
  );

  const handleOpenBulkAssign = useCallback(
    (trialIds: string[]) => {
      const ids = pickTrialIds(trialIds, "assign");
      if (ids.length === 0) {
        message.warning("Không có mẫu thử nào phân công được");
        return;
      }
      setBulkAssignTrialIds(ids);
    },
    [pickTrialIds],
  );

  // Phạm vi popup "Phân công hàng loạt": gom theo mẫu → chỉ tiêu → mẫu thử
  const bulkAssignScope = useMemo<BulkAssignScopeSample[]>(() => {
    if (!bulkAssignTrialIds) return [];
    const wanted = new Set(bulkAssignTrialIds);
    return sampleList
      .map((sample) => ({
        sampleId: sample.sampleId,
        title: sampleTitleOf(sample),
        rows: sample.indicators
          .map((indicator) => ({
            indicator,
            parentName: indicator.parentIndicatorId
              ? sample.indicators.find(
                  (p) => !p.parentIndicatorId && p.indicatorId === indicator.parentIndicatorId,
                )?.indicatorName
              : undefined,
            trials: (indicator.trials ?? []).filter((t) => wanted.has(t.id)),
          }))
          .filter((row) => row.trials.length > 0),
      }))
      .filter((sample) => sample.rows.length > 0);
  }, [bulkAssignTrialIds, sampleList]);

  const handleBulkAssignSave = async (
    trialIds: string[],
    userIds: string[],
    mode: SampleTrialAssignMode.Add | SampleTrialAssignMode.Replace,
    reason?: string,
  ) => {
    if (!taskId) return;
    try {
      const result = await laboratoryTaskService.assignTrials(taskId, {
        trialIds,
        userIds,
        mode,
        reason,
      });
      setTask(result);
      setBulkAssignTrialIds(null);
      handleSelectTrials(trialIds, false);
      message.success(`Đã phân công ${trialIds.length} mẫu thử`);
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không thể phân công"));
    }
  };

  // Duyệt mẫu thử (tự gửi QLCL); duyệt mẫu thử QLCL trả về = "Gửi QLCL" lại
  const handleApproveTrials = useCallback(
    async (trialIds: string[]) => {
      if (!taskId || trialIds.length === 0) return;
      const standardIds = buildTrialStandardIds(trialIds);
      const isResend = trialIds.every(
        (trialId) => trialEntryById.get(trialId)?.trial.isRejectedByQuality,
      );
      try {
        const result = await laboratoryTaskService.approveTrials(taskId, {
          trialIds,
          approve: true,
          standardIds,
        });
        setTask(result);
        setStandardSelections((prev) => {
          const next = { ...prev };
          Object.keys(standardIds).forEach((indicatorId) => delete next[indicatorId]);
          return next;
        });
        handleSelectTrials(trialIds, false);
        message.success(
          isResend
            ? `Đã gửi lại QLCL ${trialIds.length} mẫu thử`
            : `Đã duyệt ${trialIds.length} mẫu thử`,
        );
      } catch (error) {
        message.error(getApiErrorMessage(error, "Không thể duyệt mẫu thử"));
        await reloadData();
      }
    },
    [taskId, buildTrialStandardIds, trialEntryById, handleSelectTrials, reloadData],
  );

  const handleOpenRejectTrials = useCallback((trialIds: string[]) => {
    if (trialIds.length > 0) setRejectTrialIds(trialIds);
  }, []);

  const handleConfirmRejectTrials = async (reason: string) => {
    if (!taskId || !rejectTrialIds?.length) return;
    const trialIds = rejectTrialIds;
    try {
      const result = await laboratoryTaskService.approveTrials(taskId, {
        trialIds,
        approve: false,
        comment: reason,
      });
      setTask(result);
      handleSelectTrials(trialIds, false);
      setRejectTrialIds(null);
      message.success(`Đã từ chối ${trialIds.length} mẫu thử`);
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không thể từ chối mẫu thử"));
    }
  };

  const rejectTrialCodes = (rejectTrialIds ?? [])
    .map((trialId) => trialEntryById.get(trialId)?.trial.code)
    .filter((code): code is string => !!code);

  // Chọn mẫu thử hiển thị KQ của chỉ tiêu (null = MAX)
  const handleSelectResultTrial = useCallback(
    async (indicatorId: string, trialId: string | null) => {
      try {
        await laboratoryTaskService.selectResultTrial(indicatorId, trialId);
        await reloadData();
      } catch (error) {
        message.error(getApiErrorMessage(error, "Không thể chọn kết quả mẫu thử"));
      }
    },
    [reloadData],
  );

  const handleOpenTrialHistory = useCallback(
    (indicator: LaboratoryTaskIndicatorDto) => setHistoryIndicator(indicator),
    [],
  );

  const trialModeProps = useMemo<IndicatorTrialModeProps>(
    () => ({
      canAssign: trialPerms.canAssign,
      canApprove: trialPerms.canApprove,
      selectedTrialIds,
      onSelectTrials: handleSelectTrials,
      onAssignUser: handleAssignTrialUser,
      onApproveTrials: handleApproveTrials,
      onRejectTrials: handleOpenRejectTrials,
      onOpenBulkAssign: handleOpenBulkAssign,
      onOpenHistory: handleOpenTrialHistory,
      onSelectResultTrial: handleSelectResultTrial,
    }),
    [
      trialPerms,
      selectedTrialIds,
      handleSelectTrials,
      handleAssignTrialUser,
      handleApproveTrials,
      handleOpenRejectTrials,
      handleOpenBulkAssign,
      handleOpenTrialHistory,
      handleSelectResultTrial,
    ],
  );

  const imagesSample = imagesSampleId
    ? sampleList.find((s) => s.sampleId === imagesSampleId)
    : undefined;

  const handleGlobalBulkNoteModal = () => {
    const allSelectedIds = Object.values(selectedIndicators).flat();
    if (allSelectedIds.length === 0) {
      message.warning("Vui lòng chọn ít nhất một chỉ tiêu");
      return;
    }
    const allIds = task?.indicators?.map((i) => i.id) || [];
    const firstIndicator = task?.indicators?.find((i) =>
      allSelectedIds.includes(i.id),
    );
    const selectedIndicatorsMasterData = allSelectedIds.map((indicatorId) => {
      const indicator = task?.indicators?.find((i) => i.id === indicatorId);
      return {
        indicatorId,
        masterDataNoteIds: indicator?.masterDataNoteIds || "",
      };
    });

    setNoteModal({
      visible: true,
      selectedIndicatorIds: allSelectedIds,
      allIndicatorIds: allIds,
      sampleId: firstIndicator?.sampleId || "",
      initialFreeTextNote: firstIndicator?.freeTextNote || "",
      selectedIndicatorsMasterData,
    });
  };

  const handleGlobalBulkMethodSelect = async () => {
    try {
      const values = await methodSelectForm.validateFields();
      const methodId: string = values.methodId;

      const allSelectedIds = Object.values(selectedIndicators).flat();
      if (allSelectedIds.length === 0) return;

      // PP đặt theo nhóm: selection chỉ chứa chỉ tiêu phụ (cha không có checkbox riêng)
      // → suy ra chỉ tiêu cha (cùng mẫu + cùng PP cũ), rồi cập nhật cha + toàn bộ con của nhóm
      const allIndicators = task?.indicators ?? [];
      const rootIds = new Set<string>();
      for (const id of allSelectedIds) {
        const ind = allIndicators.find((i) => i.id === id);
        if (!ind) continue;
        if (!ind.parentIndicatorId) {
          rootIds.add(ind.id);
          continue;
        }
        // Cha = dòng cha ứng viên đầu tiên (nhiều dòng cha cùng chỉ tiêu + PP → ưu tiên cùng nền mẫu)
        const parentId = subParentIndex.candidatesOf(ind.id)[0];
        // Sub mồ côi (không có cha trong task) → đổi riêng chính nó
        rootIds.add(parentId ?? ind.id);
      }

      const idsToUpdate = new Set<string>(rootIds);
      rootIds.forEach((rootId) => {
        const root = allIndicators.find((i) => i.id === rootId);
        if (!root || root.parentIndicatorId) return;
        subParentIndex.subsOf(root.id).forEach((s) => idsToUpdate.add(s.id));
      });

      // Chỉ tiêu "Từ chối TN" bị khoá PP → không đổi (BE cũng bỏ qua)
      allIndicators.forEach((i) => {
        if (i.approvalStatus === IndicatorApprovalStatus.TestingRejected) {
          idsToUpdate.delete(i.id);
        }
      });

      if (idsToUpdate.size === 0) return;

      setActionLoading(true);
      try {
        const updated = await laboratoryTaskService.bulkUpdateIndicatorMethod(
          task!.id,
          Array.from(idsToUpdate),
          methodId,
        );

        const method = methods.find((m) => m.id === methodId);
        updateIndicatorsOptimistically(Array.from(idsToUpdate), {
          methodId,
          methodName: method?.name,
        });

        // Sync returned indicators into task state
        if (updated.length > 0) {
          const updatedById = new Map(updated.map((ind) => [ind.id, ind]));
          setTask((prev) => {
            if (!prev?.indicators) return prev;
            return {
              ...prev,
              indicators: prev.indicators.map((ind) =>
                mergeIndicatorKeepTrials(ind, updatedById.get(ind.id)),
              ),
            };
          });
        }

        await reloadData();

        // Đếm giống số trên nút: không tính dòng cha gom nhóm
        const updatedCount = Array.from(idsToUpdate).filter((id) => {
          const ind = allIndicators.find((i) => i.id === id);
          return !ind || !isParentWithChildren(ind);
        }).length;
        message.success(`Đã cập nhật phương pháp cho ${updatedCount} chỉ tiêu`);
        setMethodSelectModalOpen(false);
        methodSelectForm.resetFields();
        setSelectedTrialIds([]);
      } catch (error: any) {
        message.error(getApiErrorMessage(error, "Không thể cập nhật phương pháp"));
        await loadTask();
      } finally {
        setActionLoading(false);
      }
    } catch {
      // Form validation error
    }
  };

  // Check if can upload images
  // Cho phép QLKT upload ảnh ở mọi giai đoạn trừ khi đã hoàn thành (Approved, Rejected, SentToQuality, TestingRejected)
  const canUploadImages = !isCompletedPhase;

  // Get status tag
  const getStatusTag = (status: LaboratoryTaskStatus) => {
    if (isTestRequestCancelled) {
      return <StatusTag color="error">Hủy bỏ yêu cầu</StatusTag>;
    }

    return (
      <StatusTag color={LaboratoryTaskStatusColors[status]}>
        {LaboratoryTaskStatusLabels[status]}
      </StatusTag>
    );
  };

  // Get sample status tag for display (outlined style: color as text+border, light bg)
  // Note: 'assigned' is displayed as 'notStarted' (Chưa thực hiện) per customer requirement
  const sampleStatusHexColors: Record<string, string> = {
    default: "#8C8C8C",
    processing: "#1890FF",
    warning: "#FAAD14",
    success: "#52C41A",
    error: "#F5222D",
    volcano: "#FA541C",
  };

  const getSampleStatusTag = (status: SampleStatus) => {
    const displayStatus = status === "assigned" ? "notStarted" : status;
    const colorKey = SampleStatusColors[displayStatus] || "default";
    const hex = sampleStatusHexColors[colorKey] || "#8C8C8C";
    return (
      <Tag
        style={{
          color: hex,
          backgroundColor: "#F6FFED",
          border: `1px solid ${hex}`,
          borderRadius: 18,
          padding: "2px 8px",
          minWidth: 70,
          textAlign: "center",
          margin: 0,
        }}
      >
        {SampleStatusLabels[displayStatus]}
      </Tag>
    );
  };

  // Kiểm tra có thể chỉnh sửa task không
  // Cho phép khi: FullyAccepted/PartialAccepted (sau khi QLKT đánh giá) hoặc Đã giao việc VÀ có quyền editMethod
  // KHÔNG cho phép khi đang trong giai đoạn đánh giá (UnderEvaluation/WaitingCustomerResponse)
  const canEditTask =
    !isInEvaluationPhase &&
    (task?.status === LaboratoryTaskStatus.FullyAccepted ||
      task?.status === LaboratoryTaskStatus.PartialAccepted ||
      task?.status === LaboratoryTaskStatus.Assigned) &&
    canEditMethod;

  // Check if sample has selected indicators for bulk actions
  const getSampleSelectedCount = (sampleId: string) => {
    return (selectedIndicators[sampleId] || []).length;
  };

  // Generate Collapse items
  const collapseItems = filteredSampleList.map((sample) => {
    const selectedCount = getSampleSelectedCount(sample.sampleId);
    const sampleTrialIds = selectedTrialIds.filter(
      (trialId) => trialEntryById.get(trialId)?.indicator.sampleId === sample.sampleId,
    );
    const assignIds = pickTrialIds(sampleTrialIds, "assign");
    const approveIds = pickTrialIds(sampleTrialIds, "approve");
    const resendIds = pickTrialIds(sampleTrialIds, "resend");
    const rejectIds = pickTrialIds(sampleTrialIds, "reject");
    const sampleImagesData = sampleImages[sample.sampleId];
    const imageCount =
      (sampleImagesData?.beforeTesting.length ?? 0) +
      (sampleImagesData?.afterTesting.length ?? 0);

    return {
      key: sample.sampleId,
      label: (
        <Row justify="space-between" align="middle" style={{ width: "100%" }}>
          <Col>
            <Space>
              <Tag color="blue">
                {[sample.sampleCode, sample.sampleName, sample.specimenTypeName]
                  .filter(Boolean)
                  .join(" - ")}
              </Tag>
              <Text type="secondary">({sample.indicatorCount} chỉ tiêu)</Text>
              {getSampleStatusTag(sample.sampleStatus)}
            </Space>
            {(sample.sampleQuantity || sample.sampleStatusText) && (
              <div style={{ marginTop: 4, display: "flex", gap: 16, fontSize: 13 }}>
                {sample.sampleQuantity && (
                  <Text style={{ fontSize: 13 }}>
                    <Text type="secondary" style={{ fontSize: 13 }}>Lượng mẫu gửi:</Text>{" "}
                    {sample.sampleQuantity}
                  </Text>
                )}
                {sample.sampleStatusText && (
                  <Text style={{ fontSize: 13 }}>
                    <Text type="secondary" style={{ fontSize: 13 }}>Tình trạng mẫu:</Text>{" "}
                    {sample.sampleStatusText}
                  </Text>
                )}
              </div>
            )}
          </Col>
          <Col>
            {/* Chặn click lan lên header Collapse (không đóng/mở panel khi bấm nút) */}
            <div onClick={(e) => e.stopPropagation()}>
              <Space wrap>
                <Button
                  size="small"
                  icon={<PictureOutlined />}
                  onClick={() => setImagesSampleId(sample.sampleId)}
                >
                  Hình ảnh{imageCount > 0 ? ` (${imageCount})` : ""}
                </Button>
                {trialPerms.canAssign && !sample.isApproved && (
                  <Button
                    size="small"
                    icon={<TeamOutlined />}
                    disabled={assignIds.length === 0}
                    onClick={() => handleOpenBulkAssign(assignIds)}
                  >
                    Phân công{assignIds.length > 0 ? ` (${assignIds.length})` : ""}
                  </Button>
                )}
                {selectedCount > 0 && !sample.isApproved && !isCompletedPhase && (
                  <Button
                    size="small"
                    icon={<EditOutlined />}
                    loading={actionLoading}
                    onClick={() => handleOpenBulkNoteModal(sample.sampleId)}
                  >
                    Ghi chú ({selectedCount})
                  </Button>
                )}
                {rejectIds.length > 0 && (
                  <Button
                    danger
                    size="small"
                    icon={<CloseOutlined />}
                    onClick={() => handleOpenRejectTrials(rejectIds)}
                  >
                    Từ chối ({rejectIds.length})
                  </Button>
                )}
                {approveIds.length > 0 && (
                  <AsyncSubmitButton
                    size="small"
                    icon={<CheckOutlined />}
                    label={`Duyệt (${approveIds.length})`}
                    onSubmit={() => handleApproveTrials(approveIds)}
                  />
                )}
                {resendIds.length > 0 && (
                  <AsyncSubmitButton
                    size="small"
                    icon={<SendOutlined />}
                    label={`Gửi QLCL (${resendIds.length})`}
                    onSubmit={() => handleApproveTrials(resendIds)}
                  />
                )}
              </Space>
            </div>
          </Col>
        </Row>
      ),
      children: (
        <>
          {/* Hình mẫu từ phiếu yêu cầu (chỉ xem). Hình trước / sau TN quản lý theo mẫu thử ở popup "Hình ảnh". */}
          <SampleImagesDisplay sampleImages={sampleImagesData?.sampleAttachments} />
          <IndicatorTable
            indicators={sample.indicators}
            methods={methods}
            technicians={technicians}
            isAssigned={sample.sampleStatus !== "notStarted"}
            canEdit={canEditTask}
            canAssignTechnician={canAssignToIndicator}
            sampleStatus={sample.sampleStatus}
            sampleId={sample.sampleId}
            onMethodChange={handleMethodChange}
            onUpdateSubContractMethod={handleUpdateSubContractMethod}
            onTechnicianChange={handleTechnicianChange}
            onApprove={handleApprove}
            onUpdateNote={handleUpdateNote}
            onOpenNoteModal={handleOpenNoteModal}
            onUnitChange={handleUnitChange}
            savingMethodIndicatorIds={savingMethodIndicatorIds}
            loading={actionLoading}
            showCheckbox={true}
            trialMode={trialModeProps}
            standardSelections={standardSelections}
            onStandardChange={handleStandardChange}
            forceDisableAll={isTestRequestCancelled}
          />
        </>
      ),
    };
  });

  if (loading) {
    return (
      <div style={{ textAlign: "center", padding: 50 }}>
        <Spin size="large" />
      </div>
    );
  }

  if (!task) {
    return (
      <Card>
        <div style={{ textAlign: "center", padding: 50 }}>
          <Text type="secondary">Không tìm thấy công việc</Text>
          <br />
          <Button type="link" onClick={() => navigate(PATH_ROUTES.tasks.index)}>
            Quay lại danh sách
          </Button>
        </div>
      </Card>
    );
  }

  return (
    <div>
      {/* Back button */}
      <div style={{ marginBottom: 16 }}>
        <Tooltip title="Quay lại">
          <Button
            shape="circle"
            icon={<ArrowLeftOutlined />}
            onClick={() => navigate(PATH_ROUTES.tasks.index)}
          />
        </Tooltip>
      </div>

      {/* Alert khi phiếu yêu cầu đã bị hủy */}
      {isTestRequestCancelled && (
        <Alert
          message="Phiếu yêu cầu đã bị hủy"
          description="Phiếu yêu cầu đã bị hủy. Không thể thực hiện bất kỳ thao tác nào trên task này."
          type="error"
          showIcon
          style={{ marginBottom: 8 }}
        />
      )}

      {/* Alert và actions cho Shared Sample (Mẫu chung) */}
      {task.isSharedSampleTask && (
        <div style={{ marginBottom: 8 }}>
          {/* Alert thông báo mẫu chung - Lab Hóa có thể làm việc song song */}
          {isWaitingSharedSample && (
            <Alert
              message="Mẫu chung - Lab Vi Sinh chưa gửi mẫu"
              description={
                <>
                  <div>
                    Đây là mẫu chung. Lab Vi Sinh chưa gửi mẫu vật lý. Bạn vẫn
                    có thể đánh giá và phân công công việc song song.
                  </div>
                </>
              }
              type="info"
              showIcon
              style={{ marginBottom: 16 }}
            />
          )}

          {/* Button xác nhận nhận mẫu khi Lab Vi Sinh đã gửi */}
          {canReceiveSharedSample && (
            <Alert
              message="Lab Vi Sinh đã gửi mẫu chung"
              description={
                <>
                  <div>
                    Lab Vi Sinh đã gửi mẫu vật lý. Nhấn nút bên dưới để xác nhận
                    nhận mẫu và ghi nhận ngày nhận.
                  </div>
                  <div style={{ marginTop: 12 }}>
                    <Button
                      type="primary"
                      onClick={handleReceiveSharedSample}
                      loading={actionLoading}
                    >
                      Xác nhận nhận mẫu
                    </Button>
                  </div>
                </>
              }
              type="success"
              showIcon
              style={{ marginBottom: 16 }}
            />
          )}

          {/* Alert và button khi Lab Vi Sinh cần gửi mẫu cho Lab Hóa */}
          {canSendSharedSample && (
            <Alert
              message="Mẫu chung - Cần gửi cho Lab Hóa"
              description={
                <>
                  <div>
                    Đã hoàn thành xử lý mẫu chung. Vui lòng gửi mẫu cho Lab Hóa
                    để tiếp tục quy trình.
                  </div>
                  <div style={{ marginTop: 12 }}>
                    <Button
                      type="primary"
                      onClick={handleSendSharedSample}
                      loading={actionLoading}
                    >
                      Gửi mẫu cho Lab Hóa
                    </Button>
                  </div>
                </>
              }
              type="info"
              showIcon
              style={{ marginBottom: 16 }}
            />
          )}

          {/* Badge hiển thị đây là mẫu chung (đã gửi) - Lab Vi Sinh */}
          {task.sampleSentToNextLab && !task.priorLabTaskId && (
            <Alert
              message="Đã gửi mẫu chung cho Lab Hóa"
              description={`Ngày gửi: ${task.sampleSentDate ? formatDate(task.sampleSentDate) : "-"}`}
              type="success"
              showIcon
              style={{ marginBottom: 16 }}
            />
          )}

          {/* Badge hiển thị đã xác nhận nhận mẫu chung - Lab Hóa */}
          {task.priorLabTaskId && task.sampleReceivedDate && (
            <Alert
              message="Đã xác nhận nhận mẫu chung"
              description={`Ngày xác nhận: ${formatDate(task.sampleReceivedDate)}`}
              type="success"
              showIcon
              style={{ marginBottom: 16 }}
            />
          )}
        </div>
      )}

      <Card>
        {/* Header Card */}
        <Card
          style={{
            marginBottom: 16,
            background: "#FAFAFA",
            border: "1px solid #D9D9D9",
          }}
        >
          <Row
            justify="space-between"
            align="middle"
            style={{ marginBottom: 16 }}
          >
            <Col>
              <Title level={5} style={{ margin: 0 }}>
                Số nhận mẫu giao việc
              </Title>
            </Col>
          </Row>
          <Row gutter={[48, 10]}>
            <Col xs={24} sm={12}>
              <div style={{ display: "flex", gap: 12 }}>
                <Text type="secondary" style={{ minWidth: 90, flexShrink: 0 }}>
                  Số hợp đồng:
                </Text>
                <Text>{task.contractNumber || "-"}</Text>
              </div>
            </Col>
            <Col xs={24} sm={12}>
              <div style={{ display: "flex", gap: 12 }}>
                <Text type="secondary" style={{ minWidth: 100, flexShrink: 0 }}>
                  Ngày gửi KP:
                </Text>
                <Text>{formatDateVN(task.underReviewDate)}</Text>
              </div>
            </Col>
            <Col xs={24} sm={12}>
              <div style={{ display: "flex", gap: 12 }}>
                <Text type="secondary" style={{ minWidth: 90, flexShrink: 0 }}>
                  Phòng:
                </Text>
                <Text>{task.laboratoryName || "-"}</Text>
              </div>
            </Col>
            <Col xs={24} sm={12}>
              <div style={{ display: "flex", gap: 12 }}>
                <Text type="secondary" style={{ minWidth: 100, flexShrink: 0 }}>
                  Ngày YC xong:
                </Text>
                <Text>{formatDate(task.requestCompletionDate)}</Text>
              </div>
            </Col>
            <Col xs={24} sm={12}>
              <div style={{ display: "flex", gap: 12 }}>
                <Text type="secondary" style={{ minWidth: 90, flexShrink: 0 }}>
                  QLKT:
                </Text>
                <Text>{task.technicalManagerName || "-"}</Text>
              </div>
            </Col>
            <Col xs={24} sm={12}>
              <div style={{ display: "flex", gap: 12 }}>
                <Text type="secondary" style={{ minWidth: 100, flexShrink: 0 }}>
                  Ngày TN:
                </Text>
                <Text>
                  {task.testDateRange ||
                    (task.testDate ? formatDate(task.testDate) : "Chưa đặt")}
                </Text>
              </div>
            </Col>
            <Col xs={24} sm={12}>
              <div style={{ display: "flex", gap: 12, alignItems: "center" }}>
                <Text type="secondary" style={{ minWidth: 90, flexShrink: 0 }}>
                  Trạng thái:
                </Text>
                <Space size={4}>
                  {getStatusTag(task.status)}
                  {task.isSharedSampleTask && (
                    <Tag color="purple">Mẫu chung</Tag>
                  )}
                </Space>
              </div>
            </Col>
          </Row>
        </Card>

        {/* Tabs for Evaluation and Sample List */}
        <div className="statistics-detail-tabs">
          <Radio.Group
            value={activeTab}
            onChange={(e) => setActiveTab(e.target.value)}
            optionType="button"
          >
            <Radio.Button value="evaluation">
              Đánh giá chỉ tiêu ({activeIndicatorCount})
            </Radio.Button>
            <Radio.Button value="samples">
              Danh sách mẫu ({sampleList.length})
            </Radio.Button>
          </Radio.Group>
        </div>
        <Card className="statistics-detail-card task-detail-card">
          {activeTab === "evaluation" && (
            <div className="task-tab-evaluation">
              {/* Alert based on task status */}
              {task.status === LaboratoryTaskStatus.UnderEvaluation ||
              task.status === LaboratoryTaskStatus.WaitingCustomerResponse ? (
                <Alert
                  message={
                    task.status === LaboratoryTaskStatus.WaitingCustomerResponse
                      ? "Chờ khách hàng xác nhận"
                      : "Chế độ đánh giá thử nghiệm"
                  }
                  description={
                    task.status === LaboratoryTaskStatus.WaitingCustomerResponse
                      ? "Có chỉ tiêu đang chờ KH xác nhận (đổi PP hoặc từ chối TN). QLKT vẫn có thể đánh giá các chỉ tiêu Pending còn lại."
                      : "QLKT đánh giá từng chỉ tiêu: Chấp nhận, Yêu cầu đổi phương pháp, hoặc Từ chối thử nghiệm."
                  }
                  type={
                    task.status === LaboratoryTaskStatus.WaitingCustomerResponse
                      ? "warning"
                      : "info"
                  }
                  showIcon
                  style={{ marginBottom: 16 }}
                />
              ) : (
                <Alert
                  message="Không có yêu cầu đánh giá"
                  description="Công việc này đã hoàn thành giai đoạn đánh giá hoặc chưa cần đánh giá."
                  type="info"
                  showIcon
                  style={{ marginBottom: 16 }}
                />
              )}
              <EvaluationIndicatorTable
                indicators={task.indicators || []}
                methods={methods}
                taskId={task.id}
                canEvaluate={
                  !isTestRequestCancelled &&
                  canApproveResult &&
                  (task.status === LaboratoryTaskStatus.UnderEvaluation ||
                    task.status ===
                      LaboratoryTaskStatus.WaitingCustomerResponse ||
                    // Cho phép evaluate khi task đã ở trạng thái sau nhưng còn indicator Pending (gửi QLKT sau)
                    ((task.status === LaboratoryTaskStatus.FullyAccepted ||
                      task.status === LaboratoryTaskStatus.PartialAccepted ||
                      task.status === LaboratoryTaskStatus.Assigned ||
                      task.status === LaboratoryTaskStatus.InProgress ||
                      task.status === LaboratoryTaskStatus.WaitingApproval ||
                      task.status === LaboratoryTaskStatus.SentToQuality) &&
                      (task.indicators?.some(
                        (ind) =>
                          ind.approvalStatus ===
                            IndicatorApprovalStatus.Pending ||
                          ind.approvalStatus ===
                            IndicatorApprovalStatus.CannotTest,
                      ) ??
                        false)))
                }
                canDeleteSubIndicator={!isTestRequestCancelled && canApproveResult}
                loading={loading}
                onEvaluationComplete={reloadData}
                isSharedSampleTask={task.isSharedSampleTask}
                isTestRequestCancelled={isTestRequestCancelled}
              />
            </div>
          )}
          {activeTab === "samples" && (
            <>
              <div style={{ marginBottom: 8 }}>
                <Select
                  mode="multiple"
                  allowClear
                  placeholder="Chọn chỉ tiêu"
                  style={{ width: 300 }}
                  options={indicatorFilterOptions}
                  value={indicatorFilter}
                  onChange={(values) => {
                    setIndicatorFilter(values);
                    setSelectedTrialIds([]);
                  }}
                  optionFilterProp="label"
                  maxTagCount="responsive"
                />
              </div>
              {(trialPerms.canAssign || trialPerms.canApprove) && totalGlobalSelectable > 0 && (
                <div
                  style={{
                    marginBottom: 8,
                    padding: "10px 16px",
                    boxShadow: "0px 2px 8px 0px rgba(0, 0, 0, 0.08)",
                  }}
                >
                  <Row justify="space-between" align="middle">
                    <Col>
                      <div
                        onClick={handleGlobalSelectAll}
                        style={{ cursor: "pointer", userSelect: "none" }}
                      >
                        <Checkbox
                          checked={isGlobalAllSelected}
                          indeterminate={isGlobalIndeterminate}
                        >
                          Chọn tất cả (Đã chọn {globalSelectedSampleCount} mẫu -{" "}
                          {totalGlobalSelected} mẫu thử)
                        </Checkbox>
                      </div>
                    </Col>
                    <Col>
                      <Space wrap>
                        {trialPerms.canAssign && (
                          <Button
                            size="small"
                            icon={<SwapOutlined />}
                            disabled={totalGlobalSelectedIndicators === 0}
                            loading={actionLoading}
                            onClick={() => setMethodSelectModalOpen(true)}
                          >
                            Chọn phương pháp
                            {totalGlobalSelectedIndicators > 0
                              ? ` (${totalGlobalSelectedIndicators})`
                              : ""}
                          </Button>
                        )}
                        {trialPerms.canAssign && (
                          <Button
                            size="small"
                            icon={<TeamOutlined />}
                            disabled={globalAssignIds.length === 0}
                            onClick={() => handleOpenBulkAssign(globalAssignIds)}
                          >
                            Phân công
                            {globalAssignIds.length > 0
                              ? ` (${globalAssignIds.length})`
                              : ""}
                          </Button>
                        )}
                        <Button
                          size="small"
                          icon={<EditOutlined />}
                          disabled={totalGlobalSelectedIndicators === 0}
                          loading={actionLoading}
                          onClick={handleGlobalBulkNoteModal}
                        >
                          Ghi chú
                          {totalGlobalSelectedIndicators > 0
                            ? ` (${totalGlobalSelectedIndicators})`
                            : ""}
                        </Button>
                        {trialPerms.canApprove && (
                          <>
                            <Button
                              danger
                              size="small"
                              icon={<CloseOutlined />}
                              disabled={globalRejectIds.length === 0}
                              onClick={() => handleOpenRejectTrials(globalRejectIds)}
                            >
                              Từ chối KQ
                              {globalRejectIds.length > 0
                                ? ` (${globalRejectIds.length})`
                                : ""}
                            </Button>
                            <AsyncSubmitButton
                              size="small"
                              icon={<CheckOutlined />}
                              disabled={globalApproveIds.length === 0}
                              label={`Duyệt KQ${globalApproveIds.length > 0 ? ` (${globalApproveIds.length})` : ""}`}
                              onSubmit={() => handleApproveTrials(globalApproveIds)}
                            />
                            {globalResendIds.length > 0 && (
                              <AsyncSubmitButton
                                size="small"
                                icon={<SendOutlined />}
                                label={`Gửi QLCL (${globalResendIds.length})`}
                                onSubmit={() => handleApproveTrials(globalResendIds)}
                              />
                            )}
                          </>
                        )}
                      </Space>
                    </Col>
                  </Row>
                </div>
              )}
              <Collapse
                defaultActiveKey={filteredSampleList.map((s) => s.sampleId)}
                expandIcon={({ isActive }) => (
                  <CaretRightOutlined rotate={isActive ? 90 : 0} />
                )}
                items={collapseItems}
              />
            </>
          )}
        </Card>
      </Card>

      {/* Alert khi có lý do từ chối từ QLCL */}
      {task.resultRejectionReason && (
        <Alert
          message="Kết quả bị từ chối"
          description={
            <>
              <div>
                Quản lý Chất lượng đã từ chối kết quả. Vui lòng xem xét và gửi
                lại.
              </div>
              <div style={{ marginTop: 8 }}>
                <strong>Lý do:</strong> {task.resultRejectionReason}
              </div>
            </>
          }
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
        />
      )}

      {/* Supporter Modal */}
      <SupporterModal
        open={supporterModalOpen}
        onClose={() => setSupporterModalOpen(false)}
        taskId={task.id}
        currentSupporters={task.supporters || []}
        onSuccess={reloadData}
      />

      {/* Note Modal */}
      <NoteModal
        open={noteModal.visible}
        onClose={() =>
          setNoteModal({
            visible: false,
            selectedIndicatorIds: [],
            allIndicatorIds: [],
            sampleId: "",
            initialFreeTextNote: "",
            selectedIndicatorsMasterData: [],
          })
        }
        selectedIndicatorIds={noteModal.selectedIndicatorIds}
        allIndicatorIds={noteModal.allIndicatorIds}
        onSave={handleSaveNote}
        loading={actionLoading}
        title={
          noteModal.selectedIndicatorIds.length > 1
            ? `Ghi chú cho ${noteModal.selectedIndicatorIds.length} chỉ tiêu`
            : "Ghi chú"
        }
        initialFreeTextNote={noteModal.initialFreeTextNote}
        selectedIndicatorsMasterData={noteModal.selectedIndicatorsMasterData}
      />

      {/* Bulk Method Select Modal */}
      <Modal
        title={`Chọn phương pháp cho ${totalGlobalSelectedIndicators} chỉ tiêu`}
        open={methodSelectModalOpen}
        onOk={handleGlobalBulkMethodSelect}
        onCancel={() => {
          setMethodSelectModalOpen(false);
          methodSelectForm.resetFields();
        }}
        okText="Xác nhận"
        cancelText="Hủy"
        okButtonProps={{ loading: actionLoading }}
        width={500}
        centered
      >
        <Form form={methodSelectForm} layout="vertical">
          <Form.Item
            name="methodId"
            label="Phương pháp"
            rules={[{ required: true, message: "Vui lòng chọn phương pháp" }]}
          >
            <Select
              placeholder="Chọn phương pháp..."
              options={methods.map((m) => ({ value: m.id, label: m.name }))}
              showSearch
              filterOption={(input, option) =>
                (option?.label ?? "").toLowerCase().includes(input.toLowerCase())
              }
            />
          </Form.Item>
        </Form>
      </Modal>

      {/* Popup mẫu thử */}
      <BulkAssignModal
        open={bulkAssignTrialIds !== null}
        scope={bulkAssignScope}
        technicians={technicians}
        onCancel={() => setBulkAssignTrialIds(null)}
        onSave={handleBulkAssignSave}
      />
      <TrialRejectModal
        open={rejectTrialIds !== null}
        trialCodes={rejectTrialCodes}
        onCancel={() => setRejectTrialIds(null)}
        onConfirm={handleConfirmRejectTrials}
      />
      <TrialHistoryModal
        indicator={historyIndicator}
        sampleTitle={historyIndicator ? sampleTitleOf(historyIndicator) : undefined}
        onClose={() => setHistoryIndicator(undefined)}
      />
      <TrialImagesModal
        open={!!imagesSample}
        taskId={task.id}
        sampleId={imagesSample?.sampleId}
        sampleTitle={imagesSample ? sampleTitleOf(imagesSample) : undefined}
        indicatorCount={
          imagesSample
            ? imagesSample.indicators.filter((ind) => !isParentWithChildren(ind)).length
            : 0
        }
        trialCount={imagesSample ? getSampleTrialCount(imagesSample.indicators) : 0}
        canUpload={canUploadImages}
        onClose={() => setImagesSampleId(null)}
        onChanged={handleTrialImagesChanged}
      />
    </div>
  );
};

export default TaskManagementDetail;
