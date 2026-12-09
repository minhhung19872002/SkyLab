import React from "react";
import { Alert, Button, Form, Modal, Space, Spin, Typography } from "antd";
import type { Control, FieldErrors } from "react-hook-form";
import AsyncSubmitButton from "../../../components/common/AsyncSubmitButton";
import type { EmployeeFormData } from "../schemas/employeeSchema";
import BranchAssignmentSection, { type AssignmentRowView } from "./BranchAssignmentSection";
import EmployeeGeneralSection from "./EmployeeGeneralSection";
import PasswordSection from "./PasswordSection";

export type { AssignmentRowView } from "./BranchAssignmentSection";

const { Text } = Typography;

export interface EmployeeFormModalProps {
  open: boolean;
  mode: "create" | "edit";
  /** Đang tải danh mục phân công / chi tiết nhân viên */
  preparing: boolean;
  optionsError: string | null;
  employeeName: string | null;
  employeeUsername: string | null;
  control: Control<EmployeeFormData>;
  errors: FieldErrors<EmployeeFormData>;
  isTemporaryAccount: boolean;
  passwordMode: "auto" | "manual";
  assignments: AssignmentRowView[];
  assignmentSummary: string;
  hasAllBranchesRow: boolean;
  canAddRow: boolean;
  showCollapsedNotice: boolean;
  assignmentListError: string | null;
  positionOptions: string[];
  onBranchChange: (index: number, value: string | null) => void;
  onAddRow: () => void;
  onRemoveRow: (index: number) => void;
  onCancel: () => void;
  /** Tự try/catch bên trong, không ném lỗi */
  onSubmit: () => Promise<void>;
}

const EmployeeFormModal: React.FC<EmployeeFormModalProps> = ({
  open,
  mode,
  preparing,
  optionsError,
  employeeName,
  employeeUsername,
  control,
  errors,
  isTemporaryAccount,
  passwordMode,
  assignments,
  assignmentSummary,
  hasAllBranchesRow,
  canAddRow,
  showCollapsedNotice,
  assignmentListError,
  positionOptions,
  onBranchChange,
  onAddRow,
  onRemoveRow,
  onCancel,
  onSubmit,
}) => {
  const isEditing = mode === "edit";
  const subtitle =
    isEditing && employeeName ? `${employeeName}${employeeUsername ? ` · @${employeeUsername}` : ""}` : null;

  return (
    <Modal
      open={open}
      width={1000}
      destroyOnHidden
      maskClosable={false}
      className="employee-form-modal"
      onCancel={onCancel}
      // Form cao hơn màn hình → chỉ cuộn phần thân, giữ tiêu đề + nút luôn trong khung nhìn
      styles={{ body: { maxHeight: "calc(100vh - 200px)", overflowY: "auto", overflowX: "hidden" } }}
      title={
        <div>
          <div>{isEditing ? "Chỉnh sửa nhân viên" : "Thêm nhân viên mới"}</div>
          {subtitle && (
            <Text type="secondary" style={{ fontSize: 13, fontWeight: 400 }}>
              {subtitle}
            </Text>
          )}
        </div>
      }
      footer={
        <Space>
          <Button onClick={onCancel}>Hủy</Button>
          <AsyncSubmitButton
            label={isEditing ? "Cập nhật" : "Tạo mới"}
            onSubmit={onSubmit}
            disabled={preparing || !!optionsError}
          />
        </Space>
      }
    >
      {optionsError && <Alert type="error" showIcon title={optionsError} style={{ marginBottom: 16 }} />}
      <Spin spinning={preparing}>
        <Form layout="vertical" component="div" className="employee-form">
          <EmployeeGeneralSection
            number={1}
            isEditing={isEditing}
            control={control}
            errors={errors}
            isTemporaryAccount={isTemporaryAccount}
          />
          <BranchAssignmentSection
            number={2}
            control={control}
            rows={assignments}
            summary={assignmentSummary}
            hasAllBranchesRow={hasAllBranchesRow}
            canAddRow={canAddRow}
            showCollapsedNotice={showCollapsedNotice}
            listError={assignmentListError}
            positionOptions={positionOptions}
            onBranchChange={onBranchChange}
            onAddRow={onAddRow}
            onRemoveRow={onRemoveRow}
          />
          {!isEditing && (
            <PasswordSection number={3} control={control} errors={errors} passwordMode={passwordMode} />
          )}
        </Form>
      </Spin>
    </Modal>
  );
};

export default EmployeeFormModal;
