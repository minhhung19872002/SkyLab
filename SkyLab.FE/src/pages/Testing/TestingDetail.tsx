import React, { useState, useEffect, useCallback, useMemo, useTransition, useRef } from "react";
import { useParams, useNavigate, useSearchParams } from "react-router-dom";
import { message, Form } from "antd";
import { testingService } from "../../services/testingService";
import { testResultValueService } from "../../services/testResultValueService";
import { laboratoryTaskService } from "../../services/laboratoryTaskService";
import { MethodLookupDto } from "../../types/laboratoryTask";
import { getApiErrorMessage } from "../../utils/errorHandler";
import {
  TestingDetailDto,
  TestingIndicatorDto,
  SampleTestingImageType,
  SampleTestingImageDto,
  IndicatorTestingStatus,
} from "../../types/testing";
import TestingDetailContainer, { TrialHistoryTarget } from "./components/TestingDetailContainer";
import { useMultipleActionPermissions } from "../../hooks/useActionPermission";
import { usePageTitleOverride } from "../../hooks/usePageTitle";
import { TestRequestStatus } from "../../types/testRequest";
import { PATH_ROUTES, STORAGE_KEYS } from "../../constants";
import {
  applyTrialValues,
  DEFAULT_INDICATOR_VISIBLE_COLUMNS,
  replaceIndicators,
  TrialValues,
} from "./components/SampleTrials/utils";
import type { ResultOption } from "./components/SampleTrials/TrialInputs";
import { useTestingTrials } from "./hooks/useTestingTrials";
import "./Testing.css";

interface IndicatorSpecimenTypePair {
  indicatorId: string;
  specimenTypeId: string;
}

interface TestResultValueWithIndicator {
  id: string;
  name: string;
  // List of (indicatorId, specimenTypeId) pairs this result value is associated with
  indicatorSpecimenTypePairs: IndicatorSpecimenTypePair[];
}

const sampleTitleOf = (sample: { sampleCode?: string; sampleName?: string }) =>
  [sample.sampleCode, sample.sampleName].filter(Boolean).join(" - ");

const TestingDetail: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [loading, setLoading] = useState(false);
  const [detail, setDetail] = useState<TestingDetailDto | null>(null);
  const [allResultValues, setAllResultValues] = useState<TestResultValueWithIndicator[]>([]);
  // Danh sách phương pháp từ master data cho dropdown chọn PP
  const [methods, setMethods] = useState<MethodLookupDto[]>([]);
  // Các chỉ tiêu đang lưu PP/ĐVT (disable control trong lúc chờ API)
  const [savingIndicatorIds, setSavingIndicatorIds] = useState<string[]>([]);

  // Bulk chọn phương pháp
  const [methodSelectModalOpen, setMethodSelectModalOpen] = useState(false);
  const [bulkMethodLoading, setBulkMethodLoading] = useState(false);
  const [methodSelectForm] = Form.useForm();

  // Giá trị mẫu thử đang lưu dở — áp lại khi tải lại dữ liệu để không mất chữ đang nhập
  const pendingTrialValuesRef = useRef(new Map<string, TrialValues>());

  // Check if viewing from "Công việc của Lab" tab (readonly mode)
  // Valid viewMode values: "my" (default), "lab" (readonly)
  const rawViewMode = searchParams.get("view");
  const viewMode = rawViewMode === "lab" ? "lab" : "my"; // Validate: chỉ accept "lab", còn lại default "my"
  const isLabView = viewMode === "lab";
  // Map viewMode for API: "lab" -> "all", "my" -> "my"
  const apiViewMode: "my" | "all" = isLabView ? "all" : "my";

  // Tab header = Mã số mẫu khi mở từ "Sổ nhận mẫu giao việc" (mở tab trình duyệt mới)
  usePageTitleOverride(searchParams.get("sampleCode") || undefined);

  // Sử dụng hook để check permissions cho tất cả actions theo Permission Matrix
  // Testing: KTV (A), QLKT (V), Admin (V)
  const actionPermissions = useMultipleActionPermissions("testing", [
    "viewDetail",
    "inputResult",
    "editResult",
    "sendResult",
  ]);

  // Check quyền xem chi tiết từ Permission Matrix
  const hasViewDetailPermission = actionPermissions.viewDetail?.canAll || actionPermissions.viewDetail?.canView || false;

  // KTV có quyền ALL = canAll = true, QLKT/Admin chỉ có View
  const canInputResult = actionPermissions.inputResult?.canAll || false;
  const canEditResult = actionPermissions.editResult?.canAll || false;
  const canSendResult = actionPermissions.sendResult?.canAll || false;

  // Check if test request is cancelled - disable all actions
  const isTestRequestCancelled = detail?.testRequestStatus === TestRequestStatus.Cancelled;

  // Tổng hợp: có thể thao tác (nhập/sửa/gửi) nếu có bất kỳ quyền nào
  // Ưu tiên isMy: nếu task là của user hiện tại thì cho phép thao tác bất kể view mode
  // Disable tất cả khi phiếu yêu cầu đã bị hủy
  const canPerformActions =
    !isTestRequestCancelled &&
    !!detail?.isMy &&
    !detail?.lacksCompetency && // TNV không có ủy quyền năng lực cho chỉ tiêu nào → chỉ xem
    (canInputResult || canEditResult || canSendResult);

  // Column visibility state for indicator table
  const [indicatorVisibleColumns, setIndicatorVisibleColumns] = useState<string[]>(() => {
    const saved = localStorage.getItem(STORAGE_KEYS.TESTING_INDICATOR_VISIBLE_COLUMNS);
    if (saved) {
      try { return JSON.parse(saved); } catch { /* ignore */ }
    }
    return DEFAULT_INDICATOR_VISIBLE_COLUMNS;
  });

  const handleIndicatorVisibleColumnsChange = useCallback((keys: string[]) => {
    setIndicatorVisibleColumns(keys);
    localStorage.setItem(STORAGE_KEYS.TESTING_INDICATOR_VISIBLE_COLUMNS, JSON.stringify(keys));
  }, []);

  // Kiểm tra quyền xem chi tiết:
  // - Có quyền viewDetail từ Permission Matrix (QLKT, Admin)
  // - Hoặc task là của user hiện tại (isMy)
  const canViewTestingDetail = hasViewDetailPermission || detail?.isMy;

  // Redirect đến 403 nếu không có quyền xem (sau khi đã load detail xong)
  useEffect(() => {
    if (!loading && detail !== null && !canViewTestingDetail) {
      navigate(PATH_ROUTES.forbidden, { replace: true });
    }
  }, [loading, detail, canViewTestingDetail, navigate]);

  // Reload full data from server (giữ selection, panel đang mở, giá trị đang lưu dở)
  const reloadData = useCallback(async () => {
    if (!id) return;
    try {
      const result = await testingService.get(id, apiViewMode);
      setDetail(applyTrialValues(result, pendingTrialValuesRef.current));
    } catch (error) {
      console.error("Failed to reload data:", error);
    }
  }, [id, apiViewMode]);

  // Active collapse keys (open all panels by default)
  const [activeKeys, setActiveKeys] = useState<string[]>([]);
  const [, startTransition] = useTransition();
  const handleCollapseChange = useCallback(
    (keys: string[]) => startTransition(() => setActiveKeys(keys)),
    [],
  );

  // Rejection history modal (lịch sử từ chối theo chỉ tiêu)
  const [historyModal, setHistoryModal] = useState({
    visible: false,
    indicatorId: "",
    indicatorName: "",
  });

  // Cannot test modal
  const [cannotTestModal, setCannotTestModal] = useState({
    visible: false,
    indicatorId: "",
    indicatorName: "",
  });

  // Lịch sử thử nghiệm theo mẫu thử + popup hình trước / sau TN theo mẫu thử
  const [trialHistory, setTrialHistory] = useState<TrialHistoryTarget>();
  const [imagesSampleId, setImagesSampleId] = useState<string | null>(null);

  const loadDetail = useCallback(async () => {
    if (!id) return;
    setLoading(true);
    try {
      const result: TestingDetailDto = await testingService.get(id, apiViewMode);
      pendingTrialValuesRef.current.clear();
      setDetail(result);
      // Open all sample panels by default
      setActiveKeys(result.samples.map((s) => s.sampleId));
    } catch (error: any) {
      console.error("Failed to load testing detail:", error);
      // Nếu API trả về 403 (Forbidden) hoặc 401 (Unauthorized), redirect đến trang 403
      if (error?.response?.status === 403 || error?.response?.status === 401) {
        navigate(PATH_ROUTES.forbidden, { replace: true });
        return;
      }
      message.error("Không thể tải thông tin xét nghiệm");
    } finally {
      setLoading(false);
    }
  }, [id, apiViewMode, navigate]);

  useEffect(() => {
    loadDetail();
  }, [loadDetail]);

  // Load result value options for autocomplete
  useEffect(() => {
    const loadResultOptions = async () => {
      try {
        // Use getWithIndicators to get full data including indicators array
        const data = await testResultValueService.getWithIndicators();
        setAllResultValues(
          data.map((item) => ({
            id: item.id,
            name: item.name,
            indicatorSpecimenTypePairs: item.indicators?.map((ind) => ({
              indicatorId: ind.indicatorId,
              specimenTypeId: ind.specimenTypeId,
            })) || [],
          }))
        );
      } catch (error) {
        console.error("Failed to load result options:", error);
      }
    };
    loadResultOptions();
  }, []);

  // Load danh sách phương pháp (tất cả từ master data) cho dropdown chọn PP
  useEffect(() => {
    const loadMethods = async () => {
      try {
        // Không truyền indicatorId -> trả về toàn bộ method active
        const result = await laboratoryTaskService.getMethodsByIndicator();
        setMethods(result || []);
      } catch (error) {
        console.error("Failed to load methods:", error);
      }
    };
    loadMethods();
  }, []);

  // Kết quả gợi ý theo (indicatorId + specimenTypeId); không khai báo riêng → trả về tất cả
  const getResultOptionsForIndicator = useCallback((indicatorId: string, specimenTypeId?: string): ResultOption[] => {
    const specificResults = allResultValues.filter(r =>
      r.indicatorSpecimenTypePairs.some(pair =>
        pair.indicatorId === indicatorId &&
        (!specimenTypeId || pair.specimenTypeId === specimenTypeId)
      )
    );
    return (specificResults.length > 0 ? specificResults : allResultValues).map(item => ({
      value: item.name,
      label: item.name,
    }));
  }, [allResultValues]);

  // Thay indicator bằng DTO server trả về (DTO lẻ không kèm mẫu thử → giữ mẫu thử đang có)
  const replaceIndicator = useCallback((updated: TestingIndicatorDto) => {
    setDetail((prev) => (prev ? replaceIndicators(prev, new Map([[updated.id, updated]])) : prev));
  }, []);

  // Đổi phương pháp: lưu ngay qua API riêng, thay indicator bằng DTO server trả về
  // (DTO mang sẵn ĐVT resolved theo PP mới + giới hạn mới + testingStatus mới)
  const handleMethodChange = useCallback(async (
    indicatorId: string,
    methodId: string | null
  ) => {
    setSavingIndicatorIds((prev) => [...prev, indicatorId]);
    try {
      const updated = await testingService.updateIndicatorMethod(indicatorId, methodId);
      replaceIndicator(updated);
      message.open({
        type: "success",
        content: "Đã lưu phương pháp",
        duration: 1.2,
        key: "testing-method-autosave-success",
      });
    } catch (error: any) {
      console.error("Failed to update method:", error);
      message.error(getApiErrorMessage(error, "Không thể cập nhật phương pháp"));
    } finally {
      setSavingIndicatorIds((prev) => prev.filter((i) => i !== indicatorId));
    }
  }, [replaceIndicator]);

  // Đổi ĐVT (chọn từ danh mục ĐVT): lưu ngay khi chọn qua API riêng.
  // Không track savingIndicatorIds ở đây: ĐVT không cần disable khi lưu, và
  // push/filter trùng id với save PP sẽ mở khóa Select PP sớm hơn dự kiến.
  const handleUnitChange = useCallback(async (
    indicatorId: string,
    unit: string | null
  ) => {
    try {
      const updated = await testingService.updateIndicatorUnit(indicatorId, unit);
      replaceIndicator(updated);
    } catch (error: any) {
      console.error("Failed to update unit:", error);
      message.error(getApiErrorMessage(error, "Không thể cập nhật đơn vị tính"));
    }
  }, [replaceIndicator]);

  const showRejectionHistory = useCallback((indicatorId: string, indicatorName: string) => {
    setHistoryModal({ visible: true, indicatorId, indicatorName });
  }, []);

  const showCannotTestModal = useCallback((indicatorId: string, indicatorName: string) => {
    setCannotTestModal({ visible: true, indicatorId, indicatorName });
  }, []);

  const closeCannotTestModal = useCallback(() => {
    setCannotTestModal({ visible: false, indicatorId: "", indicatorName: "" });
  }, []);

  const handleCannotTestSuccess = useCallback(async () => {
    closeCannotTestModal();
    await reloadData();
    message.success("Đã báo không thể thử nghiệm thành công");
  }, [closeCannotTestModal, reloadData]);

  // Check if deadline is urgent (<=3 days)
  const isUrgent = detail?.requestCompletionDate
    ? (() => {
        const deadline = new Date(detail.requestCompletionDate);
        const today = new Date();
        const diffDays = Math.ceil(
          (deadline.getTime() - today.getTime()) / (1000 * 60 * 60 * 24)
        );
        return diffDays <= 3;
      })()
    : false;

  const sortedSamples = useMemo(
    () => detail?.samples
      ? [...detail.samples].sort((a, b) => (a.sampleCode || "").localeCompare(b.sampleCode || ""))
      : [],
    [detail?.samples]
  );

  // Options cho dropdown "Chọn chỉ tiêu" (chỉ tiêu gốc, dedup theo indicatorId).
  // Sub mà task không có chỉ tiêu cha thì tự là 1 option (nếu không sẽ không lọc được)
  const indicatorFilterOptions = useMemo(() => {
    const taskIndicatorIds = new Set(
      sortedSamples.flatMap((sample) => sample.indicators.map((ind) => ind.indicatorId)),
    );
    const seen = new Map<string, string>();
    sortedSamples.forEach((sample) => {
      sample.indicators.forEach((ind) => {
        const isRoot = !ind.parentIndicatorId || !taskIndicatorIds.has(ind.parentIndicatorId);
        if (ind.indicatorId && ind.indicatorName && isRoot && !seen.has(ind.indicatorId)) {
          seen.set(ind.indicatorId, ind.indicatorName);
        }
      });
    });
    return Array.from(seen.entries()).map(([value, label]) => ({ value, label }));
  }, [sortedSamples]);

  const trials = useTestingTrials({
    taskId: id,
    detail,
    setDetail,
    reloadData,
    canPerformActions,
    pendingTrialValuesRef,
    sortedSamples,
  });
  const { methodTargets, clearSelection } = trials;

  // ===== Lịch sử thử nghiệm theo mẫu thử =====
  const detailRef = useRef(detail);
  useEffect(() => {
    detailRef.current = detail;
  }, [detail]);

  const handleOpenTrialHistory = useCallback((indicator: TestingIndicatorDto) => {
    const sample = detailRef.current?.samples.find((s) => s.indicators.some((i) => i.id === indicator.id));
    setTrialHistory({ indicator, sampleTitle: sample ? sampleTitleOf(sample) : "" });
  }, []);
  const handleCloseTrialHistory = useCallback(() => setTrialHistory(undefined), []);

  // ===== Hình trước / sau TN theo mẫu thử =====
  const handleOpenImages = useCallback((sampleId: string) => setImagesSampleId(sampleId), []);
  const handleCloseImages = useCallback(() => setImagesSampleId(null), []);
  const handleImagesChanged = useCallback((sampleId: string, images: SampleTestingImageDto[]) => {
    setDetail((prev) => {
      if (!prev) return prev;
      return {
        ...prev,
        samples: prev.samples.map((sample) =>
          sample.sampleId === sampleId
            ? {
                ...sample,
                beforeTestingImages: images.filter((i) => i.imageType === SampleTestingImageType.BeforeTesting),
                afterTestingImages: images.filter((i) => i.imageType === SampleTestingImageType.AfterTesting),
              }
            : sample
        ),
      };
    });
  }, []);

  const imagesSample = useMemo(
    () => (imagesSampleId ? detail?.samples.find((s) => s.sampleId === imagesSampleId) : undefined),
    [detail, imagesSampleId]
  );
  const imagesModal = useMemo(() => {
    if (!imagesSample) return undefined;
    const leafIndicators = imagesSample.indicators.filter((ind) => (ind.trials?.length ?? 0) > 0);
    return {
      sampleId: imagesSample.sampleId,
      sampleTitle: sampleTitleOf(imagesSample),
      indicatorCount: leafIndicators.length,
      trialCount: Math.max(1, ...leafIndicators.map((ind) => ind.trials?.length ?? 0)),
      canUpload:
        canPerformActions &&
        imagesSample.canUploadImages !== false &&
        !imagesSample.indicators.every((ind) => ind.testingStatus === IndicatorTestingStatus.Done),
    };
  }, [imagesSample, canPerformActions]);

  // ===== Đổi phương pháp hàng loạt =====
  const handleOpenMethodModal = useCallback(() => setMethodSelectModalOpen(true), []);
  const handleCloseMethodModal = useCallback(() => {
    setMethodSelectModalOpen(false);
    methodSelectForm.resetFields();
  }, [methodSelectForm]);

  const handleBulkMethodConfirm = useCallback(async () => {
    if (!id) return;

    let methodId: string;
    try {
      const values = await methodSelectForm.validateFields();
      methodId = values.methodId;
    } catch {
      return; // Form validation error — antd đã hiện lỗi tại field
    }

    const { rootIds, idsToUpdate } = methodTargets;
    if (idsToUpdate.size === 0) {
      message.warning("Không có chỉ tiêu đủ điều kiện để đổi phương pháp");
      return;
    }

    setBulkMethodLoading(true);
    try {
      const updated = await testingService.bulkUpdateIndicatorMethod(
        id,
        Array.from(idsToUpdate),
        methodId
      );
      if (updated.length > 0) {
        const updatedById = new Map(updated.map((ind) => [ind.id, ind]));
        setDetail((prev) => (prev ? replaceIndicators(prev, updatedById) : prev));
      }

      await reloadData();

      // Đếm chỉ tiêu gốc theo kết quả BE thực sự update (BE có thể skip thêm)
      const updatedRootCount = updated.filter((u) => rootIds.has(u.id)).length;
      if (updatedRootCount < rootIds.size) {
        message.warning(
          `Đã cập nhật phương pháp cho ${updatedRootCount}/${rootIds.size} chỉ tiêu (bỏ qua chỉ tiêu không đủ điều kiện hoặc chưa được ủy quyền năng lực thử nghiệm với phương pháp này)`
        );
      } else {
        message.success(`Đã cập nhật phương pháp cho ${updatedRootCount} chỉ tiêu`);
      }
      setMethodSelectModalOpen(false);
      methodSelectForm.resetFields();
      clearSelection();
    } catch (error: any) {
      console.error("Failed to bulk update method:", error);
      message.error(getApiErrorMessage(error, "Không thể cập nhật phương pháp"));
    } finally {
      setBulkMethodLoading(false);
    }
  }, [id, methodSelectForm, methodTargets, reloadData, clearSelection]);

  // Thu gọn / mở rộng tất cả mẫu đang hiển thị (theo bộ lọc)
  const allSamplesExpanded = useMemo(() => {
    const open = new Set(activeKeys);
    return trials.filteredSamples.length > 0 && trials.filteredSamples.every((s) => open.has(s.sampleId));
  }, [activeKeys, trials.filteredSamples]);
  const handleToggleExpandAll = useCallback(() => {
    const shownIds = trials.filteredSamples.map((s) => s.sampleId);
    startTransition(() =>
      setActiveKeys((prev) =>
        allSamplesExpanded
          ? prev.filter((k) => !shownIds.includes(k))
          : Array.from(new Set([...prev, ...shownIds])),
      ),
    );
  }, [trials.filteredSamples, allSamplesExpanded]);

  const handleBack = useCallback(() => navigate("/testing"), [navigate]);
  const handleCloseHistoryModal = useCallback(() =>
    setHistoryModal({ visible: false, indicatorId: "", indicatorName: "" }), []);

  return (
    <TestingDetailContainer
      detail={detail}
      taskId={id!}
      loading={loading}
      isUrgent={isUrgent}
      sortedSamples={sortedSamples}
      activeKeys={activeKeys}
      canPerformActions={canPerformActions}
      isTestRequestCancelled={isTestRequestCancelled}
      methods={methods}
      savingIndicatorIds={savingIndicatorIds}
      indicatorVisibleColumns={indicatorVisibleColumns}
      getResultOptionsForIndicator={getResultOptionsForIndicator}
      onIndicatorVisibleColumnsChange={handleIndicatorVisibleColumnsChange}
      onBack={handleBack}
      onCollapseChange={handleCollapseChange}
      onMethodChange={handleMethodChange}
      onUnitChange={handleUnitChange}
      // lọc
      filteredSamples={trials.filteredSamples}
      indicatorFilter={trials.indicatorFilter}
      indicatorFilterOptions={indicatorFilterOptions}
      statusFilter={trials.statusFilter}
      shownIndicatorCount={trials.shownIndicatorCount}
      totalIndicatorCount={trials.totalIndicatorCount}
      onIndicatorFilterChange={trials.handleIndicatorFilterChange}
      onStatusFilterChange={trials.handleStatusFilterChange}
      onClearFilters={trials.handleClearFilters}
      allSamplesExpanded={allSamplesExpanded}
      onToggleExpandAll={handleToggleExpandAll}
      // chọn + thao tác mẫu thử
      getSelectedTrialIds={trials.getSelectedTrialIds}
      reopenedTrialIds={trials.reopenedTrialIds}
      selectableTrialCount={trials.selectableTrialCount}
      isAllSelected={trials.isAllSelected}
      selectedTrialCount={trials.selectedTrialCount}
      selectedSampleCount={trials.selectedSampleCount}
      selectedIndicatorCount={trials.selectedIndicatorCount}
      dateEditableCount={trials.dateEditableCount}
      sendableCount={trials.sendableCount}
      reopenableCount={trials.reopenableCount}
      notice={trials.notice}
      onCloseNotice={trials.closeNotice}
      onSelectTrials={trials.handleSelectTrials}
      onToggleSelectAll={trials.handleToggleSelectAll}
      onSaveTrial={trials.handleSaveTrial}
      onSubmitTrials={trials.submitTrials}
      onReopenTrials={trials.handleReopenTrials}
      onSubmitSelected={trials.handleSubmitSelected}
      onReopenSelected={trials.handleReopenSelected}
      onBulkTestDate={trials.handleBulkTestDate}
      // đổi PP hàng loạt
      methodEditableCount={methodTargets.rootIds.size}
      methodSelectModalOpen={methodSelectModalOpen}
      bulkMethodLoading={bulkMethodLoading}
      methodSelectForm={methodSelectForm}
      onOpenMethodModal={handleOpenMethodModal}
      onCloseMethodModal={handleCloseMethodModal}
      onBulkMethodConfirm={handleBulkMethodConfirm}
      // modal
      historyModal={historyModal}
      cannotTestModal={cannotTestModal}
      trialHistory={trialHistory}
      imagesModal={imagesModal}
      onShowRejectionHistory={showRejectionHistory}
      onCloseHistoryModal={handleCloseHistoryModal}
      onShowCannotTestModal={showCannotTestModal}
      onCloseCannotTestModal={closeCannotTestModal}
      onCannotTestSuccess={handleCannotTestSuccess}
      onOpenTrialHistory={handleOpenTrialHistory}
      onCloseTrialHistory={handleCloseTrialHistory}
      onOpenImages={handleOpenImages}
      onCloseImages={handleCloseImages}
      onImagesChanged={handleImagesChanged}
    />
  );
};

export default TestingDetail;
