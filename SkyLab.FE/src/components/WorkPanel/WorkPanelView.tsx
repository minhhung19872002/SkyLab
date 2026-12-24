import React from "react";
import WorkPanelHeader, { WorkPanelHeaderProps } from "./WorkPanelHeader";
import WorkPanelToolbar, { WorkPanelToolbarProps } from "./WorkPanelToolbar";
import WorkPanelList, { WorkPanelListProps } from "./WorkPanelList";
import WorkPanelPill from "./WorkPanelPill";
import "./WorkPanel.css";

export interface WorkPanelViewProps {
  open: boolean;
  total: number;
  urgentCount: number;
  largeText: boolean;
  panelRef: React.Ref<HTMLDivElement>;
  onOpen: () => void;
  header: WorkPanelHeaderProps;
  toolbar: WorkPanelToolbarProps;
  list: WorkPanelListProps;
}

/** Khung nổi "Việc cần làm": nút tròn khi thu gọn, khung danh sách khi mở */
const WorkPanelView: React.FC<WorkPanelViewProps> = ({
  open,
  total,
  urgentCount,
  largeText,
  panelRef,
  onOpen,
  header,
  toolbar,
  list,
}) => (
  <div className="work-panel-root" ref={panelRef}>
    {open ? (
      <section className={`work-panel${largeText ? " work-panel--large" : ""}`} aria-label="Việc cần làm">
        <WorkPanelHeader {...header} />
        <WorkPanelToolbar {...toolbar} />
        <WorkPanelList {...list} />
      </section>
    ) : (
      <WorkPanelPill total={total} urgentCount={urgentCount} onOpen={onOpen} />
    )}
  </div>
);

export default WorkPanelView;
