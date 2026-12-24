import React from "react";
import { Button } from "antd";
import TestingImageGroup, { type TestingImageGroupProps, type TestingImageGroupVm } from "./TestingImageGroup";

export interface TestingImagesSectionProps
  extends Omit<TestingImageGroupProps, "group" | "onToggle"> {
  groups: TestingImageGroupVm[];
  subtitle: string;
  /** Có hình nào người dùng được xoá → hiện nút "Chọn nhiều" */
  canPick: boolean;
  allOpen: boolean;
  onTogglePicking: () => void;
  onToggleAll: () => void;
  onToggleGroup: (groupKey: string) => void;
}

/** Phần "Hình trước / sau thử nghiệm": luôn có nhóm Chung + mỗi mẫu của công việc 1 nhóm. */
const TestingImagesSection: React.FC<TestingImagesSectionProps> = ({
  groups,
  subtitle,
  canPick,
  allOpen,
  onTogglePicking,
  onToggleAll,
  onToggleGroup,
  ...groupProps
}) => (
  <section className="tf-section" aria-label="Hình trước / sau thử nghiệm">
    <div className="tf-section-head">
      <div className="tf-section-head-text">
        <h3 className="tf-section-title">Hình trước / sau thử nghiệm</h3>
        <div className="tf-section-sub">{subtitle}</div>
      </div>
      {canPick && (
        <Button
          aria-pressed={groupProps.picking}
          type={groupProps.picking ? "primary" : "default"}
          ghost={groupProps.picking}
          onClick={onTogglePicking}
        >
          Chọn nhiều
        </Button>
      )}
      {groups.length > 1 && <Button onClick={onToggleAll}>{allOpen ? "Đóng tất cả" : "Mở tất cả"}</Button>}
    </div>
    {groups.map((group) => (
      <TestingImageGroup key={group.key} group={group} onToggle={onToggleGroup} {...groupProps} />
    ))}
  </section>
);

export default TestingImagesSection;
