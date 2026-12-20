import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { message } from "antd";
import technicianCompetencyService, {
  type CompetencyCatalogItemDto,
  type TechnicianCompetencyDto,
  type TechnicianCompetencyHistoryDto,
  type TechnicianCompetencyOverviewDto,
  type TechnicianCompetencyProfileDto,
} from "../../../services/technicianCompetencyService";
import { authService } from "../../../services/authService";
import { PERMISSIONS } from "../../../constants/permissionMapping";
import { getApiErrorMessage } from "../../../utils/errorHandler";
import { useEvaluationForm } from "./useEvaluationForm";
import {
  NO_EXPIRY_TEXT,
  isBlankHtml,
  toEditorHtml,
  buildCatalogPanel,
  downloadBlob,
  itemKeyOf,
  itemNameOf,
  toApiDate,
  validateDates,
  type CompetencyGroupBy,
} from "./utils";
import type { CompetencyViewProps } from "./CompetencyView";

const EMPTY_PROFILE: TechnicianCompetencyProfileDto = { qualification: null, experience: null, training: null };

const sortRows = (rows: TechnicianCompetencyDto[]) =>
  [...rows].sort(
    (a, b) =>
      a.specimenTypeName.localeCompare(b.specimenTypeName, "vi") ||
      a.indicatorName.localeCompare(b.indicatorName, "vi") ||
      a.testMethodName.localeCompare(b.testMethodName, "vi")
  );

const normalizeProfileField = (v: string | null) => (isBlankHtml(v) ? null : v!.trim());

const normalizeProfile = (p: TechnicianCompetencyProfileDto): TechnicianCompetencyProfileDto => ({
  qualification: normalizeProfileField(p.qualification),
  experience: normalizeProfileField(p.experience),
  training: normalizeProfileField(p.training),
});

/** Hồ sơ từ API → HTML cho rich text editor (dữ liệu cũ dạng text thường) */
const toEditorProfile = (p: TechnicianCompetencyProfileDto | null | undefined): TechnicianCompetencyProfileDto =>
  p
    ? { qualification: toEditorHtml(p.qualification), experience: toEditorHtml(p.experience), training: toEditorHtml(p.training) }
    : EMPTY_PROFILE;

/** State + handler cho tab Năng lực thử nghiệm (Container) */
export const useCompetencyTab = (userId: string): CompetencyViewProps => {
  const canManagePermission = authService.hasPermission(PERMISSIONS.TechnicianCompetencies.Manage);

  // ---------- Danh sách + hồ sơ ----------
  const [overview, setOverview] = useState<TechnicianCompetencyOverviewDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [profileDraft, setProfileDraft] = useState<TechnicianCompetencyProfileDto>(EMPTY_PROFILE);
  // Bỏ kết quả của lần tải cũ khi đổi nhân viên giữa chừng
  const requestSeq = useRef(0);

  const loadOverview = useCallback(async () => {
    const seq = ++requestSeq.current;
    setLoading(true);
    try {
      const data = await technicianCompetencyService.getOverview(userId);
      if (seq !== requestSeq.current) return;
      setOverview({ ...data, profile: toEditorProfile(data.profile) });
      setProfileDraft(toEditorProfile(data.profile));
    } catch (err) {
      if (seq === requestSeq.current) message.error(getApiErrorMessage(err, "Không tải được năng lực thử nghiệm"));
    } finally {
      if (seq === requestSeq.current) setLoading(false);
    }
  }, [userId]);

  useEffect(() => {
    void loadOverview();
  }, [loadOverview]);

  const rows = useMemo(() => sortRows(overview?.items ?? []), [overview]);
  const isTechnician = overview?.isTechnician ?? true;
  const canManage = canManagePermission && !!overview?.isTechnician;

  const savedProfile = overview?.profile ?? EMPTY_PROFILE;
  const profileDirty = useMemo(() => {
    const a = normalizeProfile(profileDraft);
    const b = normalizeProfile(savedProfile);
    return a.qualification !== b.qualification || a.experience !== b.experience || a.training !== b.training;
  }, [profileDraft, savedProfile]);

  const onProfileChange = useCallback((field: keyof TechnicianCompetencyProfileDto, value: string) => {
    setProfileDraft((p) => ({ ...p, [field]: value }));
  }, []);

  const onSaveProfile = useCallback(async () => {
    try {
      const saved = await technicianCompetencyService.updateProfile(userId, normalizeProfile(profileDraft));
      setOverview((o) => (o ? { ...o, profile: saved } : o));
      setProfileDraft(saved);
      message.success("Đã lưu hồ sơ năng lực chung.");
    } catch (err) {
      message.error(getApiErrorMessage(err, "Lưu hồ sơ năng lực chung thất bại"));
    }
  }, [userId, profileDraft]);

  // ---------- Tệp minh chứng ----------
  const onDownloadEvidence = useCallback(async (fileId: string, fileName: string) => {
    try {
      const blob = await technicianCompetencyService.downloadEvidence(fileId);
      downloadBlob(blob, fileName);
    } catch (err) {
      message.error(getApiErrorMessage(err, "Không tải được tệp minh chứng"));
    }
  }, []);

  // ---------- Thêm ủy quyền ----------
  const [addOpen, setAddOpen] = useState(false);
  const [catalog, setCatalog] = useState<CompetencyCatalogItemDto[]>([]);
  const [catalogLoading, setCatalogLoading] = useState(false);
  const [groupBy, setGroupBy] = useState<CompetencyGroupBy>("specimenType");
  const [activeGroupId, setActiveGroupId] = useState<string | null>(null);
  const [selectedKeys, setSelectedKeys] = useState<Set<string>>(() => new Set());
  const [addError, setAddError] = useState<string | null>(null);
  const clearAddError = useCallback(() => setAddError(null), []);
  const addForm = useEvaluationForm(clearAddError);
  const resetAddForm = addForm.reset;

  const onOpenAdd = useCallback(async () => {
    setAddOpen(true);
    setGroupBy("specimenType");
    setActiveGroupId(null);
    setSelectedKeys(new Set());
    setAddError(null);
    resetAddForm();
    setCatalog([]);
    setCatalogLoading(true);
    try {
      setCatalog(await technicianCompetencyService.getCatalog(userId));
    } catch (err) {
      message.error(getApiErrorMessage(err, "Không tải được danh sách chỉ tiêu, phương pháp"));
    } finally {
      setCatalogLoading(false);
    }
  }, [userId, resetAddForm]);

  const onCloseAdd = useCallback(() => setAddOpen(false), []);

  const onGroupByChange = useCallback((value: CompetencyGroupBy) => {
    setGroupBy(value);
    setActiveGroupId(null);
  }, []);

  const onToggleItem = useCallback((key: string) => {
    setSelectedKeys((prev) => {
      const next = new Set(prev);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
    setAddError(null);
  }, []);

  const catalogPanel = useMemo(
    () => buildCatalogPanel(catalog, groupBy, activeGroupId, selectedKeys),
    [catalog, groupBy, activeGroupId, selectedKeys]
  );

  const onToggleAllInGroup = useCallback(() => {
    const { freeKeys, allFreeSelected } = catalogPanel;
    setSelectedKeys((prev) => {
      const next = new Set(prev);
      freeKeys.forEach((k) => (allFreeSelected ? next.delete(k) : next.add(k)));
      return next;
    });
    setAddError(null);
  }, [catalogPanel]);

  const catalogByKey = useMemo(() => new Map(catalog.map((c) => [itemKeyOf(c), c])), [catalog]);
  const selectedItems = useMemo(
    () =>
      [...selectedKeys]
        .map((k) => catalogByKey.get(k))
        .filter((x): x is CompetencyCatalogItemDto => !!x)
        .map((x) => ({ key: itemKeyOf(x), label: itemNameOf(x) })),
    [selectedKeys, catalogByKey]
  );

  const onSaveAdd = useCallback(async () => {
    const items = [...selectedKeys].map((k) => catalogByKey.get(k)).filter((x): x is CompetencyCatalogItemDto => !!x);
    if (items.length === 0) {
      setAddError("Vui lòng chọn ít nhất 1 chỉ tiêu và phương pháp.");
      return;
    }
    const { evaluatedDate, expiryDate, evidence } = addForm.state;
    const dateError = validateDates(evaluatedDate, expiryDate);
    if (dateError) {
      setAddError(dateError);
      return;
    }
    try {
      const created = await technicianCompetencyService.createMany(userId, {
        items: items.map((x) => ({ specimenTypeId: x.specimenTypeId, indicatorId: x.indicatorId, testMethodId: x.testMethodId })),
        evaluatedDate: toApiDate(evaluatedDate)!,
        expiryDate: toApiDate(expiryDate),
        evidenceFileId: evidence?.fileId ?? null,
        evidenceFileName: evidence?.fileName ?? null,
      });
      message.success(`Đã thêm ${created.length} ủy quyền.`);
      setAddOpen(false);
      void loadOverview();
    } catch (err) {
      setAddError(getApiErrorMessage(err, "Lưu ủy quyền thất bại"));
    }
  }, [selectedKeys, catalogByKey, addForm.state, userId, loadOverview]);

  // ---------- Đánh giá lại ----------
  const [reevaluateRow, setReevaluateRow] = useState<TechnicianCompetencyDto | null>(null);
  const [reevaluateError, setReevaluateError] = useState<string | null>(null);
  const clearReevaluateError = useCallback(() => setReevaluateError(null), []);
  const reevaluateForm = useEvaluationForm(clearReevaluateError);
  const resetReevaluateForm = reevaluateForm.reset;

  const onOpenReevaluate = useCallback(
    (row: TechnicianCompetencyDto) => {
      setReevaluateRow(row);
      setReevaluateError(null);
      resetReevaluateForm(
        row.evidenceFileId ? { fileId: row.evidenceFileId, fileName: row.evidenceFileName ?? "Tệp minh chứng" } : null
      );
    },
    [resetReevaluateForm]
  );

  const onCloseReevaluate = useCallback(() => setReevaluateRow(null), []);

  const onSaveReevaluate = useCallback(async () => {
    if (!reevaluateRow) return;
    const { evaluatedDate, expiryDate, evidence } = reevaluateForm.state;
    const dateError = validateDates(evaluatedDate, expiryDate);
    if (dateError) {
      setReevaluateError(dateError);
      return;
    }
    try {
      const saved = await technicianCompetencyService.reevaluate(reevaluateRow.id, {
        evaluatedDate: toApiDate(evaluatedDate)!,
        expiryDate: toApiDate(expiryDate),
        evidenceFileId: evidence?.fileId ?? null,
        evidenceFileName: evidence?.fileName ?? null,
      });
      const expiryText = expiryDate ? `, hết hạn ${expiryDate.format("DD/MM/YYYY")}` : `, ${NO_EXPIRY_TEXT.toLowerCase()}`;
      message.success(`Đã lưu đánh giá lại ${saved.indicatorName} · ${saved.testMethodName}${expiryText}.`);
      setReevaluateRow(null);
      void loadOverview();
    } catch (err) {
      setReevaluateError(getApiErrorMessage(err, "Lưu đánh giá lại thất bại"));
    }
  }, [reevaluateRow, reevaluateForm.state, loadOverview]);

  // ---------- Thu hồi ----------
  const [revokeRow, setRevokeRow] = useState<TechnicianCompetencyDto | null>(null);
  const [revokeReason, setRevokeReason] = useState("");
  const [revokeError, setRevokeError] = useState<string | null>(null);

  const onOpenRevoke = useCallback((row: TechnicianCompetencyDto) => {
    setRevokeRow(row);
    setRevokeReason("");
    setRevokeError(null);
  }, []);

  const onCloseRevoke = useCallback(() => setRevokeRow(null), []);

  const onRevokeReasonChange = useCallback((value: string) => {
    setRevokeReason(value);
    setRevokeError(null);
  }, []);

  const onConfirmRevoke = useCallback(async () => {
    if (!revokeRow) return;
    const reason = revokeReason.trim();
    if (!reason) {
      setRevokeError("Vui lòng nhập lý do thu hồi.");
      return;
    }
    try {
      await technicianCompetencyService.revoke(revokeRow.id, reason);
      message.success(`Đã thu hồi ủy quyền ${revokeRow.indicatorName} · ${revokeRow.testMethodName}.`);
      setRevokeRow(null);
      void loadOverview();
    } catch (err) {
      setRevokeError(getApiErrorMessage(err, "Thu hồi ủy quyền thất bại"));
    }
  }, [revokeRow, revokeReason, loadOverview]);

  // ---------- Lịch sử ----------
  const [historyOpen, setHistoryOpen] = useState(false);
  const [historyRow, setHistoryRow] = useState<TechnicianCompetencyDto | null>(null);
  const [historyItems, setHistoryItems] = useState<TechnicianCompetencyHistoryDto[]>([]);
  const [historyLoading, setHistoryLoading] = useState(false);
  const historySeq = useRef(0);

  const loadHistory = useCallback(
    async (row: TechnicianCompetencyDto | null) => {
      const seq = ++historySeq.current;
      setHistoryRow(row);
      setHistoryItems([]);
      setHistoryLoading(true);
      try {
        const items = await technicianCompetencyService.getHistory(userId, row?.id);
        if (seq === historySeq.current) setHistoryItems(items);
      } catch (err) {
        if (seq === historySeq.current) message.error(getApiErrorMessage(err, "Không tải được lịch sử thay đổi"));
      } finally {
        if (seq === historySeq.current) setHistoryLoading(false);
      }
    },
    [userId]
  );

  const onOpenHistory = useCallback(
    (row: TechnicianCompetencyDto | null) => {
      setHistoryOpen(true);
      void loadHistory(row);
    },
    [loadHistory]
  );

  const onShowAllHistory = useCallback(() => void loadHistory(null), [loadHistory]);
  const onCloseHistory = useCallback(() => setHistoryOpen(false), []);

  return {
    loading,
    isTechnician,
    canManage,
    rows,
    onOpenAdd,
    onOpenReevaluate,
    onOpenRevoke,
    onOpenHistory,
    onDownloadEvidence,

    profile: profileDraft,
    profileDirty,
    onProfileChange,
    onSaveProfile,

    add: {
      open: addOpen,
      catalogLoading,
      catalogEmpty: !catalogLoading && catalog.length === 0,
      groupBy,
      panel: catalogPanel,
      selectedItems,
      form: addForm.state,
      formHandlers: addForm.handlers,
      error: addError,
      onGroupByChange,
      onSelectGroup: setActiveGroupId,
      onToggleItem,
      onToggleAllInGroup,
      onClose: onCloseAdd,
      onSave: onSaveAdd,
    },

    reevaluate: {
      row: reevaluateRow,
      form: reevaluateForm.state,
      formHandlers: reevaluateForm.handlers,
      error: reevaluateError,
      onClose: onCloseReevaluate,
      onSave: onSaveReevaluate,
    },

    revoke: {
      row: revokeRow,
      reason: revokeReason,
      error: revokeError,
      onReasonChange: onRevokeReasonChange,
      onClose: onCloseRevoke,
      onConfirm: onConfirmRevoke,
    },

    history: {
      open: historyOpen,
      row: historyRow,
      items: historyItems,
      loading: historyLoading,
      onShowAll: onShowAllHistory,
      onClose: onCloseHistory,
      onDownloadEvidence,
    },
  };
};
