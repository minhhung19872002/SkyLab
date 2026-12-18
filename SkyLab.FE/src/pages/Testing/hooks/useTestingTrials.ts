import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import type { Dispatch, MutableRefObject, SetStateAction } from "react";
import { message } from "antd";
import dayjs from "dayjs";
import { testingService } from "../../../services/testingService";
import { getApiErrorMessage } from "../../../utils/errorHandler";
import { buildSubParentIndex } from "../../../utils/subIndicatorParent";
import {
  TestingDetailDto,
  TestingIndicatorDto,
  TestingSampleDto,
} from "../../../types/testing";
import type { TrialStatusFilter } from "../components/SampleTrials/TrialFilterBar";
import {
  applyTrialValues,
  canBulkEditMethod,
  countLeafIndicators,
  getDisplayParents,
  getTrialTnvState,
  indexTrials,
  isTrialInputEditable,
  isTrialReopenable,
  isTrialSelectable,
  isTrialSendable,
  replaceIndicators,
  toDateOnly,
  TrialLocation,
  TrialValues,
} from "../components/SampleTrials/utils";

const EMPTY_IDS: string[] = [];

const pickValues = (trial: TrialValues): TrialValues => ({
  result: trial.result,
  testDate: toDateOnly(trial.testDate),
  note: trial.note,
});

const sameValues = (a: TrialValues, b: TrialValues) =>
  (a.result ?? "") === (b.result ?? "") &&
  (a.testDate ?? "") === (b.testDate ?? "") &&
  (a.note ?? "") === (b.note ?? "");

/** Bỏ các mẫu thử khỏi selection; mẫu không đổi giữ nguyên mảng (ổn định cho React.memo) */
const removeFromSelection = (prev: Map<string, string[]>, ids: Set<string>) => {
  let changed = false;
  const next = new Map<string, string[]>();
  prev.forEach((list, sampleId) => {
    const kept = list.filter((id) => !ids.has(id));
    if (kept.length !== list.length) changed = true;
    if (kept.length > 0) next.set(sampleId, kept.length === list.length ? list : kept);
  });
  return changed ? next : prev;
};

export interface UseTestingTrialsParams {
  taskId?: string;
  detail: TestingDetailDto | null;
  setDetail: Dispatch<SetStateAction<TestingDetailDto | null>>;
  /** Tải lại detail; phải áp lại pendingTrialValuesRef lên dữ liệu mới */
  reloadData: () => Promise<void>;
  canPerformActions: boolean;
  /** Giá trị mẫu thử đã sửa nhưng server chưa trả về (dùng chung với reloadData) */
  pendingTrialValuesRef: MutableRefObject<Map<string, TrialValues>>;
  sortedSamples: TestingSampleDto[];
}

/**
 * State + thao tác mẫu thử của màn TNV: lọc, chọn, lưu KQ/ngày/ghi chú (hàng đợi tuần tự),
 * gửi KQ, "Gửi lại KQ" (mở khoá cục bộ mẫu thử đã gửi), điền ngày hàng loạt.
 */
export function useTestingTrials({
  taskId,
  detail,
  setDetail,
  reloadData,
  canPerformActions,
  pendingTrialValuesRef,
  sortedSamples,
}: UseTestingTrialsParams) {
  // ===== Lọc =====
  const [indicatorFilter, setIndicatorFilter] = useState<string[]>([]);
  const [statusFilter, setStatusFilter] = useState<TrialStatusFilter>("all");

  // ===== Chọn mẫu thử: sampleId → trialIds =====
  const [selection, setSelection] = useState<Map<string, string[]>>(new Map());
  // Mẫu thử đã gửi KQ được TNV mở lại để sửa ("Gửi lại KQ")
  const [reopenedTrialIds, setReopenedTrialIds] = useState<Set<string>>(new Set());
  const [notice, setNotice] = useState<string>();

  useEffect(() => {
    setIndicatorFilter([]);
    setStatusFilter("all");
    setSelection(new Map());
    setReopenedTrialIds(new Set());
    setNotice(undefined);
  }, [taskId]);

  const trialIndex = useMemo(() => indexTrials(detail), [detail]);

  // Ref cho callback ổn định (truyền xuống các panel React.memo)
  const trialIndexRef = useRef(trialIndex);
  const reopenedRef = useRef(reopenedTrialIds);
  useEffect(() => {
    trialIndexRef.current = trialIndex;
  }, [trialIndex]);
  useEffect(() => {
    reopenedRef.current = reopenedTrialIds;
  }, [reopenedTrialIds]);

  // Dữ liệu mới về (gửi / duyệt / tải lại) → bỏ mẫu thử không còn chọn được
  useEffect(() => {
    setSelection((prev) => {
      const stale = new Set<string>();
      prev.forEach((ids) =>
        ids.forEach((id) => {
          const loc = trialIndex.get(id);
          if (!loc || !isTrialSelectable(loc.trial, canPerformActions)) stale.add(id);
        }),
      );
      return stale.size > 0 ? removeFromSelection(prev, stale) : prev;
    });
  }, [trialIndex, canPerformActions]);

  // ===== Lọc mẫu / chỉ tiêu =====
  const filteredSamples = useMemo(() => {
    if (indicatorFilter.length === 0 && statusFilter === "all") return sortedSamples;
    const matchLeaf = (ind: TestingIndicatorDto) => {
      if (
        indicatorFilter.length > 0 &&
        !indicatorFilter.includes(ind.indicatorId) &&
        !(ind.parentIndicatorId && indicatorFilter.includes(ind.parentIndicatorId))
      ) {
        return false;
      }
      if (statusFilter === "all") return true;
      return (ind.trials ?? []).some((t) => getTrialTnvState(t, ind) === statusFilter);
    };
    return sortedSamples
      .map((sample) => {
        const { parentBySubId, parentIds } = getDisplayParents(sample.indicators);
        const kept = new Set<string>();
        sample.indicators.forEach((ind) => {
          if (!parentIds.has(ind.id) && matchLeaf(ind)) kept.add(ind.id);
        });
        // Dòng cha combo giữ lại khi còn ít nhất 1 chỉ tiêu phụ
        Object.entries(parentBySubId).forEach(([subId, parentId]) => {
          if (parentId && kept.has(subId)) kept.add(parentId);
        });
        if (kept.size === sample.indicators.length) return sample;
        return { ...sample, indicators: sample.indicators.filter((ind) => kept.has(ind.id)) };
      })
      .filter((sample) => sample.indicators.length > 0);
  }, [sortedSamples, indicatorFilter, statusFilter]);

  const totalIndicatorCount = useMemo(() => countLeafIndicators(sortedSamples), [sortedSamples]);
  const shownIndicatorCount = useMemo(() => countLeafIndicators(filteredSamples), [filteredSamples]);

  // Đổi lọc → bỏ chọn hết (tránh thao tác ngầm trên mẫu thử đang bị ẩn)
  const handleIndicatorFilterChange = useCallback((values: string[]) => {
    setIndicatorFilter(values);
    setSelection(new Map());
  }, []);
  const handleStatusFilterChange = useCallback((value: TrialStatusFilter) => {
    setStatusFilter(value);
    setSelection(new Map());
  }, []);
  const handleClearFilters = useCallback(() => {
    setIndicatorFilter([]);
    setStatusFilter("all");
    setSelection(new Map());
  }, []);

  // ===== Chọn =====
  /** Mẫu thử "Chọn tất cả" chọn được: theo bộ lọc chỉ tiêu + trạng thái mẫu thử */
  const selectableUniverse = useMemo(() => {
    const result = new Map<string, string[]>();
    filteredSamples.forEach((sample) => {
      const ids = sample.indicators.flatMap((ind) =>
        (ind.trials ?? [])
          .filter(
            (t) =>
              isTrialSelectable(t, canPerformActions) &&
              (statusFilter === "all" || getTrialTnvState(t, ind) === statusFilter),
          )
          .map((t) => t.id),
      );
      if (ids.length > 0) result.set(sample.sampleId, ids);
    });
    return result;
  }, [filteredSamples, canPerformActions, statusFilter]);

  const selectableTrialCount = useMemo(
    () => Array.from(selectableUniverse.values()).reduce((acc, ids) => acc + ids.length, 0),
    [selectableUniverse],
  );

  const selectedLocs = useMemo(() => {
    const locs: TrialLocation[] = [];
    selection.forEach((ids) =>
      ids.forEach((id) => {
        const loc = trialIndex.get(id);
        if (loc && isTrialSelectable(loc.trial, canPerformActions)) locs.push(loc);
      }),
    );
    return locs;
  }, [selection, trialIndex, canPerformActions]);

  const isAllSelected = useMemo(() => {
    if (selectableTrialCount === 0) return false;
    const selected = new Set(selectedLocs.map((l) => l.trial.id));
    return Array.from(selectableUniverse.values()).every((ids) => ids.every((id) => selected.has(id)));
  }, [selectableUniverse, selectableTrialCount, selectedLocs]);

  const handleSelectTrials = useCallback((sampleId: string, trialIds: string[], checked: boolean) => {
    setSelection((prev) => {
      const current = prev.get(sampleId) ?? EMPTY_IDS;
      let nextList: string[];
      if (checked) {
        const toAdd = trialIds.filter((id) => !current.includes(id));
        if (toAdd.length === 0) return prev;
        nextList = [...current, ...toAdd];
      } else {
        const removeSet = new Set(trialIds);
        nextList = current.filter((id) => !removeSet.has(id));
        if (nextList.length === current.length) return prev;
      }
      const next = new Map(prev);
      if (nextList.length > 0) next.set(sampleId, nextList);
      else next.delete(sampleId);
      return next;
    });
  }, []);

  const handleToggleSelectAll = useCallback(() => {
    setSelection(isAllSelected ? new Map() : new Map(selectableUniverse));
  }, [isAllSelected, selectableUniverse]);

  const getSelectedTrialIds = useCallback(
    (sampleId: string) => selection.get(sampleId) ?? EMPTY_IDS,
    [selection],
  );

  // ===== Lưu giá trị mẫu thử: hàng đợi tuần tự, gộp phản hồi khi hết hàng đợi =====
  const saveChainRef = useRef<Promise<void>>(Promise.resolve());
  const pendingCountRef = useRef(0);
  const bufferRef = useRef(new Map<string, TestingIndicatorDto>());
  const failedRef = useRef(false);

  const saveTrialValues = useCallback(
    (entries: Map<string, TrialValues>) => {
      if (!taskId || entries.size === 0) return saveChainRef.current;
      entries.forEach((v, id) => pendingTrialValuesRef.current.set(id, v));
      setDetail((prev) => (prev ? applyTrialValues(prev, entries) : prev));

      const items = Array.from(entries, ([trialId, v]) => ({
        trialId,
        result: v.result?.trim() ? v.result : null,
        testDate: toDateOnly(v.testDate) ?? null,
        note: v.note?.trim() ? v.note : null,
      }));

      pendingCountRef.current += 1;
      const run = async () => {
        try {
          const updated = await testingService.saveTrialResults(taskId, items);
          updated.forEach((ind) => bufferRef.current.set(ind.id, ind));
        } catch (error) {
          console.error("Failed to save trial results:", error);
          failedRef.current = true;
          message.error(getApiErrorMessage(error, "Không thể lưu kết quả mẫu thử"));
        } finally {
          pendingCountRef.current -= 1;
          if (pendingCountRef.current === 0) {
            const buffered = bufferRef.current;
            const failed = failedRef.current;
            bufferRef.current = new Map();
            failedRef.current = false;
            pendingTrialValuesRef.current.clear();
            if (failed) await reloadData();
            else setDetail((prev) => (prev ? replaceIndicators(prev, buffered) : prev));
          }
        }
      };
      const next = saveChainRef.current.then(run);
      saveChainRef.current = next;
      return next;
    },
    [taskId, setDetail, reloadData, pendingTrialValuesRef],
  );

  const currentValues = useCallback(
    (loc: TrialLocation) => pendingTrialValuesRef.current.get(loc.trial.id) ?? pickValues(loc.trial),
    [pendingTrialValuesRef],
  );

  const handleSaveTrial = useCallback(
    (trialId: string, patch: Partial<TrialValues>) => {
      const loc = trialIndexRef.current.get(trialId);
      if (!loc) return;
      const base = currentValues(loc);
      const merged = { ...base, ...patch };
      if (sameValues(base, merged)) return;
      void saveTrialValues(new Map([[trialId, merged]]));
    },
    [currentValues, saveTrialValues],
  );

  // ===== Gửi KQ =====
  const submitTrials = useCallback(
    async (trialIds: string[]) => {
      if (!taskId) return;
      // Chốt danh sách theo giá trị đang hiển thị (đã gồm giá trị lạc quan chưa lưu xong)
      const index = trialIndexRef.current;
      const sendable = trialIds.filter((id) => {
        const loc = index.get(id);
        return !!loc && isTrialSendable(loc.trial, canPerformActions, reopenedRef.current.has(id));
      });
      if (sendable.length === 0) {
        message.warning("Chưa có mẫu thử nào đủ kết quả và ngày thử nghiệm để gửi");
        return;
      }
      try {
        await saveChainRef.current;
        const updated = await testingService.submitTrialResults(taskId, sendable);
        setDetail((prev) => (prev ? replaceIndicators(prev, new Map(updated.map((i) => [i.id, i]))) : prev));
        const sentSet = new Set(sendable);
        setSelection((prev) => removeFromSelection(prev, sentSet));
        setReopenedTrialIds((prev) => {
          if (!sendable.some((id) => prev.has(id))) return prev;
          const next = new Set(prev);
          sendable.forEach((id) => next.delete(id));
          return next;
        });
        const skipped = trialIds.length - sendable.length;
        setNotice(
          skipped > 0
            ? `Đã gửi KQ ${sendable.length} mẫu thử. Bỏ qua ${skipped} mẫu thử thiếu kết quả hoặc ngày thử nghiệm.`
            : undefined,
        );
        message.success(`Đã gửi KQ ${sendable.length} mẫu thử`);
        // Trạng thái chỉ tiêu / công việc do BE tính
        await reloadData();
      } catch (error) {
        console.error("Failed to submit trial results:", error);
        message.error(getApiErrorMessage(error, "Không thể gửi kết quả"));
        await reloadData();
      }
    },
    [taskId, canPerformActions, setDetail, reloadData],
  );

  const handleReopenTrials = useCallback((trialIds: string[]) => {
    if (trialIds.length === 0) return;
    setReopenedTrialIds((prev) => {
      const next = new Set(prev);
      trialIds.forEach((id) => next.add(id));
      return next;
    });
  }, []);

  // ===== Thao tác hàng loạt trên mẫu thử đã chọn =====
  const inputEditableSelected = useMemo(
    () =>
      selectedLocs.filter((l) =>
        isTrialInputEditable(l.trial, canPerformActions, reopenedTrialIds.has(l.trial.id)),
      ),
    [selectedLocs, canPerformActions, reopenedTrialIds],
  );
  const sendableCount = useMemo(
    () =>
      selectedLocs.filter((l) =>
        isTrialSendable(l.trial, canPerformActions, reopenedTrialIds.has(l.trial.id)),
      ).length,
    [selectedLocs, canPerformActions, reopenedTrialIds],
  );
  const reopenableSelectedIds = useMemo(
    () =>
      selectedLocs
        .filter((l) => isTrialReopenable(l.trial, canPerformActions, reopenedTrialIds.has(l.trial.id)))
        .map((l) => l.trial.id),
    [selectedLocs, canPerformActions, reopenedTrialIds],
  );

  const handleSubmitSelected = useCallback(
    () => submitTrials(inputEditableSelected.map((l) => l.trial.id)),
    [submitTrials, inputEditableSelected],
  );

  const handleReopenSelected = useCallback(
    () => handleReopenTrials(reopenableSelectedIds),
    [handleReopenTrials, reopenableSelectedIds],
  );

  const handleBulkTestDate = useCallback(
    (date: string) => {
      const entries = new Map<string, TrialValues>();
      inputEditableSelected.forEach((loc) => entries.set(loc.trial.id, { ...currentValues(loc), testDate: date }));
      if (entries.size === 0) {
        message.warning("Không có mẫu thử đã chọn nào sửa được ngày thử nghiệm");
        return;
      }
      void saveTrialValues(entries);
      message.success(
        `Đã điền ngày thử nghiệm ${dayjs(date).format("DD/MM/YYYY")} cho ${entries.size} mẫu thử.`,
      );
    },
    [inputEditableSelected, currentValues, saveTrialValues],
  );

  const selectedSampleCount = useMemo(
    () => new Set(selectedLocs.map((l) => l.sample.sampleId)).size,
    [selectedLocs],
  );
  const selectedIndicatorCount = useMemo(
    () => new Set(selectedLocs.map((l) => l.indicator.id)).size,
    [selectedLocs],
  );

  /**
   * Chỉ tiêu đổi PP hàng loạt: chỉ tiêu gốc có mẫu thử được chọn (sub → dòng cha combo của nó),
   * kèm các sub cùng PP với cha (giống QLKT). rootIds dùng để đếm trên nút / thông báo.
   */
  const methodTargets = useMemo(() => {
    const rootIds = new Set<string>();
    const idsToUpdate = new Set<string>();
    if (!detail || selectedLocs.length === 0) return { rootIds, idsToUpdate };
    const selectedIndicatorIds = new Set(selectedLocs.map((l) => l.indicator.id));
    detail.samples.forEach((sample) => {
      if (!sample.indicators.some((ind) => selectedIndicatorIds.has(ind.id))) return;
      const subIndex = buildSubParentIndex(sample.indicators, { matchSample: false });
      const byId = new Map(sample.indicators.map((ind) => [ind.id, ind]));
      const roots = new Set<TestingIndicatorDto>();
      sample.indicators.forEach((ind) => {
        if (!selectedIndicatorIds.has(ind.id)) return;
        if (!ind.parentIndicatorId) {
          roots.add(ind);
          return;
        }
        const parent = byId.get(subIndex.displayParentBySubId[ind.id] ?? "");
        if (parent) roots.add(parent);
      });
      roots.forEach((root) => {
        if (!canBulkEditMethod(root)) return;
        rootIds.add(root.id);
        idsToUpdate.add(root.id);
        subIndex
          .subsOf(root.id)
          .filter(canBulkEditMethod)
          .forEach((sub) => idsToUpdate.add(sub.id));
      });
    });
    return { rootIds, idsToUpdate };
  }, [detail, selectedLocs]);

  const clearSelection = useCallback(() => setSelection(new Map()), []);
  const closeNotice = useCallback(() => setNotice(undefined), []);

  return {
    // lọc
    indicatorFilter,
    statusFilter,
    filteredSamples,
    shownIndicatorCount,
    totalIndicatorCount,
    handleIndicatorFilterChange,
    handleStatusFilterChange,
    handleClearFilters,
    // chọn
    getSelectedTrialIds,
    reopenedTrialIds,
    selectableTrialCount,
    isAllSelected,
    selectedTrialCount: selectedLocs.length,
    selectedSampleCount,
    selectedIndicatorCount,
    handleSelectTrials,
    handleToggleSelectAll,
    clearSelection,
    // thao tác
    handleSaveTrial,
    submitTrials,
    handleReopenTrials,
    handleSubmitSelected,
    handleReopenSelected,
    handleBulkTestDate,
    dateEditableCount: inputEditableSelected.length,
    sendableCount,
    reopenableCount: reopenableSelectedIds.length,
    methodTargets,
    notice,
    closeNotice,
  };
}
