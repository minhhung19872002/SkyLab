import React, { useState } from 'react';
import { Card, Table, Input, Button, Space, Row, Col, Alert } from 'antd';
import { PlusOutlined, ReloadOutlined, SafetyOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { useRoleManagementList } from './hooks';
import { getColumns, CreateRoleModal } from './components';
import { PATH_ROUTES } from '../../constants/routes';
import { authService } from '../../services/authService';
import { PERMISSIONS } from '../../constants/permissionMapping';
import { isAllBranchesSelected } from '../../services/branchContext';
import '../../styles/ListCard.css';

const RoleManagementList: React.FC = () => {
  const navigate = useNavigate();
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [searchValue, setSearchValue] = useState('');
  // "Tất cả chi nhánh": chỉ xem — nhóm quyền thuộc từng chi nhánh, muốn tạo/sửa/xoá phải chọn chi nhánh cụ thể.
  const isAllBranches = isAllBranchesSelected(authService.getUserInfo());

  const {
    roles,
    loading,
    totalCount,
    params,
    refresh,
    handleSearch,
    handlePageChange,
    handleCreate,
    handleDelete,
  } = useRoleManagementList();

  const columns = getColumns({
    onDelete: handleDelete,
    isAllBranches,
  });

  const handleSearchSubmit = () => {
    handleSearch(searchValue);
  };

  const handleRowDoubleClick = (record: { id: string }) => {
    navigate(PATH_ROUTES.roleManagement.detail(record.id));
  };

  return (
    <div className="page-wrapper">
      <Card
        className="list-card"
        title={
          <Space>
            <SafetyOutlined style={{ fontSize: 20 }} />
            <span>Quản lý truy cập</span>
          </Space>
        }
        extra={
          <Space>
            <Button
              icon={<ReloadOutlined />}
              onClick={refresh}
              loading={loading}
            >
              Làm mới
            </Button>
            {!isAllBranches && authService.hasPermission(PERMISSIONS.RoleManagement.Create) && (
              <Button
                type="primary"
                icon={<PlusOutlined />}
                onClick={() => setCreateModalOpen(true)}
              >
                Thêm nhóm mới
              </Button>
            )}
          </Space>
        }
      >
        {/* Alert nằm trong Row: CSS list-card chỉ thêm padding ngang cho Row đầu tiên của card body */}
        <Row gutter={[16, 16]} align="middle">
          {isAllBranches && (
            <Col span={24}>
              <Alert
                type="info"
                showIcon
                message="Đang xem nhóm quyền của tất cả chi nhánh (chỉ xem). Chọn một chi nhánh cụ thể để thêm, sửa hoặc xoá nhóm quyền."
              />
            </Col>
          )}
          <Col xs={24} sm={12} md={8}>
            <Input.Search
              placeholder="Tìm kiếm theo tên nhóm..."
              value={searchValue}
              onChange={(e) => setSearchValue(e.target.value)}
              onSearch={handleSearchSubmit}
              allowClear
              enterButton
            />
          </Col>
        </Row>

        <Table
          columns={columns}
          dataSource={roles}
          rowKey="id"
          loading={loading}
          pagination={{
            current: Math.floor((params.skipCount || 0) / (params.maxResultCount || 10)) + 1,
            pageSize: params.maxResultCount || 10,
            total: totalCount,
            onChange: handlePageChange,
            showSizeChanger: true,
            showTotal: (total, range) => <>Hiển thị <b>{range[0]}-{range[1]}/{total}</b></>,
            pageSizeOptions: [10, 50, 100, 150],
          }}
          onRow={(record) => ({
            onDoubleClick: () => handleRowDoubleClick(record),
            style: { cursor: 'pointer' },
          })}
          scroll={{ x: 650 }}
          size="middle"
        />
      </Card>

      <CreateRoleModal
        open={createModalOpen}
        onClose={() => setCreateModalOpen(false)}
        onCreate={handleCreate}
      />
    </div>
  );
};

export default RoleManagementList;
