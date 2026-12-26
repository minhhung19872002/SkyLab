import {
  forwardRef,
  useCallback,
  useDeferredValue,
  useEffect,
  useImperativeHandle,
  useMemo,
  useState,
} from "react";
import { Modal, message } from "antd";
import type { UploadFile } from "antd/es/upload/interface";
import { useForm } from "react-hook-form";
import { useNavigate } from "react-router-dom";
import {
  serviceCatalogService,
  type ServiceCatalogItemDto,
  type ServiceGroupDto,
  type ServiceImportPreviewDto,
  type ServiceImportRowInput,
} from "../../../services/serviceCatalogService";
import { downloadBlobAsFile } from "../../../services/importService";
import { authService } from "../../../services/authService";
import { PERMISSIONS } from "../../../constants/permissionMapping";
import { getApiErrorMessage } from "../../../utils/errorHandler";
import { useLeaveConfirm } from "../../../hooks";
import ServiceCatalogView from "./ServiceCatalog/ServiceCatalogView";
import type { ServiceCellAction } from "./ServiceCatalog/ServiceCellContextMenu";
import type { ServiceGroupAction } from "./ServiceCatalog/ServiceGroupCard";
import {
  ALL_SPECIMEN_NAME,
  applyAssign,
  applyPriceToEdits,
  applyQuickFilter,
  buildGroupOptions,
  buildMethodOptions,
  buildServiceGroups,
  buildSpecimenOptions,
  cardGroupIdOf,
  cardGroupNameOf,
  filterServices,
  findEmptyGroups,
  groupIdsOf,
  groupKeyOf,
  formatPrice,
  hasSubcontract,
  isPendingPrice,
  isSelectableService,
  isSubRow,
  followParentRows,
  markSubRows,
  NO_GROUP_KEY,
  NO_GROUP_NAME,
  otherGroupNamesOf,
  parseServiceImportFile,
  SAVE_PRICE_CONCURRENCY,
  SERVICE_IMPORT_TEMPLATE_NAME,
  serviceExportFileName,
  settleWithConcurrency,
  specimenKeyOf,
  stripCardGroup,
  subRowIdsInCard,
  type AssignServiceFormData,
  type AssignTarget,
  type FoldState,
  type ServiceGroupCard as GroupCardData,
  type ServiceOpenLevel,
  type ServiceQuickFilter,
} from "./ServiceCatalog/utils";
import { buildServiceDeclareUrl } from "../ServiceDeclare/ServiceDeclare/utils";
import AssignServiceModal from "./ServiceCatalog/AssignServiceModal";
import ImportServicesModal from "./ServiceCatalog/ImportServicesModal";
import PriceHistoryModal from "./PriceHistoryModal";

/** Các nút trên header "Ngân hàng dữ liệu" gọi vào */
export interface ServiceCatalogActions {
  openBuilder: () => void;
  exportExcel: () => Promise<void>;
  openImport: () => void;
  /** Còn đơn giá chưa lưu → hỏi xác nhận rồi mới chạy `proceed` (vd: đổi danh mục trên sidebar) */
  confirmDiscard: (proceed: () => void) => void;
}

const discardConfirmText = (count: number) => ({
  title: "Bỏ các đơn giá chưa lưu?",
  content: `Có ${count} đơn giá đã sửa nhưng chưa lưu. Rời trang sẽ mất các thay đổi này.`,
});

const EMPTY_EDITS: ReadonlyMap<string, number> = new Map();
const EMPTY_SELECTION: ReadonlySet<string> = new Set();

const EMPTY_SERVICE_IMPORT_PREVIEW: ServiceImportPreviewDto = {
  rows: [],
  createCount: 0,
  updateCount: 0,
  addGroupCount: 0,
  removeGroupCount: 0,
  sameCount: 0,
  deleteCount: 0,
  skipCount: 0,
  errorCount: 0,
  newServiceGroupNames: [],
  emptiedServiceGroupNames: [],
};

/** Container L2 — Dịch vụ & Bảng giá (Dịch vụ = nhóm chỉ tiêu ▸ Nền mẫu ▸ Chỉ tiêu & giá) */
const ServiceCatalogPage = forwardRef<ServiceCatalogActions>(function ServiceCatalogPage(_props, ref) {
  const [rawServices, setServices] = useState<ServiceCatalogItemDto[]>([]);
  // Dòng chỉ tiêu phụ có dòng cha cùng PP + nền mẫu → gắn parentRowId (hiện dạng cây dưới cha, không nhập giá)
  const services = useMemo(() => markSubRows(rawServices), [rawServices]);
  // Mọi "Tên dịch vụ" (kể cả chưa có dòng nào) — cho thẻ rỗng + Select chuyển dịch vụ
  const [groups, setGroups] = useState<ServiceGroupDto[]>([]);
  const [loading, setLoading] = useState(false);

  const [keyword, setKeyword] = useState("");
  // Gõ tìm kiếm không chặn ô nhập: danh sách lọc lại ở mức ưu tiên thấp
  const deferredKeyword = useDeferredValue(keyword);
  const [testMethodId, setTestMethodId] = useState<string | undefined>();
  const [specimenKey, setSpecimenKey] = useState<string | undefined>();
  const [quickFilter, setQuickFilter] = useState<ServiceQuickFilter>("all");

  const [level, setLevel] = useState<ServiceOpenLevel>("indicator");
  const [dense, setDense] = useState(false);
  const [fold, setFold] = useState<FoldState>({});

  // Giá đã sửa chưa lưu (serviceId → giá mới); id ô đang sửa — giá đang gõ nằm trong ô (local state)
  const [edits, setEdits] = useState<ReadonlyMap<string, number>>(EMPTY_EDITS);
  const [editingId, setEditingId] = useState<string | null>(null);
  // Dòng đang tích để áp cùng giá (serviceId). Dòng bị lọc ẩn không tính — xem selectedVisible
  const [selected, setSelected] = useState<ReadonlySet<string>>(EMPTY_SELECTION);

  // Nhập Excel Template_BangGiaDichVu (A / U / D)
  const [svcImportOpen, setSvcImportOpen] = useState(false);
  const [svcImportFileList, setSvcImportFileList] = useState<UploadFile[]>([]);
  const [svcImportParsing, setSvcImportParsing] = useState(false);
  const [svcImportPreview, setSvcImportPreview] = useState<ServiceImportPreviewDto | null>(null);
  const [svcImportRows, setSvcImportRows] = useState<ServiceImportRowInput[]>([]);
  const [historyService, setHistoryService] = useState<ServiceCatalogItemDto | null>(null);
  const [assignTarget, setAssignTarget] = useState<AssignTarget | null>(null);
  const [assignSaving, setAssignSaving] = useState(false);
  const assignForm = useForm<AssignServiceFormData>({
    defaultValues: { serviceGroupKey: NO_GROUP_KEY, subcontract: "keep" },
  });

  const navigate = useNavigate();
  const canCreate = authService.hasPermission(PERMISSIONS.MasterData.Create);
  const canEdit = authService.hasPermission(PERMISSIONS.MasterData.Edit);
  const canDelete = authService.hasPermission(PERMISSIONS.MasterData.Delete);

  const loadServices = useCallback(async () => {
    setLoading(true);
    try {
      setServices(await serviceCatalogService.getList());
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không tải được danh sách dịch vụ"));
    } finally {
      setLoading(false);
    }
  }, []);

  const loadGroups = useCallback(async () => {
    try {
      setGroups(await serviceCatalogService.getServiceGroups());
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không tải được danh sách tên dịch vụ"));
    }
  }, []);

  useEffect(() => {
    loadServices();
    loadGroups();
  }, [loadServices, loadGroups]);

  // ===== Nhập Excel "Khai báo dịch vụ & bảng giá" =====
  // Giống các tab Danh mục khác: chọn file → "Xem trước" → "Xác nhận Import"
  /** "Chọn file khác" — quay lại bước chọn file */
  const resetServiceImport = useCallback(() => {
    setSvcImportPreview(null);
    setSvcImportRows([]);
    setSvcImportFileList([]);
  }, []);

  const openServiceImport = useCallback(() => {
    resetServiceImport();
    setSvcImportOpen(true);
  }, [resetServiceImport]);

  const closeServiceImport = useCallback(() => {
    setSvcImportOpen(false);
    resetServiceImport();
  }, [resetServiceImport]);

  const handleServiceImportFileListChange = useCallback((fileList: UploadFile[]) => {
    setSvcImportFileList(fileList);
    setSvcImportPreview(null);
    setSvcImportRows([]);
  }, []);

  const handlePreviewServiceImport = useCallback(async () => {
    const file = svcImportFileList[0]?.originFileObj;
    if (!file) {
      message.warning("Vui lòng chọn file Excel");
      return;
    }
    setSvcImportParsing(true);
    setSvcImportPreview(null);
    setSvcImportRows([]);
    let rowsInFile: ServiceImportRowInput[];
    try {
      rowsInFile = await parseServiceImportFile(file);
    } catch (error) {
      const reason = error instanceof Error && error.message ? error.message : "";
      setSvcImportPreview({
        ...EMPTY_SERVICE_IMPORT_PREVIEW,
        fileError: reason || "Không đọc được file — hãy chọn file .xlsx theo file mẫu",
      });
      setSvcImportParsing(false);
      return;
    }
    try {
      setSvcImportRows(rowsInFile);
      setSvcImportPreview(await serviceCatalogService.previewImport(rowsInFile));
    } catch (error) {
      setSvcImportPreview({
        ...EMPTY_SERVICE_IMPORT_PREVIEW,
        fileError: getApiErrorMessage(error, "Không kiểm tra được file"),
      });
    } finally {
      setSvcImportParsing(false);
    }
  }, [svcImportFileList]);

  const handleConfirmServiceImport = useCallback(async () => {
    if (!svcImportRows.length) return;
    try {
      const r = await serviceCatalogService.importServices(svcImportRows);
      closeServiceImport();
      const parts = [
        r.createdCount && `thêm ${r.createdCount}`,
        r.updatedCount && `cập nhật ${r.updatedCount}`,
        r.addedGroupCount && `thêm tên dịch vụ cho ${r.addedGroupCount} bộ`,
        r.removedGroupCount && `gỡ tên dịch vụ khỏi ${r.removedGroupCount} bộ`,
        r.deletedCount && `xóa ${r.deletedCount}`,
        r.newServiceGroupCount && `tạo ${r.newServiceGroupCount} tên dịch vụ mới`,
      ].filter(Boolean);
      message.success(`Đã nhập: ${parts.join(", ") || "không có thay đổi"}`);
      await Promise.all([loadServices(), loadGroups()]);
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không nhập được file"));
    }
  }, [svcImportRows, closeServiceImport, loadServices, loadGroups]);

  const downloadServiceImportTemplate = useCallback(async () => {
    try {
      const blob = await serviceCatalogService.downloadImportTemplate();
      downloadBlobAsFile(blob, SERVICE_IMPORT_TEMPLATE_NAME);
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không tải được file mẫu"));
    }
  }, []);

  // Còn giá chưa lưu: chuyển trang trong app (menu, nút Tạo dịch vụ / + Thêm) → hỏi; đóng tab / F5 → trình duyệt hỏi
  useLeaveConfirm(edits.size > 0, discardConfirmText(edits.size));

  const serviceById = useMemo(() => new Map(services.map((s) => [s.id, s])), [services]);
  // Số trong ô lọc PP / nền mẫu: không đếm dòng chỉ tiêu phụ đi theo cha
  const mainServices = useMemo(() => services.filter((s) => !isSubRow(s)), [services]);
  const methodOptions = useMemo(() => buildMethodOptions(mainServices), [mainServices]);
  const specimenOptions = useMemo(() => buildSpecimenOptions(mainServices), [mainServices]);

  // Dòng chỉ tiêu phụ luôn đi cùng dòng cha: khớp tìm → hiện cả cha; cha hiện → hiện mọi con
  const baseFiltered = useMemo(
    () => followParentRows(filterServices(services, { keyword: deferredKeyword, testMethodId, specimenKey }), services),
    [services, deferredKeyword, testMethodId, specimenKey]
  );
  const pendingCount = useMemo(() => baseFiltered.filter((s) => isPendingPrice(s, edits)).length, [baseFiltered, edits]);
  const subcontractCount = useMemo(() => baseFiltered.filter(hasSubcontract).length, [baseFiltered]);
  const visibleServices = useMemo(
    () => followParentRows(applyQuickFilter(baseFiltered, quickFilter, edits), services),
    [baseFiltered, quickFilter, edits, services]
  );

  // Xuất Excel: dịch vụ đang hiển thị (theo bộ lọc) đổ vào Template_BangGiaDichVu — sửa rồi Nhập Excel lại được
  const exportExcel = useCallback(async () => {
    if (visibleServices.length === 0) {
      message.info("Không có dịch vụ để xuất");
      return;
    }
    try {
      const blob = await serviceCatalogService.exportExcel(visibleServices.map((s) => s.id));
      downloadBlobAsFile(blob, serviceExportFileName());
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không xuất được file Excel"));
    }
  }, [visibleServices]);

  const emptyGroups = useMemo(
    () => findEmptyGroups(groups, services, { keyword: deferredKeyword, testMethodId, specimenKey, quickFilter }),
    [groups, services, deferredKeyword, testMethodId, specimenKey, quickFilter]
  );
  const cards = useMemo(
    () => buildServiceGroups(visibleServices, edits, emptyGroups),
    [visibleServices, edits, emptyGroups]
  );
  const groupOptions = useMemo(() => buildGroupOptions(groups), [groups]);
  const specimenCount = useMemo(
    () => new Set(visibleServices.map((s) => specimenKeyOf(s.specimenTypeId))).size,
    [visibleServices]
  );
  const indicatorCount = useMemo(
    () => new Set(visibleServices.filter((s) => !isSubRow(s)).map((s) => s.indicatorId)).size,
    [visibleServices]
  );

  // "Chọn tất cả" = mọi dòng đang dùng khớp bộ lọc, kể cả dòng trong nhóm đang gập
  const selectableServices = useMemo(
    () => (canEdit ? visibleServices.filter(isSelectableService) : []),
    [canEdit, visibleServices]
  );
  // Chỉ tính dòng còn khớp bộ lọc: đổi bộ lọc thì dòng đã tích bị ẩn không bị áp giá
  const selectedVisible = useMemo(() => {
    if (selected.size === 0) return EMPTY_SELECTION;
    const visibleIds = selectableServices.filter((s) => selected.has(s.id)).map((s) => s.id);
    return visibleIds.length === selected.size ? selected : new Set(visibleIds);
  }, [selected, selectableServices]);

  const hasFilter = keyword.trim() !== "" || !!testMethodId || !!specimenKey || quickFilter !== "all";
  const clearFilter = useCallback(() => {
    setKeyword("");
    setTestMethodId(undefined);
    setSpecimenKey(undefined);
    setQuickFilter("all");
  }, []);

  // Đổi "Mở đến" → bỏ các lần gập/mở tay, áp lại theo cấp mới
  const handleLevelChange = useCallback((next: ServiceOpenLevel) => {
    setLevel(next);
    setFold({});
  }, []);
  const handleToggleFold = useCallback(
    (foldKey: string, open: boolean) => setFold((prev) => ({ ...prev, [foldKey]: open })),
    []
  );

  const replaceService = useCallback((updated: ServiceCatalogItemDto) => {
    // Dòng lấy từ thẻ tên phụ mang cardGroupId (chỉ để hiển thị) → bỏ trước khi lưu vào state
    const clean = stripCardGroup(updated);
    setServices((prev) => prev.map((s) => (s.id === clean.id ? clean : s)));
  }, []);

  // serviceGroupId: "+ Thêm" trên thẻ dịch vụ → phiếu điền sẵn tên dịch vụ đó
  const openBuilder = useCallback(
    (serviceGroupId?: string | null) =>
      navigate(
        buildServiceDeclareUrl({
          ...(testMethodId ? { testMethodId } : {}),
          ...(serviceGroupId ? { serviceGroupId } : {}),
        })
      ),
    [navigate, testMethodId]
  );

  // Đổi danh mục trên sidebar không qua router → useLeaveConfirm không chặn được, cha gọi hàm này
  const confirmDiscard = useCallback(
    (proceed: () => void) => {
      if (edits.size === 0) {
        proceed();
        return;
      }
      Modal.confirm({
        ...discardConfirmText(edits.size),
        okText: "Bỏ thay đổi",
        okButtonProps: { danger: true },
        cancelText: "Ở lại",
        centered: true,
        onOk: proceed,
      });
    },
    [edits.size]
  );

  // BA 02/12: bỏ nút "Thêm nhóm dịch vụ" — tạo dịch vụ mới bằng "Tạo dịch vụ" (bước ① gõ tên mới) hoặc Nhập Excel
  useImperativeHandle(
    ref,
    () => ({
      openBuilder,
      exportExcel,
      openImport: openServiceImport,
      confirmDiscard,
    }),
    [openBuilder, exportExcel, openServiceImport, confirmDiscard]
  );

  const handleStartEdit = useCallback((serviceId: string) => setEditingId(serviceId), []);
  const handleEditCancel = useCallback(() => setEditingId(null), []);

  // Ghi nhận giá vào bản nháp (chưa gọi API); trùng giá gốc / xoá trống = bỏ sửa
  const handleEditCommit = useCallback((service: ServiceCatalogItemDto, value: number | null) => {
    setEditingId(null);
    setEdits((prev) => {
      const unchanged = value == null || value === (service.priceAtDate ?? null);
      if (unchanged && !prev.has(service.id)) return prev;
      if (!unchanged && prev.get(service.id) === value) return prev;
      const next = new Map(prev);
      if (unchanged) next.delete(service.id);
      else next.set(service.id, value);
      return next;
    });
  }, []);

  const handleCancelEdits = useCallback(() => {
    setEditingId(null);
    setEdits(EMPTY_EDITS);
  }, []);

  // Tích / bỏ tích 1 dòng hoặc cả nền mẫu
  const handleToggleSelect = useCallback((serviceIds: readonly string[], checked: boolean) => {
    setSelected((prev) => {
      const next = new Set(prev);
      serviceIds.forEach((id) => (checked ? next.add(id) : next.delete(id)));
      return next.size === 0 ? EMPTY_SELECTION : next;
    });
  }, []);

  const handleSelectAll = useCallback(
    (checked: boolean) => setSelected(checked ? new Set(selectableServices.map((s) => s.id)) : EMPTY_SELECTION),
    [selectableServices]
  );

  // Áp cùng giá cho các dòng đã tích → vào bản nháp (đè giá cũ, giá cũ gạch ngang), bấm "Lưu N thay đổi" mới gọi API
  const handleBulkApply = useCallback(
    (price: number) => {
      const targets = selectableServices.filter((s) => selectedVisible.has(s.id));
      if (targets.length === 0) return;
      setEditingId(null);
      setEdits((prev) => applyPriceToEdits(prev, targets, price));
      setSelected(EMPTY_SELECTION);
      message.success(`Đã áp giá ${formatPrice(price)} đ cho ${targets.length} dòng — bấm “Lưu” để lưu bảng giá`);
    },
    [selectableServices, selectedVisible]
  );

  const handleSaveEdits = useCallback(async () => {
    const entries = [...edits.entries()].filter(([id]) => serviceById.has(id));
    try {
      // Áp giá hàng loạt có thể ra vài trăm dòng → giới hạn số request chạy cùng lúc
      const results = await settleWithConcurrency(entries, SAVE_PRICE_CONCURRENCY, ([id, unitPrice]) =>
        serviceCatalogService.setPrice(id, {
          unitPrice,
          turnaroundDays: serviceById.get(id)?.turnaroundDays ?? null,
          note: "Sửa giá trên Bảng giá",
        })
      );
      const updated = new Map<string, ServiceCatalogItemDto>();
      let firstError: unknown;
      results.forEach((r, i) => {
        if (r.status === "fulfilled") updated.set(entries[i][0], r.value);
        else firstError ??= r.reason;
      });
      if (updated.size > 0) {
        setServices((prev) => prev.map((s) => updated.get(s.id) ?? s));
        setEdits((prev) => {
          const next = new Map(prev);
          updated.forEach((_v, id) => next.delete(id));
          return next.size === 0 ? EMPTY_EDITS : next;
        });
      }
      const failed = entries.length - updated.size;
      if (failed === 0) message.success(`Đã lưu ${updated.size} đơn giá`);
      else
        message.error(
          getApiErrorMessage(firstError, `Lưu được ${updated.size}/${entries.length} đơn giá, ${failed} đơn giá bị lỗi`)
        );
    } catch (error) {
      message.error(getApiErrorMessage(error, "Không lưu được đơn giá"));
    }
  }, [edits, serviceById]);

  const handleCellAction = useCallback(
    async (action: ServiceCellAction, service: ServiceCatalogItemDto) => {
      if (action === "history") {
        setHistoryService(service);
        return;
      }
      if (action === "assign" || action === "assignBlock") {
        // BA 07/12: bộ thuộc nhiều tên → chỉ đổi tên của thẻ đang thao tác, các tên khác giữ nguyên
        const cardGroupId = cardGroupIdOf(service);
        const currentGroupKey = groupKeyOf(cardGroupId);
        const single = action === "assign";
        const blockSpecimenKey = specimenKeyOf(service.specimenTypeId);
        // Cả nền mẫu: các dòng đang thấy (theo bộ lọc) cùng thẻ dịch vụ + cùng nền mẫu
        // Dòng chỉ tiêu phụ đi theo dòng cha (cả nền mẫu: đã có sẵn trong visibleServices)
        const ids = single
          ? [service.id, ...subRowIdsInCard(service, services, cardGroupId)]
          : visibleServices
              .filter((s) => {
                const memberIds = groupIdsOf(s);
                const inCard = cardGroupId ? memberIds.includes(cardGroupId) : memberIds.length === 0;
                return inCard && specimenKeyOf(s.specimenTypeId) === blockSpecimenKey;
              })
              .map((s) => s.id);
        const specimenName = service.specimenTypeName || ALL_SPECIMEN_NAME;
        assignForm.reset({
          serviceGroupKey: currentGroupKey,
          subcontract: single ? (service.isSubcontract ? "yes" : "no") : "keep",
        });
        setAssignTarget({
          title: single
            ? `${service.indicatorName} · ${specimenName} · ${service.testMethodName}`
            : `Nền mẫu “${specimenName}” trong dịch vụ “${cardGroupNameOf(service)}”`,
          serviceIds: ids,
          currentGroupKey,
          single,
        });
        return;
      }
      if (action === "toggle") {
        try {
          await serviceCatalogService.toggleActive(service.id);
          replaceService({ ...service, isActive: !service.isActive });
          // Dòng chỉ tiêu phụ đi theo cha: con đang cùng trạng thái cũ của cha thì đổi theo
          const subRows = services.filter((s) => s.parentRowId === service.id && s.isActive === service.isActive);
          const toggled = await settleWithConcurrency(subRows, SAVE_PRICE_CONCURRENCY, (s) =>
            serviceCatalogService.toggleActive(s.id)
          );
          subRows.forEach((s, i) => {
            if (toggled[i].status === "fulfilled") replaceService({ ...s, isActive: !s.isActive });
          });
          message.success(
            service.isActive
              ? "Đã ngừng hoạt động — chỉ tiêu không còn hiện khi tạo phiếu thử nghiệm"
              : "Đã kích hoạt lại"
          );
        } catch (error) {
          message.error(getApiErrorMessage(error, "Không đổi được trạng thái"));
        }
        return;
      }
      // BA 07/12: bộ còn ở tên dịch vụ khác → chỉ gỡ tên của thẻ này (ĐVT / giá / HĐ phụ dùng chung giữ nguyên)
      const cardGroupId = cardGroupIdOf(service);
      const others = otherGroupNamesOf(service);
      const shared = others.length > 0;
      // Dòng chỉ tiêu phụ đi theo cha → xóa / gỡ cùng cha
      const subRowIds = subRowIdsInCard(service, services, cardGroupId);
      const detail = `${service.testMethodName} · ${service.specimenTypeName || ALL_SPECIMEN_NAME}${
        service.serviceCode ? ` · ${service.serviceCode}` : ""
      }${subRowIds.length > 0 ? ` · kèm ${subRowIds.length} chỉ tiêu phụ` : ""}.`;
      Modal.confirm({
        title: shared
          ? `Gỡ chỉ tiêu “${service.indicatorName}” khỏi dịch vụ “${cardGroupNameOf(service)}”?`
          : `Xóa chỉ tiêu “${service.indicatorName}” khỏi dịch vụ?`,
        content: shared
          ? `${detail} Bộ vẫn còn ở dịch vụ: ${others.join(", ")} — giữ nguyên ĐVT, giá, HĐ phụ.`
          : `${detail} Phiếu / báo giá cũ vẫn giữ tên và giá đã lưu.`,
        okText: shared ? "Gỡ" : "Xóa",
        okButtonProps: { danger: true },
        cancelText: "Hủy",
        onOk: async () => {
          try {
            await serviceCatalogService.delete(service.id, cardGroupId);
            // Con có thể còn ở tên dịch vụ khác (BE tự gỡ đúng tên của thẻ này)
            await settleWithConcurrency(subRowIds, SAVE_PRICE_CONCURRENCY, (id) =>
              serviceCatalogService.delete(id, cardGroupId)
            );
            if (shared || subRowIds.length > 0) {
              // Tên chính có thể đổi sang tên còn lại → tải lại cho đúng
              await loadServices();
              if (shared) {
                message.success(`Đã gỡ khỏi dịch vụ “${cardGroupNameOf(service)}”`);
                return;
              }
            } else {
              setServices((prev) => prev.filter((s) => s.id !== service.id));
            }
            setEdits((prev) => {
              if (!prev.has(service.id)) return prev;
              const next = new Map(prev);
              next.delete(service.id);
              return next;
            });
            message.success("Đã xóa chỉ tiêu khỏi dịch vụ");
          } catch (error) {
            message.error(getApiErrorMessage(error, "Không xóa được dịch vụ"));
          }
        },
      });
    },
    [replaceService, services, visibleServices, assignForm, loadServices]
  );

  const handleAssignOk = useCallback(
    async (data: AssignServiceFormData) => {
      if (!assignTarget) return;
      const changeServiceGroup = data.serviceGroupKey !== assignTarget.currentGroupKey;
      const isSubcontract = data.subcontract === "keep" ? null : data.subcontract === "yes";
      // undefined = giữ nhóm; null = "Chưa thuộc dịch vụ"
      const target = changeServiceGroup ? (groups.find((g) => g.id === data.serviceGroupKey) ?? null) : undefined;
      setAssignSaving(true);
      try {
        const changed = await serviceCatalogService.assignServices({
          serviceIds: assignTarget.serviceIds,
          serviceGroupId: target?.id ?? null,
          // Chỉ đổi tên của thẻ đang thao tác — bộ thuộc nhiều tên giữ các tên khác
          fromServiceGroupId: assignTarget.currentGroupKey === NO_GROUP_KEY ? null : assignTarget.currentGroupKey,
          changeServiceGroup,
          isSubcontract,
        });
        if (changeServiceGroup) {
          // Bộ nhiều tên: tên chính / tên phụ do BE sắp lại → tải lại
          await loadServices();
        } else {
          setServices((prev) => applyAssign(prev, new Set(assignTarget.serviceIds), undefined, isSubcontract));
        }
        setAssignTarget(null);
        if (changed === 0) message.info("Không có thay đổi");
        else
          message.success(
            `Đã cập nhật ${changed} chỉ tiêu${target !== undefined ? ` sang “${target?.name ?? NO_GROUP_NAME}”` : ""}`
          );
      } catch (error) {
        message.error(getApiErrorMessage(error, "Không chuyển được dịch vụ"));
      } finally {
        setAssignSaving(false);
      }
    },
    [assignTarget, groups, loadServices]
  );

  const handleGroupAction = useCallback(
    (action: ServiceGroupAction, card: GroupCardData) => {
      const groupId = card.groupId;
      if (!groupId) return;
      if (action === "edit") {
        // Mở phiếu khai báo ở chế độ sửa: tự điền tên, nền mẫu, chỉ tiêu, PP, ĐVT, giá
        navigate(buildServiceDeclareUrl({ serviceGroupId: groupId }));
        return;
      }
      // BA 07/12: bộ còn tên dịch vụ khác chỉ mất tên này; bộ chỉ có tên này → "Chưa thuộc dịch vụ"
      const members = services.filter((s) => groupIdsOf(s).includes(groupId));
      const orphaned = members.filter((s) => groupIdsOf(s).length === 1).length;
      const kept = members.length - orphaned;
      const parts = [
        orphaned > 0 && `${orphaned} chỉ tiêu chỉ thuộc dịch vụ này sẽ chuyển về “${NO_GROUP_NAME}” (giữ nguyên giá, ĐVT)`,
        kept > 0 && `${kept} chỉ tiêu còn ở dịch vụ khác chỉ bị gỡ tên này`,
      ].filter(Boolean);
      Modal.confirm({
        title: `Xóa dịch vụ “${card.name}”?`,
        content:
          parts.length > 0
            ? `${parts.join("; ")}. Phiếu / báo giá cũ không bị ảnh hưởng.`
            : "Dịch vụ chưa có chỉ tiêu nào.",
        okText: "Xóa",
        okButtonProps: { danger: true },
        cancelText: "Hủy",
        centered: true,
        onOk: async () => {
          try {
            await serviceCatalogService.deleteServiceGroup(groupId);
            setGroups((prev) => prev.filter((g) => g.id !== groupId));
            if (members.length > 0) await loadServices();
            message.success(
              orphaned > 0 ? `Đã xóa dịch vụ, ${orphaned} chỉ tiêu chuyển về “${NO_GROUP_NAME}”` : "Đã xóa dịch vụ"
            );
          } catch (error) {
            message.error(getApiErrorMessage(error, "Không xóa được dịch vụ"));
          }
        },
      });
    },
    [navigate, services, loadServices]
  );

  return (
    <>
      <ServiceCatalogView
        toolbar={{
          keyword,
          testMethodId,
          specimenKey,
          quickFilter,
          methodOptions,
          specimenOptions,
          pendingCount,
          subcontractCount,
          hasFilter,
          onKeywordChange: setKeyword,
          onTestMethodChange: setTestMethodId,
          onSpecimenChange: setSpecimenKey,
          onQuickFilterChange: setQuickFilter,
          onClearFilter: clearFilter,
        }}
        viewBar={{
          serviceCount: cards.length,
          specimenCount,
          indicatorCount,
          level,
          dense,
          onLevelChange: handleLevelChange,
          onDenseChange: setDense,
        }}
        cards={cards}
        loading={loading}
        fold={fold}
        level={level}
        dense={dense}
        edits={edits}
        editingId={editingId}
        serviceById={serviceById}
        canCreate={canCreate}
        canEdit={canEdit}
        canDelete={canDelete}
        onToggleFold={handleToggleFold}
        onAddToGroup={openBuilder}
        onGroupAction={handleGroupAction}
        onStartEdit={handleStartEdit}
        onEditCommit={handleEditCommit}
        onEditCancel={handleEditCancel}
        onCellAction={handleCellAction}
        onCancelEdits={handleCancelEdits}
        onSaveEdits={handleSaveEdits}
        bulkBar={{
          selectedCount: selectedVisible.size,
          selectableCount: selectableServices.length,
          onSelectAll: handleSelectAll,
          onApply: handleBulkApply,
        }}
        selected={selectedVisible}
        onToggleSelect={handleToggleSelect}
      />
      <ImportServicesModal
        open={svcImportOpen}
        fileList={svcImportFileList}
        loading={svcImportParsing}
        preview={svcImportPreview}
        onFileListChange={handleServiceImportFileListChange}
        onPreview={handlePreviewServiceImport}
        onReset={resetServiceImport}
        onDownloadTemplate={downloadServiceImportTemplate}
        onClose={closeServiceImport}
        onConfirm={handleConfirmServiceImport}
      />
      <PriceHistoryModal
        service={historyService}
        canEdit={canEdit}
        onChanged={(updated) => {
          replaceService(updated);
          setHistoryService(updated);
        }}
        onClose={() => setHistoryService(null)}
      />
      <AssignServiceModal
        target={assignTarget}
        loading={assignSaving}
        groupOptions={groupOptions}
        form={assignForm}
        onOk={handleAssignOk}
        onCancel={() => setAssignTarget(null)}
      />
    </>
  );
});

export default ServiceCatalogPage;
