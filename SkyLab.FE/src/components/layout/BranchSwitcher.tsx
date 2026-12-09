import React from "react";
import { Dropdown, type MenuProps } from "antd";
import Icon, { DownOutlined, CheckOutlined } from "../common/Icon";
import { ALL_BRANCHES, type BranchSummary } from "../../services/branchContext";
import "./BranchSwitcher.css";

export interface BranchSwitcherProps {
  branches: BranchSummary[];
  canViewAll: boolean;
  /** Lựa chọn hiện tại: id chi nhánh, "all" hoặc null */
  value: string | null;
  label: string;
  switching?: boolean;
  onSelect: (value: string) => void;
}

const NO_BRANCH_LABEL = "Chưa được phân công chi nhánh";

/** Ô "Chi nhánh: <tên>" trên header để đổi chi nhánh làm việc */
const BranchSwitcher: React.FC<BranchSwitcherProps> = ({
  branches,
  canViewAll,
  value,
  label,
  switching,
  onSelect,
}) => {
  const hasOptions = branches.length > 0 || canViewAll;

  if (!hasOptions) {
    return (
      <div className="branch-switcher branch-switcher--disabled" title={NO_BRANCH_LABEL}>
        <Icon name="building" />
        <span className="branch-switcher__text">{NO_BRANCH_LABEL}</span>
      </div>
    );
  }

  const renderLabel = (text: string, key: string) => (
    <span className="branch-switcher__option">
      <span>{text}</span>
      {key === value && <CheckOutlined className="branch-switcher__check" />}
    </span>
  );

  const items: MenuProps["items"] = [
    ...(canViewAll
      ? [
          { key: ALL_BRANCHES, label: renderLabel("Tất cả chi nhánh", ALL_BRANCHES) },
          ...(branches.length > 0 ? [{ type: "divider" as const }] : []),
        ]
      : []),
    ...branches.map((branch) => ({
      key: branch.id,
      label: renderLabel(branch.name, branch.id),
      title: branch.code,
    })),
  ];

  return (
    <Dropdown
      trigger={["click"]}
      disabled={switching}
      menu={{
        items,
        selectable: true,
        selectedKeys: value ? [value] : [],
        onClick: ({ key }) => onSelect(key),
      }}
    >
      <button type="button" className="branch-switcher" title={`Chi nhánh: ${label}`}>
        <Icon name="building" />
        <span className="branch-switcher__text">
          <span className="branch-switcher__prefix">Chi nhánh: </span>
          <strong>{label}</strong>
        </span>
        <DownOutlined className="branch-switcher__arrow" />
      </button>
    </Dropdown>
  );
};

export default BranchSwitcher;
