import React from "react";
import { Tooltip } from "antd";
import { MinusOutlined, PushpinFilled, PushpinOutlined, ReloadOutlined } from "@ant-design/icons";
import { CAN_HOVER, formatUpdatedTime } from "./utils";

// Tooltip chỉ khi rê chuột được; màn cảm ứng thì bỏ (nút vẫn có aria-label)
const HeaderTooltip: React.FC<{ title: string; children: React.ReactElement }> = ({ title, children }) =>
  CAN_HOVER ? <Tooltip title={title}>{children}</Tooltip> : children;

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
  <div className="work-panel__header" data-work-panel-drag>
    <div className="work-panel__heading" title="Kéo để di chuyển · nhấp đúp để về góc mặc định">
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
      <HeaderTooltip title="Tải lại">
        <button type="button" className="work-panel__icon-btn" onClick={onRefresh} aria-label="Tải lại">
          <ReloadOutlined spin={loading} />
        </button>
      </HeaderTooltip>
      <HeaderTooltip title={largeText ? "Chữ thường" : "Chữ to"}>
        <button
          type="button"
          className={`work-panel__icon-btn${largeText ? " work-panel__icon-btn--active" : ""}`}
          onClick={onToggleLargeText}
          aria-pressed={largeText}
          aria-label="Chữ to"
        >
          A+
        </button>
      </HeaderTooltip>
      <HeaderTooltip title={pinned ? "Bỏ ghim (bấm ra ngoài sẽ tự thu gọn)" : "Ghim (luôn mở khi chuyển trang)"}>
        <button
          type="button"
          className={`work-panel__icon-btn${pinned ? " work-panel__icon-btn--active" : ""}`}
          onClick={onTogglePinned}
          aria-pressed={pinned}
          aria-label="Ghim"
        >
          {pinned ? <PushpinFilled /> : <PushpinOutlined />}
        </button>
      </HeaderTooltip>
      <HeaderTooltip title="Thu gọn">
        <button type="button" className="work-panel__icon-btn" onClick={onCollapse} aria-label="Thu gọn">
          <MinusOutlined />
        </button>
      </HeaderTooltip>
    </div>
  </div>
);

export default WorkPanelHeader;
