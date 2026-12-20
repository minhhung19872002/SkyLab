import React, { useMemo, useState } from "react";
import { Alert, Button, Card, Col, Modal, Row, Space, Statistic, Table, Tag, Upload } from "antd";
import type { ColumnsType } from "antd/es/table";
import type { UploadFile } from "antd/es/upload/interface";
import { DownloadOutlined, UploadOutlined } from "../../../../components/common/Icon";
import type { MeasureUnitImportPreviewDto, MeasureUnitImportPreviewItem } from "../types";
import { MeasureUnitLabel, catalogUnitHtml } from "../../../../components/common/MeasureUnitSelect";

export interface ImportMeasureUnitModalProps {
  open: boolean;
  fileList: UploadFile[];
  previewData: MeasureUnitImportPreviewDto | null;
  onFileListChange: (fileList: UploadFile[]) => void;
  onPreview: () => Promise<void>;
  onConfirm: () => Promise<void>;
  onCancel: () => void;
  onReset: () => void;
}

/** Nút gọi API tự quản loading (không drill loading từ parent). */
const AsyncButton = React.memo<{
  label: string;
  onClick: () => Promise<void>;
  disabled?: boolean;
}>(function AsyncButton({ label, onClick, disabled }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="primary"
      loading={loading}
      disabled={disabled || loading}
      onClick={async () => {
        setLoading(true);
        try {
          await onClick();
        } finally {
          setLoading(false);
        }
      }}
    >
      {label}
    </Button>
  );
});

const downloadBase64Excel = (base64: string, fileName: string) => {
  const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
  const blob = new Blob([bytes], {
    type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
  });
  const url = window.URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = fileName;
  document.body.appendChild(a);
  a.click();
  document.body.removeChild(a);
  window.URL.revokeObjectURL(url);
};

const columns: ColumnsType<MeasureUnitImportPreviewItem> = [
  { title: "Dòng", dataIndex: "rowNumber", key: "rowNumber", width: 60 },
  {
    title: "Tên đơn vị tính",
    dataIndex: "name",
    key: "name",
    render: (_, record) => (
      <span style={{ wordBreak: "break-word" }}>
        <MeasureUnitLabel value={catalogUnitHtml(record)} empty="-" />
      </span>
    ),
  },
  {
    title: "Trạng thái",
    key: "status",
    width: 320,
    render: (_, record) =>
      record.isValid ? (
        <Tag color="green">Mới</Tag>
      ) : (
        <Space direction="vertical" size={2}>
          <Tag color="error">Lỗi</Tag>
          <span style={{ color: "#ff4d4f", fontSize: 12 }}>{record.errors.join("; ")}</span>
        </Space>
      ),
  },
];

const ImportMeasureUnitModal: React.FC<ImportMeasureUnitModalProps> = ({
  open,
  fileList,
  previewData,
  onFileListChange,
  onPreview,
  onConfirm,
  onCancel,
  onReset,
}) => {
  const errorRows = useMemo(
    () => previewData?.items.filter((item) => !item.isValid) ?? [],
    [previewData?.items]
  );
  const hasErrors = errorRows.length > 0;

  return (
    <Modal
      title="Import Đơn vị tính từ Excel"
      open={open}
      onCancel={onCancel}
      width={760}
      styles={{ body: { maxHeight: "calc(100vh - 200px)", overflowY: "auto" } }}
      footer={[
        <Button key="cancel" onClick={onCancel}>
          Đóng
        </Button>,
        !previewData && (
          <AsyncButton
            key="preview"
            label="Xem trước"
            onClick={onPreview}
            disabled={!fileList.length}
          />
        ),
        previewData && !hasErrors && previewData.newUnits > 0 && (
          <AsyncButton key="import" label="Xác nhận Import" onClick={onConfirm} />
        ),
      ]}
    >
      {/* Bước 1: chọn file */}
      {!previewData && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          <Alert
            type="info"
            showIcon
            message="Chỉ thêm mới đơn vị tính"
            description={
              <>
                File gồm 1 cột: <b>Tên đơn vị tính</b> (bắt buộc, tối đa 50 ký tự). Mã ĐVT tự sinh khi nhập.
                Template tải về đã có sẵn các ĐVT hiện có của chi nhánh — hãy xoá các dòng đó, chỉ giữ dòng cần
                thêm. ĐVT trùng tên ĐVT đã có (không phân biệt hoa/thường, kể cả đang ngừng sử dụng) hoặc trùng
                giữa các dòng trong file sẽ báo lỗi và không nhập dòng nào.
              </>
            }
          />
          <Upload.Dragger
            fileList={fileList}
            onChange={({ fileList }) => onFileListChange(fileList)}
            beforeUpload={() => false}
            accept=".xlsx"
            maxCount={1}
          >
            <p className="ant-upload-drag-icon">
              <UploadOutlined style={{ fontSize: 48, color: "#1890ff" }} />
            </p>
            <p className="ant-upload-text">Kéo thả file Excel hoặc click để chọn file</p>
            <p className="ant-upload-hint">Chỉ hỗ trợ file .xlsx</p>
          </Upload.Dragger>
        </Space>
      )}

      {/* Bước 2: xem trước */}
      {previewData && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          <Card size="small">
            <Row gutter={16}>
              <Col span={8}>
                <Statistic title="Tổng dòng" value={previewData.validationResult.totalRows} />
              </Col>
              <Col span={8}>
                <Statistic
                  title="Thêm mới"
                  value={previewData.newUnits}
                  valueStyle={{ color: "#52c41a" }}
                />
              </Col>
              <Col span={8}>
                <Statistic
                  title="Dòng lỗi"
                  value={errorRows.length}
                  valueStyle={{ color: hasErrors ? "#ff4d4f" : undefined }}
                />
              </Col>
            </Row>
          </Card>

          {previewData.validationResult.totalRows === 0 && (
            <Alert type="warning" showIcon message="File không có dòng dữ liệu nào" />
          )}

          {hasErrors && (
            <Alert
              type="error"
              showIcon
              message={`Có ${errorRows.length} dòng lỗi - Không thể import`}
              description={
                <Space direction="vertical" style={{ width: "100%" }}>
                  <div style={{ maxHeight: 150, overflow: "auto" }}>
                    {errorRows.map((row) => (
                      <div key={row.rowNumber} style={{ marginBottom: 8 }}>
                        <div style={{ color: "#ff4d4f", fontWeight: 500 }}>Dòng {row.rowNumber}:</div>
                        <ul style={{ marginBottom: 0, paddingLeft: 20, marginTop: 4 }}>
                          {row.errors.map((msg, idx) => (
                            <li key={idx} style={{ color: "#ff4d4f" }}>
                              {msg}
                            </li>
                          ))}
                        </ul>
                      </div>
                    ))}
                  </div>
                  {previewData.errorFileBase64 && previewData.errorFileName && (
                    <Button
                      type="primary"
                      danger
                      icon={<DownloadOutlined />}
                      onClick={() =>
                        downloadBase64Excel(previewData.errorFileBase64!, previewData.errorFileName!)
                      }
                    >
                      Tải file lỗi để sửa
                    </Button>
                  )}
                </Space>
              }
            />
          )}

          <div style={{ maxHeight: 400, overflow: "auto" }}>
            <Table
              size="small"
              rowKey="rowNumber"
              dataSource={previewData.items}
              columns={columns}
              pagination={false}
              scroll={{ x: 600 }}
              rowClassName={(record) => (record.isValid ? "" : "ant-table-row-error")}
            />
          </div>

          <style>{`
            .ant-table-row-error {
              background-color: #fff2f0 !important;
            }
            .ant-table-row-error:hover > td {
              background-color: #ffebe6 !important;
            }
          `}</style>

          <Button onClick={onReset}>Chọn file khác</Button>
        </Space>
      )}
    </Modal>
  );
};

export default ImportMeasureUnitModal;
