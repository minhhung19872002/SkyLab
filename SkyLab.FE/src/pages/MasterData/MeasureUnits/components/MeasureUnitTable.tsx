import React from "react";
import { Table, Input, Row, Col } from "antd";
import { SearchOutlined } from "../../../../components/common/Icon";
import type { ColumnsType } from "antd/es/table";
import { MeasureUnitDto } from "../types";

export interface MeasureUnitTableProps {
  loading: boolean;
  data: MeasureUnitDto[];
  columns: ColumnsType<MeasureUnitDto>;
  searchText: string;
  onSearchChange: (value: string) => void;
}

const MeasureUnitTable: React.FC<MeasureUnitTableProps> = ({
  loading,
  data,
  columns,
  searchText,
  onSearchChange,
}) => (
  <>
    <Row gutter={[16, 16]} style={{ marginBottom: 16, padding: "16px 16px 0" }}>
      <Col xs={24} sm={12} md={8}>
        <Input
          placeholder="Tìm kiếm theo mã, tên ĐVT..."
          prefix={<SearchOutlined />}
          value={searchText}
          onChange={(e) => onSearchChange(e.target.value)}
          allowClear
        />
      </Col>
    </Row>

    <Table
      columns={columns}
      dataSource={data}
      rowKey="id"
      loading={loading}
      pagination={{
        pageSize: 50,
        showSizeChanger: true,
        pageSizeOptions: [50, 100, 150],
        showTotal: (total, range) => (
          <>
            Hiển thị{" "}
            <b>
              {range[0]}-{range[1]}/{total}
            </b>
          </>
        ),
      }}
    />
  </>
);

export default MeasureUnitTable;
