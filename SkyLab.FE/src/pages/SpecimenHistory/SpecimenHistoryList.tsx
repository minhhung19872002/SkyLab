import React from "react";
import { Table, Button, Space, Card, Input, Row, Col, Select } from "antd";
import { PlusOutlined, ReloadOutlined } from "../../components/common/Icon";
import { SpecimenStatus } from "../../types/specimenHistory";
import { useSpecimenHistoryList } from "./hooks";
import SpecimenHistoryFormModal from "./components/SpecimenHistoryFormModal";
import { authService } from "../../services/authService";
import { PERMISSIONS } from "../../constants/permissionMapping";
import "../../styles/ListCard.css";

const SpecimenHistoryList: React.FC = () => {
  const {
    data,
    loading,
    totalCount,
    currentPage,
    pageSize,
    searchInput,
    statusFilter,
    columns,
    isModalOpen,
    editingItem,
    form,
    specimens,
    specimensLoading,
    storageLocations,
    users,
    handleSpecimenSearch,
    loadData,
    handleSearch,
    handleSearchInputChange,
    handleClearSearch,
    handleStatusChange,
    handlePageChange,
    handleCreate,
    handleModalCancel,
    handleModalSubmit,
  } = useSpecimenHistoryList();

  return (
    <Card
      className="list-card"
      title="Lịch sử mẫu thử nghiệm"
      extra={
        <Space>
          <Button icon={<ReloadOutlined />} onClick={loadData} />
          {authService.hasPermission(PERMISSIONS.Specimens.Create) && (
            <Button type="primary" icon={<PlusOutlined />} onClick={handleCreate}>
              Thêm lịch sử
            </Button>
          )}
        </Space>
      }
    >
      {/* Search & Filter */}
      <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
        <Col xs={24} sm={12} md={8}>
          <Input.Search
            placeholder="Tìm kiếm theo mã mẫu, hành động, vị trí..."
            value={searchInput}
            onChange={(e) => handleSearchInputChange(e.target.value)}
            onSearch={handleSearch}
            onPressEnter={handleSearch}
            allowClear
            onClear={handleClearSearch}
            enterButton
          />
        </Col>
        <Col xs={24} sm={6} md={4}>
          <Select
            style={{ width: "100%" }}
            placeholder="Trạng thái"
            value={statusFilter}
            onChange={handleStatusChange}
          >
            <Select.Option value="all">Tất cả trạng thái</Select.Option>
            <Select.Option value={SpecimenStatus.Received}>
              Đã nhận
            </Select.Option>
            <Select.Option value={SpecimenStatus.Testing}>
              Đang thử nghiệm
            </Select.Option>
            <Select.Option value={SpecimenStatus.Storage}>
              Lưu kho
            </Select.Option>
            <Select.Option value={SpecimenStatus.Disposal}>
              Chờ hủy
            </Select.Option>
            <Select.Option value={SpecimenStatus.Destroyed}>
              Đã hủy
            </Select.Option>
            <Select.Option value={SpecimenStatus.ReturnedToCustomer}>
              Đã trả khách
            </Select.Option>
          </Select>
        </Col>
      </Row>

      <Table
        columns={columns}
        dataSource={data}
        rowKey="id"
        loading={loading}
        pagination={{
          current: currentPage,
          pageSize: pageSize,
          total: totalCount,
          pageSizeOptions: [50, 100, 150],
          showSizeChanger: true,
          showTotal: (total, range) => <>Hiển thị <b>{range[0]}-{range[1]}/{total}</b></>,
          onChange: handlePageChange,
        }}
        scroll={{ x: 1500 }}
      />

      {/* Create/Edit Modal */}
      <SpecimenHistoryFormModal
        open={isModalOpen}
        isEditing={!!editingItem}
        form={form}
        specimens={specimens}
        specimensLoading={specimensLoading}
        onSpecimenSearch={handleSpecimenSearch}
        storageLocations={storageLocations}
        users={users}
        onCancel={handleModalCancel}
        onSubmit={handleModalSubmit}
      />
    </Card>
  );
};

export default SpecimenHistoryList;
