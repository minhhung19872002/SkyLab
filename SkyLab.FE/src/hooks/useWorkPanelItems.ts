import { useCallback, useEffect, useRef, useState } from "react";
import { ROLES } from "../constants";
import { PERMISSIONS } from "../constants/permissionMapping";
import { authService } from "../services/authService";
import { laboratoryTaskService } from "../services/laboratoryTaskService";
import { qualityManagementService } from "../services/qualityManagementService";
import { testRequestService } from "../services/testRequestService";
import { reportVersionService } from "../services/reportVersionService";
import { signalRService } from "../services/signalRService";
import { WorkItem } from "../components/WorkPanel/utils";
import {
  mapLabTechManagerTasks,
  mapLabTechnicianTasks,
  mapPendingDestruction,
  mapQualityManagerTasks,
  mapSampleReceiverTasks,
} from "../components/WorkPanel/workPanelItems";

/**
 * Lấy việc cần làm cho khung "Việc cần làm" (độc lập với 4 popup nhắc việc).
 *
 * Nguồn việc theo vai trò (Giao nhận / QLKT / KTV / QLCL) + việc tiêu hủy phiên bản báo cáo cũ
 * nếu có quyền In báo cáo. Làm mới: khi bật, mỗi 2 phút (khi tab đang mở), khi có thông báo mới,
 * khi quay lại tab, khi đổi trang, khi mở khung — có giãn cách để không gọi API dồn dập.
 */

type SourceKey = "sampleReceiver" | "labTechManager" | "labTechnician" | "qualityManager" | "pendingDestruction";

const POLL_MS = 2 * 60 * 1000;
const STALE_ON_FOCUS_MS = 30 * 1000;
const STALE_ON_ROUTE_MS = 15 * 1000;
const NOTIFICATION_DEBOUNCE_MS = 1500;

const getSources = (): SourceKey[] => {
  const roles = authService.getUserRoles();
  const sources: SourceKey[] = [];
  if (roles.includes(ROLES.SAMPLE_RECEIVER)) sources.push("sampleReceiver");
  if (roles.includes(ROLES.LAB_TECHNICAL_MANAGER)) sources.push("labTechManager");
  if (roles.includes(ROLES.LAB_TECHNICIAN)) sources.push("labTechnician");
  if (roles.includes(ROLES.QUALITY_MANAGER)) sources.push("qualityManager");
  // Tiêu hủy làm ở tab phiên bản của trang chi tiết QLCL (route cần TestResults.Review) → cần cả 2 quyền
  if (authService.hasAllPermissions([PERMISSIONS.TestResults.Print, PERMISSIONS.TestResults.Review])) {
    sources.push("pendingDestruction");
  }
  return sources;
};

const fetchSource = async (source: SourceKey, hideCustomer: boolean): Promise<WorkItem[]> => {
  switch (source) {
    case "sampleReceiver":
      return mapSampleReceiverTasks((await testRequestService.getSampleReceiverPendingTasks()) ?? [], hideCustomer);
    case "labTechManager":
      return mapLabTechManagerTasks((await laboratoryTaskService.getLabTechManagerPendingTasks()) ?? []);
    case "labTechnician":
      return mapLabTechnicianTasks((await laboratoryTaskService.getLabTechnicianPendingTasks()) ?? []);
    case "qualityManager":
      return mapQualityManagerTasks((await qualityManagementService.getQualityManagerPendingTasks()) ?? [], hideCustomer);
    case "pendingDestruction":
      return mapPendingDestruction((await reportVersionService.getPendingDestructionSummary()) ?? [], hideCustomer);
  }
};

export interface WorkPanelItemsState {
  items: WorkItem[];
  /** Có ít nhất 1 nguồn việc theo vai trò / quyền — không có thì không hiện khung */
  hasSources: boolean;
  loading: boolean;
  /** Lần tải gần nhất mà mọi nguồn đều lỗi */
  loadError: boolean;
  lastUpdated: number | null;
  refresh: () => void;
}

export const useWorkPanelItems = (enabled: boolean, isOpen: boolean, pathname: string): WorkPanelItemsState => {
  const [items, setItems] = useState<WorkItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState(false);
  const [lastUpdated, setLastUpdated] = useState<number | null>(null);
  const [hasSources] = useState(() => getSources().length > 0);

  const enabledRef = useRef(enabled);
  enabledRef.current = enabled;
  // Kết quả từng nguồn: nguồn lỗi giữ kết quả lần trước thay vì làm mất việc trên khung
  const bySourceRef = useRef(new Map<SourceKey, WorkItem[]>());
  const inFlightRef = useRef(false);
  const queuedRef = useRef(false);
  const lastStartedRef = useRef(0);
  // Tăng khi tắt khung / unmount → kết quả về muộn bị bỏ
  const generationRef = useRef(0);

  const runFetch = useCallback(async () => {
    const generation = generationRef.current;
    const sources = getSources();
    const hideCustomer = authService.getUserRoles().includes(ROLES.LAB_TECHNICAL_MANAGER);
    lastStartedRef.current = Date.now();

    const results = await Promise.allSettled(sources.map((source) => fetchSource(source, hideCustomer)));
    if (generation !== generationRef.current) return;

    const next = new Map<SourceKey, WorkItem[]>();
    let failed = 0;
    results.forEach((result, index) => {
      const source = sources[index];
      if (result.status === "fulfilled") {
        next.set(source, result.value);
      } else {
        failed++;
        console.error(`Error fetching work panel items (${source}):`, result.reason);
        const previous = bySourceRef.current.get(source);
        if (previous) next.set(source, previous);
      }
    });
    bySourceRef.current = next;

    const allFailed = sources.length > 0 && failed === sources.length;
    setItems([...next.values()].flat());
    setLoadError(allFailed);
    if (!allFailed) setLastUpdated(Date.now());
  }, []);

  const refresh = useCallback(() => {
    if (!enabledRef.current) return;
    if (inFlightRef.current) {
      queuedRef.current = true;
      return;
    }
    inFlightRef.current = true;
    setLoading(true);
    const generation = generationRef.current;
    void (async () => {
      try {
        do {
          queuedRef.current = false;
          await runFetch();
        } while (queuedRef.current && generation === generationRef.current);
      } finally {
        // Tắt rồi bật lại khi đang tải: lượt cũ không được nhả cờ của lượt mới
        if (generation === generationRef.current) {
          inFlightRef.current = false;
          queuedRef.current = false;
          setLoading(false);
        }
      }
    })();
  }, [runFetch]);

  const refreshIfStale = useCallback(
    (staleMs: number) => {
      if (Date.now() - lastStartedRef.current >= staleMs) refresh();
    },
    [refresh]
  );

  // Bật khung: tải ngay, hẹn giờ, nghe thông báo mới + quay lại tab
  useEffect(() => {
    if (!enabled || !hasSources) return;
    const generation = generationRef;

    refresh();

    const pollTimer = setInterval(() => {
      if (document.visibilityState === "visible") refresh();
    }, POLL_MS);

    const onVisible = () => {
      if (document.visibilityState === "visible") refreshIfStale(STALE_ON_FOCUS_MS);
    };
    document.addEventListener("visibilitychange", onVisible);
    window.addEventListener("focus", onVisible);

    let debounceTimer: ReturnType<typeof setTimeout> | null = null;
    const unsubscribe = signalRService.onNewNotification(() => {
      if (debounceTimer) clearTimeout(debounceTimer);
      debounceTimer = setTimeout(refresh, NOTIFICATION_DEBOUNCE_MS);
    });

    return () => {
      generation.current++;
      inFlightRef.current = false;
      queuedRef.current = false;
      lastStartedRef.current = 0;
      clearInterval(pollTimer);
      if (debounceTimer) clearTimeout(debounceTimer);
      document.removeEventListener("visibilitychange", onVisible);
      window.removeEventListener("focus", onVisible);
      unsubscribe();
      setLoading(false);
    };
  }, [enabled, hasSources, refresh, refreshIfStale]);

  // Đổi trang (vd. vừa duyệt / gửi xong rồi quay lại danh sách) → làm mới nếu đã lâu
  useEffect(() => {
    if (enabledRef.current && hasSources) refreshIfStale(STALE_ON_ROUTE_MS);
  }, [pathname, hasSources, refreshIfStale]);

  // Mở khung → làm mới nếu đã lâu
  useEffect(() => {
    if (isOpen && enabledRef.current && hasSources) refreshIfStale(STALE_ON_FOCUS_MS);
  }, [isOpen, hasSources, refreshIfStale]);

  return { items, hasSources, loading, loadError, lastUpdated, refresh };
};

export default useWorkPanelItems;
