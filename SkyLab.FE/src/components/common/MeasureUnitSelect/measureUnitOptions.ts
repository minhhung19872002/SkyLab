import { useCallback, useEffect, useState } from "react";
import { measureUnitService, type MeasureUnitLookupDto } from "../../../services/masterDataService";
import { getStoredBranch } from "../../../services/branchContext";

/**
 * Danh mục ĐVT đang hoạt động của chi nhánh đang làm việc — dùng chung cho mọi ô chọn ĐVT trên trang
 * (bảng nhiều dòng chỉ gọi API 1 lần). Đổi chi nhánh tải lại toàn trang; vẫn kèm khoá chi nhánh cho chắc.
 */

/** Mở ô chọn khi danh mục đã tải quá lâu → tải lại (người khác vừa thêm / ngừng ĐVT) */
const STALE_MS = 60_000;

interface CacheEntry {
  branch: string | null;
  loadedAt: number;
  promise: Promise<MeasureUnitLookupDto[]>;
}

type Listener = (units: MeasureUnitLookupDto[]) => void;

let cache: CacheEntry | null = null;
const listeners = new Set<Listener>();

const fetchUnits = (branch: string | null): Promise<MeasureUnitLookupDto[]> => {
  const entry: CacheEntry = { branch, loadedAt: Date.now(), promise: measureUnitService.getActive() };
  cache = entry;
  entry.promise.then(
    (units) => {
      if (cache === entry) listeners.forEach((listener) => listener(units));
    },
    () => {
      // Lỗi → lần sau thử lại
      if (cache === entry) cache = null;
    },
  );
  return entry.promise;
};

export const loadMeasureUnitOptions = (refreshIfStale = false): Promise<MeasureUnitLookupDto[]> => {
  const branch = getStoredBranch();
  const isStale = !!cache && refreshIfStale && Date.now() - cache.loadedAt > STALE_MS;
  if (!cache || cache.branch !== branch || isStale) {
    return fetchUnits(branch);
  }
  return cache.promise;
};

/** Danh mục ĐVT vừa thêm / sửa / xoá → ô chọn ĐVT tải lại ở lần dùng sau */
export const invalidateMeasureUnitOptions = (): void => {
  cache = null;
};

export const useMeasureUnitOptions = () => {
  const [units, setUnits] = useState<MeasureUnitLookupDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let alive = true;
    const listener: Listener = (next) => {
      if (!alive) return;
      setUnits(next);
      setFailed(false);
    };
    listeners.add(listener);
    loadMeasureUnitOptions()
      .then(listener, () => alive && setFailed(true))
      .finally(() => alive && setLoading(false));
    return () => {
      alive = false;
      listeners.delete(listener);
    };
  }, []);

  /** Mở ô chọn: tải lại nếu danh mục đã cũ / lần trước lỗi */
  const refresh = useCallback(() => {
    loadMeasureUnitOptions(true).catch(() => setFailed(true));
  }, []);

  return { units, loading, failed, refresh };
};
