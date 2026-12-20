import { useCallback, useEffect, useMemo, useState } from "react";
import { Modal, message } from "antd";
import dayjs from "dayjs";
import { useNavigate, useSearchParams } from "react-router-dom";
import {
  indicatorGroupService,
  indicatorService,
  specimenTypeService,
  testMethodService,
  type IndicatorDto,
  type IndicatorGroupDto,
  type SpecimenTypeDto,
  type TestMethodDto,
} from "../../../services/masterDataService";
import {
  serviceCatalogService,
  type SaveServiceDeclarationItemInput,
  type ServiceCatalogItemDto,
  type ServiceGroupDto,
} from "../../../services/serviceCatalogService";
import { getApiErrorMessage } from "../../../utils/errorHandler";
import { authService } from "../../../services/authService";
import { PERMISSIONS } from "../../../constants/permissionMapping";
import { useHeaderHeight, useLeaveConfirm } from "../../../hooks";
import ServiceDeclareView from "./ServiceDeclare/ServiceDeclareView";
import {
  formatUnit,
  isSameFormattedUnit,
  plainUnit,
  storedUnitHtml,
} from "../../../components/common/MeasureUnitSelect/measureUnitText";
import type { IndicatorTreeGroupView } from "./ServiceDeclare/IndicatorTreePanel";
import type { PriceBlockView } from "./ServiceDeclare/PriceBlockSection";
import type { IndicatorMethodCardView, MethodRowView } from "./ServiceDeclare/IndicatorMethodCard";
import type {
  BulkPickMode,
  BulkPickPreviewItem,
  BulkPickScope,
  MethodPickModalProps,
  MethodPickOption,
} from "./ServiceDeclare/MethodPickModal";
import {
  LEGACY_ALL_SPECIMEN_COLUMN,
  SERVICE_CATALOG_URL,
  buildIndicatorTree,
  findServiceGroupByName,
  groupSpecimensByCategory,
  mergeUnique,
  normalizeSearch,
  parseServiceDeclarePrefill,
  pickKeyOf,
  rowKeyOf,
  rowKeyOfService,
  isServiceInGroup,
  isFollowingSub,
  serviceGroupNamesOf,
  serviceOwnerName,
  type DeclareColumn,
  type DeclareRowState,
  type QuickFillScope,
} from "./ServiceDeclare/utils";

const flattenIndicators = (items: IndicatorDto[]): IndicatorDto[] => {
  const map = new Map<string, IndicatorDto>();
  for (const i of items) {
    map.set(i.id, i);
    for (const sub of i.subIndicators ?? []) map.set(sub.id, sub);
  }
  return [...map.values()];
};

const toggleInSet = <T,>(set: Set<T>, value: T): Set<T> => {
  const next = new Set(set);
  if (next.has(value)) next.delete(value);
  else next.add(value);
  return next;
};

const sameList = (a: string[], b: string[]) => a.length === b.length && a.every((x) => b.includes(x));

/** Chỉ tiêu đã ngừng nhưng dịch vụ đang sửa còn dòng giá → vẫn hiện trên cây để sửa / bỏ */
const indicatorFromService = (s: ServiceCatalogItemDto): IndicatorDto => ({
  id: s.indicatorId,
  code: s.indicatorCode,
  name: s.indicatorName,
  formattedName: s.indicatorFormattedName ?? undefined,
  isActive: true,
  indicatorGroupId: s.indicatorGroupId,
  indicatorGroupName: s.indicatorGroupName,
  parentIndicatorId: s.parentIndicatorId ?? undefined,
  laboratoryId: "",
  sortOrder: Number.MAX_SAFE_INTEGER,
  canDelete: false,
  creationTime: "",
});

/** 1 dòng giá đang hiện trên phiếu */
interface DeclareRow {
  rowKey: string;
  columnKey: string;
  specimenTypeId: string | null;
  legacy: boolean;
  indicatorId: string;
  methodId: string;
  state: DeclareRowState;
  /** Dòng của chỉ tiêu phụ → khóa dòng cha cùng nền mẫu + phương pháp (ĐVT / HĐ phụ theo cha, không giá riêng) */
  parentRowKey?: string;
}

type PickingState = null | { mode: "single"; indicatorId: string; specimenKey: string } | { mode: "bulk" };

const confirmAsync = (config: Parameters<typeof Modal.confirm>[0]) =>
  new Promise<boolean>((resolve) => {
    Modal.confirm({ ...config, onOk: () => resolve(true), onCancel: () => resolve(false) });
  });

/** Container — Phiếu khai báo / Chỉnh sửa dịch vụ (BA 02/12: chỉ tiêu × nền mẫu × phương pháp) */
const ServiceDeclarePage = () => {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const headerHeight = useHeaderHeight();
  const [prefill] = useState(() => parseServiceDeclarePrefill(searchParams));

  const [loading, setLoading] = useState(true);
  const [testMethods, setTestMethods] = useState<TestMethodDto[]>([]);
  const [specimenTypes, setSpecimenTypes] = useState<SpecimenTypeDto[]>([]);
  const [indicators, setIndicators] = useState<IndicatorDto[]>([]);
  const [indicatorGroups, setIndicatorGroups] = useState<IndicatorGroupDto[]>([]);
  const [serviceGroups, setServiceGroups] = useState<ServiceGroupDto[]>([]);
  const [allServices, setAllServices] = useState<ServiceCatalogItemDto[]>([]);
  /** Dịch vụ đang sửa ("Chỉnh sửa dịch vụ" / "+ Thêm" trên thẻ dịch vụ) */
  const [editGroup, setEditGroup] = useState<ServiceGroupDto>();
  /** Tổ hợp chỉ tiêu × nền mẫu dịch vụ cũ chưa khai báo → chỉ nhắc, không chặn lưu */
  const [initialEmptyCombos, setInitialEmptyCombos] = useState<Set<string>>(() => new Set());

  const [serviceName, setServiceName] = useState("");
  /** Bấm Lưu mà tên trùng dịch vụ khác → báo đỏ ô tên tới khi sửa tên (BA: chỉ kiểm tra khi submit) */
  const [duplicateServiceGroup, setDuplicateServiceGroup] = useState<ServiceGroupDto>();
  const [specimenIds, setSpecimenIds] = useState<string[]>([]);
  /** Dịch vụ cũ có dòng "Mọi nền mẫu" (không còn tạo mới, chỉ sửa / bỏ) */
  const [legacyAll, setLegacyAll] = useState(false);
  const [pickerOpen, setPickerOpen] = useState(false);
  const [pickerQuery, setPickerQuery] = useState("");
  const [indicatorQuery, setIndicatorQuery] = useState("");
  const [selectedIndicatorIds, setSelectedIndicatorIds] = useState<Set<string>>(() => new Set());
  const [openGroups, setOpenGroups] = useState<Set<string>>(() => new Set());
  /** chỉ tiêu|nền mẫu → phương pháp đã chọn */
  const [picks, setPicks] = useState<Record<string, string[]>>({});
  const [prices, setPrices] = useState<Record<string, number | null>>({});
  /** dòng → ĐVT đã gõ; không có khóa = ĐVT có sẵn của dòng / của phương pháp */
  const [units, setUnits] = useState<Record<string, string>>({});
  const [subcontracts, setSubcontracts] = useState<Set<string>>(() => new Set());
  const [foldedBlocks, setFoldedBlocks] = useState<Set<string>>(() => new Set());
  const [blockPrices, setBlockPrices] = useState<Record<string, number | null>>({});
  const [quickPrice, setQuickPrice] = useState<number | null>(null);
  const [quickScope, setQuickScope] = useState<QuickFillScope>("empty");

  const [picking, setPicking] = useState<PickingState>(null);
  const [draft, setDraft] = useState<string[]>([]);
  const [pickQuery, setPickQuery] = useState("");
  const [pickApplyAll, setPickApplyAll] = useState(true);
  const [bulkScope, setBulkScope] = useState<BulkPickScope>("all");
  const [bulkMode, setBulkMode] = useState<BulkPickMode>("add");

  useEffect(() => {
    Promise.all([
      testMethodService.getAll(),
      specimenTypeService.getActive(),
      indicatorService.getActive(),
      indicatorGroupService.getActive(),
      serviceCatalogService.getServiceGroups(),
      serviceCatalogService.getList({ priceDate: dayjs().format("YYYY-MM-DD") }),
    ])
      .then(([methods, specimens, inds, groups, services, list]) => {
        const flat = flattenIndicators(inds);
        const specimenList = specimens.items;
        setTestMethods(methods);
        setSpecimenTypes(specimenList);
        setIndicatorGroups(groups);
        setServiceGroups(services);
        setAllServices(list);

        const group = prefill.serviceGroupId ? services.find((s) => s.id === prefill.serviceGroupId) : undefined;
        if (prefill.serviceGroupId && !group) message.error("Không tìm thấy dịch vụ cần sửa — chuyển sang khai báo mới");

        if (group) {
          // Chỉnh sửa dịch vụ: điền sẵn tên, nền mẫu, chỉ tiêu, phương pháp, ĐVT, giá, HĐ phụ
          // BA 07/12: gồm cả bộ thuộc dịch vụ này qua tên thêm (bộ nhiều tên dịch vụ)
          const own = list.filter((s) => isServiceInGroup(s, group.id));
          const activeIds = new Set(flat.map((i) => i.id));
          const extra = new Map<string, IndicatorDto>();
          for (const s of own) {
            if (!activeIds.has(s.indicatorId) && !extra.has(s.indicatorId)) extra.set(s.indicatorId, indicatorFromService(s));
          }
          setIndicators([...flat, ...extra.values()]);

          const order = new Map(specimenList.map((s, i) => [s.id, i]));
          const specIds = [...new Set(own.map((s) => s.specimenTypeId).filter((id): id is string => !!id))].sort(
            (a, b) => (order.get(a) ?? Number.MAX_SAFE_INTEGER) - (order.get(b) ?? Number.MAX_SAFE_INTEGER)
          );
          // Chỉ tiêu phụ đi theo cha: chọn cha thay cho con (dòng giá của con sinh theo phương pháp của cha)
          const allInds = [...flat, ...extra.values()];
          const allIds = new Set(allInds.map((i) => i.id));
          const parentOf = new Map(allInds.map((i) => [i.id, i.parentIndicatorId && allIds.has(i.parentIndicatorId) ? i.parentIndicatorId : i.id]));
          const indIds = [...new Set(own.map((s) => parentOf.get(s.indicatorId) ?? s.indicatorId))];
          const nextPicks: Record<string, string[]> = {};
          const nextPrices: Record<string, number | null> = {};
          const nextSubs = new Set<string>();
          for (const s of own) {
            const pk = pickKeyOf(s.indicatorId, s.specimenTypeId ?? LEGACY_ALL_SPECIMEN_COLUMN.key);
            nextPicks[pk] = mergeUnique(nextPicks[pk] ?? [], [s.testMethodId]);
            const rk = rowKeyOfService(s);
            nextPrices[rk] = s.unitPrice;
            if (s.isSubcontract) nextSubs.add(rk);
          }
          const empties = new Set<string>();
          for (const ind of indIds) {
            for (const sp of specIds) {
              const pk = pickKeyOf(ind, sp);
              if (!nextPicks[pk]) empties.add(pk);
            }
          }
          const groupOf = new Map(allInds.map((i) => [i.id, i.indicatorGroupId || "__none__"]));
          setEditGroup(group);
          setServiceName(group.name);
          setSpecimenIds(specIds);
          setLegacyAll(own.some((s) => !s.specimenTypeId));
          setSelectedIndicatorIds(new Set(indIds));
          setOpenGroups(new Set(indIds.map((id) => groupOf.get(id) ?? "__none__")));
          setPicks(nextPicks);
          setPrices(nextPrices);
          setSubcontracts(nextSubs);
          setInitialEmptyCombos(empties);
          return;
        }

        setIndicators(flat);
        // Khai báo mới từ ô trống ma trận / thêm phương pháp ở định mức: điền sẵn chỉ tiêu + nền mẫu (+ phương pháp)
        const target = prefill.indicatorId ? flat.find((i) => i.id === prefill.indicatorId) : undefined;
        // Chỉ tiêu phụ đi theo cha → điền sẵn chỉ tiêu cha
        const pre = (target?.parentIndicatorId && flat.find((i) => i.id === target.parentIndicatorId)) || target;
        const spec = prefill.specimenTypeId ? specimenList.find((s) => s.id === prefill.specimenTypeId) : undefined;
        if (spec) setSpecimenIds([spec.id]);
        if (pre) {
          setSelectedIndicatorIds(new Set([pre.id]));
          setOpenGroups(new Set([pre.indicatorGroupId || "__none__"]));
          const method = methods.find((m) => m.id === prefill.testMethodId && m.isActive && m.name !== "-");
          if (spec && method) setPicks({ [pickKeyOf(pre.id, spec.id)]: [method.id] });
        }
      })
      .catch((error) => message.error(getApiErrorMessage(error, "Không tải được danh mục")))
      .finally(() => setLoading(false));
  }, [prefill]);

  const editing = !!editGroup;
  const editId = editGroup?.id;

  // ---------- Danh mục ----------
  const methodMap = useMemo(() => new Map(testMethods.map((m) => [m.id, m])), [testMethods]);
  const activeMethods = useMemo(() => testMethods.filter((m) => m.isActive && m.name !== "-"), [testMethods]);
  const activeSpecimens = useMemo(() => specimenTypes.filter((s) => s.isActive), [specimenTypes]);
  const tree = useMemo(() => buildIndicatorTree(indicators, indicatorGroups), [indicators, indicatorGroups]);
  const groupNameOf = useMemo(() => {
    const map = new Map<string, string>();
    for (const g of tree) for (const i of g.indicators) map.set(i.id, g.name);
    return map;
  }, [tree]);

  /** Dòng có sẵn của dịch vụ đang sửa */
  const originalOwn = useMemo(() => {
    const map = new Map<string, ServiceCatalogItemDto>();
    if (editId) for (const s of allServices) if (isServiceInGroup(s, editId)) map.set(rowKeyOfService(s), s);
    return map;
  }, [allServices, editId]);
  /**
   * BA: chỉ tiêu phụ đi theo chỉ tiêu cha — không chọn riêng, không ô giá; hiện dạng cây dưới cha.
   * Gồm con đang hoạt động + con đã ngừng nhưng dịch vụ đang sửa còn dòng giá (giữ, không tự xóa).
   */
  const subsOf = useMemo(() => {
    const ids = new Set(indicators.map((i) => i.id));
    const ownIds = new Set([...originalOwn.values()].map((s) => s.indicatorId));
    const result: Record<string, IndicatorDto[]> = {};
    for (const i of indicators) {
      if (!isFollowingSub(i, ids) || (!i.isActive && !ownIds.has(i.id))) continue;
      const parentId = i.parentIndicatorId as string;
      if (result[parentId]) result[parentId].push(i);
      else result[parentId] = [i];
    }
    return result;
  }, [indicators, originalOwn]);
  /** Bộ đã có (ở dịch vụ khác / chưa thuộc dịch vụ) → BA 07/12: thêm tên dịch vụ này, dùng chung ĐVT / giá / HĐ phụ */
  const takenMap = useMemo(() => {
    const map = new Map<string, ServiceCatalogItemDto>();
    for (const s of allServices) if (!editId || !isServiceInGroup(s, editId)) map.set(rowKeyOfService(s), s);
    return map;
  }, [allServices, editId]);
  const specimenName = useMemo(() => {
    const map = new Map<string, string>();
    for (const s of allServices) if (s.specimenTypeId && s.specimenTypeName) map.set(s.specimenTypeId, s.specimenTypeName);
    for (const s of specimenTypes) map.set(s.id, s.name);
    return map;
  }, [allServices, specimenTypes]);

  const trimmedServiceName = serviceName.trim();
  const handleServiceNameChange = useCallback((name: string) => {
    setServiceName(name);
    setDuplicateServiceGroup(undefined);
  }, []);

  const rowStateOf = useCallback(
    (rowKey: string): DeclareRowState => (originalOwn.has(rowKey) ? "own" : takenMap.has(rowKey) ? "taken" : "new"),
    [originalOwn, takenMap]
  );
  // BA 02/12: ĐVT do người dùng tự chọn (danh mục ĐVT) — dòng mới để trống, không lấy gợi ý từ danh mục phương pháp
  // ĐVT dạng HTML (chỉ số trên / dưới): bản định dạng đã lưu, dòng cũ chưa có thì chữ thường đã thoát
  const defaultUnitOf = useCallback(
    (rowKey: string) => {
      const orig = originalOwn.get(rowKey);
      return storedUnitHtml(orig?.unit, orig?.formattedUnit);
    },
    [originalOwn]
  );
  const unitOf = useCallback((rowKey: string) => units[rowKey] ?? defaultUnitOf(rowKey), [units, defaultUnitOf]);

  // ---------- Khối nền mẫu + dòng giá ----------
  const columns = useMemo<DeclareColumn[]>(
    () => [
      ...(legacyAll ? [LEGACY_ALL_SPECIMEN_COLUMN] : []),
      ...specimenIds.map((id) => ({ key: id, specimenTypeId: id, name: specimenName.get(id) ?? "?", legacy: false })),
    ],
    [legacyAll, specimenIds, specimenName]
  );
  const pickableColumns = useMemo(() => columns.filter((c) => !c.legacy), [columns]);
  const selectedIndicators = useMemo(
    () => tree.flatMap((g) => g.indicators).filter((i) => selectedIndicatorIds.has(i.id)),
    [tree, selectedIndicatorIds]
  );
  const rows = useMemo<DeclareRow[]>(
    () =>
      columns.flatMap((c) =>
        selectedIndicators.flatMap((ind) =>
          (picks[pickKeyOf(ind.id, c.key)] ?? []).flatMap((methodId) => {
            const parentRowKey = rowKeyOf(ind.id, c.key, methodId);
            // Chỉ tiêu phụ sinh dòng theo đúng nền mẫu + phương pháp của cha (để phiếu thử nghiệm tự thêm con)
            return [ind, ...(subsOf[ind.id] ?? [])].map((target) => {
              const rowKey = rowKeyOf(target.id, c.key, methodId);
              return {
                rowKey,
                columnKey: c.key,
                specimenTypeId: c.specimenTypeId,
                legacy: c.legacy,
                indicatorId: target.id,
                methodId,
                state: rowStateOf(rowKey),
                parentRowKey: target.id === ind.id ? undefined : parentRowKey,
              };
            });
          })
        )
      ),
    [columns, selectedIndicators, picks, subsOf, rowStateOf]
  );
  const editableRows = useMemo(() => rows.filter((r) => r.state !== "taken"), [rows]);
  /** Dòng có ô nhập (không gồm chỉ tiêu phụ) — điền nhanh giá chỉ áp cho các dòng này */
  const editableInputRows = useMemo(() => editableRows.filter((r) => !r.parentRowKey), [editableRows]);

  // ---------- Giá trị lưu của 1 dòng (chỉ tiêu phụ: theo cha) ----------
  /** Chỉ tiêu phụ không có giá riêng → 0; dòng cũ đã có giá giữ nguyên (không migrate) */
  const rowPrice = useCallback(
    (r: DeclareRow): number | null => (r.parentRowKey ? prices[r.rowKey] ?? 0 : prices[r.rowKey] ?? null),
    [prices]
  );
  /** ĐVT: chỉ tiêu phụ giữ ĐVT cũ của dòng, chưa có thì lấy theo dòng cha */
  const rowUnit = useCallback(
    (r: DeclareRow): string => {
      if (!r.parentRowKey) return unitOf(r.rowKey);
      const own = defaultUnitOf(r.rowKey);
      if (own) return own;
      const parentTaken = takenMap.get(r.parentRowKey);
      return rowStateOf(r.parentRowKey) === "taken"
        ? storedUnitHtml(parentTaken?.unit, parentTaken?.formattedUnit)
        : unitOf(r.parentRowKey);
    },
    [unitOf, defaultUnitOf, takenMap, rowStateOf]
  );
  /** HĐ phụ: chỉ tiêu phụ theo dòng cha */
  const rowSubcontract = useCallback(
    (r: DeclareRow): boolean => {
      if (!r.parentRowKey) return subcontracts.has(r.rowKey);
      return rowStateOf(r.parentRowKey) === "taken"
        ? !!takenMap.get(r.parentRowKey)?.isSubcontract
        : subcontracts.has(r.parentRowKey);
    },
    [subcontracts, takenMap, rowStateOf]
  );

  const isOwnChanged = useCallback(
    (r: DeclareRow) => {
      const orig = originalOwn.get(r.rowKey);
      if (!orig) return false;
      return (
        rowPrice(r) !== orig.unitPrice ||
        !isSameFormattedUnit(rowUnit(r), storedUnitHtml(orig.unit, orig.formattedUnit)) ||
        rowSubcontract(r) !== orig.isSubcontract
      );
    },
    [originalOwn, rowPrice, rowUnit, rowSubcontract]
  );

  const stats = useMemo(() => {
    const perBlock = new Map<string, { rowCount: number; pendingCount: number; subcontractCount: number }>();
    let newCount = 0;
    let updateCount = 0;
    let takenCount = 0;
    let pending = 0;
    let sub = 0;
    let noUnit = 0;
    let priceBlank = 0;
    const present = new Set<string>();
    for (const r of rows) {
      if (r.state === "taken") {
        takenCount++;
        continue;
      }
      if (r.parentRowKey) {
        // Chỉ tiêu phụ: không ô nhập → không tính chờ giá / thiếu ĐVT / HĐ phụ, chỉ tính thêm / sửa / giữ
        if (r.state === "new") newCount++;
        else {
          present.add(r.rowKey);
          if (isOwnChanged(r)) updateCount++;
        }
        continue;
      }
      const s = perBlock.get(r.columnKey) ?? { rowCount: 0, pendingCount: 0, subcontractCount: 0 };
      s.rowCount++;
      const price = prices[r.rowKey] ?? null;
      if (price == null) {
        s.pendingCount++;
        pending++;
      }
      if (subcontracts.has(r.rowKey)) {
        s.subcontractCount++;
        sub++;
      }
      perBlock.set(r.columnKey, s);
      if (!plainUnit(unitOf(r.rowKey))) noUnit++;
      if (r.state === "new") newCount++;
      else {
        present.add(r.rowKey);
        if (isOwnChanged(r)) updateCount++;
        if (price == null && originalOwn.get(r.rowKey)?.unitPrice != null) priceBlank++;
      }
    }
    const deleteIds = [...originalOwn.entries()].filter(([key]) => !present.has(key)).map(([, s]) => s.id);
    // Chỉ tiêu có nền mẫu chưa chọn phương pháp (trừ tổ hợp dịch vụ cũ vốn không khai báo)
    const noPP = selectedIndicators.filter((ind) =>
      pickableColumns.some((c) => {
        const pk = pickKeyOf(ind.id, c.key);
        return !(picks[pk]?.length) && !initialEmptyCombos.has(pk);
      })
    ).length;
    return { perBlock, newCount, updateCount, takenCount, pending, sub, noUnit, priceBlank, deleteIds, noPP };
  }, [rows, prices, subcontracts, unitOf, isOwnChanged, originalOwn, selectedIndicators, pickableColumns, picks, initialEmptyCombos]);

  /** Số phương pháp (khác nhau) của từng chỉ tiêu — tag trên cây */
  const methodCounts = useMemo(() => {
    const result: Record<string, number> = {};
    for (const ind of selectedIndicators) {
      const set = new Set<string>();
      for (const c of columns) for (const m of picks[pickKeyOf(ind.id, c.key)] ?? []) set.add(m);
      result[ind.id] = set.size;
    }
    return result;
  }, [selectedIndicators, columns, picks]);

  // ---------- Cây chỉ tiêu ----------
  const treeGroups = useMemo<IndicatorTreeGroupView[]>(() => {
    const q = normalizeSearch(indicatorQuery.trim());
    return tree.flatMap((g) => {
      const groupMatch = !q || normalizeSearch(g.name).includes(q);
      // Tìm theo cả tên chỉ tiêu phụ → hiện chỉ tiêu cha
      const matched = groupMatch
        ? g.indicators
        : g.indicators.filter((i) =>
            [i, ...(subsOf[i.id] ?? [])].some((x) => normalizeSearch(`${x.code ?? ""} ${x.name}`).includes(q))
          );
      if (matched.length === 0) return [];
      const open = q ? true : openGroups.has(g.id);
      return [
        {
          id: g.id,
          name: g.name,
          total: g.indicators.length,
          selectedCount: g.indicators.reduce((n, i) => n + (selectedIndicatorIds.has(i.id) ? 1 : 0), 0),
          open,
          items: open ? matched : [],
        },
      ];
    });
  }, [tree, indicatorQuery, openGroups, selectedIndicatorIds, subsOf]);

  const handleToggleIndicator = useCallback((id: string) => setSelectedIndicatorIds((prev) => toggleInSet(prev, id)), []);
  const handleToggleGroupOpen = useCallback((id: string) => setOpenGroups((prev) => toggleInSet(prev, id)), []);
  const handleToggleGroupSelect = useCallback(
    (groupId: string) => {
      const ids = tree.find((g) => g.id === groupId)?.indicators.map((i) => i.id) ?? [];
      setSelectedIndicatorIds((prev) => {
        const next = new Set(prev);
        const allOn = ids.every((id) => next.has(id));
        for (const id of ids) {
          if (allOn) next.delete(id);
          else next.add(id);
        }
        return next;
      });
    },
    [tree]
  );

  // ---------- Nền mẫu ----------
  const specimenGroups = useMemo(() => groupSpecimensByCategory(activeSpecimens, pickerQuery), [activeSpecimens, pickerQuery]);
  const specimenIdSet = useMemo(() => new Set(specimenIds), [specimenIds]);
  const handleToggleSpecimen = useCallback(
    (id: string) => setSpecimenIds((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id])),
    []
  );
  const handleToggleCategory = useCallback((ids: string[], select: boolean) => {
    setSpecimenIds((prev) => (select ? mergeUnique(prev, ids) : prev.filter((id) => !ids.includes(id))));
  }, []);

  // ---------- Dòng giá ----------
  const handleRemoveMethod = useCallback((indicatorId: string, specimenKey: string, methodId: string) => {
    setPicks((prev) => {
      const pk = pickKeyOf(indicatorId, specimenKey);
      const list = (prev[pk] ?? []).filter((m) => m !== methodId);
      const next = { ...prev };
      if (list.length) next[pk] = list;
      else delete next[pk];
      return next;
    });
  }, []);
  const handlePriceChange = useCallback(
    (rowKey: string, value: number | null) => setPrices((prev) => ({ ...prev, [rowKey]: value })),
    []
  );
  const handleUnitChange = useCallback((rowKey: string, value: string) => setUnits((prev) => ({ ...prev, [rowKey]: value })), []);
  const handleSubcontractChange = useCallback((rowKey: string, checked: boolean) => {
    setSubcontracts((prev) => (prev.has(rowKey) === checked ? prev : toggleInSet(prev, rowKey)));
  }, []);
  const handleCopyPrice = useCallback(
    (indicatorId: string, methodId: string, value: number) => {
      setPrices((prev) => {
        const next = { ...prev };
        for (const c of pickableColumns) {
          if (!(picks[pickKeyOf(indicatorId, c.key)] ?? []).includes(methodId)) continue;
          const rk = rowKeyOf(indicatorId, c.key, methodId);
          if (rowStateOf(rk) !== "taken") next[rk] = value;
        }
        return next;
      });
    },
    [pickableColumns, picks, rowStateOf]
  );
  const handleToggleFold = useCallback((key: string) => setFoldedBlocks((prev) => toggleInSet(prev, key)), []);
  const handleBlockPriceChange = useCallback(
    (key: string, value: number | null) => setBlockPrices((prev) => ({ ...prev, [key]: value })),
    []
  );
  const fillPrices = (targets: DeclareRow[], value: number) =>
    setPrices((prev) => {
      const next = { ...prev };
      for (const r of targets) next[r.rowKey] = value;
      return next;
    });
  const handleFillBlock = (columnKey: string) => {
    const value = blockPrices[columnKey];
    if (value == null) return;
    fillPrices(
      editableInputRows.filter((r) => r.columnKey === columnKey && prices[r.rowKey] == null),
      value
    );
  };
  const handleQuickFill = () => {
    if (quickPrice == null) return;
    fillPrices(
      quickScope === "all" ? editableInputRows : editableInputRows.filter((r) => prices[r.rowKey] == null),
      quickPrice
    );
  };

  const blocks = useMemo<PriceBlockView[]>(
    () =>
      columns.map((column) => {
        const cards: IndicatorMethodCardView[] = [];
        for (const ind of selectedIndicators) {
          const pk = pickKeyOf(ind.id, column.key);
          const methods = picks[pk] ?? [];
          if (column.legacy && methods.length === 0) continue;
          const cardRows: MethodRowView[] = methods.map((methodId) => {
            const rowKey = rowKeyOf(ind.id, column.key, methodId);
            const state = rowStateOf(rowKey);
            const orig = originalOwn.get(rowKey);
            const price = prices[rowKey] ?? null;
            const takenService = state === "taken" ? takenMap.get(rowKey) : undefined;
            const otherNames = orig && editId ? serviceGroupNamesOf(orig, editId) : [];
            return {
              rowKey,
              indicatorId: ind.id,
              indicatorName: ind.name,
              specimenKey: column.key,
              specimenName: column.name,
              methodId,
              methodName: methodMap.get(methodId)?.name ?? orig?.testMethodName ?? "?",
              state,
              showNewTag: editing,
              taken: takenService
                ? {
                    by: serviceOwnerName(takenService),
                    unit: storedUnitHtml(takenService.unit, takenService.formattedUnit) || null,
                    price: takenService.unitPrice ?? null,
                    isSubcontract: takenService.isSubcontract,
                  }
                : undefined,
              sharedWith: otherNames.length > 0 ? otherNames.map((n) => `“${n}”`).join(", ") : undefined,
              price,
              unit: unitOf(rowKey),
              // Chỉ đánh dấu "đã đổi" với dòng có sẵn; dòng mới luôn tự chọn nên không tô
              unitChanged:
                orig != null && units[rowKey] !== undefined && !isSameFormattedUnit(units[rowKey], defaultUnitOf(rowKey)),
              isSubcontract: subcontracts.has(rowKey),
              priceRequired: price == null && orig?.unitPrice != null,
              canCopy:
                !column.legacy &&
                pickableColumns.some((c) => c.key !== column.key && (picks[pickKeyOf(ind.id, c.key)] ?? []).includes(methodId)),
              subs: (subsOf[ind.id] ?? []).map((sub) => ({
                rowKey: rowKeyOf(sub.id, column.key, methodId),
                name: sub.name,
                formattedName: sub.formattedName,
              })),
            };
          });
          cards.push({
            indicatorId: ind.id,
            indicatorName: ind.name,
            formattedName: ind.formattedName,
            groupName: groupNameOf.get(ind.id),
            rows: cardRows,
            emptyNotice: methods.length ? undefined : initialEmptyCombos.has(pk) ? "optional" : "required",
          });
        }
        return {
          column,
          cards,
          stats: stats.perBlock.get(column.key) ?? { rowCount: 0, pendingCount: 0, subcontractCount: 0 },
          folded: foldedBlocks.has(column.key),
          blockPrice: blockPrices[column.key] ?? null,
        };
      }),
    [
      columns,
      selectedIndicators,
      picks,
      rowStateOf,
      originalOwn,
      prices,
      methodMap,
      editing,
      takenMap,
      editId,
      unitOf,
      units,
      defaultUnitOf,
      subcontracts,
      pickableColumns,
      subsOf,
      groupNameOf,
      initialEmptyCombos,
      stats,
      foldedBlocks,
      blockPrices,
    ]
  );

  // ---------- Modal chọn phương pháp ----------
  /** Chỉ tiêu còn nền mẫu chưa có phương pháp */
  const emptyIndicatorIds = useMemo(
    () =>
      selectedIndicators
        .filter((ind) => pickableColumns.some((c) => !(picks[pickKeyOf(ind.id, c.key)]?.length)))
        .map((i) => i.id),
    [selectedIndicators, pickableColumns, picks]
  );

  const handlePick = useCallback(
    (indicatorId: string, specimenKey: string) => {
      const current = picks[pickKeyOf(indicatorId, specimenKey)] ?? [];
      // Mặc định áp cho mọi nền mẫu chỉ khi các nền mẫu đang giống nhau — tránh ghi đè lựa chọn riêng
      const uniform = pickableColumns.every((c) => sameList(picks[pickKeyOf(indicatorId, c.key)] ?? [], current));
      setDraft(current);
      setPickQuery("");
      setPickApplyAll(uniform);
      setPicking({ mode: "single", indicatorId, specimenKey });
    },
    [picks, pickableColumns]
  );
  const handleOpenBulkPick = () => {
    if (pickableColumns.length === 0) {
      message.info("Chọn nền mẫu ở bước ② trước");
      return;
    }
    setDraft([]);
    setPickQuery("");
    setBulkScope(emptyIndicatorIds.length > 0 ? "empty" : "all");
    setBulkMode("add");
    setPicking({ mode: "bulk" });
  };
  const closePick = () => setPicking(null);

  const bulkTargetKeys = (indicatorId: string): string[] =>
    pickableColumns
      .map((c) => pickKeyOf(indicatorId, c.key))
      .filter((pk) => bulkScope === "all" || !(picks[pk]?.length));
  const bulkIndicators = bulkScope === "empty" ? selectedIndicators.filter((i) => emptyIndicatorIds.includes(i.id)) : selectedIndicators;

  const handleSavePick = () => {
    if (!picking) return;
    if (picking.mode === "single") {
      const targets = pickApplyAll ? pickableColumns.map((c) => c.key) : [picking.specimenKey];
      setPicks((prev) => {
        const next = { ...prev };
        for (const key of targets) {
          const pk = pickKeyOf(picking.indicatorId, key);
          if (draft.length) next[pk] = [...draft];
          else delete next[pk];
        }
        return next;
      });
    } else {
      if (draft.length === 0) return;
      setPicks((prev) => {
        const next = { ...prev };
        for (const ind of bulkIndicators) {
          for (const pk of bulkTargetKeys(ind.id)) {
            next[pk] = bulkMode === "replace" ? [...draft] : mergeUnique(prev[pk] ?? [], draft);
          }
        }
        return next;
      });
    }
    setPicking(null);
  };

  const methodNameOf = (id: string) => methodMap.get(id)?.name ?? "?";
  const pickOptions = useMemo<MethodPickOption[]>(() => {
    if (!picking) return [];
    const q = normalizeSearch(pickQuery.trim());
    const activeIds = new Set(activeMethods.map((m) => m.id));
    // Phương pháp đã ngừng nhưng đang chọn (dòng cũ) → vẫn hiện để bỏ
    const extra = draft.filter((id) => !activeIds.has(id)).flatMap((id) => methodMap.get(id) ?? []);
    return [...extra, ...activeMethods]
      .filter((m) => !q || normalizeSearch(`${m.name} ${m.code}`).includes(q))
      .map((m) => ({ id: m.id, name: m.name, checked: draft.includes(m.id) }));
  }, [picking, pickQuery, activeMethods, draft, methodMap]);

  const bulkPreview = (() => {
    if (picking?.mode !== "bulk") return { items: [] as BulkPickPreviewItem[], lose: 0 };
    let lose = 0;
    const items = bulkIndicators.map((ind): BulkPickPreviewItem => {
      const keys = bulkTargetKeys(ind.id);
      const old = keys.reduce<string[]>((acc, pk) => mergeUnique(acc, picks[pk] ?? []), []);
      const removed = bulkMode === "replace" ? old.filter((m) => !draft.includes(m)) : [];
      const result = bulkMode === "replace" ? draft : mergeUnique(old, draft);
      if (removed.length) {
        for (const pk of keys) {
          const specKey = pk.slice(ind.id.length + 1);
          for (const m of picks[pk] ?? []) {
            if (!removed.includes(m)) continue;
            const rk = rowKeyOf(ind.id, specKey, m);
            if (originalOwn.has(rk) || prices[rk] != null || units[rk] !== undefined) lose++;
          }
        }
      }
      return {
        indicatorId: ind.id,
        indicatorName: ind.name,
        removed: removed.map(methodNameOf),
        hadNone: old.length === 0,
        result: result.map((m) => ({ name: methodNameOf(m), isNew: !old.includes(m) })),
      };
    });
    return { items: draft.length ? items : [], lose: draft.length ? lose : 0 };
  })();

  const pickingIndicator = picking?.mode === "single" ? indicators.find((i) => i.id === picking.indicatorId) : undefined;
  const pickModal: MethodPickModalProps = {
    open: !!picking,
    query: pickQuery,
    options: pickOptions,
    draftCount: draft.length,
    onQueryChange: setPickQuery,
    onToggle: (id) => setDraft((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id])),
    onCancel: closePick,
    onSave: handleSavePick,
    single:
      picking?.mode === "single"
        ? {
            indicatorName: pickingIndicator?.name ?? "",
            specimenName: columns.find((c) => c.key === picking.specimenKey)?.name ?? "",
            applyAll: pickApplyAll,
            specimenCount: pickableColumns.length,
            onApplyAllChange: setPickApplyAll,
          }
        : undefined,
    bulk:
      picking?.mode === "bulk"
        ? {
            scope: bulkScope,
            mode: bulkMode,
            allCount: selectedIndicators.length,
            emptyCount: emptyIndicatorIds.length,
            specimenCount: pickableColumns.length,
            preview: bulkPreview.items,
            loseCount: bulkPreview.lose,
            onScopeChange: setBulkScope,
            onModeChange: setBulkMode,
          }
        : undefined,
  };

  // ---------- Hủy / Lưu ----------
  const nameChanged = !!editGroup && trimmedServiceName !== editGroup.name;
  const dirty = editing
    ? nameChanged || stats.newCount > 0 || stats.updateCount > 0 || stats.deleteIds.length > 0
    : !!trimmedServiceName || specimenIds.length > 0 || selectedIndicatorIds.size > 0;
  // Rời phiếu bằng mọi đường (nút quay lại, Hủy, menu sang trang khác, đóng tab) đều hỏi lại
  const allowLeave = useLeaveConfirm(dirty, {
    title: editing ? "Hủy chỉnh sửa dịch vụ?" : "Hủy phiếu khai báo?",
    content: "Các lựa chọn và giá đã nhập trên phiếu sẽ không được lưu.",
    okText: editing ? "Hủy chỉnh sửa" : "Hủy phiếu",
    cancelText: "Tiếp tục",
  });
  const handleCancel = () => navigate(SERVICE_CATALOG_URL);

  const problems: string[] = [];
  if (!trimmedServiceName) problems.push("Chưa nhập tên dịch vụ");
  if (stats.noPP > 0) problems.push(`${stats.noPP} chỉ tiêu chưa chọn phương pháp`);
  if (stats.noUnit > 0) problems.push(`${stats.noUnit} dòng chưa chọn ĐVT`);
  if (stats.priceBlank > 0) problems.push(`${stats.priceBlank} dòng đã có giá không được để trống`);
  // Khớp kiểm quyền ở BE (SaveDeclarationAsync): sửa cần Sửa; thêm dòng (kể cả bộ đã có ở dịch vụ khác) cần Tạo;
  // bỏ dòng cần Xóa
  if (editing && !authService.hasPermission(PERMISSIONS.MasterData.Edit)) problems.push("Không có quyền sửa dịch vụ");
  if ((!editing || stats.newCount > 0 || stats.takenCount > 0) && !authService.hasPermission(PERMISSIONS.MasterData.Create))
    problems.push("Không có quyền tạo dịch vụ");
  if (stats.deleteIds.length > 0 && !authService.hasPermission(PERMISSIONS.MasterData.Delete))
    problems.push(`Không có quyền xóa — ${stats.deleteIds.length} dòng bị bỏ`);
  // BA 07/12: dòng "đã có" cũng là thay đổi — thêm tên dịch vụ này cho bộ
  const hasChanges = editing
    ? nameChanged || stats.newCount > 0 || stats.takenCount > 0 || stats.updateCount > 0 || stats.deleteIds.length > 0
    : stats.newCount + stats.takenCount > 0;
  const canSubmit = hasChanges && problems.length === 0;

  const handleSubmit = async () => {
    if (!canSubmit) return;
    const duplicate = findServiceGroupByName(serviceGroups, trimmedServiceName, editId);
    if (duplicate) {
      setDuplicateServiceGroup(duplicate);
      message.error(`Dịch vụ "${trimmedServiceName}" đã tồn tại`);
      return;
    }
    if (stats.deleteIds.length > 0) {
      // Bộ còn thuộc dịch vụ khác → chỉ gỡ tên dịch vụ này; bộ chỉ thuộc dịch vụ này → xóa khỏi danh mục
      const deleteSet = new Set(stats.deleteIds);
      const sharedCount = [...originalOwn.values()].filter(
        (s) => deleteSet.has(s.id) && editId && serviceGroupNamesOf(s, editId).length > 0
      ).length;
      const removeCount = stats.deleteIds.length - sharedCount;
      const ok = await confirmAsync({
        title: `Bỏ ${stats.deleteIds.length} dòng giá khỏi dịch vụ?`,
        content: [
          removeCount > 0 &&
            `${removeCount} dòng (chỉ tiêu × nền mẫu × phương pháp) chỉ thuộc dịch vụ này sẽ bị xóa khỏi danh mục dịch vụ.`,
          sharedCount > 0 && `${sharedCount} dòng còn thuộc dịch vụ khác chỉ bị gỡ khỏi dịch vụ này (giữ ĐVT, giá, HĐ phụ).`,
        ]
          .filter(Boolean)
          .join(" "),
        okText: "Bỏ và lưu",
        okButtonProps: { danger: true },
        cancelText: "Xem lại",
      });
      if (!ok) return;
    }
    const items: SaveServiceDeclarationItemInput[] = editableRows.map((r) => {
      const orig = originalOwn.get(r.rowKey);
      return {
        id: orig?.id,
        testMethodId: r.methodId,
        indicatorId: r.indicatorId,
        specimenTypeId: r.specimenTypeId,
        unitPrice: rowPrice(r),
        // HTML chuẩn (chỉ <sup> / <sub>) → BE giữ nguyên ĐVT đang lưu nếu trùng, khác thì lấy theo danh mục ĐVT
        unit: plainUnit(rowUnit(r)) ? formatUnit(rowUnit(r)) : null,
        isSubcontract: rowSubcontract(r),
        subcontractorId: orig?.subcontractorId ?? null,
      };
    });
    // BA 07/12: bộ đã có → gửi đúng ĐVT / giá / HĐ phụ đang dùng để BE thêm tên dịch vụ này (khác → BE báo lỗi)
    for (const r of rows) {
      const existing = r.state === "taken" ? takenMap.get(r.rowKey) : undefined;
      if (!existing) continue;
      items.push({
        testMethodId: r.methodId,
        indicatorId: r.indicatorId,
        specimenTypeId: r.specimenTypeId,
        unitPrice: existing.unitPrice ?? null,
        unit: existing.unit?.trim() || null,
        isSubcontract: existing.isSubcontract,
        subcontractorId: existing.subcontractorId ?? null,
      });
    }
    try {
      const result = await serviceCatalogService.saveDeclaration({
        serviceGroupId: editId ?? null,
        serviceGroupName: trimmedServiceName,
        items,
        deleteIds: stats.deleteIds,
      });
      const linkedText = result.linkedCount > 0 ? ` · ${result.linkedCount} dùng chung` : "";
      if (editing) {
        const unlinkedText = result.unlinkedCount > 0 ? ` · ${result.unlinkedCount} gỡ` : "";
        message.success(
          `Đã lưu: ${result.createdCount} mới${linkedText} · ${result.updatedCount} sửa · ${result.deletedCount} xóa${unlinkedText}`
        );
      } else if (result.createdCount + result.linkedCount > 0) {
        message.success(`Đã tạo dịch vụ: ${result.createdCount} dòng mới${linkedText}`);
      } else {
        // Mọi dòng bị bỏ qua → không tạo dịch vụ rỗng
        message.warning("Không tạo dịch vụ nào — không còn dòng nào để thêm");
      }
      if (result.skippedMessages.length > 0) {
        Modal.warning({
          title: `Bỏ qua ${result.skippedCount} dòng đã có trong dịch vụ`,
          width: 560,
          content: (
            <ul style={{ margin: 0, paddingLeft: 18, maxHeight: 320, overflowY: "auto" }}>
              {result.skippedMessages.map((m) => (
                <li key={m}>{m}</li>
              ))}
            </ul>
          ),
        });
      }
      allowLeave();
      navigate(SERVICE_CATALOG_URL);
    } catch (error) {
      message.error(getApiErrorMessage(error, editing ? "Không lưu được dịch vụ" : "Không tạo được dịch vụ"));
    }
  };

  const nameDone = !!trimmedServiceName;
  const specimenDone = columns.length > 0;
  const indicatorDone = selectedIndicators.length > 0;
  const ready = specimenDone && indicatorDone;
  const pricesDone = editableRows.length + stats.takenCount > 0 && stats.noPP === 0 && stats.noUnit === 0 && stats.priceBlank === 0;

  return (
    <ServiceDeclareView
      headerHeight={headerHeight}
      loading={loading}
      editing={editing}
      pillLabel={
        editing
          ? `${editableRows.length + stats.takenCount} dòng giá`
          : `${stats.newCount + stats.takenCount} dịch vụ${stats.takenCount > 0 ? "" : " mới"}`
      }
      onBack={handleCancel}
      setup={{
        serviceName,
        onServiceNameChange: handleServiceNameChange,
        editingServiceGroup: editGroup,
        duplicateServiceGroup,
        selectedSpecimens: specimenIds.map((id) => ({ id, name: specimenName.get(id) ?? "?" })),
        onRemoveSpecimen: handleToggleSpecimen,
        legacyAllSpecimen: legacyAll,
        onRemoveLegacyAllSpecimen: () => setLegacyAll(false),
        pickerOpen,
        onPickerOpenChange: setPickerOpen,
        picker: {
          query: pickerQuery,
          groups: specimenGroups,
          selectedIds: specimenIdSet,
          onQueryChange: setPickerQuery,
          onToggleSpecimen: handleToggleSpecimen,
          onToggleCategory: handleToggleCategory,
          onDone: () => setPickerOpen(false),
        },
        step1: { done: nameDone, active: !nameDone },
        step2: { done: specimenDone, active: nameDone && !specimenDone },
      }}
      tree={{
        step: { done: indicatorDone, active: nameDone && specimenDone && !indicatorDone },
        lockMessage: nameDone ? undefined : "Nhập tên dịch vụ ở bước ① trước.",
        query: indicatorQuery,
        groups: treeGroups,
        selectedIds: selectedIndicatorIds,
        methodCounts,
        subsOf,
        selectedCount: selectedIndicators.length,
        onQueryChange: setIndicatorQuery,
        onToggleGroupOpen: handleToggleGroupOpen,
        onToggleGroupSelect: handleToggleGroupSelect,
        onToggleIndicator: handleToggleIndicator,
      }}
      prices={{
        step: { done: pricesDone, active: indicatorDone && !pricesDone },
        ready,
        blocks,
        quickFill: {
          price: quickPrice,
          scope: quickScope,
          emptyCount: stats.pending,
          totalCount: editableInputRows.length,
          onPriceChange: setQuickPrice,
          onScopeChange: setQuickScope,
          onApply: handleQuickFill,
        },
        shared: {
          onToggleFold: handleToggleFold,
          onBlockPriceChange: handleBlockPriceChange,
          onFillBlock: handleFillBlock,
          onPick: handlePick,
          onRemove: handleRemoveMethod,
          onPriceChange: handlePriceChange,
          onUnitChange: handleUnitChange,
          onCopyPrice: handleCopyPrice,
          onSubcontractChange: handleSubcontractChange,
        },
        onOpenBulkPick: handleOpenBulkPick,
      }}
      footer={{
        editing,
        problems,
        summary: {
          serviceName,
          specimenCount: columns.length,
          indicatorCount: selectedIndicators.length,
          newCount: stats.newCount,
          updateCount: stats.updateCount,
          deleteCount: stats.deleteIds.length,
          takenCount: stats.takenCount,
          pendingCount: stats.pending,
          subcontractCount: stats.sub,
        },
        canSubmit,
        onCancel: handleCancel,
        onSubmit: handleSubmit,
      }}
      pickModal={pickModal}
    />
  );
};

export default ServiceDeclarePage;
