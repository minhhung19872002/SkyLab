import React, { useState } from "react";
import { Alert, Button, Checkbox, Empty, List, Modal, Space, Tag, Typography } from "antd";
import { CheckOutlined, EyeOutlined, FileWordOutlined, PrinterOutlined } from "../../../components/common/Icon";
import { ReportVersionDto } from "../../../types/reportVersion";
import { ReportVersionReprintState } from "./useReportVersions";
import { getReprintFiles } from "./utils";

const { Text } = Typography;

export interface ReportVersionReprintModalProps {
  reprint: ReportVersionReprintState | null;
  onChangeSamples: (sampleIds: string[]) => void;
  onSubmit: (version: ReportVersionDto, sampleIds: string[]) => Promise<void>;
  onOpenFile: (fileName: string) => void;
  onClose: () => void;
}

const ReprintSubmitButton = React.memo<{
  version: ReportVersionDto;
  sampleIds: string[];
  disabled?: boolean;
  onSubmit: (version: ReportVersionDto, sampleIds: string[]) => Promise<void>;
}>(function ReprintSubmitButton({ version, sampleIds, disabled, onSubmit }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="primary"
      icon={<PrinterOutlined />}
      loading={loading}
      disabled={disabled || loading}
      onClick={async () => {
        setLoading(true);
        try {
          await onSubmit(version, sampleIds);
        } finally {
          setLoading(false);
        }
      }}
    >
      In lại
    </Button>
  );
});

const ReportVersionReprintModal: React.FC<ReportVersionReprintModalProps> = ({
  reprint,
  onChangeSamples,
  onSubmit,
  onOpenFile,
  onClose,
}) => {
  const version = reprint?.version;
  const selected = reprint?.selectedSampleIds ?? [];
  const results = reprint?.results ?? null;
  const total = version?.samples.length ?? 0;
  const previewFiles = version ? getReprintFiles(version, selected) : [];
  // File gộp nhiều mẫu (vd BM02) trả về nguyên file dù chỉ chọn 1 mẫu trong đó
  const hasCombinedPartial =
    !!version &&
    selected.length < total &&
    previewFiles.some((f) => f.sampleIds.some((id) => !selected.includes(id)));

  const footer = results ? (
    <Button type="primary" onClick={onClose}>
      Đóng
    </Button>
  ) : (
    <Space>
      <Button onClick={onClose}>Hủy</Button>
      {version && (
        <ReprintSubmitButton
          version={version}
          sampleIds={selected}
          disabled={previewFiles.length === 0}
          onSubmit={onSubmit}
        />
      )}
    </Space>
  );

  return (
    <Modal
      open={!!reprint}
      onCancel={onClose}
      width={720}
      destroyOnHidden
      maskClosable={false}
      footer={footer}
      title={
        <span>
          <PrinterOutlined style={{ marginRight: 8 }} />
          {results ? `Kết quả In lại — ${version?.code}` : `In lại phiên bản ${version?.code}`}
        </span>
      }
      styles={{ body: { maxHeight: "calc(100vh - 240px)", overflowY: "auto" } }}
    >
      {version && !results && (
        <>
          <Alert
            type="info"
            showIcon
            style={{ marginBottom: 12 }}
            message="In lại trả về file đã lưu của phiên bản này, gồm cả chỉnh sửa đã Save trong trình soạn thảo (không tạo phiên bản mới, không lấy lại dữ liệu hiện tại)."
          />
          <div style={{ marginBottom: 8 }}>
            <Checkbox
              checked={total > 0 && selected.length === total}
              indeterminate={selected.length > 0 && selected.length < total}
              onChange={(e) => onChangeSamples(e.target.checked ? version.samples.map((s) => s.sampleId) : [])}
            >
              <Text strong>
                Chọn tất cả mẫu ({selected.length}/{total})
              </Text>
            </Checkbox>
          </div>
          {total === 0 ? (
            <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Phiên bản không có mẫu" />
          ) : (
            <Checkbox.Group
              value={selected}
              onChange={(values) => onChangeSamples(values as string[])}
              style={{ display: "flex", flexDirection: "column", gap: 6, paddingLeft: 24, marginBottom: 12 }}
            >
              {version.samples.map((s) => (
                <Checkbox key={s.sampleId} value={s.sampleId}>
                  <Text strong>{s.sampleCode || "(không mã)"}</Text>
                  {s.sampleName ? <Text type="secondary"> · {s.sampleName}</Text> : null}
                </Checkbox>
              ))}
            </Checkbox.Group>
          )}

          <Text type="secondary">File sẽ In lại ({previewFiles.length}):</Text>
          {previewFiles.length === 0 ? (
            <div style={{ padding: "8px 0" }}>
              <Text type="warning">
                {selected.length === 0
                  ? "Chưa chọn mẫu nào."
                  : "Các mẫu đã chọn không có file nào trong phiên bản này."}
              </Text>
            </div>
          ) : (
            <List
              size="small"
              dataSource={previewFiles}
              rowKey="id"
              renderItem={(f) => (
                <List.Item>
                  <Space wrap size={4}>
                    <FileWordOutlined style={{ color: "#1677ff" }} />
                    {f.templateName && <Tag>{f.templateName}</Tag>}
                    {f.laboratoryName && <Text type="secondary">{f.laboratoryName}</Text>}
                    <Text style={{ wordBreak: "break-word" }}>{f.sampleCodes || "-"}</Text>
                  </Space>
                </List.Item>
              )}
            />
          )}
          {hasCombinedPartial && (
            <Alert
              type="warning"
              showIcon
              style={{ marginTop: 8 }}
              message="Có file gộp nhiều mẫu: file đó được In lại nguyên bản, gồm cả các mẫu không chọn."
            />
          )}
        </>
      )}

      {version && results && (
        <List
          dataSource={results}
          rowKey={(r) => r.fileName}
          locale={{ emptyText: "Không có file" }}
          renderItem={(r) => {
            const viewed = reprint?.viewedFiles.has(r.fileName);
            return (
              <List.Item
                actions={[
                  <Button
                    key="view"
                    size="small"
                    type={viewed ? "default" : "primary"}
                    icon={viewed ? <CheckOutlined /> : <EyeOutlined />}
                    onClick={() => onOpenFile(r.fileName)}
                  >
                    {viewed ? "Đã xem" : "Xem"}
                  </Button>,
                ]}
              >
                <List.Item.Meta
                  avatar={<FileWordOutlined style={{ fontSize: 20, color: "#1677ff" }} />}
                  title={
                    <Space wrap size={4}>
                      {r.templateName && <Tag>{r.templateName}</Tag>}
                      <span>{r.sampleCode || r.laboratoryName || r.fileName}</span>
                    </Space>
                  }
                  description={[r.sampleName, r.laboratoryName].filter(Boolean).join(" · ") || undefined}
                />
              </List.Item>
            );
          }}
        />
      )}
    </Modal>
  );
};

export default ReportVersionReprintModal;
