import React from "react";
import { Button, Card } from "antd";
import Icon, { PlusOutlined } from "../../../components/common/Icon";
import type { BranchStatsDto } from "../../../services/branchService";
import EmployeeFormModal, { type EmployeeFormModalProps } from "../../Employees/Employees/EmployeeFormModal";
import BranchStatsCards from "./BranchStatsCards";
import BranchesToolbar, { type BranchesToolbarProps } from "./BranchesToolbar";
import BranchTable, { type BranchTableProps } from "./BranchTable";
import BranchFormModal, { type BranchFormModalProps } from "./BranchFormModal";
import "../../../styles/ListCard.css";
import "../../Dashboard/Dashboard.css";
import "../../Employees/Employees/Employees.css";
import "./Branches.css";

export interface BranchesViewProps {
  stats: BranchStatsDto;
  canCreate: boolean;
  onAdd: () => void;
  toolbar: BranchesToolbarProps;
  table: BranchTableProps;
  form: BranchFormModalProps;
  /** Form "Tạo nhân viên mới" (chế độ nháp) mở từ phần giám đốc chi nhánh */
  employeeForm: EmployeeFormModalProps;
}

/** Trang "Quản lý chi nhánh" */
const BranchesView: React.FC<BranchesViewProps> = ({
  stats,
  canCreate,
  onAdd,
  toolbar,
  table,
  form,
  employeeForm,
}) => (
  <div className="branches-page">
    <BranchStatsCards stats={stats} />
    <Card
      className="list-card"
      title="Quản lý chi nhánh"
      extra={
        canCreate && (
          <Button type="primary" icon={<PlusOutlined />} onClick={onAdd}>
            Thêm chi nhánh
          </Button>
        )
      }
    >
      <BranchesToolbar {...toolbar} />
      <div className="branches-info-line">
        <Icon name="info-circle" />
        <span>Mỗi chi nhánh luôn có đúng 1 giám đốc. Muốn thay người, bấm Sửa và chọn giám đốc khác.</span>
      </div>
      <BranchTable {...table} />
    </Card>
    <BranchFormModal {...form} />
    <EmployeeFormModal {...employeeForm} />
  </div>
);

export default BranchesView;
