import React from "react";
import { Card, Space, Typography } from "antd";
import Icon from "../../../components/common/Icon";
import BranchesToolbar, { type BranchesToolbarProps } from "./BranchesToolbar";
import BranchTable, { type BranchTableProps } from "./BranchTable";
import BranchFormModal, { type BranchFormModalProps } from "./BranchFormModal";
import "../../../styles/ListCard.css";
import "./Branches.css";

const { Text } = Typography;

export interface BranchesViewProps {
  toolbar: BranchesToolbarProps;
  table: BranchTableProps;
  form: BranchFormModalProps;
}

/** Trang "Quản trị doanh nghiệp" — hiện tại chỉ có danh sách chi nhánh */
const BranchesView: React.FC<BranchesViewProps> = ({ toolbar, table, form }) => (
  <div className="branches-page">
    <Card
      className="list-card"
      title={
        <Space align="center">
          <Icon name="building" style={{ fontSize: 20 }} />
          <div>
            <div>Quản trị doanh nghiệp</div>
            <Text type="secondary" style={{ fontSize: 13, fontWeight: 400 }}>
              Danh sách chi nhánh của doanh nghiệp. Dữ liệu nghiệp vụ được tách riêng theo từng chi nhánh.
            </Text>
          </div>
        </Space>
      }
    >
      <BranchesToolbar {...toolbar} />
      <BranchTable {...table} />
    </Card>
    <BranchFormModal {...form} />
  </div>
);

export default BranchesView;
