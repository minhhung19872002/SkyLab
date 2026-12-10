import React, { useState } from "react";
import { Alert, Button, Card, Col, Modal, Row, Space, Statistic, Table, Tag, Upload } from "antd";
import type { ColumnsType } from "antd/es/table";
import type { UploadFile } from "antd/es/upload/interface";
import { DownloadOutlined, UploadOutlined } from "../../../../components/common/Icon";
import {
  ServiceImportRowResult,
  type ServiceImportPreviewDto,
  type ServiceImportRowDto,
} from "../../../../services/serviceCatalogService";
import { ALL_SPECIMEN_NAME, PENDING_PRICE_LABEL, formatPrice, isUntouchedImportRow } from "./utils";

export interface ImportServicesModalProps {
  open: boolean;
  fileList: UploadFile[];
  /** Đang đọc file + kiểm tra (bước Xem trước) */
  loading: boolean;
  preview: ServiceImportPreviewDto | null;
  onFileListChange: (fileList: UploadFile[]) => void;
  onPreview: () => void;
  /** "Chọn file khác" — quay lại bước chọn file */
  onReset: () => void;
  /** Handler tự try/catch, không re-throw */
  onDownloadTemplate: () => Promise<void>;
  onClose: () => void;
  /** Handler tự try/catch, không re-throw */
  onConfirm: () => Promise<void>;
}

const ACTION_TAG: Record<string, React.ReactNode> = {
  A: <Tag color="green">A · Thêm</Tag>,
  U: <Tag color="blue">U · Sửa</Tag>,
  D: <Tag color="volcano">D · Xóa</Tag>,
};

const RESULT_TAG: Record<ServiceImportRowResult, React.ReactNode> = {
  [ServiceImportRowResult.Create]: <Tag color="green">Tạo mới</Tag>,
  [ServiceImportRowResult.Update]: <Tag color="blue">Cập nhật</Tag>,
  [ServiceImportRowResult.AddGroup]: <Tag color="purple">Thêm tên DV</Tag>,
  [ServiceImportRowResult.RemoveGroup]: <Tag color="magenta">Gỡ tên DV</Tag>,
  [ServiceImportRowResult.Same]: <Tag>Không đổi</Tag>,
  [ServiceImportRowResult.Delete]: <Tag color="volcano">Xóa</Tag>,
  [ServiceImportRowResult.Skip]: <Tag color="gold">Bỏ qua</Tag>,
  [ServiceImportRowResult.Error]: <Tag color="red">Lỗi</Tag>,
};

/** Lỗi lên đầu, rồi theo số dòng */
const RESULT_ORDER: Record<ServiceImportRowResult, number> = {
  [ServiceImportRowResult.Error]: 0,
  [ServiceImportRowResult.Skip]: 1,
  [ServiceImportRowResult.Delete]: 2,
  [ServiceImportRowResult.RemoveGroup]: 2,
  [ServiceImportRowResult.AddGroup]: 3,
  [ServiceImportRowResult.Create]: 3,
  [ServiceImportRowResult.Update]: 3,
  [ServiceImportRowResult.Same]: 4,
};

const ELLIPSIS: React.CSSProperties = { minWidth: 0, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" };
const MUTED: React.CSSProperties = { color: "#8c8c8c" };

/** Giá trị mới (nếu đổi) kèm giá trị cũ gạch ngang */
const renderChange = (oldText: string | null, newText: string | null): React.ReactNode => {
  if (newText == null || newText === oldText) return oldText ?? "—";
  return (
    <span>
      {oldText != null && <span style={{ ...MUTED, textDecoration: "line-through", marginRight: 4 }}>{oldText}</span>}
      <strong style={{ fontWeight: 600 }}>{newText}</strong>
    </span>
  );
};

const priceText = (value?: number | null): string | null => (value == null ? null : formatPrice(value));
const yesNo = (value?: boolean | null): string | null => (value == null ? null : value ? "Y" : "N");

const columns: ColumnsType<ServiceImportRowDto> = [
  { title: "Dòng", dataIndex: "line", key: "line", width: 64 },
  {
    title: "Thao tác",
    key: "action",
    width: 96,
    render: (_, r) => ACTION_TAG[r.action ?? ""] ?? <Tag>{r.action || "—"}</Tag>,
  },
  {
    title: "Chỉ tiêu · Phương pháp / Dịch vụ · Nền mẫu",
    key: "combo",
    render: (_, r) => {
      const indicator = r.subIndicatorName ? `${r.indicatorName || "?"} › ${r.subIndicatorName}` : r.indicatorName || "?";
      const main = `${indicator} · ${r.testMethodName || "?"}`;
      const specimen = r.specimenTypeName || ALL_SPECIMEN_NAME;
      const sub = `${r.serviceGroupName || "?"} · ${specimen}`;
      // BA 07/12: bộ đã có → hiện các tên dịch vụ bộ đang thuộc
      const current =
        (r.result === ServiceImportRowResult.AddGroup || r.result === ServiceImportRowResult.RemoveGroup) &&
        r.currentServiceGroupNames
          ? r.currentServiceGroupNames
          : null;
      return (
        <div style={{ minWidth: 0 }}>
          <div style={{ ...ELLIPSIS, fontWeight: 500 }} title={main}>
            {r.serviceCode && <span style={{ ...MUTED, marginRight: 6 }}>{r.serviceCode}</span>}
            {main}
          </div>
          <div
            style={{ ...ELLIPSIS, fontSize: 12, ...MUTED }}
            title={current ? `${sub} (bộ đang thuộc: ${current})` : sub}
          >
            {r.newServiceGroup && (
              <Tag color="green" style={{ fontSize: 11, lineHeight: "16px", marginInlineEnd: 4 }}>
                DV mới
              </Tag>
            )}
            {r.result === ServiceImportRowResult.AddGroup ? (
              <>
                <span style={{ color: "#531dab", fontWeight: 600 }}>+ {r.serviceGroupName}</span> · {specimen}
              </>
            ) : r.result === ServiceImportRowResult.RemoveGroup ? (
              <>
                <span style={{ color: "#c41d7f", fontWeight: 600, textDecoration: "line-through" }}>
                  {r.serviceGroupName}
                </span>{" "}
                · {specimen}
              </>
            ) : (
              sub
            )}
            {current && <div style={{ ...ELLIPSIS, fontSize: 11 }}>Đang thuộc: {current}</div>}
          </div>
        </div>
      );
    },
  },
  {
    title: "ĐVT",
    key: "unit",
    width: 100,
    render: (_, r) => renderChange(r.oldUnit ?? null, r.unit ?? null),
  },
  {
    title: "Đơn giá",
    key: "price",
    width: 150,
    align: "right",
    render: (_, r) =>
      r.result === ServiceImportRowResult.Create && r.unitPrice == null ? (
        <span style={MUTED}>{PENDING_PRICE_LABEL}</span>
      ) : (
        renderChange(priceText(r.oldPrice), priceText(r.unitPrice))
      ),
  },
  {
    title: "HĐ phụ",
    key: "sub",
    width: 76,
    align: "center",
    render: (_, r) => renderChange(yesNo(r.oldIsSubcontract), yesNo(r.isSubcontract)),
  },
  {
    title: "Kết quả",
    key: "result",
    width: 300,
    render: (_, r) => {
      const isError = r.errors.length > 0;
      const text = isError ? r.errors.join("; ") : r.message;
      return (
        <span style={{ display: "inline-flex", alignItems: "flex-start", gap: 6, minWidth: 0, maxWidth: "100%" }}>
          <span style={{ flexShrink: 0 }}>{RESULT_TAG[r.result]}</span>
          {text && (
            <span style={{ fontSize: 12, color: isError ? "#cf1322" : "#595959" }} title={text}>
              {text}
            </span>
          )}
        </span>
      );
    },
  },
];

const ConfirmImportButton = React.memo<{ label: string; onConfirm: () => Promise<void> }>(function ConfirmImportButton({
  label,
  onConfirm,
}) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="primary"
      loading={loading}
      disabled={loading}
      onClick={async () => {
        setLoading(true);
        try {
          await onConfirm();
        } finally {
          setLoading(false);
        }
      }}
    >
      {label}
    </Button>
  );
});

const DownloadTemplateButton = React.memo<{ onDownload: () => Promise<void> }>(function DownloadTemplateButton({
  onDownload,
}) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="link"
      icon={<DownloadOutlined />}
      loading={loading}
      style={{ paddingInline: 0 }}
      onClick={async () => {
        setLoading(true);
        try {
          await onDownload();
        } finally {
          setLoading(false);
        }
      }}
    >
      Tải file mẫu
    </Button>
  );
});

/** "Xác nhận Import (thêm 3, sửa 2)" */
const confirmLabel = (p: ServiceImportPreviewDto): string => {
  const parts = [
    p.createCount && `thêm ${p.createCount}`,
    p.updateCount && `sửa ${p.updateCount}`,
    p.addGroupCount && `thêm tên ${p.addGroupCount}`,
    p.removeGroupCount && `gỡ tên ${p.removeGroupCount}`,
    p.deleteCount && `xóa ${p.deleteCount}`,
  ].filter(Boolean);
  return parts.length ? `Xác nhận Import (${parts.join(", ")})` : "Xác nhận Import";
};

/**
 * Nhập Excel Template_BangGiaDichVu (mẫu BA): mỗi dòng = 1 tên dịch vụ của 1 bộ Nền mẫu · Chỉ tiêu (+ phụ) · Phương pháp,
 * cột Thao tác A / U / D. BA 07/12: 1 bộ thuộc được nhiều tên dịch vụ, dùng chung ĐVT / giá / HĐ phụ.
 * Còn lỗi thì không nhập dòng nào.
 * Luồng giống các tab Danh mục khác: chọn file → Xem trước → Xác nhận Import.
 */
const ImportServicesModal: React.FC<ImportServicesModalProps> = ({
  open,
  fileList,
  loading,
  preview,
  onFileListChange,
  onPreview,
  onReset,
  onDownloadTemplate,
  onClose,
  onConfirm,
}) => {
  const allRows = preview?.rows ?? [];
  const rows = allRows
    .filter((r) => !isUntouchedImportRow(r))
    .sort((a, b) => RESULT_ORDER[a.result] - RESULT_ORDER[b.result] || a.line - b.line);
  const untouchedCount = allRows.length - rows.length;
  const hasErrors = Boolean(preview?.fileError) || (preview?.errorCount ?? 0) > 0;
  const workCount = preview
    ? preview.createCount +
      preview.updateCount +
      preview.addGroupCount +
      preview.removeGroupCount +
      preview.deleteCount
    : 0;
  const canImport = Boolean(preview) && !hasErrors && workCount > 0;

  return (
    <Modal
      open={open}
      onCancel={onClose}
      title="Import dịch vụ & bảng giá từ Excel"
      width={1180}
      centered
      destroyOnHidden
      styles={{ body: { maxHeight: "calc(100vh - 200px)", overflowY: "auto" } }}
      footer={[
        <Button key="close" onClick={onClose}>
          Đóng
        </Button>,
        !preview && (
          <Button key="preview" type="primary" loading={loading} disabled={!fileList.length} onClick={onPreview}>
            Xem trước
          </Button>
        ),
        canImport && preview && (
          <ConfirmImportButton key="import" label={confirmLabel(preview)} onConfirm={onConfirm} />
        ),
      ]}
    >
      {!preview && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          <Alert
            type="info"
            showIcon
            message="Hướng dẫn"
            description={
              <>
                Dùng file mẫu <strong>Template_BangGiaDichVu</strong> (hoặc file Xuất Excel). Mỗi dòng ={" "}
                <strong>Tên dịch vụ + Nền mẫu + Chỉ tiêu (+ Chỉ tiêu phụ) + Tên phương pháp</strong> (bắt buộc). 1 bộ Nền
                + Chỉ tiêu + Phương pháp thuộc được <strong>nhiều tên dịch vụ</strong> (mỗi tên 1 dòng), dùng chung 1 ĐVT /
                1 đơn giá / 1 HĐ phụ — các dòng cùng bộ ghi khác nhau sẽ báo lỗi. Ghi cột <strong>Thao tác</strong>:{" "}
                <strong>A</strong> thêm (bộ chưa có → tạo; bộ đã có ở tên khác → thêm tên trên dòng; đã có ở tên này → báo
                “đã có”), <strong>U</strong> cập nhật ĐVT / Đơn giá / Hợp đồng phụ của bộ (áp cho mọi tên),{" "}
                <strong>D</strong> gỡ tên trên dòng khỏi bộ (gỡ hết tên = xóa bộ); để trống = bỏ qua. A: ĐVT trống = ĐVT
                phương pháp, Đơn giá trống = Chờ định giá, HĐ phụ trống = N; U: ô trống = giữ nguyên. Dòng trùng y hệt chỉ
                nhập 1 lần. File mẫu điền sẵn các dịch vụ đang có. Còn lỗi thì chưa nhập dòng nào.
                <div>
                  <DownloadTemplateButton onDownload={onDownloadTemplate} />
                </div>
              </>
            }
          />
          <Upload.Dragger
            fileList={fileList}
            onChange={({ fileList: next }) => onFileListChange(next)}
            beforeUpload={() => false}
            accept=".xlsx"
            maxCount={1}
            disabled={loading}
          >
            <p className="ant-upload-drag-icon">
              <UploadOutlined style={{ fontSize: 48, color: "#1890ff" }} />
            </p>
            <p className="ant-upload-text">Kéo thả file Excel hoặc click để chọn file</p>
            <p className="ant-upload-hint">Chỉ hỗ trợ file .xlsx</p>
          </Upload.Dragger>
        </Space>
      )}

      {preview && (
        <Space direction="vertical" style={{ width: "100%" }} size="middle">
          {preview.fileError ? (
            <Alert type="error" showIcon message="File không hợp lệ - Không thể import" description={preview.fileError} />
          ) : (
            <>
              <Card size="small">
                <Row gutter={16}>
                  <Col flex={1}>
                    <Statistic title="Tổng số dòng" value={allRows.length} />
                  </Col>
                  <Col flex={1}>
                    <Statistic title="Tạo mới" value={preview.createCount} valueStyle={{ color: "#52c41a" }} />
                  </Col>
                  <Col flex={1}>
                    <Statistic title="Cập nhật" value={preview.updateCount} valueStyle={{ color: "#1890ff" }} />
                  </Col>
                  {preview.addGroupCount > 0 && (
                    <Col flex={1}>
                      <Statistic title="Thêm tên DV" value={preview.addGroupCount} valueStyle={{ color: "#722ed1" }} />
                    </Col>
                  )}
                  {preview.removeGroupCount > 0 && (
                    <Col flex={1}>
                      <Statistic title="Gỡ tên DV" value={preview.removeGroupCount} valueStyle={{ color: "#c41d7f" }} />
                    </Col>
                  )}
                  <Col flex={1}>
                    <Statistic title="Xóa" value={preview.deleteCount} valueStyle={{ color: "#fa541c" }} />
                  </Col>
                  <Col flex={1}>
                    <Statistic title="Không đổi" value={preview.sameCount} />
                  </Col>
                  <Col flex={1}>
                    <Statistic title="Bỏ qua" value={Math.max(0, preview.skipCount - untouchedCount)} />
                  </Col>
                  <Col flex={1}>
                    <Statistic
                      title="Lỗi"
                      value={preview.errorCount}
                      valueStyle={{ color: preview.errorCount > 0 ? "#ff4d4f" : undefined }}
                    />
                  </Col>
                </Row>
              </Card>
              {untouchedCount > 0 && (
                <span style={MUTED}>{untouchedCount} dòng không ghi thao tác — đã ẩn khỏi bảng.</span>
              )}

              {preview.errorCount > 0 && (
                <Alert
                  type="error"
                  showIcon
                  message={`Có ${preview.errorCount} dòng lỗi - Không thể import`}
                  description="Xem cột Kết quả của các dòng lỗi bên dưới, sửa file rồi chọn lại."
                />
              )}
              {!hasErrors && workCount === 0 && (
                <Alert type="info" showIcon message="Không có dòng nào cần thêm / cập nhật / xóa." />
              )}
              {!hasErrors && preview.deleteCount > 0 && (
                <Alert
                  type="warning"
                  showIcon
                  message={`Sẽ xóa ${preview.deleteCount} bộ (thao tác D gỡ tên dịch vụ cuối cùng của bộ).`}
                />
              )}
              {!hasErrors && preview.addGroupCount > 0 && (
                <Alert
                  type="info"
                  showIcon
                  message={`Thêm tên dịch vụ cho ${preview.addGroupCount} bộ đã có — bộ dùng chung ĐVT / đơn giá / HĐ phụ / mã DV / định mức với các tên đang có.`}
                />
              )}
              {!hasErrors && preview.removeGroupCount > 0 && (
                <Alert
                  type="info"
                  showIcon
                  message={`Gỡ tên dịch vụ khỏi ${preview.removeGroupCount} bộ — bộ vẫn còn ở tên dịch vụ khác, không bị xóa.`}
                />
              )}
              {!hasErrors && preview.emptiedServiceGroupNames.length > 0 && (
                <Alert
                  type="warning"
                  showIcon
                  message={`Sau khi nhập, ${preview.emptiedServiceGroupNames.length} dịch vụ sẽ không còn bộ nào (tên vẫn giữ): ${preview.emptiedServiceGroupNames.join(", ")}`}
                />
              )}
              {!hasErrors && preview.newServiceGroupNames.length > 0 && (
                <Alert
                  type="info"
                  showIcon
                  message={`Tạo ${preview.newServiceGroupNames.length} tên dịch vụ mới: ${preview.newServiceGroupNames.join(", ")}`}
                />
              )}

              {rows.length > 0 && (
                <Table<ServiceImportRowDto>
                  rowKey="line"
                  size="small"
                  columns={columns}
                  dataSource={rows}
                  pagination={rows.length > 100 ? { pageSize: 100, showSizeChanger: false } : false}
                  scroll={{ y: 380 }}
                  rowClassName={(r) => (r.errors.length > 0 ? "ant-table-row-error" : "")}
                />
              )}

              <style>{`
                .ant-table-row-error > td {
                  background-color: #fff2f0 !important;
                }
                .ant-table-row-error:hover > td {
                  background-color: #ffebe6 !important;
                }
              `}</style>
            </>
          )}

          <Button onClick={onReset}>Chọn file khác</Button>
        </Space>
      )}
    </Modal>
  );
};

export default ImportServicesModal;
