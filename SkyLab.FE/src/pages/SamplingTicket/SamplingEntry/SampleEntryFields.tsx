import React from "react";
import { Col, Form, Input, Row, Select, Typography } from "antd";
import SamplingImagePicker from "../shared/SamplingImagePicker";
import { SampleDraft, SpecimenTypeOption, draftErrors } from "./utils";

const { Text } = Typography;

export interface SampleEntryFieldsProps {
  draft: SampleDraft;
  specimenTypes: SpecimenTypeOption[];
  disabled?: boolean;
  /** Mobile / iPad: 1 cột, ô ảnh to, có nút chụp ảnh */
  touch?: boolean;
  imageHint?: string;
  onChange: (patch: Partial<SampleDraft>) => void;
}

/** Bộ trường nhập 1 mẫu: Nền mẫu, Lượng mẫu, Tình trạng mẫu (bắt buộc) + hình ảnh (tối thiểu 1) */
const SampleEntryFields: React.FC<SampleEntryFieldsProps> = ({
  draft,
  specimenTypes,
  disabled,
  touch,
  imageHint = "Cần tối thiểu 1 hình ảnh trước khi xác nhận mẫu này",
  onChange,
}) => {
  const err = draft.tried ? draftErrors(draft) : null;
  const span = touch ? 24 : 8;
  return (
    <Form layout="vertical" component="div" disabled={disabled} size={touch ? "large" : "middle"}>
      <Row gutter={16}>
        <Col xs={24} md={span}>
          <Form.Item
            label="Nền mẫu"
            required
            validateStatus={err?.specimenType ? "error" : undefined}
            help={err?.specimenType ? "Vui lòng chọn nền mẫu" : undefined}
          >
            <Select
              showSearch
              optionFilterProp="label"
              placeholder="Chọn nền mẫu"
              value={draft.specimenTypeId}
              options={specimenTypes}
              onChange={(v) => onChange({ specimenTypeId: v })}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={span}>
          <Form.Item
            label="Lượng mẫu"
            required
            validateStatus={err?.quantity ? "error" : undefined}
            help={err?.quantity ? "Vui lòng nhập lượng mẫu" : undefined}
          >
            <Input
              placeholder="Ví dụ: 1 Chai x 1.5L"
              maxLength={256}
              value={draft.quantity}
              onChange={(e) => onChange({ quantity: e.target.value })}
            />
          </Form.Item>
        </Col>
        <Col xs={24} md={span}>
          <Form.Item
            label="Tình trạng mẫu"
            required
            validateStatus={err?.condition ? "error" : undefined}
            help={err?.condition ? "Vui lòng nhập tình trạng mẫu" : undefined}
          >
            <Input
              placeholder="Ví dụ: Nguyên vẹn, đủ lượng, bảo quản lạnh"
              maxLength={1000}
              value={draft.condition}
              onChange={(e) => onChange({ condition: e.target.value })}
            />
          </Form.Item>
        </Col>
      </Row>
      <div>
        <div style={{ marginBottom: 8 }}>
          <Text strong>Ảnh lấy mẫu</Text>{" "}
          <Text type="secondary">· {draft.images.length} ảnh</Text>
        </div>
        <SamplingImagePicker
          value={draft.images}
          onChange={(images) => onChange({ images })}
          disabled={disabled}
          camera={touch}
          size={touch ? 96 : 88}
          error={!!err?.images}
          addLabel={touch ? "Thêm ảnh" : "Thêm hình"}
          onUploadingChange={(uploading) => onChange({ uploading })}
        />
        {err?.images && (
          <Text type="danger" style={{ display: "block", marginTop: 6, fontSize: 13 }}>
            {imageHint}
          </Text>
        )}
      </div>
    </Form>
  );
};

export default React.memo(SampleEntryFields);
