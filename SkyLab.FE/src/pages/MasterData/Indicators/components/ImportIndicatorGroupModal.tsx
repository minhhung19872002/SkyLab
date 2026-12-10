import React from "react";
import {
  Modal,
  Space,
  Alert,
  Upload,
  Card,
  Statistic,
  Table,
  Tag,
  Button,
  Row,
  Col,
} from "antd";
import {
  UploadOutlined,
  DownloadOutlined,
} from "../../../../components/common/Icon";
import type { UploadFile } from "antd/es/upload/interface";
import type {
  IndicatorGroupImportPreviewDto,
  IndicatorGroupImportPreviewItem,
} from "../../../../services/importService";
import { UNGROUPED_NAME } from "../../../../utils/indicatorGroups";

interface ImportIndicatorGroupModalProps {
  open: boolean;
  loading: boolean;
  fileList: UploadFile[];
  previewData: IndicatorGroupImportPreviewDto | null;
  onFileListChange: (fileList: UploadFile[]) => void;
  onPreview: () => void;
  onConfirm: () => void;
  onCancel: () => void;
  onReset: () => void;
}

const ImportIndicatorGroupModal: React.FC<ImportIndicatorGroupModalProps> = ({
  open,
  loading,
  fileList,
  previewData,
  onFileListChange,
  onPreview,
  onConfirm,
  onCancel,
  onReset,
}) => {
  const hasErrors =
    previewData && previewData.validationResult.errors.length > 0;

  // Group errors by row number
  const groupedErrors = React.useMemo(() => {
    if (!previewData?.validationResult.errors.length) return [];

    const errorMap = new Map<number, string[]>();
    previewData.validationResult.errors.forEach((err) => {
      const messages = errorMap.get(err.rowNumber) || [];
      // Thông báo lỗi đã chứa giá trị (vd tên chỉ tiêu) thì không lặp lại trong ngoặc
      const message = err.value && !err.errorMessage.includes(err.value)
        ? `${err.errorMessage} (${err.value})`
        : err.errorMessage;
      messages.push(message);
      errorMap.set(err.rowNumber, messages);
    });

    return Array.from(errorMap.entries())
      .sort((a, b) => a[0] - b[0])
      .map(([rowNumber, messages]) => ({ rowNumber, messages }));
  }, [previewData?.validationResult.errors]);

  // Download error file from base64
  const handleDownloadErrorFile = () => {
    if (previewData?.errorFileBase64 && previewData?.errorFileName) {
      try {
        const byteCharacters = atob(previewData.errorFileBase64);
        const byteNumbers = new Array(byteCharacters.length);
        for (let i = 0; i < byteCharacters.length; i++) {
          byteNumbers[i] = byteCharacters.charCodeAt(i);
        }
        const byteArray = new Uint8Array(byteNumbers);
        const blob = new Blob([byteArray], {
          type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        });
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = previewData.errorFileName;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        window.URL.revokeObjectURL(url);
      } catch (error) {
        console.error("Error downloading file:", error);
      }
    }
  };

  // Template BA 02/12: 4 cột — Tên nhóm chỉ tiêu | Khoa phòng thực hiện | Chỉ tiêu | Chỉ tiêu phụ.
  // Import chỉ thêm mới; trùng tên chỉ tiêu (toàn hệ thống / trong file) → lỗi, không import.
  const renderName = (text?: string, formatted?: string) =>
    formatted ? (
      <span dangerouslySetInnerHTML={{ __html: formatted }} />
    ) : (
      <span>{text}</span>
    );

  const columns = [
    {
      title: "Dòng",
      dataIndex: "rowNumber",
      key: "rowNumber",
      width: 60,
    },
    {
      title: "Tên nhóm chỉ tiêu",
      dataIndex: "indicatorGroupName",
      key: "indicatorGroupName",
      width: 170,
      render: (text: string) =>
        // Nhóm không bắt buộc: để trống → chỉ tiêu chưa phân nhóm
        !text?.trim() ? (
          <span style={{ color: "#999" }}>{UNGROUPED_NAME}</span>
        ) : (
          <span>{text}</span>
        ),
    },
    {
      title: "Khoa phòng thực hiện",
      dataIndex: "departmentName",
      key: "departmentName",
      width: 150,
      render: (text: string) => <span>{text || "-"}</span>,
    },
    {
      title: "Chỉ tiêu",
      dataIndex: "indicatorName",
      key: "indicatorName",
      width: 240,
      render: (text: string, record: IndicatorGroupImportPreviewItem) =>
        renderName(text, record.formattedIndicatorName),
    },
    {
      title: "Chỉ tiêu phụ",
      dataIndex: "subIndicatorName",
      key: "subIndicatorName",
      width: 170,
      render: (text: string, record: IndicatorGroupImportPreviewItem) =>
        !record.hasSubIndicator || !text ? (
          <span style={{ color: "#999" }}>-</span>
        ) : (
          renderName(text, record.formattedSubIndicatorName)
        ),
    },
    {
      title: "Trạng thái",
      key: "status",
      width: 300,
      render: (_: unknown, record: IndicatorGroupImportPreviewItem) =>
        record.isValid ? (
          record.isNewIndicator ? (
            <Tag color="green">Thêm mới</Tag>
          ) : (
            // Chỉ tiêu đã có → chỉ thêm chỉ tiêu phụ mới cho nó
            <Tag color="blue">Thêm chỉ tiêu phụ</Tag>
          )
        ) : (
          <Space direction="vertical" size={2}>
            <Tag color="red">Lỗi</Tag>
            {record.errors?.map((err, i) => (
              <span key={i} style={{ color: "#ff4d4f", fontSize: 12 }}>
                {err}
              </span>
            ))}
          </Space>
        ),
    },
  ];

  return (
    <Modal
      title="Import Chỉ tiêu từ Excel"
      open={open}
      onCancel={onCancel}
      width={1200}
      centered
      styles={{ body: { maxHeight: "calc(100vh - 200px)", overflowY: "auto" } }}
      footer={[
        <Button key="cancel" onClick={onCancel}>
          Đóng
        </Button>,
        !previewData && (
          <Button
            key="preview"
            type="primary"
            loading={loading}
            onClick={onPreview}
            disabled={!fileList.length}
          >
            Xem trước
          </Button>
        ),
        previewData && !hasErrors && (
          <Button
            key="import"
            type="primary"
            loading={loading}
            onClick={onConfirm}
          >
            Xác nhận Import
          </Button>
        ),
      ]}
    >
      {/* Step 1: Upload file */}
      {!previewData && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          <Alert
            type="info"
            showIcon
            message="Template gồm sẵn danh sách chỉ tiêu hiện có. Chỉ để lại các dòng MỚI để import: chỉ tiêu mới, hoặc chỉ tiêu phụ mới cho chỉ tiêu đã có (giữ đúng nhóm, khoa phòng). Tên trùng với hệ thống hoặc trùng trong file sẽ báo lỗi và không import."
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
            <p className="ant-upload-text">
              Kéo thả file Excel hoặc click để chọn file
            </p>
            <p className="ant-upload-hint">Chỉ hỗ trợ file .xlsx</p>
          </Upload.Dragger>
        </Space>
      )}

      {/* Step 2: Preview data */}
      {previewData && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          {/* Summary */}
          <Card size="small">
            <Row gutter={[16, 8]}>
              <Col span={6}>
                <Statistic title="Tổng dòng" value={previewData.totalRows} />
              </Col>
              <Col span={6}>
                <Statistic
                  title="Chỉ tiêu mới"
                  value={previewData.newIndicators}
                  valueStyle={{ color: "#52c41a" }}
                />
              </Col>
              <Col span={6}>
                <Statistic
                  title="Chỉ tiêu phụ mới"
                  value={previewData.newSubIndicators}
                  valueStyle={{ color: "#52c41a" }}
                />
              </Col>
              <Col span={6}>
                <Statistic
                  title="Dòng lỗi"
                  value={previewData.invalidRows}
                  valueStyle={{
                    color: previewData.invalidRows > 0 ? "#ff4d4f" : undefined,
                  }}
                />
              </Col>
            </Row>
          </Card>

          {/* Errors */}
          {hasErrors && (
            <Alert
              type="error"
              message={`Có ${groupedErrors.length} dòng lỗi - Không thể import`}
              description={
                <Space direction="vertical" style={{ width: "100%" }}>
                  <div style={{ maxHeight: 150, overflow: "auto" }}>
                    {groupedErrors.map((group, idx) => (
                      <div key={idx} style={{ marginBottom: 8 }}>
                        <div style={{ color: "#ff4d4f", fontWeight: 500 }}>
                          Dòng {group.rowNumber}:
                        </div>
                        <ul
                          style={{
                            marginBottom: 0,
                            paddingLeft: 20,
                            marginTop: 4,
                          }}
                        >
                          {group.messages.map((msg, msgIdx) => (
                            <li key={msgIdx} style={{ color: "#ff4d4f" }}>
                              {msg}
                            </li>
                          ))}
                        </ul>
                      </div>
                    ))}
                  </div>
                  {previewData.errorFileBase64 && (
                    <Button
                      type="primary"
                      danger
                      icon={<DownloadOutlined />}
                      onClick={handleDownloadErrorFile}
                    >
                      Tải file lỗi để sửa
                    </Button>
                  )}
                </Space>
              }
              showIcon
            />
          )}

          {/* Preview Table */}
          <Table
            size="small"
            dataSource={previewData.items.map((item, i) => ({
              ...item,
              key: i,
            }))}
            columns={columns}
            pagination={{ pageSize: 50, showSizeChanger: false, size: "small" }}
            scroll={{ x: 1090, y: 400 }}
            rowClassName={(record) =>
              record.isValid ? "" : "ant-table-row-error"
            }
          />

          <Button onClick={onReset}>Chọn file khác</Button>
        </Space>
      )}

      <style>{`
        .ant-table-row-error {
          background-color: #fff2f0 !important;
        }
        .ant-table-row-error:hover > td {
          background-color: #ffebe6 !important;
        }
      `}</style>
    </Modal>
  );
};

export default ImportIndicatorGroupModal;
