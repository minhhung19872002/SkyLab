import React from "react";
import { Col, Empty, Row, Table, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import { CheckOutlined } from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketItemDto } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import SampleEntryFields from "./SampleEntryFields";
import { SampleDraft, SpecimenTypeOption } from "./utils";

const { Text } = Typography;

export interface BulkEntryPanelProps {
  /** Các mẫu chưa lấy */
  items: SamplingTicketItemDto[];
  ticketStatus: SamplingTicketDisplayStatus;
  selectedIds: string[];
  draft: SampleDraft;
  specimenTypes: SpecimenTypeOption[];
  canEdit: boolean;
  /** Đã bấm áp dụng mà chưa chọn mẫu */
  selectionError: boolean;
  onSelectionChange: (ids: string[]) => void;
  onDraftChange: (patch: Partial<SampleDraft>) => void;
  onApply: () => Promise<void>;
}

/** Chế độ "Nhập nhiều mẫu cùng lúc" (desktop): chọn mẫu bên trái, nhập thông tin chung bên phải */
const BulkEntryPanel: React.FC<BulkEntryPanelProps> = ({
  items,
  ticketStatus,
  selectedIds,
  draft,
  specimenTypes,
  canEdit,
  selectionError,
  onSelectionChange,
  onDraftChange,
  onApply,
}) => {
  if (items.length === 0) {
    return <Empty description="Tất cả mẫu đã được lấy" />;
  }
  const columns: ColumnsType<SamplingTicketItemDto> = [
    { title: "Mã mẫu", dataIndex: "sampleCode", width: 120, render: (v) => <b>{v}</b> },
    { title: "Tên mẫu", dataIndex: "sampleName", ellipsis: true },
    { title: "Nền mẫu", dataIndex: "specimenTypeName", width: 130, render: (v) => v || "—" },
    { title: "Lượng mẫu", dataIndex: "quantity", width: 120, render: (v) => v || "—" },
    {
      title: "Trạng thái",
      key: "st",
      width: 120,
      render: () => <SamplingStatusTag status={ticketStatus} size="small" />,
    },
  ];
  return (
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={13}>
        <Table
          rowKey="id"
          size="small"
          bordered
          columns={columns}
          dataSource={items}
          pagination={items.length > 15 ? { pageSize: 15, showSizeChanger: false } : false}
          scroll={{ x: 620 }}
          rowSelection={{
            selectedRowKeys: selectedIds,
            onChange: (keys) => onSelectionChange(keys as string[]),
            getCheckboxProps: () => ({ disabled: !canEdit }),
          }}
          onRow={(r) => ({
            onClick: () =>
              canEdit &&
              onSelectionChange(
                selectedIds.includes(r.id) ? selectedIds.filter((x) => x !== r.id) : [...selectedIds, r.id]
              ),
            style: { cursor: canEdit ? "pointer" : undefined },
          })}
        />
      </Col>
      <Col xs={24} xl={11}>
        <div className="detail-section">
          <Typography.Title level={5}>Áp dụng cho {selectedIds.length} mẫu đã chọn</Typography.Title>
          {selectionError && selectedIds.length === 0 && (
            <Text type="danger" style={{ display: "block", marginBottom: 8 }}>
              Chọn ít nhất 1 mẫu ở bảng bên trái
            </Text>
          )}
          <SampleEntryFields
            draft={draft}
            specimenTypes={specimenTypes}
            disabled={!canEdit}
            imageHint="Cần tối thiểu 1 hình ảnh"
            onChange={onDraftChange}
          />
          <div style={{ marginTop: 16 }}>
            <AsyncButton type="primary" block icon={<CheckOutlined />} disabled={!canEdit} onClick={onApply}>
              {selectedIds.length > 0 ? `Xác nhận đã lấy ${selectedIds.length} mẫu` : "Xác nhận đã lấy mẫu"}
            </AsyncButton>
            <Text type="secondary" style={{ display: "block", marginTop: 6, fontSize: 12 }}>
              Thông tin trên sẽ ghi đè cho tất cả mẫu đã chọn (ô để trống sẽ xoá giá trị cũ). Sau khi lưu vẫn
              sửa riêng từng mẫu được.
            </Text>
          </div>
        </div>
      </Col>
    </Row>
  );
};

export default BulkEntryPanel;
