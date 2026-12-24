import React from "react";
import { Alert, Descriptions, Empty, Modal, Spin, Table, Tag, Timeline, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import { HistoryOutlined } from "../../../components/common/Icon";
import StatusTag from "../../../components/common/StatusTag";
import { formatDateTime } from "../../../utils/formatters";
import { ReportVersionChangeDto } from "../../../types/reportVersion";
import { ReportVersionHistoryState } from "./useReportVersions";
import {
  REPORT_VERSION_CHANGE_COLORS,
  REPORT_VERSION_CHANGE_LABELS,
  REPORT_VERSION_LOG_COLORS,
  REPORT_VERSION_LOG_LABELS,
  REPORT_VERSION_STATUS_COLORS,
  REPORT_VERSION_STATUS_LABELS,
  formatVersionSamples,
  getReportCode,
  getVersionTagColor,
} from "./utils";

const { Text, Title } = Typography;

export interface ReportVersionHistoryModalProps {
  history: ReportVersionHistoryState | null;
  onClose: () => void;
}

const valueStyle: React.CSSProperties = { whiteSpace: "pre-wrap", wordBreak: "break-word" };

const renderValue = (value?: string) =>
  value ? <span style={valueStyle}>{value}</span> : <Text type="secondary">(trống)</Text>;

const changeColumns: ColumnsType<ReportVersionChangeDto & { _key: number }> = [
  {
    title: "Loại",
    dataIndex: "changeType",
    key: "changeType",
    width: 150,
    render: (value: ReportVersionChangeDto["changeType"]) => (
      <StatusTag color={REPORT_VERSION_CHANGE_COLORS[value]}>{REPORT_VERSION_CHANGE_LABELS[value]}</StatusTag>
    ),
  },
  {
    title: "Mẫu",
    key: "sample",
    width: 170,
    render: (_, record) =>
      record.sampleCode ? (
        <span style={valueStyle}>
          <Text strong>{record.sampleCode}</Text>
          {record.sampleName ? <Text type="secondary"> · {record.sampleName}</Text> : null}
        </span>
      ) : (
        "-"
      ),
  },
  {
    title: "Chỉ tiêu / Mục",
    key: "target",
    width: 220,
    render: (_, record) => (
      <span style={valueStyle}>
        {record.indicatorName || (record.changeType === "SettingChanged" ? record.fieldName : "-")}
        {record.indicatorName && record.fieldName ? <Text type="secondary"> — {record.fieldName}</Text> : null}
      </span>
    ),
  },
  {
    title: "Bản trước",
    dataIndex: "oldValue",
    key: "oldValue",
    render: (value?: string, record?: ReportVersionChangeDto) =>
      record?.changeType === "SampleAdded" || record?.changeType === "IndicatorAdded" ? "-" : renderValue(value),
  },
  {
    title: "Bản này",
    dataIndex: "newValue",
    key: "newValue",
    render: (value?: string, record?: ReportVersionChangeDto) =>
      record?.changeType === "SampleRemoved" || record?.changeType === "IndicatorRemoved" ? "-" : renderValue(value),
  },
];

const ReportVersionHistoryModal: React.FC<ReportVersionHistoryModalProps> = ({ history, onClose }) => {
  const version = history?.version;
  const data = history?.data;
  const changes = (data?.changes ?? []).map((c, i) => ({ ...c, _key: i }));

  return (
    <Modal
      open={!!history}
      onCancel={onClose}
      footer={null}
      width={1100}
      destroyOnHidden
      title={
        <span>
          <HistoryOutlined style={{ marginRight: 8 }} />
          Lịch sử báo cáo {getReportCode(version?.code)}
        </span>
      }
      styles={{ body: { maxHeight: "calc(100vh - 200px)", overflowY: "auto" } }}
    >
      {version && (
        <Descriptions
          size="small"
          bordered
          column={{ xs: 1, md: 2 }}
          style={{ marginBottom: 16 }}
          styles={{ label: { whiteSpace: "nowrap" } }}
        >
          <Descriptions.Item label="Phiên bản">
            <Tag
              color={getVersionTagColor(version.versionNumber)}
              style={{ marginInlineEnd: 0, fontWeight: 600 }}
            >
              {version.code}
            </Tag>
          </Descriptions.Item>
          <Descriptions.Item label="Trạng thái">
            <StatusTag color={REPORT_VERSION_STATUS_COLORS[version.status]}>
              {REPORT_VERSION_STATUS_LABELS[version.status]}
            </StatusTag>
          </Descriptions.Item>
          <Descriptions.Item label="Thời điểm in">
            {formatDateTime(version.printedAt)} · {version.printerName || "-"}
          </Descriptions.Item>
          <Descriptions.Item label="Biểu mẫu">{version.templateNames || "-"}</Descriptions.Item>
          <Descriptions.Item label="Người ký">{version.vicePresidentName || "-"}</Descriptions.Item>
          <Descriptions.Item label={`Mẫu (${version.samples.length})`} span={2}>
            <span style={valueStyle}>{formatVersionSamples(version) || "-"}</span>
          </Descriptions.Item>
          {version.destroyedAt && (
            <Descriptions.Item label="Tiêu hủy" span={2}>
              {formatDateTime(version.destroyedAt)} · {version.destroyedByName || "-"}
            </Descriptions.Item>
          )}
        </Descriptions>
      )}

      {history?.loading ? (
        <div style={{ textAlign: "center", padding: 32 }}>
          <Spin />
        </div>
      ) : data ? (
        <>
          <Title level={5} style={{ marginTop: 0 }}>
            {data.previousVersionCode ? `Thay đổi so với ${data.previousVersionCode}` : "Thay đổi so với bản trước"}
          </Title>
          {!data.previousVersionCode ? (
            <Alert
              type="info"
              showIcon
              style={{ marginBottom: 16 }}
              message="Đây là phiên bản đầu tiên — không có bản trước để so sánh."
            />
          ) : (
            <>
              {data.previousIsLegacy && (
                <Alert
                  type="info"
                  showIcon
                  style={{ marginBottom: 12 }}
                  message={`${data.previousVersionCode} là bản in trước khi có quản lý phiên bản: dữ liệu của bản đó được ghi nhận lúc bật tính năng, không so được biểu mẫu / ghi chú / người ký.`}
                />
              )}
              {changes.length === 0 ? (
                <Alert
                  type="success"
                  showIcon
                  style={{ marginBottom: 16 }}
                  message="Không có thay đổi về nội dung so với bản trước."
                />
              ) : (
                <Table
                  rowKey="_key"
                  size="small"
                  columns={changeColumns}
                  dataSource={changes}
                  pagination={changes.length > 50 ? { pageSize: 50, showSizeChanger: false } : false}
                  scroll={{ x: 900 }}
                  style={{ marginBottom: 16 }}
                />
              )}
            </>
          )}

          <Title level={5}>Nhật ký (tất cả phiên bản)</Title>
          {data.logs.length === 0 ? (
            <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Chưa có nhật ký" />
          ) : (
            <Timeline
              items={data.logs.map((log) => ({
                key: log.id,
                color: REPORT_VERSION_LOG_COLORS[log.action],
                children: (
                  <div style={{ display: "flex", gap: 10, alignItems: "flex-start" }}>
                    <Tag
                      color={getVersionTagColor(log.versionNumber)}
                      title={log.versionCode}
                      style={{ marginInlineEnd: 0, minWidth: 40, textAlign: "center", fontWeight: 600 }}
                    >
                      V{log.versionNumber}
                    </Tag>
                    <div style={{ minWidth: 0, flex: 1 }}>
                      <div>
                        <Text strong>{formatDateTime(log.creationTime)}</Text>
                        <Tag style={{ marginLeft: 8 }}>{REPORT_VERSION_LOG_LABELS[log.action]}</Tag>
                        <Text type="secondary">{log.creatorName || "-"}</Text>
                      </div>
                      {log.detail && <div style={valueStyle}>{log.detail}</div>}
                    </div>
                  </div>
                ),
              }))}
            />
          )}
        </>
      ) : null}
    </Modal>
  );
};

export default ReportVersionHistoryModal;
