import React from "react";
import { Collapse, Descriptions, Empty, Modal, Spin, Table, Tag, Typography } from "antd";
import type { AuditLogActionDto, AuditLogDto, EntityChangeDto } from "../../../services/auditLogService";
import { HttpMethodTag, StatusCodeTag } from "./AuditLogTags";
import {
  CHANGE_TYPE_LABELS,
  formatDateTime,
  formatIp,
  formatPropertyValue,
  formatUserName,
  shortTypeName,
} from "./utils";

const { Text } = Typography;

export interface AuditLogDetailModalProps {
  open: boolean;
  /** Dòng đang xem: hiện ngay thông tin cơ bản, phần chi tiết thay vào khi tải xong */
  log: AuditLogDto | null;
  /** Đang tải lỗi / action / thay đổi dữ liệu (danh sách không trả các phần này) */
  loading: boolean;
  onClose: () => void;
}

const preStyle: React.CSSProperties = {
  whiteSpace: "pre-wrap",
  wordBreak: "break-all",
  maxHeight: 300,
  overflow: "auto",
  margin: 0,
  fontSize: 12,
};

const EntityChangeBlock: React.FC<{ change: EntityChangeDto }> = ({ change }) => {
  const type = CHANGE_TYPE_LABELS[change.changeType ?? ""];
  return (
    <div style={{ marginTop: 12 }}>
      <Tag color={type?.color ?? "default"}>{type?.label ?? change.changeType}</Tag>
      <Text strong>{shortTypeName(change.entityTypeFullName)}</Text>
      {change.entityId && (
        <Text type="secondary" copyable={{ text: change.entityId }} style={{ marginLeft: 8, fontSize: 12 }}>
          #{change.entityId}
        </Text>
      )}
      {change.propertyChanges && change.propertyChanges.length > 0 && (
        <Table
          style={{ marginTop: 8 }}
          dataSource={change.propertyChanges}
          rowKey="id"
          pagination={false}
          size="small"
          columns={[
            { title: "Trường", dataIndex: "propertyName", key: "propertyName", width: "30%" },
            {
              title: "Giá trị cũ",
              dataIndex: "originalValue",
              key: "originalValue",
              render: (value?: string) => {
                const text = formatPropertyValue(value);
                return text ? <Text delete type="danger">{text}</Text> : "-";
              },
            },
            {
              title: "Giá trị mới",
              dataIndex: "newValue",
              key: "newValue",
              render: (value?: string) => {
                const text = formatPropertyValue(value);
                return text ? <Text type="success">{text}</Text> : "-";
              },
            },
          ]}
        />
      )}
    </div>
  );
};

const actionItems = (actions: AuditLogActionDto[]) =>
  actions.map((action) => ({
    key: action.id,
    label: (
      <span>
        {shortTypeName(action.serviceName)}.{action.methodName}{" "}
        <Text type="secondary">({action.executionDuration} ms)</Text>
      </span>
    ),
    children: <pre style={preStyle}>{action.parameters || "{}"}</pre>,
  }));

const AuditLogDetailModal: React.FC<AuditLogDetailModalProps> = ({ open, log, loading, onClose }) => (
  <Modal
    title="Chi tiết lịch sử thay đổi"
    open={open}
    onCancel={onClose}
    footer={null}
    width={900}
    // Nội dung dài (lỗi + thao tác + thay đổi dữ liệu) cuộn trong modal, không tràn màn hình
    styles={{ body: { maxHeight: "calc(100vh - 160px)", overflowY: "auto" } }}
  >
    {log && (
      <>
        <Descriptions bordered size="small" column={{ xs: 1, sm: 2 }} style={{ marginBottom: 16 }}>
          <Descriptions.Item label="Thời gian">{formatDateTime(log.executionTime, true)}</Descriptions.Item>
          <Descriptions.Item label="Thời gian xử lý">{log.executionDuration} ms</Descriptions.Item>
          <Descriptions.Item label="Người thực hiện">{formatUserName(log.userName)}</Descriptions.Item>
          <Descriptions.Item label="HTTP Method">
            <HttpMethodTag method={log.httpMethod} />
          </Descriptions.Item>
          <Descriptions.Item label="URL" span={{ xs: 1, sm: 2 }}>
            <Text style={{ wordBreak: "break-all" }}>{log.url || "-"}</Text>
          </Descriptions.Item>
          <Descriptions.Item label="HTTP Status">
            <StatusCodeTag code={log.httpStatusCode} />
          </Descriptions.Item>
          <Descriptions.Item label="Địa chỉ IP">{formatIp(log.clientIpAddress)}</Descriptions.Item>
          <Descriptions.Item label="Trình duyệt" span={{ xs: 1, sm: 2 }}>
            <Text style={{ fontSize: 12 }}>{log.browserInfo || "-"}</Text>
          </Descriptions.Item>
          <Descriptions.Item label="Application">{log.applicationName || "-"}</Descriptions.Item>
          <Descriptions.Item label="Correlation ID">
            {log.correlationId ? (
              <Text copyable style={{ fontSize: 12 }}>
                {log.correlationId}
              </Text>
            ) : (
              "-"
            )}
          </Descriptions.Item>
          {log.comments && (
            <Descriptions.Item label="Ghi chú" span={{ xs: 1, sm: 2 }}>
              {log.comments}
            </Descriptions.Item>
          )}
        </Descriptions>

        <Spin spinning={loading}>
          {log.exceptions && (
            <Collapse
              size="small"
              style={{ marginBottom: 16 }}
              items={[
                {
                  key: "exceptions",
                  label: <Text type="danger">Chi tiết lỗi</Text>,
                  children: <pre style={preStyle}>{log.exceptions}</pre>,
                },
              ]}
            />
          )}

          {log.actions && log.actions.length > 0 && (
            <div style={{ marginBottom: 16 }}>
              <Text strong>Thao tác ({log.actions.length})</Text>
              <Collapse size="small" style={{ marginTop: 8 }} items={actionItems(log.actions)} />
            </div>
          )}

          <Text strong>Thay đổi dữ liệu</Text>
          {log.entityChanges && log.entityChanges.length > 0 ? (
            log.entityChanges.map((change) => <EntityChangeBlock key={change.id} change={change} />)
          ) : (
            <Empty
              image={Empty.PRESENTED_IMAGE_SIMPLE}
              description={loading ? "Đang tải..." : "Không có thay đổi dữ liệu"}
            />
          )}
        </Spin>
      </>
    )}
  </Modal>
);

export default AuditLogDetailModal;
