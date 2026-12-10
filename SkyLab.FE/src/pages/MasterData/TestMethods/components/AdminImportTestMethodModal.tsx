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
import { UploadOutlined } from "../../../../components/common/Icon";
import type { UploadFile } from "antd/es/upload/interface";
import type {
  AdminTestMethodPreviewDto,
  AdminTestMethodPreviewItem,
  AdminIndicatorRowStatus,
} from "../../../../services/importService";

export interface AdminImportTestMethodModalProps {
  open: boolean;
  loading: boolean;
  fileList: UploadFile[];
  previewData: AdminTestMethodPreviewDto | null;
  onFileListChange: (fileList: UploadFile[]) => void;
  onPreview: () => void;
  onConfirm: () => void;
  onCancel: () => void;
  onReset: () => void;
}

const STATUS_TAG: Record<AdminIndicatorRowStatus, { color?: string; label: string }> = {
  Add: { color: "green", label: "Thêm" },
  Update: { color: "blue", label: "Sửa" },
  Delete: { color: "red", label: "Xóa" },
  Unchanged: { label: "Không đổi" },
  Skip: { color: "default", label: "Bỏ qua" },
  Error: { color: "error", label: "Lỗi" },
};

// Lỗi lên đầu, rồi Xóa → Thêm → Sửa → còn lại
const STATUS_ORDER: Record<AdminIndicatorRowStatus, number> = {
  Error: 0,
  Delete: 1,
  Add: 2,
  Update: 3,
  Skip: 4,
  Unchanged: 5,
};

const renderName = (text?: string | null) =>
  text?.includes("<") ? (
    <span dangerouslySetInnerHTML={{ __html: text }} />
  ) : (
    <span>{text || "-"}</span>
  );

const AdminImportTestMethodModal: React.FC<AdminImportTestMethodModalProps> = ({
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
  const hasErrors = !!previewData && previewData.errorRows > 0;
  const canImport = !!previewData && !hasErrors && previewData.changedRows > 0;

  const columns = [
    {
      title: "Dòng",
      dataIndex: "rowNumber",
      key: "rowNumber",
      width: 60,
    },
    {
      title: "Action",
      dataIndex: "action",
      key: "action",
      width: 70,
      align: "center" as const,
    },
    {
      title: "Mã",
      dataIndex: "code",
      key: "code",
      width: 140,
      render: (code: string | null, r: AdminTestMethodPreviewItem) => (
        <span>
          {code || "-"}
          {r.isInactive && (
            <Tag style={{ marginLeft: 4 }} color="default">
              Ngừng
            </Tag>
          )}
        </span>
      ),
    },
    {
      title: "Tên phương pháp",
      key: "name",
      render: (_: unknown, r: AdminTestMethodPreviewItem) => {
        if (r.action === "D") return renderName(r.currentFormattedName);
        if (r.action === "A" || r.status !== "Update") return renderName(r.newFormattedName);
        return (
          <Space direction="vertical" size={0}>
            <span style={{ color: "#8c8c8c", textDecoration: "line-through" }}>
              {renderName(r.currentFormattedName)}
            </span>
            <span style={{ color: "#fa8c16" }}>{renderName(r.newFormattedName)}</span>
          </Space>
        );
      },
    },
    {
      title: "Trạng thái",
      key: "status",
      width: 260,
      render: (_: unknown, r: AdminTestMethodPreviewItem) => {
        const tag = STATUS_TAG[r.status] ?? STATUS_TAG.Error;
        return (
          <Space direction="vertical" size={2}>
            <Tag color={tag.color}>{tag.label}</Tag>
            {r.status === "Error" ? (
              <span style={{ color: "#ff4d4f", fontSize: 12 }}>{r.errors.join("; ")}</span>
            ) : (
              r.note && <span style={{ fontSize: 12, color: "#595959" }}>{r.note}</span>
            )}
          </Space>
        );
      },
    },
  ];

  const sortedItems = [...(previewData?.items ?? [])].sort(
    (a, b) =>
      (STATUS_ORDER[a.status] ?? 9) - (STATUS_ORDER[b.status] ?? 9) || a.rowNumber - b.rowNumber
  );
  const errorItems = previewData?.items.filter((i) => i.status === "Error") ?? [];

  return (
    <Modal
      title="[Admin] Nhập danh sách phương pháp (Thêm / Sửa / Xóa)"
      open={open}
      onCancel={onCancel}
      width={1000}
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
        canImport && (
          <Button
            key="import"
            type="primary"
            danger={previewData!.deleteRows > 0}
            loading={loading}
            onClick={onConfirm}
          >
            Xác nhận nhập
          </Button>
        ),
      ]}
    >
      {!previewData && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          <Alert
            message="Hướng dẫn"
            description={
              <div>
                <div>
                  Tải template (Admin), ghi cột <b>Action</b> cho các dòng cần xử lý rồi upload lại.
                  Dòng để trống Action sẽ được bỏ qua.
                </div>
                <div>
                  <b>A</b> = Thêm mới: để trống ID, nhập Tên phương pháp (không trùng phương pháp đã có).
                </div>
                <div>
                  <b>U</b> = Sửa tên theo ID. Phiếu / báo giá cũ vẫn giữ tên tại thời điểm lập.
                </div>
                <div>
                  <b>D</b> = Xóa theo ID — chỉ xóa được phương pháp không còn chỉ tiêu nào.
                </div>
                <div>Có dòng lỗi thì không ghi gì. Tên giữ định dạng chỉ số trên/dưới, in đậm/nghiêng theo ô Excel.</div>
              </div>
            }
            type="info"
            showIcon
          />
          <Upload.Dragger
            fileList={fileList}
            onChange={({ fileList }) => onFileListChange(fileList)}
            beforeUpload={() => false}
            accept=".xlsx,.xls"
            maxCount={1}
          >
            <p className="ant-upload-drag-icon">
              <UploadOutlined style={{ fontSize: 48, color: "#1890ff" }} />
            </p>
            <p className="ant-upload-text">Kéo thả file Excel hoặc click để chọn file</p>
            <p className="ant-upload-hint">Chỉ hỗ trợ file .xlsx, .xls</p>
          </Upload.Dragger>
        </Space>
      )}

      {previewData && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          <Card size="small">
            <Row gutter={[16, 8]}>
              <Col flex={1}>
                <Statistic title="Tổng dòng" value={previewData.totalRows} />
              </Col>
              <Col flex={1}>
                <Statistic
                  title="Thêm"
                  value={previewData.addRows}
                  valueStyle={{ color: previewData.addRows > 0 ? "#52c41a" : undefined }}
                />
              </Col>
              <Col flex={1}>
                <Statistic
                  title="Sửa"
                  value={previewData.updateRows}
                  valueStyle={{ color: previewData.updateRows > 0 ? "#1677ff" : undefined }}
                />
              </Col>
              <Col flex={1}>
                <Statistic
                  title="Xóa"
                  value={previewData.deleteRows}
                  valueStyle={{ color: previewData.deleteRows > 0 ? "#ff4d4f" : undefined }}
                />
              </Col>
              <Col flex={1}>
                <Statistic
                  title="Không đổi / Bỏ qua"
                  value={previewData.unchangedRows + previewData.skippedRows}
                />
              </Col>
              <Col flex={1}>
                <Statistic
                  title="Lỗi"
                  value={previewData.errorRows}
                  valueStyle={{ color: previewData.errorRows > 0 ? "#ff4d4f" : undefined }}
                />
              </Col>
            </Row>
          </Card>

          {hasErrors && (
            <Alert
              type="error"
              message={`Có ${previewData.errorRows} dòng lỗi — không thể nhập, vui lòng sửa file`}
              description={
                <div style={{ maxHeight: 150, overflow: "auto" }}>
                  {errorItems.map((item) => (
                    <div key={item.rowNumber} style={{ marginBottom: 4 }}>
                      <span style={{ color: "#ff4d4f", fontWeight: 500 }}>Dòng {item.rowNumber}:</span>{" "}
                      {item.errors.join("; ")}
                    </div>
                  ))}
                </div>
              }
              showIcon
            />
          )}

          {!hasErrors && previewData.deleteRows > 0 && (
            <Alert
              type="warning"
              showIcon
              message={`Sẽ xóa ${previewData.deleteRows} phương pháp`}
              description="Phiếu / báo giá đã dùng phương pháp vẫn hiển thị đúng (xóa mềm)."
            />
          )}

          {!hasErrors && previewData.changedRows === 0 && (
            <Alert
              type="info"
              showIcon
              message={
                previewData.items.length === 0
                  ? "Không có dòng nào ghi Action (A / U / D) — không có gì để nhập"
                  : "Không có phương pháp nào cần thêm, sửa hoặc xóa"
              }
            />
          )}

          {sortedItems.length > 0 && (
            <div style={{ maxHeight: 400, overflow: "auto" }}>
              <Table
                size="small"
                rowKey="rowNumber"
                dataSource={sortedItems}
                columns={columns}
                pagination={false}
                rowClassName={(record) => (record.status === "Error" ? "ant-table-row-error" : "")}
              />
            </div>
          )}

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

export default AdminImportTestMethodModal;
