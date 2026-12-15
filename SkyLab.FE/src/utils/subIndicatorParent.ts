/**
 * Ghép chỉ tiêu phụ ↔ dòng chỉ tiêu cha trong cùng 1 danh sách (task / mẫu / phiếu).
 *
 * Cha ứng viên của 1 chỉ tiêu phụ = các dòng KHÔNG có parentIndicatorId, cùng mẫu (nếu matchSample),
 * indicatorId === sub.parentIndicatorId, cùng phương pháp.
 * - 0 hoặc 1 ứng viên → giữ nguyên như trước.
 * - Nhiều ứng viên (1 chỉ tiêu + cùng PP xuất hiện nhiều dòng, khác nền mẫu/giá) → ưu tiên dòng cùng
 *   nền mẫu (specimenTypeId) với sub; không dòng nào khớp → giữ toàn bộ ứng viên (hành vi cũ).
 *
 * Phiếu bình thường (mỗi mẫu + chỉ tiêu + PP chỉ 1 dòng cha) cho kết quả y hệt logic cũ.
 */
export interface SubParentRow {
  id: string;
  indicatorId: string;
  parentIndicatorId?: string | null;
  methodId?: string | null;
  specimenTypeId?: string | null;
  sampleId?: string | null;
}

export interface SubParentIndexOptions {
  /** So khớp cả sampleId (danh sách nhiều mẫu). Bảng theo từng mẫu → false để giữ đúng logic cũ. */
  matchSample?: boolean;
}

export interface SubParentIndex<T extends SubParentRow> {
  /** Các dòng cha ứng viên (id) của 1 chỉ tiêu phụ, theo thứ tự xuất hiện trong danh sách. */
  candidatesOf: (subId: string) => string[];
  /** Các chỉ tiêu phụ nhận dòng cha này làm ứng viên (dùng cho lan truyền PP/KTV, "cha có con"). */
  subsOf: (parentId: string) => T[];
  hasSubs: (parentId: string) => boolean;
  /**
   * Gán mỗi sub vào đúng 1 dòng cha để hiển thị (sub.id → parent.id, "" = mồ côi).
   * Nhiều ứng viên → chia đều theo thứ tự như logic cũ (ceil(n / số cha)).
   */
  displayParentBySubId: Record<string, string>;
}

const norm = (v: string | null | undefined) => v || "";

export function buildSubParentIndex<T extends SubParentRow>(
  rows: readonly T[],
  options: SubParentIndexOptions = {},
): SubParentIndex<T> {
  const matchSample = options.matchSample ?? true;
  const keyOf = (
    sampleId: string | null | undefined,
    indicatorId: string,
    methodId: string | null | undefined,
  ) =>
    `${matchSample ? norm(sampleId) : ""}|${indicatorId}|${norm(methodId)}`;

  const parentsByKey = new Map<string, T[]>();
  for (const row of rows) {
    if (row.parentIndicatorId) continue;
    const key = keyOf(row.sampleId, row.indicatorId, row.methodId);
    const list = parentsByKey.get(key);
    if (list) list.push(row);
    else parentsByKey.set(key, [row]);
  }

  const candidatesBySubId = new Map<string, string[]>();
  const subsByParentId = new Map<string, T[]>();
  // Nhóm sub theo (key + tập cha ứng viên) để chia đều như logic cũ
  const subGroups = new Map<string, { parentIds: string[]; subs: T[] }>();

  for (const row of rows) {
    if (!row.parentIndicatorId) continue;
    const key = keyOf(row.sampleId, row.parentIndicatorId, row.methodId);
    const all = parentsByKey.get(key) ?? [];
    let picked = all;
    if (all.length > 1) {
      const sameSpecimen = all.filter(
        (p) => norm(p.specimenTypeId) === norm(row.specimenTypeId),
      );
      if (sameSpecimen.length > 0) picked = sameSpecimen;
    }
    const parentIds = picked.map((p) => p.id);
    candidatesBySubId.set(row.id, parentIds);

    for (const pid of parentIds) {
      const list = subsByParentId.get(pid);
      if (list) list.push(row);
      else subsByParentId.set(pid, [row]);
    }

    const groupKey = `${key}#${parentIds.join(",")}`;
    const group = subGroups.get(groupKey);
    if (group) group.subs.push(row);
    else subGroups.set(groupKey, { parentIds, subs: [row] });
  }

  const displayParentBySubId: Record<string, string> = {};
  subGroups.forEach(({ parentIds, subs }) => {
    if (parentIds.length === 0) {
      subs.forEach((s) => {
        displayParentBySubId[s.id] = "";
      });
      return;
    }
    // Ví dụ: 4 sub, 2 cha → sub0,sub1 → cha0; sub2,sub3 → cha1
    const subsPerParent = Math.ceil(subs.length / parentIds.length);
    subs.forEach((s, idx) => {
      const parentIdx = Math.min(
        Math.floor(idx / subsPerParent),
        parentIds.length - 1,
      );
      displayParentBySubId[s.id] = parentIds[parentIdx];
    });
  });

  return {
    candidatesOf: (subId) => candidatesBySubId.get(subId) ?? [],
    subsOf: (parentId) => subsByParentId.get(parentId) ?? [],
    hasSubs: (parentId) => (subsByParentId.get(parentId)?.length ?? 0) > 0,
    displayParentBySubId,
  };
}

/**
 * Sắp xếp chỉ tiêu phụ mồ côi theo nhóm (chỉ tiêu cha + PP) theo thứ tự xuất hiện đầu tiên trong `allSubs`
 * — giữ đúng thứ tự hiển thị như logic gom nhóm cũ.
 */
export function orderOrphanSubsByGroup<T extends SubParentRow>(
  orphans: T[],
  allSubs: readonly T[],
): T[] {
  const groupOf = (s: T) => `${s.parentIndicatorId}|${norm(s.methodId)}`;
  const order = new Map<string, number>();
  allSubs.forEach((s) => {
    const key = groupOf(s);
    if (!order.has(key)) order.set(key, order.size);
  });
  // Array.prototype.sort ổn định → trong cùng nhóm giữ nguyên thứ tự
  return [...orphans].sort(
    (a, b) => (order.get(groupOf(a)) ?? 0) - (order.get(groupOf(b)) ?? 0),
  );
}
