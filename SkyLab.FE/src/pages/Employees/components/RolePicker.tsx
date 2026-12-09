import React, { useMemo, useState } from "react";
import { Button, Checkbox, Input, Popover, Tag, Tooltip } from "antd";
import { DownOutlined } from "../../../components/common/Icon";
import { getRoleColor, getRoleLabel, groupRoleOptions, type SelectOption } from "../Employees/utils";

export interface RolePickerProps {
  value: string[];
  onChange: (value: string[]) => void;
  onBlur?: () => void;
  options: SelectOption[];
  status?: "error";
  /** Nhãn cho trình đọc màn hình, vd "Chọn nhóm quyền, dòng 2" */
  ariaLabel: string;
}

const VISIBLE_CHIPS = 2;

/**
 * Bộ chọn nhiều nhóm quyền: ô hiển thị 2 chip + "+N", bấm mở popover có ô tìm (không phân biệt dấu),
 * danh sách checkbox chia theo nhóm, và nút "Bỏ chọn hết" / "Xong".
 * Là 1 control độc lập (như Select): chỉ giữ trạng thái giao diện (mở/đóng, từ khóa), giá trị do form quản.
 * Nhóm quyền bị khóa (option disabled) vẫn hiện đã chọn, không bỏ được — kể cả khi "Bỏ chọn hết".
 */
const RolePicker: React.FC<RolePickerProps> = ({ value, onChange, onBlur, options, status, ariaLabel }) => {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState("");

  const selected = useMemo(() => new Set(value.map((v) => v.toLowerCase())), [value]);
  const groups = useMemo(() => groupRoleOptions(options, query), [options, query]);
  const lockedValues = useMemo(
    () => value.filter((v) => options.some((o) => o.disabled && o.value.toLowerCase() === v.toLowerCase())),
    [value, options]
  );

  const handleOpenChange = (next: boolean) => {
    setOpen(next);
    if (!next) {
      setQuery("");
      onBlur?.();
    }
  };

  const toggle = (optionValue: string, checked: boolean) =>
    onChange(
      checked
        ? [...value, optionValue]
        : value.filter((v) => v.toLowerCase() !== optionValue.toLowerCase())
    );

  const content = (
    <div className="role-picker-panel">
      <Input
        allowClear
        autoFocus
        placeholder="Tìm nhóm quyền..."
        aria-label="Tìm nhóm quyền"
        value={query}
        onChange={(e) => setQuery(e.target.value)}
      />
      <div className="role-picker-list">
        {groups.length === 0 ? (
          <div className="role-picker-empty">Không tìm thấy nhóm quyền phù hợp. Thử từ khóa khác.</div>
        ) : (
          groups.map((group) => (
            <div key={group.title} role="group" aria-label={group.title}>
              <div className="role-picker-group-title">{group.title}</div>
              {group.options.map((option) => {
                const checked = selected.has(option.value.toLowerCase());
                const item = (
                  <Checkbox
                    className={`role-picker-item${checked ? " is-checked" : ""}`}
                    checked={checked}
                    disabled={option.disabled}
                    onChange={(e) => toggle(option.value, e.target.checked)}
                  >
                    {option.label}
                  </Checkbox>
                );
                return option.title ? (
                  <Tooltip key={option.value} title={option.title} placement="left">
                    {item}
                  </Tooltip>
                ) : (
                  <React.Fragment key={option.value}>{item}</React.Fragment>
                );
              })}
            </div>
          ))
        )}
      </div>
      <div className="role-picker-footer">
        <span className="role-picker-count">Đã chọn {value.length} nhóm quyền</span>
        <span className="role-picker-actions">
          <Button size="small" onClick={() => onChange(lockedValues)} disabled={value.length === lockedValues.length}>
            Bỏ chọn hết
          </Button>
          <Button size="small" type="primary" onClick={() => handleOpenChange(false)}>
            Xong
          </Button>
        </span>
      </div>
    </div>
  );

  const hiddenCount = value.length - VISIBLE_CHIPS;

  return (
    <Popover
      open={open}
      onOpenChange={handleOpenChange}
      trigger="click"
      placement="bottomRight"
      arrow={false}
      destroyOnHidden
      rootClassName="role-picker-popover"
      content={content}
    >
      <button
        type="button"
        className={`role-picker-trigger${open ? " is-open" : ""}${status === "error" ? " is-error" : ""}`}
        aria-haspopup="dialog"
        aria-expanded={open}
        aria-label={ariaLabel}
      >
        {value.length === 0 ? (
          <span className="role-picker-placeholder">Chọn nhóm quyền</span>
        ) : (
          value.slice(0, VISIBLE_CHIPS).map((role) => (
            <Tag key={role} className="employee-role-tag" style={{ backgroundColor: getRoleColor(role) }}>
              {getRoleLabel(role)}
            </Tag>
          ))
        )}
        {hiddenCount > 0 && <Tag className="role-picker-more">+{hiddenCount}</Tag>}
        <DownOutlined className="role-picker-arrow" />
      </button>
    </Popover>
  );
};

export default RolePicker;
