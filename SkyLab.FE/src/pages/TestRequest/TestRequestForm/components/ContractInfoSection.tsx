// @ts-nocheck
import React from "react";
import { Form, Input, DatePicker, Checkbox, Typography, Radio } from "antd";
import { TestRequestStatus, SamplingMethod } from "../../../../types/testRequest";

const { Title } = Typography;

/**
 * Loại hình đã bỏ khỏi form mới (BA chốt) — chỉ còn Dịch vụ / Hợp đồng / Mẫu nhiệm vụ.
 * Phiếu cũ đang tick các loại này thì vẫn hiện checkbox để GIỮ NGUYÊN giá trị khi sửa
 * (Checkbox.Group tự loại bỏ value không có checkbox tương ứng khi user bấm checkbox khác).
 */
const LEGACY_SAMPLE_TYPES = [
  { value: "subContract", label: "Hợp đồng phụ" },
  { value: "surveillance", label: "Mẫu giám sát/ nghiên cứu" },
];

interface ContractInfoSectionProps {
  isEditMode: boolean;
  isFieldLocked: (fieldName: string) => boolean;
  updateSampleCodesPrefix: (prefix: string) => void;
  validateContractNumberDebounced: (contractNumber: string) => void;
  currentStatus?: TestRequestStatus;
}

const ContractInfoSection: React.FC<ContractInfoSectionProps> = ({
  isEditMode,
  isFieldLocked,
  updateSampleCodesPrefix,
  validateContractNumberDebounced,
  currentStatus,
}) => {
  const form = Form.useFormInstance();
  const watchedSampleTypes = Form.useWatch("sampleType", form);
  const selectedSampleTypes: string[] = Array.isArray(watchedSampleTypes)
    ? watchedSampleTypes
    : watchedSampleTypes
      ? [watchedSampleTypes]
      : [];
  const isSubContractSelected = selectedSampleTypes.includes("subContract");

  // Loại hình cũ đã từng xuất hiện trên phiếu (nạp từ phiếu cũ / nháp) → giữ checkbox
  // hiển thị kể cả khi user bỏ tick, để có thể tick lại
  const legacySeenRef = React.useRef<Set<string>>(new Set());
  LEGACY_SAMPLE_TYPES.forEach(({ value }) => {
    if (selectedSampleTypes.includes(value)) legacySeenRef.current.add(value);
  });
  const visibleLegacyTypes = LEGACY_SAMPLE_TYPES.filter(({ value }) =>
    legacySeenRef.current.has(value),
  );

  React.useEffect(() => {
    if (!isSubContractSelected) {
      form.setFieldValue("subContract", undefined);
    }
  }, [form, isSubContractSelected]);

  const showSentToAccounting = currentStatus === TestRequestStatus.ResultSent;
  return (
    <div className="form-section trf-contract-card">
      <Title level={5} className="section-title">
        Thông tin phiếu
      </Title>
      <div className="section-body trf-stack">
        <Form.Item
          name="contractNumber"
          label="Số phiếu"
          rules={[{ required: true, message: "Vui lòng nhập số phiếu" }]}
        >
          <Input
            placeholder="Nhập số phiếu"
            disabled={isFieldLocked("contractNumber")}
            onChange={(e) => {
              validateContractNumberDebounced(e.target.value || "");
            }}
            onBlur={(e) => {
              const normalizedContractNumber = e.target.value?.trim() || "";
              const currentContractNumber = form.getFieldValue("contractNumber") || "";
              if (currentContractNumber !== normalizedContractNumber) {
                form.setFieldValue("contractNumber", normalizedContractNumber);
              }
              updateSampleCodesPrefix(normalizedContractNumber);
              validateContractNumberDebounced(normalizedContractNumber);
            }}
          />
        </Form.Item>
        <Form.Item
          name="contractDate"
          label="Ngày HĐ"
          rules={[{ required: true, message: "Vui lòng chọn ngày HĐ" }]}
        >
          <DatePicker
            style={{ width: "100%" }}
            format="DD/MM/YYYY HH:mm"
            showTime={{ format: "HH:mm" }}
            disabled={isFieldLocked("contractDate")}
          />
        </Form.Item>
        <Form.Item name="expectedCompletionDate" label="Ngày hẹn trả kết quả">
          <DatePicker format="DD/MM/YYYY" style={{ width: "100%" }} />
        </Form.Item>
        <Form.Item
          name="sampleType"
          label="Loại hình mẫu"
          rules={[
            {
              validator: (_, value) => {
                if (Array.isArray(value) && value.length > 0) {
                  return Promise.resolve();
                }
                return Promise.reject(
                  new Error("Vui lòng chọn ít nhất một loại hình mẫu"),
                );
              },
            },
          ]}
        >
          <Checkbox.Group disabled={isFieldLocked("sampleType")} style={{ width: "100%" }}>
            <div className="trf-checkgrid">
              <Checkbox value="service">Dịch vụ</Checkbox>
              <Checkbox value="contract">Hợp đồng</Checkbox>
              <Checkbox value="task">Mẫu nhiệm vụ</Checkbox>
              {visibleLegacyTypes.map(({ value, label }) => (
                <Checkbox value={value} key={value}>
                  {label}
                </Checkbox>
              ))}
            </div>
          </Checkbox.Group>
        </Form.Item>
        {/* Hợp đồng phụ: chỉ còn cho phiếu cũ đang tick "Hợp đồng phụ" */}
        {isSubContractSelected && (
          <Form.Item
            name="subContract"
            label="Hợp đồng phụ"
            dependencies={["sampleType"]}
            rules={[
              ({ getFieldValue }) => ({
                validator: (_, value) => {
                  const selectedTypes = getFieldValue("sampleType");
                  const selected = Array.isArray(selectedTypes)
                    ? selectedTypes.includes("subContract")
                    : selectedTypes === "subContract";
                  if (!selected || (value && String(value).trim())) {
                    return Promise.resolve();
                  }
                  return Promise.reject(new Error("Vui lòng nhập hợp đồng phụ"));
                },
              }),
            ]}
          >
            <Input
              placeholder="Nhập hợp đồng phụ"
              disabled={isFieldLocked("subContract")}
            />
          </Form.Item>
        )}
        <Form.Item
          name="samplingMethod"
          label="Hình thức lấy mẫu"
          rules={[{ required: true, message: "Vui lòng chọn hình thức lấy mẫu" }]}
        >
          <Radio.Group disabled={isFieldLocked("samplingMethod")}>
            <Radio value={SamplingMethod.DirectReceipt}>Nhận mẫu trực tiếp</Radio>
            <Radio value={SamplingMethod.OnSite}>Lấy mẫu tại nhà</Radio>
          </Radio.Group>
        </Form.Item>
        {isEditMode && showSentToAccounting && (
          <Form.Item name="sentToAccounting" valuePropName="checked">
            <Checkbox>Gửi kế toán</Checkbox>
          </Form.Item>
        )}
      </div>
    </div>
  );
};

// memo: chan re-render lan tu form cha khi go phim o bang mau (handlers da useCallback)
export default React.memo(ContractInfoSection);
