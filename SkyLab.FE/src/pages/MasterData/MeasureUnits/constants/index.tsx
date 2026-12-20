import { Button, Space, Tag, Popconfirm, Tooltip } from "antd";
import {
  EditOutlined,
  DeleteOutlined,
  CheckCircleOutlined,
  StopOutlined,
} from "../../../../components/common/Icon";
import type { ColumnsType } from "antd/es/table";
import { MeasureUnitDto } from "../types";
import { authService } from "../../../../services/authService";
import { PERMISSIONS } from "../../../../constants/permissionMapping";
import MasterDataHistoryButton from "../../../../components/common/MasterDataHistory/MasterDataHistoryButton";
import { MeasureUnitLabel, catalogUnitHtml } from "../../../../components/common/MeasureUnitSelect";

export const getMeasureUnitColumns = (
  handleEdit: (record: MeasureUnitDto) => void,
  handleDelete: (id: string) => void,
  handleToggleActive: (record: MeasureUnitDto) => void
): ColumnsType<MeasureUnitDto> => {
  const canEdit = authService.hasPermission(PERMISSIONS.MasterData.Edit);
  const canDelete = authService.hasPermission(PERMISSIONS.MasterData.Delete);

  return [
    {
      title: "STT",
      key: "index",
      width: 60,
      align: "center",
      render: (_, __, index) => index + 1,
    },
    {
      title: "Mã ĐVT",
      dataIndex: "code",
      key: "code",
      width: 140,
    },
    {
      title: "Tên ĐVT",
      dataIndex: "name",
      key: "name",
      ellipsis: { showTitle: false },
      render: (_, record) => (
        <span title={record.name}>
          <MeasureUnitLabel value={catalogUnitHtml(record)} />
        </span>
      ),
    },
    {
      title: "Trạng thái",
      dataIndex: "isActive",
      key: "isActive",
      width: 120,
      render: (isActive: boolean) => (
        <Tag color={isActive ? "green" : "red"}>{isActive ? "Hoạt động" : "Ngừng"}</Tag>
      ),
    },
    // Cột thao tác luôn hiển thị (Lịch sử) + Sửa/Xóa theo quyền
    {
      title: "Thao tác",
      key: "actions",
      width: 160,
      render: (_, record) => (
        <Space size="small">
          <MasterDataHistoryButton entityType="measureUnits" entityId={record.id} title={record.name} />
          {canEdit && (
            <>
              <Tooltip title="Sửa">
                <Button type="link" size="small" icon={<EditOutlined />} onClick={() => handleEdit(record)} />
              </Tooltip>
              <Tooltip title={record.isActive ? "Ngừng hoạt động" : "Kích hoạt"}>
                <Button
                  type="link"
                  size="small"
                  icon={record.isActive ? <StopOutlined /> : <CheckCircleOutlined />}
                  onClick={() => handleToggleActive(record)}
                  style={{ color: record.isActive ? "#faad14" : "#52c41a" }}
                />
              </Tooltip>
            </>
          )}
          {canDelete && (
            <Popconfirm
              title="Xóa đơn vị tính này?"
              description="Dữ liệu đã chọn ĐVT này vẫn giữ nguyên tên đã lưu."
              onConfirm={() => handleDelete(record.id)}
              okText="Xóa"
              cancelText="Hủy"
            >
              <Tooltip title="Xóa">
                <Button type="link" size="small" danger icon={<DeleteOutlined />} />
              </Tooltip>
            </Popconfirm>
          )}
        </Space>
      ),
    },
  ];
};
