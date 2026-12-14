// @ts-nocheck
import React from "react";
import { Form, Input, Typography } from "antd";
import { numberToVietnameseWords } from "../../../../utils/numberToWords";
import { formatVnd, sumOtherServices } from "./costUtils";

const { Title, Text } = Typography;

export interface CostInfoSectionProps {
  /** Tổng tiền chỉ tiêu thử nghiệm (tất cả mẫu) */
  totalSampleCost: number;
  sampleTypeTask: boolean;
  isEditMode: boolean;
}

/**
 * Thông tin chi phí: Tổng chỉ tiêu + Dịch vụ khác = Tổng tiền (không VAT).
 * Mẫu nhiệm vụ: không tính phí → hiển thị 0.
 */
const CostInfoSection: React.FC<CostInfoSectionProps> = ({
  totalSampleCost,
  sampleTypeTask,
  isEditMode,
}) => {
  const form = Form.useFormInstance();
  const otherServices = Form.useWatch("otherServices", form);
  const indicatorTotal = sampleTypeTask ? 0 : totalSampleCost;
  const otherServiceTotal = sampleTypeTask ? 0 : sumOtherServices(otherServices);
  const grandTotal = indicatorTotal + otherServiceTotal;

  return (
    <div className="form-section">
      <Title level={5} className="section-title">
        Thông tin chi phí
      </Title>
      <div className="section-body" style={{ display: "flex", flexDirection: "column", gap: 8 }}>
        <div className="trf-cost-row">
          <span>Tổng chỉ tiêu thử nghiệm</span>
          <span className="trf-num">{formatVnd(indicatorTotal)}</span>
        </div>
        <div className="trf-cost-row">
          <span>Dịch vụ khác</span>
          <span className="trf-num">{formatVnd(otherServiceTotal)}</span>
        </div>
        <div className="trf-cost-total">
          <div style={{ color: "#595959" }}>Tổng tiền</div>
          <div className="trf-cost-total-value">{formatVnd(grandTotal)}</div>
          {sampleTypeTask && (
            <Text type="secondary" style={{ display: "block", fontSize: 13 }}>
              Mẫu nhiệm vụ không tính phí
            </Text>
          )}
        </div>
        <div>
          <span style={{ display: "block", fontSize: 14, lineHeight: "22px", color: "#595959" }}>
            Bằng chữ
          </span>
          <div style={{ fontSize: 16, lineHeight: "24px", fontWeight: 500, color: "#262626", marginTop: 2 }}>
            {grandTotal > 0 ? numberToVietnameseWords(grandTotal) : "—"}
          </div>
        </div>
        {/* "Số phiếu thu" chỉ khi đang chỉnh sửa (không hiển thị khi tạo mới) */}
        {isEditMode && (
          <Form.Item
            name="receiptNumber"
            label="Số phiếu thu"
            style={{ marginBottom: 0, marginTop: 4 }}
          >
            <Input placeholder="Số phiếu thu TTDV..." maxLength={100} />
          </Form.Item>
        )}
      </div>
    </div>
  );
};

// memo: chan re-render lan tu form cha khi go phim o bang mau (props khong doi)
export default React.memo(CostInfoSection);
