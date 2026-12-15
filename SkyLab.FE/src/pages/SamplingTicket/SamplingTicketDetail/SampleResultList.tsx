import React from "react";
import { Button, Card, Col, Collapse, Empty, Image, Row, Space, Typography } from "antd";
import { DownOutlined, UpOutlined } from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketItemDto } from "../../../types/samplingTicket";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import { fmtDateTime, imageUrl } from "../shared/utils";
import { sampleExtraInfoEntries } from "../SamplingEntry/utils";

const { Text } = Typography;

export interface SampleResultListProps {
  items: SamplingTicketItemDto[];
  /** Trạng thái phiếu — mẫu chưa lấy hiển thị theo trạng thái này */
  ticketStatus: SamplingTicketDisplayStatus;
  openKeys: string[];
  onOpenKeysChange: (keys: string[]) => void;
}

const Field: React.FC<{ label: string; children: React.ReactNode }> = ({ label, children }) => (
  <div>
    <Text type="secondary" style={{ fontSize: 12 }}>
      {label}
    </Text>
    <div>{children || "—"}</div>
  </div>
);

/** "Kết quả lấy mẫu từng mẫu": thông tin + hình ảnh (bấm hình mở lightbox, có hình trước/sau) */
const SampleResultList: React.FC<SampleResultListProps> = ({ items, ticketStatus, openKeys, onOpenKeysChange }) => {
  const taken = items.filter((i) => i.isTaken).length;
  const photoCount = items.reduce((s, i) => s + i.images.length, 0);
  const allOpen = items.length > 0 && openKeys.length === items.length;

  return (
    <Card
      className="list-card"
      title={
        <Space wrap size={[8, 0]}>
          <span>Kết quả lấy mẫu từng mẫu</span>
          <span style={{ fontWeight: 400, fontSize: 13, opacity: 0.9 }}>
            (Đã lấy {taken}/{items.length} mẫu · {photoCount} hình ảnh)
          </span>
        </Space>
      }
      extra={
        items.length > 0 && (
          <Button
            size="small"
            type="link"
            icon={allOpen ? <UpOutlined /> : <DownOutlined />}
            onClick={() => onOpenKeysChange(allOpen ? [] : items.map((i) => i.id))}
          >
            {allOpen ? "Thu gọn tất cả" : "Mở rộng tất cả"}
          </Button>
        )
      }
    >
      {items.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Phiếu chưa có mẫu" />
      ) : (
        <Collapse
          className="sampling-collapse"
          activeKey={openKeys}
          onChange={(k) => onOpenKeysChange(Array.isArray(k) ? k : [k])}
          items={items.map((it) => ({
            key: it.id,
            className: it.isTaken ? "is-taken" : undefined,
            label: (
              <Space wrap size={[8, 4]}>
                <b>{it.sampleCode}</b>
                <Text ellipsis style={{ maxWidth: 360 }}>
                  {it.sampleName}
                </Text>
              </Space>
            ),
            extra: (
              <Space size={8}>
                {it.isTaken ? (
                  <>
                    <SamplingStatusTag status={SamplingTicketDisplayStatus.Sampled} label="Đã lấy" size="small" />
                    <Text type="secondary" style={{ fontSize: 12 }}>
                      {fmtDateTime(it.takenAt)}
                    </Text>
                  </>
                ) : (
                  <SamplingStatusTag status={ticketStatus} size="small" />
                )}
              </Space>
            ),
            children: (
              <Row gutter={[16, 12]}>
                <Col xs={12} md={6}>
                  <Field label="Mã mẫu">{it.sampleCode}</Field>
                </Col>
                <Col xs={12} md={6}>
                  <Field label="Nền mẫu">{it.specimenTypeName}</Field>
                </Col>
                <Col xs={12} md={6}>
                  <Field label="Lượng mẫu">{it.quantity}</Field>
                </Col>
                <Col xs={12} md={6}>
                  <Field label="Tình trạng mẫu">{it.condition}</Field>
                </Col>
                {sampleExtraInfoEntries(it).map((e) => (
                  <Col key={e.key} xs={12} md={6}>
                    <Field label={e.label}>
                      <span style={{ wordBreak: "break-word" }}>{e.value}</span>
                    </Field>
                  </Col>
                ))}
                <Col span={24}>
                  <Field label="Tên mẫu">{it.sampleName}</Field>
                </Col>
                {it.isTaken && it.takenByName && (
                  <Col span={24}>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                      Người lấy: {it.takenByName} · {fmtDateTime(it.takenAt)}
                    </Text>
                  </Col>
                )}
                <Col span={24}>
                  {it.images.length === 0 ? (
                    <Text type="secondary">Chưa có hình ảnh</Text>
                  ) : (
                    <Image.PreviewGroup>
                      <Space wrap size={8}>
                        {it.images.map((im) => (
                          <Image
                            key={im.id}
                            src={imageUrl(im.fileId)}
                            alt={im.fileName}
                            width={96}
                            height={96}
                            style={{ objectFit: "cover", borderRadius: 8, border: "1px solid #f0f0f0" }}
                          />
                        ))}
                      </Space>
                    </Image.PreviewGroup>
                  )}
                </Col>
              </Row>
            ),
          }))}
        />
      )}
    </Card>
  );
};

export default SampleResultList;
