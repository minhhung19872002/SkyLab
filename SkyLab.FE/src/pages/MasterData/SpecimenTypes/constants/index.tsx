import { Button, Space, Tag, Tooltip, Popconfirm } from "antd";
import {
  EditOutlined,
  DeleteOutlined,
} from "../../../../components/common/Icon";
import type { ColumnsType } from "antd/es/table";
import { GroupedSpecimenTypeData } from "../types";
import { authService } from "../../../../services/authService";
import { PERMISSIONS } from "../../../../constants/permissionMapping";
import MasterDataHistoryButton from "../../../../components/common/MasterDataHistory/MasterDataHistoryButton";

export const DEFAULT_PAGE_SIZE = 50;

// Columns cho bảng nền mẫu (flat list với cột danh mục)
export const getSpecimenTypeColumns = (
  handleEdit: (record: GroupedSpecimenTypeData) => void,
  handleDelete: (id: string) => void
): ColumnsType<GroupedSpecimenTypeData> => [
  {
    title: "Tên nền mẫu",
    dataIndex: "name",
    key: "name",
    width: 200,
  },
  {
    title: "Danh mục nền mẫu",
    dataIndex: "sampleTypeCategoryName",
    key: "sampleTypeCategoryName",
    width: 180,
    ellipsis: true,
    render: (categoryName: string | undefined) => categoryName || "-",
  },
  {
    title: "Mô tả",
    dataIndex: "description",
    key: "description",
    ellipsis: {
      showTitle: false,
    },
    render: (description: string | undefined) => (
      <Tooltip placement="topLeft" title={description}>
        {description || "-"}
      </Tooltip>
    ),
  },
  {
    title: "Trạng thái",
    dataIndex: "isActive",
    key: "isActive",
    width: 100,
    render: (isActive: boolean) => (
      <Tag color={isActive ? "green" : "red"}>
        {isActive ? "Hoạt động" : "Ngừng"}
      </Tag>
    ),
  },
  {
    title: "Thao tác",
    key: "actions",
    width: 130,
    render: (_, record) => {
      const canEdit = authService.hasPermission(PERMISSIONS.MasterData.Edit);
      const canDelete = authService.hasPermission(PERMISSIONS.MasterData.Delete);

      return (
        <Space size="small">
          <MasterDataHistoryButton
            entityType="specimenTypes"
            entityId={record.id}
            title={record.name}
          />
          {canEdit && (
            <Tooltip title="Sửa">
              <Button
                type="link"
                size="small"
                icon={<EditOutlined />}
                onClick={(e) => {
                  e.stopPropagation();
                  handleEdit(record);
                }}
              />
            </Tooltip>
          )}
          {canDelete && (
            <Popconfirm
              title="Bạn có chắc chắn muốn xóa nền mẫu này?"
              onConfirm={(e) => {
                e?.stopPropagation();
                handleDelete(record.id);
              }}
              onCancel={(e) => e?.stopPropagation()}
              okText="Có"
              cancelText="Không"
            >
              <Button
                type="link"
                size="small"
                danger
                icon={<DeleteOutlined />}
                onClick={(e) => e.stopPropagation()}
              />
            </Popconfirm>
          )}
        </Space>
      );
    },
  },
];
