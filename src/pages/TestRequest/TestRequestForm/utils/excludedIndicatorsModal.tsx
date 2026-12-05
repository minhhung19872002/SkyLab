import { Modal } from "antd";

// Lý do 1 dòng chỉ tiêu của báo giá / hợp đồng cũ không được đưa vào phiếu mới
export type ExcludeReason = "indicatorDeleted" | "indicatorInactive" | "methodUnusable" | "serviceUnusable";

const REASON_LABELS: Record<ExcludeReason, string> = {
  indicatorDeleted: "Chỉ tiêu đã bị xóa khỏi danh mục",
  indicatorInactive: "Chỉ tiêu đã ngừng hoạt động",
  methodUnusable: "Phương pháp đã bị xóa hoặc ngừng hoạt động",
  serviceUnusable: "Dịch vụ (chỉ tiêu × phương pháp × nền mẫu) đã bị xóa hoặc ngừng hoạt động",
};

const REASON_ORDER: ExcludeReason[] = ["indicatorDeleted", "indicatorInactive", "methodUnusable", "serviceUnusable"];

export interface ExcludedIndicatorCollector {
  add: (reason: ExcludeReason, name: string) => void;
  /** Hiện hộp thông báo giữa màn hình (không tự tắt) nếu có dòng bị loại. */
  showIfAny: (title: string) => void;
}

export function createExcludedIndicatorCollector(): ExcludedIndicatorCollector {
  const byReason = new Map<ExcludeReason, Set<string>>();
  return {
    add: (reason, name) => {
      if (!byReason.has(reason)) byReason.set(reason, new Set());
      byReason.get(reason)!.add(name);
    },
    showIfAny: (title) => {
      const groups = REASON_ORDER.filter((r) => byReason.get(r)?.size).map((r) => ({
        reason: r,
        names: [...byReason.get(r)!],
      }));
      if (groups.length === 0) return;
      Modal.warning({
        title,
        width: 600,
        okText: "Đã hiểu",
        content: (
          <div>
            {groups.map((g) => (
              <div key={g.reason} style={{ marginBottom: 8 }}>
                <div style={{ fontWeight: 500 }}>{REASON_LABELS[g.reason]}:</div>
                <ul style={{ margin: "4px 0 0", paddingLeft: 20, maxHeight: 200, overflowY: "auto" }}>
                  {g.names.map((n) => (
                    <li key={n}>{n}</li>
                  ))}
                </ul>
              </div>
            ))}
            <div>Vui lòng chọn lại chỉ tiêu / phương pháp đang hoạt động cho các mẫu liên quan.</div>
          </div>
        ),
      });
    },
  };
}
