import React from "react";
import { Alert, AutoComplete, Button, Form, Input, Select, Tag, Tooltip } from "antd";
import { Controller, type Control } from "react-hook-form";
import { DeleteOutlined, PlusOutlined } from "../../../components/common/Icon";
import type { EmployeeFormData } from "../schemas/employeeSchema";
import FormSection from "./FormSection";
import RolePicker from "../components/RolePicker";
import { getRoleColor, getRoleLabel, type SelectOption } from "./utils";

/** Dữ liệu hiển thị cho 1 dòng phân công (tính sẵn ở hook) */
export interface AssignmentRowView {
  key: string;
  index: number;
  readOnly: boolean;
  /** Đang là giám đốc chi nhánh của dòng này → khoá chi nhánh, chức vụ, không gỡ được */
  isDirector: boolean;
  isAllBranches: boolean;
  branchValue: string | null;
  branchLabel: string | null;
  departmentLabel: string | null;
  position: string | null;
  roleNames: string[];
  branchOptions: SelectOption[];
  departmentOptions: SelectOption[];
  roleOptions: SelectOption[];
  canRemove: boolean;
  branchError?: string;
  departmentError?: string;
  rolesError?: string;
}

export interface BranchAssignmentSectionProps {
  number: number;
  control: Control<EmployeeFormData>;
  rows: AssignmentRowView[];
  summary: string;
  hasAllBranchesRow: boolean;
  canAddRow: boolean;
  showCollapsedNotice: boolean;
  listError: string | null;
  positionOptions: string[];
  onBranchChange: (index: number, value: string | null) => void;
  onAddRow: () => void;
  onRemoveRow: (index: number) => void;
}

const READ_ONLY_TOOLTIP = "Chi nhánh ngoài phạm vi quản lý của bạn — giữ nguyên khi lưu";
const DIRECTOR_TOOLTIP = "Đang là giám đốc chi nhánh này. Đổi giám đốc ở Quản lý chi nhánh trước.";

const removeTooltip = (row: AssignmentRowView): string =>
  row.isDirector ? DIRECTOR_TOOLTIP : row.canRemove ? "Gỡ dòng" : "Cần ít nhất 1 dòng";

const ReadOnlyRow: React.FC<{ row: AssignmentRowView }> = ({ row }) => (
  <div className="branch-assignment-row">
    <div className="branch-assignment-cell branch-assignment-readonly">
      <Tooltip title={READ_ONLY_TOOLTIP}>
        <span>{row.branchLabel ?? "-"}</span>
      </Tooltip>
      <Tag style={{ marginInlineStart: 4 }}>Chỉ xem</Tag>
    </div>
    <div className="branch-assignment-cell branch-assignment-readonly">{row.departmentLabel || "-"}</div>
    <div className="branch-assignment-cell branch-assignment-readonly">{row.position || "-"}</div>
    <div className="branch-assignment-cell branch-assignment-readonly">
      {row.roleNames.length > 0
        ? row.roleNames.map((r) => (
            <Tag key={r} className="employee-role-tag" style={{ backgroundColor: getRoleColor(r) }}>
              {getRoleLabel(r)}
            </Tag>
          ))
        : "-"}
    </div>
    <div className="branch-assignment-row-end">
      <Tooltip title={READ_ONLY_TOOLTIP}>
        <Button type="text" icon={<DeleteOutlined />} disabled aria-label="Gỡ dòng" />
      </Tooltip>
    </div>
  </div>
);

const EditableRow: React.FC<{
  row: AssignmentRowView;
  control: Control<EmployeeFormData>;
  positionOptions: string[];
  onBranchChange: (index: number, value: string | null) => void;
  onRemoveRow: (index: number) => void;
}> = ({ row, control, positionOptions, onBranchChange, onRemoveRow }) => (
  <div className="branch-assignment-row">
    <div className="branch-assignment-cell">
      <Form.Item validateStatus={row.branchError ? "error" : ""} help={row.branchError}>
        <Tooltip title={row.isDirector ? DIRECTOR_TOOLTIP : undefined}>
          <Select
            value={row.branchValue ?? undefined}
            onChange={(value: string) => onBranchChange(row.index, value ?? null)}
            options={row.branchOptions}
            placeholder="Chọn chi nhánh"
            disabled={row.isDirector}
            showSearch
            optionFilterProp="label"
            style={{ width: "100%" }}
          />
        </Tooltip>
      </Form.Item>
    </div>
    <div className="branch-assignment-cell">
      <Form.Item validateStatus={row.departmentError ? "error" : ""} help={row.departmentError}>
        <Controller
          name={`branchAssignments.${row.index}.departmentId`}
          control={control}
          render={({ field }) => (
            <Select
              value={field.value ?? undefined}
              onChange={(value?: string) => field.onChange(value ?? null)}
              onBlur={field.onBlur}
              options={row.departmentOptions}
              disabled={!row.branchValue}
              placeholder={
                !row.branchValue
                  ? "Chọn chi nhánh trước"
                  : row.isAllBranches
                    ? "Phòng ban (không bắt buộc)"
                    : "Chọn phòng ban"
              }
              notFoundContent="Chi nhánh chưa có phòng ban"
              showSearch
              optionFilterProp="label"
              allowClear
              style={{ width: "100%" }}
            />
          )}
        />
      </Form.Item>
    </div>
    <div className="branch-assignment-cell">
      <Form.Item>
        <Controller
          name={`branchAssignments.${row.index}.position`}
          control={control}
          render={({ field }) =>
            row.isDirector ? (
              <Tooltip title={DIRECTOR_TOOLTIP}>
                <Input value={field.value ?? ""} disabled />
              </Tooltip>
            ) : (
            <AutoComplete
              value={field.value ?? ""}
              onChange={(value: string) => field.onChange(value || null)}
              onBlur={field.onBlur}
              options={positionOptions.map((p) => ({ value: p }))}
              filterOption={(input, option) =>
                String(option?.value ?? "").toLowerCase().includes(input.toLowerCase())
              }
              placeholder="Chức vụ"
              allowClear
              style={{ width: "100%" }}
            />
            )
          }
        />
      </Form.Item>
    </div>
    <div className="branch-assignment-cell">
      <Form.Item validateStatus={row.rolesError ? "error" : ""} help={row.rolesError}>
        <Controller
          name={`branchAssignments.${row.index}.roleNames`}
          control={control}
          render={({ field }) => (
            <RolePicker
              value={field.value ?? []}
              onChange={field.onChange}
              onBlur={field.onBlur}
              options={row.roleOptions}
              status={row.rolesError ? "error" : undefined}
              ariaLabel={`Chọn nhóm quyền, dòng ${row.index + 1}`}
            />
          )}
        />
      </Form.Item>
    </div>
    <div className="branch-assignment-row-end">
      <Tooltip title={removeTooltip(row)}>
        <Button
          type="text"
          danger
          icon={<DeleteOutlined />}
          disabled={!row.canRemove}
          onClick={() => onRemoveRow(row.index)}
          aria-label="Gỡ dòng"
        />
      </Tooltip>
    </div>
  </div>
);

const BranchAssignmentSection: React.FC<BranchAssignmentSectionProps> = ({
  number,
  control,
  rows,
  summary,
  hasAllBranchesRow,
  canAddRow,
  showCollapsedNotice,
  listError,
  positionOptions,
  onBranchChange,
  onAddRow,
  onRemoveRow,
}) => (
  <FormSection
    number={number}
    title="Phân công chi nhánh làm việc"
    subtitle="Mỗi chi nhánh có phòng ban, chức vụ riêng và có thể gán nhiều nhóm quyền để dùng được nhiều chức năng hơn."
    extra={
      <Tag color="blue" className="branch-assignment-summary" role="status">
        {summary}
      </Tag>
    }
  >
    <div className="branch-assignment-table">
      <div className="branch-assignment-row branch-assignment-head-row">
        <div className="branch-assignment-head required">Chi nhánh</div>
        <div className={`branch-assignment-head${hasAllBranchesRow ? "" : " required"}`}>Phòng ban</div>
        <div className="branch-assignment-head">Chức vụ</div>
        <div className="branch-assignment-head required">Nhóm quyền</div>
        <div />
      </div>
      {rows.map((row) =>
        row.readOnly ? (
          <ReadOnlyRow key={row.key} row={row} />
        ) : (
          <EditableRow
            key={row.key}
            row={row}
            control={control}
            positionOptions={positionOptions}
            onBranchChange={onBranchChange}
            onRemoveRow={onRemoveRow}
          />
        )
      )}
    </div>

    {listError && <div className="branch-assignment-list-error">{listError}</div>}

    {showCollapsedNotice && (
      <Alert
        type="warning"
        showIcon
        title='Đã chọn "Tất cả chi nhánh" nên các dòng chi nhánh riêng lẻ được gỡ, vì đã nằm trong phạm vi này.'
      />
    )}
    {hasAllBranchesRow && (
      <Alert
        type="info"
        showIcon
        title='Dòng "Tất cả chi nhánh" áp dụng cho mọi chi nhánh, kể cả chi nhánh tạo thêm sau này. Cần quyền khác nhau ở từng chi nhánh thì đổi sang chọn từng chi nhánh.'
      />
    )}

    {canAddRow && (
      <div className="branch-assignment-footer">
        <Button type="dashed" icon={<PlusOutlined />} onClick={onAddRow}>
          Thêm chi nhánh
        </Button>
        <span className="branch-assignment-hint">
          Cần ít nhất 1 dòng. Chi nhánh đã gán không chọn lại được ở dòng khác.
        </span>
      </div>
    )}
  </FormSection>
);

export default BranchAssignmentSection;
