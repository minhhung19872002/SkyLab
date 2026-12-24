import React from "react";

export interface WorkPanelPillProps {
  total: number;
  urgentCount: number;
  onOpen: () => void;
}

/** Nút tròn khi khung thu gọn: "N Việc cần làm / M việc khẩn" */
const WorkPanelPill: React.FC<WorkPanelPillProps> = ({ total, urgentCount, onOpen }) => (
  <button
    type="button"
    className="work-panel-pill"
    data-work-panel-drag
    title="Bấm để mở · kéo để di chuyển"
    onClick={onOpen}
    aria-label={`Mở khung việc cần làm: ${total} việc, ${urgentCount} việc khẩn`}
  >
    <span className="work-panel-pill__count">{total > 99 ? "99+" : total}</span>
    <span className="work-panel-pill__text">
      <span className="work-panel-pill__title">Việc cần làm</span>
      {urgentCount > 0 ? (
        <span className="work-panel-pill__sub work-panel-pill__sub--urgent">
          <span className="work-panel-pill__dot" />
          {urgentCount} việc khẩn
        </span>
      ) : (
        <span className="work-panel-pill__sub">Không có việc khẩn</span>
      )}
    </span>
  </button>
);

export default WorkPanelPill;
