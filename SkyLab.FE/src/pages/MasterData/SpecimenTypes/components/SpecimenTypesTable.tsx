import React from "react";
import { Table, Input, Row, Col, Spin } from "antd";
import { SearchOutlined } from "../../../../components/common/Icon";
import type { ColumnsType } from "antd/es/table";
import { GroupedSpecimenTypeData } from "../types";

export interface SpecimenTypesTableProps {
  loading: boolean;
  groupedData: GroupedSpecimenTypeData[];
  specimenTypeColumns: ColumnsType<GroupedSpecimenTypeData>;
  searchText: string;
  onSearchChange: (value: string) => void;
}

// Danh sách phẳng nền mẫu — chỉ tiêu theo nền mẫu khai báo ở "Dịch vụ & Bảng giá"
const SpecimenTypesTable: React.FC<SpecimenTypesTableProps> = ({
  loading,
  groupedData,
  specimenTypeColumns,
  searchText,
  onSearchChange,
}) => {
  return (
    <>
      <Row
        gutter={[16, 16]}
        style={{ marginBottom: 16, padding: "16px 16px 0" }}
      >
        <Col xs={24} sm={12} md={8}>
          <Input
            placeholder="Tìm kiếm theo tên, mô tả, danh mục..."
            prefix={<SearchOutlined />}
            value={searchText}
            onChange={(e) => onSearchChange(e.target.value)}
            allowClear
          />
        </Col>
      </Row>

      <Spin spinning={loading}>
        <Table
          columns={specimenTypeColumns}
          dataSource={groupedData}
          rowKey="id"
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
      </Spin>
    </>
  );
};

export default SpecimenTypesTable;
