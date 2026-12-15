import React, { useState } from "react";
import { Alert, Button, Modal, Space, Tabs, Typography, message } from "antd";
import { QRCodeSVG } from "qrcode.react";
import QRCode from "qrcode";
import { PrinterOutlined } from "../../../../components/common/Icon";
import {
  buildSampleLabelCode,
  isValidTakenSampleCount,
  LABEL_PREVIEW_LIMIT,
  MAX_LABELS_PER_PRINT,
} from "../utils";

export interface SampleCodeInfo {
  sampleCode: string;
  sampleName: string;
  samplingAddress?: string;
  sampleQuantity?: string;
  storageLocation?: string;
  /** Số mẫu lấy = số tem cần in. Chưa nhập (null) → tạm in 1 tem. */
  takenSampleCount?: number | null;
}

interface BarcodeQRModalProps {
  visible: boolean;
  onClose: () => void;
  sampleInfo: SampleCodeInfo | null;
}

type LabelMode = "qrcode" | "barcode";

const QR_SIZE = 180;
/** Rộng modal + cửa sổ in: đủ để barcode mã tem dài nhất (VD "*2612-0006/01-1000*" ≈ 440px) nằm 1 hàng */
const LABEL_WINDOW_WIDTH = 600;
const BARCODE_FONT_URL = "https://fonts.googleapis.com/css2?family=Libre+Barcode+39&display=swap";

const escapeHtml = (value: string) =>
  value
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");

const infoRowStyle: React.CSSProperties = {
  display: "flex",
  justifyContent: "space-between",
  fontSize: 10,
  color: "#666",
  margin: "4px 0",
};

/** 1 tem mã mẫu (xem trước trong modal) */
const SampleLabel: React.FC<{ code: string; mode: LabelMode; info: SampleCodeInfo }> = ({ code, mode, info }) => (
  <div
    style={{
      display: "inline-block",
      padding: "16px 24px",
      border: "2px solid #333",
      borderRadius: 8,
      minWidth: 280,
      background: "white",
    }}
  >
    <div
      style={{
        fontSize: 11,
        fontWeight: "bold",
        color: "#1890ff",
        marginBottom: 10,
        textTransform: "uppercase",
        letterSpacing: 1,
      }}
    >
      Phiếu mẫu xét nghiệm
    </div>
    <div style={{ fontSize: 16, fontWeight: "bold", marginBottom: mode === "qrcode" ? 8 : 4, letterSpacing: 1 }}>
      {code}
    </div>
    {mode === "qrcode" ? (
      <div style={{ margin: "10px 0" }}>
        <QRCodeSVG value={code} size={QR_SIZE} marginSize={2} />
      </div>
    ) : (
      <div
        style={{
          fontFamily: "'Libre Barcode 39', cursive",
          fontSize: 48,
          letterSpacing: 0,
          margin: "8px 0",
          whiteSpace: "nowrap",
        }}
      >
        *{code}*
      </div>
    )}
    <div
      style={{
        fontSize: 13,
        fontWeight: 600,
        color: "#333",
        margin: "8px 0",
        paddingBottom: 8,
        borderBottom: "1px dashed #ccc",
      }}
    >
      {info.sampleName || ""}
    </div>
    {[
      ["Địa chỉ:", info.samplingAddress],
      ["Số lượng:", info.sampleQuantity],
      ["Vị trí lưu:", info.storageLocation],
    ]
      .filter(([, value]) => value)
      .map(([label, value]) => (
        <div key={label} style={infoRowStyle}>
          <span style={{ fontWeight: 600, color: "#333", minWidth: 70 }}>{label}</span>
          <span style={{ flex: 1, textAlign: "right" }}>{value}</span>
        </div>
      ))}
  </div>
);

const buildPrintHtml = (
  codes: string[],
  mode: LabelMode,
  info: SampleCodeInfo,
  qrDataUrls: string[]
): string => {
  const isQRCode = mode === "qrcode";
  const kind = isQRCode ? "QR Code" : "Barcode";
  const infoRows = [
    ["Địa chỉ:", info.samplingAddress],
    ["Số lượng:", info.sampleQuantity],
    ["Vị trí lưu:", info.storageLocation],
  ]
    .filter(([, value]) => value)
    .map(
      ([label, value]) =>
        `<div class="info-row"><span class="label">${label}</span><span class="value">${escapeHtml(String(value))}</span></div>`
    )
    .join("");

  const labels = codes
    .map((code, i) => {
      const safeCode = escapeHtml(code);
      const visual = isQRCode
        ? `<div class="qr-code"><img src="${qrDataUrls[i]}" alt="QR Code" /></div>`
        : `<div class="barcode">*${safeCode}*</div>`;
      return `
        <div class="code-container">
          <div class="header">Phiếu mẫu xét nghiệm</div>
          <div class="sample-code">${safeCode}</div>
          ${visual}
          <div class="sample-name">${escapeHtml(info.sampleName || "")}</div>
          ${infoRows}
        </div>`;
    })
    .join("");

  const title =
    codes.length === 1 ? `${kind} - ${codes[0]}` : `${kind} - ${codes[0]} → ${codes[codes.length - 1]}`;

  return `<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8" />
  <title>${escapeHtml(title)}</title>
  <style>
    body { font-family: Arial, sans-serif; text-align: center; padding: 15px; margin: 0; background: #f5f5f5; }
    .actions { position: sticky; top: 0; padding: 8px 0 12px; background: #f5f5f5; z-index: 1; }
    .count { font-size: 12px; color: #666; margin-top: 6px; }
    .btn { padding: 8px 20px; margin: 0 5px; border: none; border-radius: 4px; cursor: pointer; font-size: 14px; font-weight: 500; }
    .btn-print { background: #1890ff; color: white; }
    .btn-print:hover { background: #40a9ff; }
    .btn-close { background: #fff; color: #666; border: 1px solid #d9d9d9; }
    .btn-close:hover { background: #f5f5f5; }
    .code-container { display: block; width: fit-content; margin: 0 auto 16px; padding: 16px 24px; border: 2px solid #333; border-radius: 8px; min-width: 300px; background: white; box-sizing: border-box; }
    .header { font-size: 11px; font-weight: bold; color: #1890ff; margin-bottom: 10px; text-transform: uppercase; letter-spacing: 1px; }
    .sample-code { font-size: 16px; font-weight: bold; margin-bottom: 8px; letter-spacing: 1px; }
    .qr-code { margin: 10px 0; }
    .qr-code img { width: ${QR_SIZE}px; height: ${QR_SIZE}px; }
    .barcode { font-family: 'Libre Barcode 39', cursive; font-size: 48px; letter-spacing: 0; margin: 8px 0; white-space: nowrap; }
    .sample-name { font-size: 13px; font-weight: 600; color: #333; margin: 8px 0; padding-bottom: 8px; border-bottom: 1px dashed #ccc; }
    .info-row { display: flex; justify-content: space-between; font-size: 10px; color: #666; margin: 4px 0; text-align: left; }
    .info-row .label { font-weight: 600; color: #333; min-width: 70px; }
    .info-row .value { flex: 1; text-align: right; }
    @media print {
      body { margin: 0; padding: 5px; background: white; }
      .actions { display: none; }
      .code-container { border-width: 1px; margin: 0 auto; break-inside: avoid; page-break-inside: avoid; break-after: page; page-break-after: always; }
      .code-container:last-child { break-after: auto; page-break-after: auto; }
    }
  </style>
  <link href="${BARCODE_FONT_URL}" rel="stylesheet">
</head>
<body>
  <div class="actions">
    <button class="btn btn-print" onclick="window.print()">In ${kind}</button>
    <button class="btn btn-close" onclick="window.close()">Đóng</button>
    <div class="count">${codes.length} tem</div>
  </div>
  ${labels}
</body>
</html>`;
};

const BarcodeQRModal: React.FC<BarcodeQRModalProps> = ({ visible, onClose, sampleInfo }) => {
  const [activeTab, setActiveTab] = useState<LabelMode>("qrcode");

  if (!sampleInfo) return null;

  const countMissing = !isValidTakenSampleCount(sampleInfo.takenSampleCount);
  const total = countMissing ? 1 : (sampleInfo.takenSampleCount as number);
  const tooMany = total > MAX_LABELS_PER_PRINT;
  const codes = tooMany
    ? []
    : Array.from({ length: total }, (_, i) => buildSampleLabelCode(sampleInfo.sampleCode, i + 1, total));
  const previewCodes = codes.slice(0, LABEL_PREVIEW_LIMIT);
  const kind = activeTab === "qrcode" ? "QR Code" : "Barcode";

  const handlePrint = async () => {
    if (codes.length === 0) return;

    const width = LABEL_WINDOW_WIDTH;
    const height = 600;
    const left = window.screenX + (window.outerWidth - width) / 2;
    const top = window.screenY + (window.outerHeight - height) / 2;
    // Mở cửa sổ ngay trong sự kiện click (tránh bị chặn popup), tạo ảnh QR xong mới ghi nội dung
    const printWindow = window.open(
      "",
      "code_preview",
      `width=${width},height=${height},left=${left},top=${top},scrollbars=yes,resizable=yes`
    );
    if (!printWindow) return;
    printWindow.document.write('<p style="font-family: Arial, sans-serif; text-align: center">Đang tạo mã…</p>');

    let qrDataUrls: string[] = [];
    try {
      if (activeTab === "qrcode") {
        qrDataUrls = await Promise.all(codes.map((code) => QRCode.toDataURL(code, { width: QR_SIZE, margin: 2 })));
      }
    } catch (error) {
      console.error("Tạo QR Code thất bại:", error);
      printWindow.close();
      message.error("Không tạo được QR Code, vui lòng thử lại");
      return;
    }

    printWindow.document.open();
    printWindow.document.write(buildPrintHtml(codes, activeTab, sampleInfo, qrDataUrls));
    printWindow.document.close();
  };

  const renderLabels = (mode: LabelMode) => (
    <div style={{ maxHeight: "50vh", overflow: "auto", padding: "8px 0" }}>
      {previewCodes.map((code) => (
        <div key={code} style={{ textAlign: "center", marginBottom: 12 }}>
          <SampleLabel code={code} mode={mode} info={sampleInfo} />
        </div>
      ))}
      {codes.length > previewCodes.length && (
        <Typography.Text type="secondary" style={{ display: "block", textAlign: "center" }}>
          … và {codes.length - previewCodes.length} tem nữa (vẫn in đủ {codes.length} tem)
        </Typography.Text>
      )}
    </div>
  );

  return (
    <Modal
      title="In mã mẫu"
      open={visible}
      onCancel={onClose}
      width={LABEL_WINDOW_WIDTH}
      footer={
        <Space>
          <Button onClick={onClose}>Đóng</Button>
          <Button type="primary" icon={<PrinterOutlined />} onClick={handlePrint} disabled={codes.length === 0}>
            In {kind}
            {codes.length > 1 ? ` (${codes.length} tem)` : ""}
          </Button>
        </Space>
      }
    >
      <link href={BARCODE_FONT_URL} rel="stylesheet" />

      {countMissing && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 12 }}
          message="Mẫu chưa nhập Số mẫu lấy — tạm in 1 tem."
        />
      )}

      {tooMany && (
        <Alert
          type="error"
          showIcon
          style={{ marginBottom: 12 }}
          message={`Số mẫu lấy ${total.toLocaleString("vi-VN")} vượt quá giới hạn in ${MAX_LABELS_PER_PRINT.toLocaleString("vi-VN")} tem. Vui lòng kiểm tra lại Số mẫu lấy.`}
        />
      )}

      <Tabs
        activeKey={activeTab}
        onChange={(key) => setActiveTab(key as LabelMode)}
        centered
        items={[
          { key: "qrcode", label: "QR Code", children: renderLabels("qrcode") },
          { key: "barcode", label: "Barcode", children: renderLabels("barcode") },
        ]}
      />
    </Modal>
  );
};

export default BarcodeQRModal;
