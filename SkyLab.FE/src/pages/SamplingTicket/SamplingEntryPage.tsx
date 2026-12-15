import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { App, Button, Card, Result, Spin } from "antd";
import dayjs, { Dayjs } from "dayjs";
import { useNavigate, useParams } from "react-router-dom";
import { PATH_ROUTES } from "../../constants/routes";
import { usePageTitleOverride } from "../../hooks/usePageTitle";
import { MOBILE_QUERY, RAIL_QUERY, useMediaQuery } from "../../hooks/useNavLayout";
import { specimenTypeService } from "../../services/masterDataService";
import { samplingTicketService } from "../../services/samplingTicketService";
import { ConfirmSamplingItemInput, SamplingTicketDto, SamplingTicketStatus } from "../../types/samplingTicket";
import "./SamplingTicket.css";
import SamplingEntryDesktop from "./SamplingEntry/SamplingEntryDesktop";
import SamplingEntryTouch from "./SamplingEntry/SamplingEntryTouch";
import {
  EntryMode,
  PickerFilter,
  SampleDraft,
  SpecimenTypeOption,
  TouchScreen,
  draftFromItem,
  emptyDraft,
  isDraftValid,
} from "./SamplingEntry/utils";
import { TOUCH_TABLET_QUERY, apiErrorMessage, getSamplingPermissions, toApiDateTime } from "./shared/utils";

/** Phiếu nhiều mẫu: chỉ mở sẵn mẫu đầu tiên chưa lấy */
const OPEN_ALL_LIMIT = 10;

const toInput = (itemId: string, d: SampleDraft): ConfirmSamplingItemInput => ({
  itemId,
  specimenTypeId: d.specimenTypeId,
  quantity: d.quantity.trim(),
  condition: d.condition.trim(),
  takenSampleCount: d.takenSampleCount,
  // Ghi ngược vào mẫu của PTN: chuỗi rỗng = xoá giá trị cũ
  orchardCode: d.orchardCode.trim(),
  packingHouseCode: d.packingHouseCode.trim(),
  truckPlateNumber: d.truckPlateNumber.trim(),
  trailerNumber: d.trailerNumber.trim(),
  containerNumber: d.containerNumber.trim(),
  images: d.images,
});

/** Câu thông báo do BA chốt khi lưu chung nhiều mẫu */
const BULK_OVERWRITE_CONFIRM =
  "Thông tin của các mẫu sẽ bị thay đổi cho toàn bộ mẫu đã chọn nếu bạn thay đổi thông tin. Bạn có chắc chắn muốn thay đổi thông tin?";

const SamplingEntryPage: React.FC = () => {
  const { id = "" } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { message, modal } = App.useApp();
  const isMobile = useMediaQuery(MOBILE_QUERY);
  const isRail = useMediaQuery(RAIL_QUERY);
  const isTouchTablet = useMediaQuery(TOUCH_TABLET_QUERY);
  const isTablet = !isMobile && (isRail || isTouchTablet);
  const touch = isMobile || isTablet;
  const perms = useMemo(getSamplingPermissions, []);

  const [ticket, setTicket] = useState<SamplingTicketDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [specimenTypesRaw, setSpecimenTypesRaw] = useState<SpecimenTypeOption[]>([]);
  const [drafts, setDrafts] = useState<Record<string, SampleDraft>>({});
  const draftsRef = useRef(drafts);
  draftsRef.current = drafts;

  // desktop
  const [takenAt, setTakenAt] = useState<Dayjs | null>(null);
  const [mode, setMode] = useState<EntryMode>("one");
  const [openKeys, setOpenKeys] = useState<string[]>([]);
  // nhập nhiều
  const [bulkSelected, setBulkSelected] = useState<string[]>([]);
  const [bulkDraft, setBulkDraft] = useState<SampleDraft>(emptyDraft);
  const [bulkSelectionError, setBulkSelectionError] = useState(false);
  const bulkRef = useRef({ selected: bulkSelected, draft: bulkDraft });
  bulkRef.current = { selected: bulkSelected, draft: bulkDraft };
  // mobile / iPad
  const [screen, setScreen] = useState<TouchScreen>("sample");
  const [currentId, setCurrentId] = useState<string>();
  const [pickerOpen, setPickerOpen] = useState(false);
  const [pickerFilter, setPickerFilter] = useState<PickerFilter>("all");
  const [pickerSearch, setPickerSearch] = useState("");

  usePageTitleOverride(ticket ? `Nhập lấy mẫu ${ticket.ticketNumber}` : null);

  /** Nhận phiếu mới từ server: mẫu đã lấy lấy theo server, mẫu chưa lấy giữ nội dung đang nhập */
  const applyTicket = useCallback((t: SamplingTicketDto) => {
    setTicket(t);
    setDrafts((prev) => {
      const next: Record<string, SampleDraft> = {};
      for (const it of t.items) {
        next[it.id] = !it.isTaken && prev[it.id] ? prev[it.id] : draftFromItem(it);
      }
      return next;
    });
    const pending = new Set(t.items.filter((i) => !i.isTaken).map((i) => i.id));
    setBulkSelected((prev) => prev.filter((x) => pending.has(x)));
  }, []);

  /** Thao tác lỗi (vd: phiếu vừa bị đổi trạng thái ở nơi khác) → tải lại phiếu, giữ nội dung đang nhập */
  const refreshSilently = useCallback(() => {
    samplingTicketService
      .get(id)
      .then(applyTicket)
      .catch(() => undefined);
  }, [id, applyTicket]);

  useEffect(() => {
    if (!id) return;
    let cancelled = false;
    setLoading(true);
    samplingTicketService
      .get(id)
      .then((t) => {
        if (cancelled) return;
        applyTicket(t);
        const pending = t.items.filter((i) => !i.isTaken);
        setOpenKeys(pending.length > OPEN_ALL_LIMIT ? pending.slice(0, 1).map((i) => i.id) : pending.map((i) => i.id));
        setCurrentId((pending[0] ?? t.items[0])?.id);
      })
      .catch((err) => {
        if (!cancelled) message.error(apiErrorMessage(err, "Không tải được phiếu lấy mẫu"));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [id, applyTicket, message]);

  useEffect(() => {
    specimenTypeService
      .getActive()
      .then((res) => setSpecimenTypesRaw(res.items.map((s) => ({ value: s.id, label: s.name }))))
      .catch(() => message.error("Không tải được danh mục nền mẫu"));
  }, [message]);

  /** Thêm nền mẫu đang gắn với mẫu nhưng đã ngừng dùng, để ô chọn vẫn hiện đúng tên */
  const specimenTypes = useMemo(() => {
    const known = new Set(specimenTypesRaw.map((o) => o.value));
    const extra: SpecimenTypeOption[] = [];
    for (const it of ticket?.items ?? []) {
      if (it.specimenTypeId && !known.has(it.specimenTypeId)) {
        known.add(it.specimenTypeId);
        extra.push({ value: it.specimenTypeId, label: it.specimenTypeName || it.specimenTypeId });
      }
    }
    return [...specimenTypesRaw, ...extra];
  }, [specimenTypesRaw, ticket?.items]);

  const approved =
    ticket?.status === SamplingTicketStatus.NotSampled || ticket?.status === SamplingTicketStatus.Sampled;
  const canEdit = perms.canSample && approved;
  const pendingItems = useMemo(() => ticket?.items.filter((i) => !i.isTaken) ?? [], [ticket?.items]);

  const currentTakenAt = useCallback(
    () => {
      const now = dayjs();
      // desktop chọn tay: không gửi thời điểm ở tương lai (BE cũng chặn)
      return toApiDateTime(touch || !takenAt || takenAt.isAfter(now) ? now : takenAt);
    },
    [touch, takenAt]
  );

  /** Sau khi lưu trên mobile: sang mẫu chưa lấy kế tiếp, hết thì sang màn hoàn tất */
  const goNextPending = useCallback((t: SamplingTicketDto, fromId: string) => {
    const idx = t.items.findIndex((i) => i.id === fromId);
    const ordered = [...t.items.slice(idx + 1), ...t.items.slice(0, idx + 1)];
    const next = ordered.find((i) => !i.isTaken);
    if (next) {
      setCurrentId(next.id);
      window.scrollTo({ top: 0, behavior: "smooth" });
    } else {
      setScreen("finish");
    }
  }, []);

  const handleDraftChange = useCallback((itemId: string, patch: Partial<SampleDraft>) => {
    setDrafts((prev) => ({ ...prev, [itemId]: { ...prev[itemId], ...patch } }));
  }, []);

  const handleConfirm = useCallback(
    async (itemId: string) => {
      const d = draftsRef.current[itemId];
      if (!d) return;
      if (d.uploading) {
        message.warning("Đang tải ảnh lên, vui lòng đợi");
        return;
      }
      if (!isDraftValid(d)) {
        setDrafts((prev) => ({ ...prev, [itemId]: { ...prev[itemId], tried: true } }));
        message.warning("Vui lòng nhập đủ thông tin và tối thiểu 1 hình ảnh");
        return;
      }
      try {
        const t = await samplingTicketService.confirmItems(id, {
          takenAt: currentTakenAt(),
          items: [toInput(itemId, d)],
        });
        applyTicket(t);
        const code = t.items.find((i) => i.id === itemId)?.sampleCode ?? "";
        message.success(`Đã xác nhận lấy mẫu ${code}`);
        if (touch) {
          goNextPending(t, itemId);
        } else {
          // đóng mẫu vừa xong, mở mẫu chưa lấy kế tiếp
          const idx = t.items.findIndex((i) => i.id === itemId);
          const next = [...t.items.slice(idx + 1), ...t.items.slice(0, idx)].find((i) => !i.isTaken);
          setOpenKeys((prev) => {
            const keys = prev.filter((k) => k !== itemId);
            return next && !keys.includes(next.id) ? [...keys, next.id] : keys;
          });
        }
      } catch (err) {
        message.error(apiErrorMessage(err, "Xác nhận lấy mẫu thất bại"));
        refreshSilently();
      }
    },
    [id, applyTicket, currentTakenAt, goNextPending, message, touch, refreshSilently]
  );

  const handleRevert = useCallback(
    async (itemId: string) => {
      try {
        const t = await samplingTicketService.revertItem(id, itemId);
        applyTicket(t);
        setOpenKeys((prev) => (prev.includes(itemId) ? prev : [...prev, itemId]));
        message.info("Đã mở lại mẫu để sửa, xác nhận lại sau khi chỉnh");
      } catch (err) {
        message.error(apiErrorMessage(err, "Không mở lại được mẫu"));
        refreshSilently();
      }
    },
    [id, applyTicket, message, refreshSilently]
  );

  const handleBulkApply = useCallback(async () => {
    const { selected, draft } = bulkRef.current;
    if (selected.length === 0) {
      setBulkSelectionError(true);
      message.warning("Chọn ít nhất 1 mẫu");
      return;
    }
    if (draft.uploading) {
      message.warning("Đang tải ảnh lên, vui lòng đợi");
      return;
    }
    if (!isDraftValid(draft)) {
      setBulkDraft((d) => ({ ...d, tried: true }));
      message.warning("Vui lòng nhập đủ thông tin và tối thiểu 1 hình ảnh");
      return;
    }
    // Thông tin nhập chung ghi đè toàn bộ mẫu đã chọn → hỏi lại trước khi lưu (nút Lưu vẫn loading tới khi đóng hộp thoại)
    const agreed = await new Promise<boolean>((resolve) => {
      modal.confirm({
        title: "Ghi đè thông tin mẫu",
        content: BULK_OVERWRITE_CONFIRM,
        okText: "Đồng ý",
        cancelText: "Huỷ",
        onOk: () => resolve(true),
        onCancel: () => resolve(false),
      });
    });
    if (!agreed) return;
    try {
      const t = await samplingTicketService.confirmItems(id, {
        takenAt: currentTakenAt(),
        items: selected.map((itemId) => toInput(itemId, draft)),
      });
      applyTicket(t);
      setBulkDraft(emptyDraft());
      setBulkSelected([]);
      setBulkSelectionError(false);
      message.success(`Đã xác nhận lấy ${selected.length} mẫu`);
      if (touch) {
        const next = t.items.find((i) => !i.isTaken);
        if (next) {
          setCurrentId(next.id);
          setScreen("sample");
        } else {
          setScreen("finish");
        }
      }
    } catch (err) {
      message.error(apiErrorMessage(err, "Xác nhận lấy mẫu thất bại"));
      refreshSilently();
    }
  }, [id, applyTicket, currentTakenAt, message, modal, touch, refreshSilently]);

  const handleComplete = useCallback(async () => {
    try {
      await samplingTicketService.complete(id);
      message.success("Đã hoàn tất phiếu lấy mẫu");
      navigate(PATH_ROUTES.samplingTickets.detail(id), { replace: true });
    } catch (err) {
      message.error(apiErrorMessage(err, "Hoàn tất phiếu thất bại"));
      refreshSilently();
    }
  }, [id, message, navigate, refreshSilently]);

  const handleBulkToggle = useCallback((itemId: string) => {
    setBulkSelected((prev) => (prev.includes(itemId) ? prev.filter((x) => x !== itemId) : [...prev, itemId]));
  }, []);

  const handleBulkSelectAllPending = useCallback(() => {
    setBulkSelected((prev) => (prev.length === pendingItems.length ? [] : pendingItems.map((i) => i.id)));
  }, [pendingItems]);

  const handleScreenChange = useCallback((s: TouchScreen) => {
    setScreen(s);
    if (s === "select") {
      setPickerFilter("todo");
      setPickerSearch("");
    }
    window.scrollTo({ top: 0 });
  }, []);

  const step = useCallback(
    (dir: 1 | -1) => {
      if (!ticket) return;
      const idx = ticket.items.findIndex((i) => i.id === currentId);
      const next = ticket.items[idx + dir];
      if (next) {
        setCurrentId(next.id);
        window.scrollTo({ top: 0, behavior: "smooth" });
      }
    },
    [ticket, currentId]
  );

  const handlePick = useCallback((itemId: string) => {
    setCurrentId(itemId);
    setPickerOpen(false);
    window.scrollTo({ top: 0 });
  }, []);

  const handleBack = useCallback(() => navigate(PATH_ROUTES.samplingTickets.detail(id)), [id, navigate]);

  if (!ticket) {
    return (
      <Spin spinning={loading}>
        <Card style={{ minHeight: 240 }}>
          {!loading && (
            <Result
              status="404"
              title="Không tìm thấy phiếu lấy mẫu"
              extra={<Button onClick={() => navigate(PATH_ROUTES.samplingTickets.index)}>Về danh sách</Button>}
            />
          )}
        </Card>
      </Spin>
    );
  }

  if (touch) {
    return (
      <SamplingEntryTouch
        ticket={ticket}
        isTablet={isTablet}
        canEdit={canEdit}
        specimenTypes={specimenTypes}
        drafts={drafts}
        screen={screen}
        currentId={currentId}
        pickerOpen={pickerOpen}
        pickerFilter={pickerFilter}
        pickerSearch={pickerSearch}
        bulkSelected={bulkSelected}
        bulkDraft={bulkDraft}
        onBack={handleBack}
        onScreenChange={handleScreenChange}
        onPick={handlePick}
        onPrev={() => step(-1)}
        onNext={() => step(1)}
        onPickerOpenChange={setPickerOpen}
        onPickerFilterChange={setPickerFilter}
        onPickerSearchChange={setPickerSearch}
        onDraftChange={handleDraftChange}
        onConfirm={handleConfirm}
        onRevert={handleRevert}
        onBulkToggle={handleBulkToggle}
        onBulkSelectAllPending={handleBulkSelectAllPending}
        onBulkDraftChange={(patch) => setBulkDraft((d) => ({ ...d, ...patch }))}
        onBulkApply={handleBulkApply}
        onComplete={handleComplete}
      />
    );
  }

  return (
    <Spin spinning={loading}>
      <SamplingEntryDesktop
        ticket={ticket}
        canEdit={canEdit}
        specimenTypes={specimenTypes}
        drafts={drafts}
        takenAt={takenAt}
        mode={mode}
        openKeys={openKeys}
        pendingItems={pendingItems}
        bulkSelected={bulkSelected}
        bulkDraft={bulkDraft}
        bulkSelectionError={bulkSelectionError}
        onBack={handleBack}
        onTakenAtChange={setTakenAt}
        onModeChange={setMode}
        onOpenKeysChange={setOpenKeys}
        onDraftChange={handleDraftChange}
        onConfirm={handleConfirm}
        onRevert={handleRevert}
        onBulkSelectionChange={setBulkSelected}
        onBulkDraftChange={(patch) => setBulkDraft((d) => ({ ...d, ...patch }))}
        onBulkApply={handleBulkApply}
      />
    </Spin>
  );
};

export default SamplingEntryPage;
