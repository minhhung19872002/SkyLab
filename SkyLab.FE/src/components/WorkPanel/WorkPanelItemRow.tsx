import React from "react";
import { RightOutlined } from "@ant-design/icons";
import { PRIORITY_LABELS, WORK_GROUPS, WorkItemView } from "./utils";

export interface WorkPanelItemRowProps {
  item: WorkItemView;
  /** Tab "Theo hợp đồng": số HĐ đã ở tiêu đề nhóm → dòng phụ hiện loại việc thay cho số HĐ */
  showContract: boolean;
  onItemClick: (event: React.MouseEvent<HTMLAnchorElement>, item: WorkItemView) => void;
}

const WorkPanelItemRow: React.FC<WorkPanelItemRowProps> = ({ item, showContract, onItemClick }) => {
  const lead = showContract ? item.contractNumber : WORK_GROUPS.find((g) => g.key === item.group)?.label;
  const meta = [lead, item.subtitle].filter(Boolean).join(" · ");
  const overdue = item.daysLeft !== null && item.daysLeft < 0;

  return (
    <li>
      <a
        href={item.link}
        className={`work-panel__item work-panel__item--${item.priority}`}
        onClick={(event) => onItemClick(event, item)}
        title={[item.title, meta].filter(Boolean).join("\n")}
      >
        <div className="work-panel__item-body">
          <div className="work-panel__item-title">{item.title}</div>
          {meta && <div className="work-panel__item-meta">{meta}</div>}
        </div>
        <div className="work-panel__item-tags">
          <span className={`work-panel__tag work-panel__tag--${item.priority}`}>{PRIORITY_LABELS[item.priority]}</span>
          {item.dueLabel && (
            <span className={`work-panel__tag work-panel__tag--due${overdue ? " work-panel__tag--overdue" : ""}`}>
              {item.dueLabel}
            </span>
          )}
        </div>
        <RightOutlined className="work-panel__item-arrow" />
      </a>
    </li>
  );
};

export default React.memo(WorkPanelItemRow);
