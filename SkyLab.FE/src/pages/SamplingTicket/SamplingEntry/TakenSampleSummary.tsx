import React from "react";
import { Col, Image, Row, Space, Typography } from "antd";
import { SamplingTicketItemDto } from "../../../types/samplingTicket";
import { imageUrl } from "../shared/utils";
import { sampleExtraInfoEntries } from "./utils";

const { Text } = Typography;

export interface TakenSampleSummaryProps {
  item: SamplingTicketItemDto;
  imageSize?: number;
}

/** Thông tin mẫu đã xác nhận lấy (chỉ xem) */
const TakenSampleSummary: React.FC<TakenSampleSummaryProps> = ({ item: it, imageSize = 88 }) => (
  <Row gutter={[16, 12]}>
    <Col xs={12} md={8}>
      <Text type="secondary" style={{ fontSize: 12 }}>
        Nền mẫu
      </Text>
      <div>{it.specimenTypeName || "—"}</div>
    </Col>
    <Col xs={12} md={8}>
      <Text type="secondary" style={{ fontSize: 12 }}>
        Lượng mẫu
      </Text>
      <div>{it.quantity || "—"}</div>
    </Col>
    <Col xs={24} md={8}>
      <Text type="secondary" style={{ fontSize: 12 }}>
        Tình trạng mẫu
      </Text>
      <div>{it.condition || "—"}</div>
    </Col>
    {sampleExtraInfoEntries(it).map((e) => (
      <Col key={e.key} xs={12} md={8}>
        <Text type="secondary" style={{ fontSize: 12 }}>
          {e.label}
        </Text>
        <div style={{ wordBreak: "break-word" }}>{e.value}</div>
      </Col>
    ))}
    <Col span={24}>
      <Image.PreviewGroup>
        <Space wrap size={8}>
          {it.images.map((im) => (
            <Image
              key={im.id}
              src={imageUrl(im.fileId)}
              alt={im.fileName}
              width={imageSize}
              height={imageSize}
              style={{ objectFit: "cover", borderRadius: 8, border: "1px solid #f0f0f0" }}
            />
          ))}
        </Space>
      </Image.PreviewGroup>
    </Col>
  </Row>
);

export default React.memo(TakenSampleSummary);
