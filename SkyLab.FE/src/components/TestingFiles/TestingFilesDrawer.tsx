import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { App } from "antd";
import testingService from "../../services/testingService";
import { getApiErrorMessage } from "../../utils/errorHandler";
import {
  SampleTestingImageType,
  type TestingDocumentDto,
  type TestingFileHistoryScope,
  type TestingFileImageDto,
  type TestingFileLogDto,
  type TestingFilesDto,
} from "../../types/testing";
import TestingFilesView, { type TestingFilesViewMode } from "./TestingFilesView";
import type { TestingImageGroupVm } from "./TestingImageGroup";
import {
  COMMON_GROUP,
  DOCUMENT_EXTENSIONS,
  IMAGE_SIDES,
  MAX_DOCUMENT_SIZE,
  downloadBlob,
  extensionOf,
  groupKeyOf,
  type HistoryKind,
} from "./utils";

export interface TestingFilesDrawerProps {
  open: boolean;
  taskId?: string;
  /** Mẫu vừa bấm nút → mở sẵn nhóm hình của mẫu đó */
  focusSampleId?: string | null;
  files: TestingFilesDto | null;
  loading: boolean;
  onReload: () => Promise<void>;
  /** Cờ của màn hình (vd QLCV chưa hoàn thành, TNV còn thao tác được) — BE vẫn kiểm tra lại */
  canEdit: boolean;
  /** Nếu có: chỉ các mẫu này được thêm / xoá hình (vd màn TNV khoá mẫu đã xong hết chỉ tiêu) */
  editableSampleIds?: ReadonlySet<string>;
  canViewHistory: boolean;
  historyScope: TestingFileHistoryScope;
  onClose: () => void;
}

const MAX_DOCUMENT_SIZE_MB = MAX_DOCUMENT_SIZE / 1024 / 1024;

/** Container của drawer "Tài liệu thử nghiệm": giữ state UI + gọi API, render TestingFilesView. */
const TestingFilesDrawer: React.FC<TestingFilesDrawerProps> = ({
  open,
  taskId,
  focusSampleId,
  files,
  loading,
  onReload,
  canEdit,
  editableSampleIds,
  canViewHistory,
  historyScope,
  onClose,
}) => {
  const { message } = App.useApp();

  const [mode, setMode] = useState<TestingFilesViewMode>("files");
  const [showAllDocs, setShowAllDocs] = useState(false);
  const [askingDocId, setAskingDocId] = useState<string | null>(null);
  const [openGroups, setOpenGroups] = useState<Record<string, boolean>>({});
  const [picking, setPicking] = useState(false);
  const [picked, setPicked] = useState<Record<string, true>>({});
  const [pickConfirming, setPickConfirming] = useState(false);
  const [askingImageId, setAskingImageId] = useState<string | null>(null);
  const [history, setHistory] = useState<TestingFileLogDto[]>([]);
  const [historyLoading, setHistoryLoading] = useState(false);
  const [historyKind, setHistoryKind] = useState<HistoryKind>("all");

  // onReload đổi reference theo trang cha → giữ qua ref để effect mở drawer chỉ chạy khi mở
  const reloadRef = useRef(onReload);
  reloadRef.current = onReload;

  useEffect(() => {
    if (!open) return;
    setMode("files");
    setShowAllDocs(false);
    setAskingDocId(null);
    setOpenGroups({ [COMMON_GROUP]: true, ...(focusSampleId ? { [focusSampleId]: true } : {}) });
    setPicking(false);
    setPicked({});
    setPickConfirming(false);
    setAskingImageId(null);
    setHistory([]);
    setHistoryKind("all");
    reloadRef.current();
  }, [open, focusSampleId]);

  const samples = useMemo(() => files?.samples ?? [], [files]);
  const contractNumber = files?.contractNumber || "";
  const maxPerType = files?.maxImagesPerType ?? 5;
  const canManageDocs = canEdit && !!files?.canManageCommon;

  // ===== Nhóm hình: Chung + từng mẫu =====
  const groups = useMemo<TestingImageGroupVm[]>(() => {
    const images = files?.images ?? [];
    const build = (
      sampleId: string | null,
      chip: string,
      name: string,
      canManage: boolean,
    ): TestingImageGroupVm => {
      const key = groupKeyOf(sampleId);
      return {
        key,
        sampleId,
        chip,
        name,
        isCommon: sampleId === null,
        canManage: canEdit && canManage,
        open: !!openGroups[key],
        sides: IMAGE_SIDES.map((side) => ({
          type: side.type,
          label: side.label,
          images: images
            .filter((i) => (i.sampleId || null) === sampleId && i.imageType === side.type)
            .sort((a, b) => a.displayNo - b.displayNo),
        })),
      };
    };
    return [
      build(null, "Chung", "Hình ảnh chung", !!files?.canManageCommon),
      ...samples.map((s) =>
        build(
          s.sampleId,
          s.sampleCode || "Mẫu",
          s.sampleName || "",
          s.canManage && (!editableSampleIds || editableSampleIds.has(s.sampleId)),
        ),
      ),
    ];
  }, [files, samples, openGroups, canEdit, editableSampleIds]);

  const deletableImageIds = useMemo(
    () => groups.filter((g) => g.canManage).flatMap((g) => g.sides.flatMap((s) => s.images.map((i) => i.id))),
    [groups],
  );

  const allOpen = groups.every((g) => g.open);
  const completeSamples = groups.filter((g) => !g.isCommon && g.sides.every((s) => s.images.length > 0)).length;
  const pickedIds = Object.keys(picked);

  const pickDetail = useMemo(() => {
    const parts: string[] = [];
    for (const g of groups) {
      const n = g.sides.reduce((sum, s) => sum + s.images.filter((i) => picked[i.id]).length, 0);
      if (n > 0) parts.push(`${g.chip}: ${n} hình`);
    }
    return parts.join(" · ");
  }, [groups, picked]);

  // ===== Tài liệu =====
  const handleUploadDocuments = useCallback(
    async (selected: File[]) => {
      if (!taskId) return;
      const valid: File[] = [];
      for (const file of selected) {
        if (!DOCUMENT_EXTENSIONS.includes(extensionOf(file.name))) {
          message.warning(`"${file.name}" không phải PDF, Word hoặc Excel`);
        } else if (file.size > MAX_DOCUMENT_SIZE) {
          message.warning(`"${file.name}" vượt quá ${MAX_DOCUMENT_SIZE_MB}MB`);
        } else {
          valid.push(file);
        }
      }
      if (valid.length === 0) return;
      try {
        await testingService.uploadTestingDocuments(taskId, valid);
        message.success(`Đã tải lên ${valid.length} tài liệu`);
        await onReload();
      } catch (err) {
        message.error(getApiErrorMessage(err, "Không thể tải tài liệu lên"));
      }
    },
    [taskId, message, onReload],
  );

  const handleOpenDocument = useCallback(
    async (doc: TestingDocumentDto) => {
      try {
        const blob = await testingService.downloadTestingDocument(doc.id);
        if (extensionOf(doc.fileName) === ".pdf") {
          const url = URL.createObjectURL(new Blob([blob], { type: "application/pdf" }));
          window.open(url, "_blank", "noopener");
          setTimeout(() => URL.revokeObjectURL(url), 60_000);
        } else {
          downloadBlob(blob, doc.fileName);
        }
      } catch (err) {
        message.error(getApiErrorMessage(err, "Không thể mở tài liệu"));
      }
    },
    [message],
  );

  const handleDeleteDocument = useCallback(
    async (doc: TestingDocumentDto) => {
      try {
        await testingService.deleteTestingDocument(doc.id);
        setAskingDocId(null);
        message.success("Đã xóa tài liệu");
        await onReload();
      } catch (err) {
        message.error(getApiErrorMessage(err, "Không thể xóa tài liệu"));
      }
    },
    [message, onReload],
  );

  // ===== Hình ảnh =====
  const handleUploadImages = useCallback(
    async (group: TestingImageGroupVm, type: SampleTestingImageType, selected: File[]) => {
      if (!taskId) return;
      const images = selected.filter((f) => f.type.startsWith("image/"));
      if (images.length < selected.length) message.warning("Chỉ nhận file hình ảnh");
      const current = group.sides.find((s) => s.type === type)?.images.length ?? 0;
      const remaining = Math.max(0, maxPerType - current);
      if (remaining === 0) {
        message.warning(`Đã đủ ${maxPerType} hình`);
        return;
      }
      const toUpload = images.slice(0, remaining);
      if (images.length > remaining) {
        message.warning(`Chỉ thêm được ${remaining} hình nữa (tối đa ${maxPerType})`);
      }
      if (toUpload.length === 0) return;
      try {
        await testingService.uploadTestingImages(taskId, group.sampleId, type, toUpload);
        message.success(`Đã tải lên ${toUpload.length} hình`);
        await onReload();
      } catch (err) {
        message.error(getApiErrorMessage(err, "Không thể tải hình lên"));
      }
    },
    [taskId, maxPerType, message, onReload],
  );

  const handleDeleteImage = useCallback(
    async (image: TestingFileImageDto) => {
      if (!taskId) return;
      try {
        await testingService.deleteTestingImages(taskId, [image.id]);
        setAskingImageId(null);
        message.success("Đã xóa hình");
        await onReload();
      } catch (err) {
        message.error(getApiErrorMessage(err, "Không thể xóa hình"));
      }
    },
    [taskId, message, onReload],
  );

  const handleSetPicked = useCallback((ids: string[], on: boolean) => {
    setPickConfirming(false);
    setPicked((prev) => {
      const next = { ...prev };
      ids.forEach((id) => {
        if (on) next[id] = true;
        else delete next[id];
      });
      return next;
    });
  }, []);

  const stopPicking = useCallback(() => {
    setPicking(false);
    setPicked({});
    setPickConfirming(false);
  }, []);

  const handleDeletePicked = useCallback(async () => {
    if (!taskId || pickedIds.length === 0) return;
    try {
      await testingService.deleteTestingImages(taskId, pickedIds);
      message.success(`Đã xóa ${pickedIds.length} hình`);
      stopPicking();
      await onReload();
    } catch (err) {
      message.error(getApiErrorMessage(err, "Không thể xóa hình"));
    }
  }, [taskId, pickedIds, message, stopPicking, onReload]);

  const toggleGroup = useCallback((key: string) => {
    setOpenGroups((prev) => ({ ...prev, [key]: !prev[key] }));
  }, []);

  const toggleAll = useCallback(() => {
    setOpenGroups(allOpen ? {} : Object.fromEntries(groups.map((g) => [g.key, true])));
  }, [allOpen, groups]);

  // ===== Lịch sử =====
  const loadHistory = useCallback(async () => {
    if (!taskId) return;
    setHistoryLoading(true);
    try {
      setHistory(await testingService.getTestingFileHistory(taskId, historyScope));
    } catch (err) {
      message.error(getApiErrorMessage(err, "Không thể tải lịch sử thay đổi"));
    } finally {
      setHistoryLoading(false);
    }
  }, [taskId, historyScope, message]);

  const toggleMode = useCallback(() => {
    if (mode === "files") {
      stopPicking();
      setMode("history");
      loadHistory();
    } else {
      setMode("files");
    }
  }, [mode, stopPicking, loadHistory]);

  // ===== Text =====
  const sampleCount = samples.length;
  const subtitle = [contractNumber && `Hợp đồng ${contractNumber}`, `${sampleCount} mẫu`].filter(Boolean).join(" · ");
  const docSubtitle =
    sampleCount > 1
      ? `Dùng chung cho cả ${sampleCount} mẫu${contractNumber ? ` của hợp đồng ${contractNumber}` : ""}`
      : `Dùng chung${contractNumber ? ` cho hợp đồng ${contractNumber}` : " cho công việc"}`;
  const deleteQuestion = sampleCount > 1 ? `Xóa tài liệu này khỏi cả ${sampleCount} mẫu?` : "Xóa tài liệu này?";

  return (
    <TestingFilesView
      open={open}
      loading={loading && !files}
      subtitle={subtitle}
      mode={mode}
      canViewHistory={canViewHistory}
      onToggleMode={toggleMode}
      onClose={onClose}
      documents={{
        documents: files?.documents ?? [],
        subtitle: docSubtitle,
        deleteQuestion,
        canManage: canManageDocs,
        showAll: showAllDocs,
        askingId: askingDocId,
        onToggleShowAll: () => setShowAllDocs((v) => !v),
        onUpload: handleUploadDocuments,
        onOpen: handleOpenDocument,
        onAskDelete: setAskingDocId,
        onDelete: handleDeleteDocument,
      }}
      images={{
        groups,
        subtitle: `${completeSamples}/${sampleCount} mẫu đã có đủ hình trước và sau`,
        canPick: deletableImageIds.length > 0,
        allOpen,
        maxPerType,
        picking,
        picked,
        askingImageId,
        onTogglePicking: () => (picking ? stopPicking() : (setAskingImageId(null), setPicking(true))),
        onToggleAll: toggleAll,
        onToggleGroup: toggleGroup,
        onSetPicked: handleSetPicked,
        onUpload: handleUploadImages,
        onAskDelete: setAskingImageId,
        onDelete: handleDeleteImage,
      }}
      pickBar={
        picking
          ? {
              count: pickedIds.length,
              detail: pickDetail,
              confirming: pickConfirming,
              onCancel: pickConfirming ? () => setPickConfirming(false) : stopPicking,
              onAsk: () => setPickConfirming(true),
              onConfirm: handleDeletePicked,
            }
          : undefined
      }
      history={{
        logs: history,
        loading: historyLoading,
        kind: historyKind,
        onKindChange: setHistoryKind,
      }}
    />
  );
};

export default TestingFilesDrawer;
