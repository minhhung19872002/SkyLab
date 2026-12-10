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
  AdminIndicatorNamePreviewDto,
  AdminIndicatorNamePreviewItem,
  AdminIndicatorRowStatus,
} from "../../../../services/importService";

interface AdminImportNameModalProps {
  open: boolean;
  loading: boolean;
  fileList: UploadFile[];
  previewData: AdminIndicatorNamePreviewDto | null;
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

/** "cũ → mới" khi đổi, chỉ "mới" khi giống nhau */
const renderChange = (from: string, to: string, isNew: boolean) => {
  if (isNew || from === to) return <span>{to || "-"}</span>;
  return (
    <span>
      <span style={{ color: "#8c8c8c", textDecoration: "line-through" }}>{from || "(trống)"}</span>
      {" → "}
      <span style={{ color: "#fa8c16" }}>{to || "Chưa phân nhóm"}</span>
    </span>
  );
};

const AdminImportNameModal: React.FC<AdminImportNameModalProps> = ({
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
      width: 110,
      render: (code: string | null, record: AdminIndicatorNamePreviewItem) => (
        <span>
          {code || "-"}
          {record.isSubIndicator && (
            <Tag style={{ marginLeft: 4 }} color="purple">
              Phụ
            </Tag>
          )}
        </span>
      ),
    },
    {
      title: "Nhóm chỉ tiêu",
      key: "group",
      width: 200,
      render: (_: unknown, r: AdminIndicatorNamePreviewItem) =>
        r.action === "D" ? (
          <span>{r.groupName || "-"}</span>
        ) : (
          renderChange(r.groupName, r.newGroupName, r.action === "A")
        ),
    },
    {
      title: "Tên chỉ tiêu",
      key: "name",
      width: 260,
      render: (_: unknown, r: AdminIndicatorNamePreviewItem) => {
        if (r.action === "D") return renderName(r.currentFormattedName);
        if (r.action === "A" || r.status !== "Update") return renderName(r.newFormattedName);
        const changed = r.currentFormattedName !== r.newFormattedName;
        if (!changed) return renderName(r.newFormattedName);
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
      title: "Khoa phòng",
      key: "lab",
      width: 160,
      render: (_: unknown, r: AdminIndicatorNamePreviewItem) =>
        r.action === "D" ? (
          <span>{r.currentLaboratoryName || "-"}</span>
        ) : (
          renderChange(r.currentLaboratoryName, r.laboratoryName, r.action === "A")
        ),
    },
    {
      title: "Trạng thái",
      key: "status",
      width: 220,
      render: (_: unknown, r: AdminIndicatorNamePreviewItem) => {
        const tag = STATUS_TAG[r.status] ?? STATUS_TAG.Error;
        return (
          <Space direction="vertical" size={2}>
            <Tag color={tag.color}>{tag.label}</Tag>
            {r.status === "Error" ? (
              <span style={{ color: "#ff4d4f", fontSize: 12 }}>{r.errors.join("; ")}</span>
            ) : (
              <>
                {r.note && <span style={{ fontSize: 12, color: "#595959" }}>{r.note}</span>}
                {r.status === "Delete" && r.subIndicatorCount > 0 && (
                  <span style={{ fontSize: 12, color: "#ff4d4f" }}>
                    Xóa kèm {r.subIndicatorCount} chỉ tiêu phụ
                  </span>
                )}
              </>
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
  const deleteTotal = previewData ? previewData.deleteRows + previewData.deleteSubIndicatorCount : 0;

  return (
    <Modal
      title="[Admin] Nhập danh sách chỉ tiêu (Thêm / Sửa / Xóa)"
      open={open}
      onCancel={onCancel}
      width={1150}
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
                  <b>A</b> = Thêm mới: để trống ID; nhập Tên, Nhóm (trống = Chưa phân nhóm), Khoa phòng
                  (trống = theo khoa phòng của nhóm).
                </div>
                <div>
                  <b>U</b> = Sửa theo ID: Tên, Nhóm (trống = Chưa phân nhóm), Khoa phòng (trống = giữ nguyên). Chỉ tiêu phụ chỉ sửa tên — nhóm, khoa phòng theo chỉ tiêu cha.
                </div>
                <div>
                  <b>D</b> = Xóa theo ID (xóa chỉ tiêu cha sẽ xóa luôn chỉ tiêu phụ).
                </div>
                <div>Tên chỉ tiêu giữ định dạng chỉ số trên/dưới, in đậm/nghiêng theo ô Excel.</div>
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
                <Statistic title="Không đổi / Bỏ qua" value={previewData.unchangedRows + previewData.skippedRows} />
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
              message={`Sẽ xóa ${deleteTotal} chỉ tiêu`}
              description={
                previewData.deleteSubIndicatorCount > 0
                  ? `Gồm ${previewData.deleteRows} chỉ tiêu ghi D và ${previewData.deleteSubIndicatorCount} chỉ tiêu phụ đi kèm. Phiếu đã dùng chỉ tiêu vẫn hiển thị đúng (xóa mềm).`
                  : "Phiếu đã dùng chỉ tiêu vẫn hiển thị đúng (xóa mềm)."
              }
            />
          )}

          {!hasErrors && previewData.changedRows === 0 && (
            <Alert
              type="info"
              showIcon
              message={
                previewData.items.length === 0
                  ? "Không có dòng nào ghi Action (A / U / D) — không có gì để nhập"
                  : "Không có chỉ tiêu nào cần thêm, sửa hoặc xóa"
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
                scroll={{ x: 1050 }}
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

export default AdminImportNameModal;
