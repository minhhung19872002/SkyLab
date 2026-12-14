import React from "react";
import { Row, Col, Typography, Button } from "antd";
import { HistoryOutlined } from "../../../../components/common/Icon";
import { TestRequestDto } from "../../../../types/testRequest";
import { numberToVietnameseWords } from "../../../../utils/numberToWords";

const { Title, Text } = Typography;

interface CostInfoSectionProps {
  data: TestRequestDto;
  onViewCostHistory?: () => void;
}

const CostInfoSection: React.FC<CostInfoSectionProps> = ({
  data,
  onViewCostHistory,
}) => {
  // Mẫu nhiệm vụ: Không cần thanh toán
  const isTaskSample = data.sampleTypeTask;
  const displayCost = isTaskSample ? 0 : data.totalCost || 0;
  // totalCost = tổng chỉ tiêu + dịch vụ khác (phiếu cũ không có dịch vụ khác → otherServiceCost = 0)
  const otherServiceCost = isTaskSample ? 0 : Math.max(0, data.otherServiceCost || 0);
  const indicatorCost = Math.max(0, displayCost - otherServiceCost);
  const otherServices = (data.otherServices || []).filter((s) => s?.name?.trim());
  const rowStyle: React.CSSProperties = { display: "flex", justifyContent: "space-between", gap: 16 };
  const fmt = (v: number) => `${(Number(v) || 0).toLocaleString("vi-VN")} đ`;

  return (
    <>
      <div className="detail-section">
        <div
          style={{
            display: "flex",
            justifyContent: "space-between",
            alignItems: "center",
            marginBottom: 12,
          }}
        >
          <Title level={5} style={{ margin: 0 }}>
            Thông tin chi phí
          </Title>
          {onViewCostHistory && !isTaskSample && (
            <Button
              type="link"
              icon={<HistoryOutlined />}
              onClick={onViewCostHistory}
              size="small"
            >
              Xem lịch sử thay đổi
            </Button>
          )}
        </div>
        <Row gutter={[16, 12]}>
          <Col xs={24}>
            <div style={rowStyle}>
              <Text type="secondary">Tổng chỉ tiêu thử nghiệm</Text>
              <Text>{fmt(indicatorCost)}</Text>
            </div>
            <div style={{ ...rowStyle, marginTop: 8 }}>
              <Text type="secondary">Dịch vụ khác</Text>
              <Text>{fmt(otherServiceCost)}</Text>
            </div>
            {otherServices.length > 0 && (
              <div style={{ marginTop: 4, paddingLeft: 12, borderLeft: "2px solid #f0f0f0" }}>
                {otherServices.map((svc, i) => (
                  <div key={i} style={{ ...rowStyle, fontSize: 13 }}>
                    <Text type="secondary" style={{ fontSize: 13 }}>{svc.name}</Text>
                    <Text style={{ fontSize: 13 }}>{fmt(isTaskSample ? 0 : svc.price)}</Text>
                  </div>
                ))}
              </div>
            )}
          </Col>
          <Col xs={24}>
            <div
              style={{
                background: "#e6f7ff",
                padding: "16px",
                borderRadius: 8,
                border: "1px solid #91d5ff",
                textAlign: "center",
              }}
            >
              <Text
                type="secondary"
                style={{ display: "block", marginBottom: 4 }}
              >
                Tổng tiền:
              </Text>
              <Text strong style={{ fontSize: 24, color: "#1890ff" }}>
                {fmt(displayCost)}
              </Text>
              {isTaskSample && (
                <Text type="secondary" style={{ display: "block", fontSize: 13 }}>
                  Mẫu nhiệm vụ không tính phí
                </Text>
              )}
            </div>
          </Col>
          {!isTaskSample && displayCost > 0 && (
            <Col xs={24}>
              <div className="detail-item">
                <Text type="secondary">Bằng chữ:</Text>
                <Text italic>{numberToVietnameseWords(displayCost)}</Text>
              </div>
            </Col>
          )}
        </Row>
      </div>

      {data.notes && (
        <div className="detail-section" style={{ marginTop: 16 }}>
          <Title level={5} style={{ marginBottom: 12 }}>
            Ghi chú
          </Title>
          <Text>{data.notes}</Text>
        </div>
      )}

    </>
  );
};

export default CostInfoSection;
