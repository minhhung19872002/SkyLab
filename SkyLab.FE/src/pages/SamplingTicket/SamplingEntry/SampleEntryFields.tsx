import React from "react";
import { Col, Form, Input, Row, Select, Typography } from "antd";
import SamplingImagePicker from "../shared/SamplingImagePicker";
import FormNumericInput from "../../TestRequest/TestRequestForm/components/FormNumericInput";
import {
  EXTRA_CODE_MAX_LENGTH,
  MAX_TAKEN_SAMPLE_COUNT,
  SAMPLE_EXTRA_CODE_FIELDS,
  SampleDraft,
  SpecimenTypeOption,
  draftErrors,
} from "./utils";

const { Text } = Typography;

export interface SampleEntryFieldsProps {
  draft: SampleDraft;
  specimenTypes: SpecimenTypeOption[];
  disabled?: boolean;
  /** Mobile / iPad: 2 khối "Thông tin mẫu" + "Ảnh lấy mẫu", ô nhập cao, lưới ảnh 4:3 có nút chụp ảnh */
  touch?: boolean;
  /** Tiêu đề khối thông tin (chế độ touch) */
  infoTitle?: string;
  imageHint?: string;
  onChange: (patch: Partial<SampleDraft>) => void;
}

/**
 * Bộ trường nhập 1 mẫu: Nền mẫu, Lượng mẫu, Tình trạng mẫu, Số mẫu lấy (bắt buộc),
 * 5 mã của mẫu (không bắt buộc) + hình ảnh (tối thiểu 1)
 */
const SampleEntryFields: React.FC<SampleEntryFieldsProps> = ({
  draft,
  specimenTypes,
  disabled,
  touch,
  infoTitle = "Thông tin mẫu",
  imageHint = "Cần tối thiểu 1 hình ảnh trước khi xác nhận mẫu này",
  onChange,
}) => {
  const err = draft.tried ? draftErrors(draft) : null;

  const specimenItem = (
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
  );

  const quantityItem = (
    <Form.Item
      label={touch ? "Lượng mẫu (mỗi mẫu)" : "Lượng mẫu"}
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
  );

  const conditionItem = (
    <Form.Item
      label="Tình trạng mẫu"
      required
      validateStatus={err?.condition ? "error" : undefined}
      help={err?.condition ? "Vui lòng nhập tình trạng mẫu" : undefined}
    >
      {touch ? (
        <Input.TextArea
          placeholder="Ví dụ: Nguyên vẹn, đủ lượng, bảo quản lạnh"
          maxLength={1000}
          autoSize={{ minRows: 3, maxRows: 6 }}
          value={draft.condition}
          onChange={(e) => onChange({ condition: e.target.value })}
        />
      ) : (
        <Input
          placeholder="Ví dụ: Nguyên vẹn, đủ lượng, bảo quản lạnh"
          maxLength={1000}
          value={draft.condition}
          onChange={(e) => onChange({ condition: e.target.value })}
        />
      )}
    </Form.Item>
  );

  /** Số mẫu lấy (bắt buộc) + 5 mã của mẫu — đồng bộ với mẫu của phiếu yêu cầu thử nghiệm */
  const takenCountItem = (
    <Form.Item
      label="Số mẫu lấy"
      required
      validateStatus={err?.takenSampleCount ? "error" : undefined}
      help={
        err?.takenSampleCount
          ? draft.takenSampleCount == null
            ? "Vui lòng nhập số mẫu lấy"
            : "Số mẫu lấy phải lớn hơn 0"
          : undefined
      }
    >
      <FormNumericInput
        value={draft.takenSampleCount}
        onChange={(v) => onChange({ takenSampleCount: v })}
        decimalScale={0}
        isAllowed={({ floatValue }) => floatValue === undefined || floatValue <= MAX_TAKEN_SAMPLE_COUNT}
        inputMode="numeric"
        placeholder="Chỉ nhập số nguyên"
        style={{ width: "100%" }}
      />
    </Form.Item>
  );

  const extraItems = [
    { key: "takenSampleCount", node: takenCountItem },
    ...SAMPLE_EXTRA_CODE_FIELDS.map(({ field, label, placeholder }) => ({
      key: field,
      node: (
        <Form.Item label={label}>
          <Input
            placeholder={placeholder}
            maxLength={EXTRA_CODE_MAX_LENGTH}
            value={draft[field]}
            onChange={(e) => onChange({ [field]: e.target.value })}
          />
        </Form.Item>
      ),
    })),
  ];

  const imageError = err?.images && (
    <Text type="danger" style={{ display: "block", marginTop: 6, fontSize: 13 }}>
      {imageHint}
    </Text>
  );

  if (touch) {
    return (
      <>
        <section className="sampling-touch-card">
          <h3 className="sampling-touch-card-title">{infoTitle}</h3>
          <Form layout="vertical" component="div" disabled={disabled} size="large" className="sampling-touch-form">
            <Row gutter={12}>
              {/* Điện thoại: mỗi trường 1 hàng (cuộn dọc); iPad: 2 cột */}
              <Col xs={24} sm={12}>
                {specimenItem}
              </Col>
              <Col xs={24} sm={12}>
                {quantityItem}
              </Col>
            </Row>
            {conditionItem}
            <Row gutter={12}>
              {extraItems.map((it) => (
                <Col key={it.key} xs={24} sm={12}>
                  {it.node}
                </Col>
              ))}
            </Row>
          </Form>
        </section>
        <section className="sampling-touch-card">
          <div className="sampling-touch-card-head">
            <h3 className="sampling-touch-card-title">Ảnh lấy mẫu</h3>
            <span className="sampling-touch-card-meta">{draft.images.length} ảnh</span>
          </div>
          <SamplingImagePicker
            value={draft.images}
            onChange={(images) => onChange({ images })}
            disabled={disabled}
            camera
            grid
            error={!!err?.images}
            addLabel="Thêm ảnh"
            onUploadingChange={(uploading) => onChange({ uploading })}
          />
          {imageError}
        </section>
      </>
    );
  }

  return (
    <Form layout="vertical" component="div" disabled={disabled} size="middle">
      <Row gutter={16}>
        <Col xs={24} md={8}>
          {specimenItem}
        </Col>
        <Col xs={24} md={8}>
          {quantityItem}
        </Col>
        <Col xs={24} md={8}>
          {conditionItem}
        </Col>
        {extraItems.map((it) => (
          <Col key={it.key} xs={24} md={8}>
            {it.node}
          </Col>
        ))}
      </Row>
      <div>
        <div style={{ marginBottom: 8 }}>
          <Text strong>Ảnh lấy mẫu</Text> <Text type="secondary">· {draft.images.length} ảnh</Text>
        </div>
        <SamplingImagePicker
          value={draft.images}
          onChange={(images) => onChange({ images })}
          disabled={disabled}
          size={88}
          error={!!err?.images}
          addLabel="Thêm hình"
          onUploadingChange={(uploading) => onChange({ uploading })}
        />
        {imageError}
      </div>
    </Form>
  );
};

export default React.memo(SampleEntryFields);
