import React from "react";
import { Tooltip } from "antd";
import { MinusOutlined, PushpinFilled, PushpinOutlined, ReloadOutlined } from "@ant-design/icons";
import { formatUpdatedTime } from "./utils";

export interface WorkPanelHeaderProps {
  total: number;
  lastUpdated: number | null;
  loading: boolean;
  loadError: boolean;
  pinned: boolean;
  largeText: boolean;
  onRefresh: () => void;
  onToggleLargeText: () => void;
  onTogglePinned: () => void;
  onCollapse: () => void;
}

const WorkPanelHeader: React.FC<WorkPanelHeaderProps> = ({
  total,
  lastUpdated,
  loading,
  loadError,
  pinned,
  largeText,
  onRefresh,
  onToggleLargeText,
  onTogglePinned,
  onCollapse,
}) => (
  <div className="work-panel__header">
    <div className="work-panel__heading">
      <div className="work-panel__title">Việc cần làm ({total})</div>
      <div className="work-panel__updated">
        <span className={`work-panel__live-dot${loadError ? " work-panel__live-dot--error" : ""}`} />
        {loadError
          ? "Không tải được, thử lại sau"
          : loading && !lastUpdated
            ? "Đang tải..."
            : `Cập nhật lúc ${formatUpdatedTime(lastUpdated)}`}
      </div>
    </div>
    <div className="work-panel__actions">
      <Tooltip title="Tải lại">
        <button type="button" className="work-panel__icon-btn" onClick={onRefresh} aria-label="Tải lại">
          <ReloadOutlined spin={loading} />
        </button>
      </Tooltip>
      <Tooltip title={largeText ? "Chữ thường" : "Chữ to"}>
        <button
          type="button"
          className={`work-panel__icon-btn${largeText ? " work-panel__icon-btn--active" : ""}`}
          onClick={onToggleLargeText}
          aria-pressed={largeText}
          aria-label="Chữ to"
        >
          A+
        </button>
      </Tooltip>
      <Tooltip title={pinned ? "Bỏ ghim (bấm ra ngoài sẽ tự thu gọn)" : "Ghim (luôn mở khi chuyển trang)"}>
        <button
          type="button"
          className={`work-panel__icon-btn${pinned ? " work-panel__icon-btn--active" : ""}`}
          onClick={onTogglePinned}
          aria-pressed={pinned}
          aria-label="Ghim"
        >
          {pinned ? <PushpinFilled /> : <PushpinOutlined />}
        </button>
      </Tooltip>
      <Tooltip title="Thu gọn">
        <button type="button" className="work-panel__icon-btn" onClick={onCollapse} aria-label="Thu gọn">
          <MinusOutlined />
        </button>
      </Tooltip>
    </div>
  </div>
);

export default WorkPanelHeader;
