import React from "react";
import { Tag, Typography } from "antd";
import dayjs from "dayjs";
import { SamplingRequirement, TestRequestDto } from "../../../../types/testRequest";
import { formatDate } from "../../../../utils/formatters";
import {
  BoolTag,
  getResultLanguageText,
  getSampleStorageWithDaysText,
  getSamplingMethodText,
  getSamplingRequirementText,
} from "./shared";

const { Title, Text } = Typography;

export interface CustomerRequirementsSectionProps {
  data: TestRequestDto;
}

const yesNo = (v?: boolean) => (v ? "Có" : "Không");

/**
 * Yêu cầu của khách hàng (theo form phiếu mới): cách trả KQ, ngôn ngữ, tiêu chuẩn so sánh,
 * QR, trả lại mẫu, lưu mẫu, nhà thầu phụ, yêu cầu khác + ngày trả KQ / hoàn thành.
 * Các trường đã bỏ khỏi form chỉ hiện khi phiếu cũ có giá trị khác mặc định.
 */
const CustomerRequirementsSection: React.FC<CustomerRequirementsSectionProps> = ({ data }) => {
  const standards = (data.comparisonStandards || []).filter((s) => s?.name?.trim());
  const legacyRows = [
    data.samplingRequirement === SamplingRequirement.LabSampling && {
      label: "Lấy mẫu",
      value: getSamplingRequirementText(data.samplingRequirement),
    },
    data.resultCopyCount?.trim() && { label: "Số bản", value: data.resultCopyCount },
    data.conformityDeclaration?.trim() && {
      label: "Công bố hợp quy",
      value: data.conformityDeclaration,
    },
    data.changeRequest?.trim() && { label: "Thay đổi yêu cầu", value: data.changeRequest },
  ].filter(Boolean) as { label: string; value: string }[];

  return (
    <div className="detail-section">
      <Title level={5} style={{ marginBottom: 12 }}>
        Yêu cầu của khách hàng
      </Title>
      <div className="detail-column-list">
        <div className="detail-item">
          <Text type="secondary">Hình thức lấy mẫu:</Text>
          <Text>{getSamplingMethodText(data.samplingMethod)}</Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Ngày trả KQ:</Text>
          <Text
            strong
            style={{
              background: "linear-gradient(to right, #1E63F8, #009AE3)",
              WebkitBackgroundClip: "text",
              WebkitTextFillColor: "transparent",
            }}
          >
            {formatDate(data.resultDeliveryDate)}
          </Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Ngày HT dự kiến:</Text>
          <Text strong style={{ color: "#389E0D" }}>
            {data.expectedCompletionDate
              ? dayjs(data.expectedCompletionDate).format("DD/MM/YYYY")
              : "-"}
          </Text>
        </div>
        <div className="detail-item-col">
          <Text type="secondary">Trả kết quả:</Text>
          <div className="sample-type-tags" style={{ flexDirection: "row", flexWrap: "wrap", gap: 12 }}>
            <BoolTag value={data.deliveryDirectPickup} label="Trực tiếp" />
            <BoolTag value={data.deliveryPostal} label="Thư" />
            <BoolTag value={data.deliveryEmail} label="Email" />
            <BoolTag value={data.deliveryFax} label="Fax" />
          </div>
        </div>
        <div className="detail-item">
          <Text type="secondary">Ngôn ngữ:</Text>
          <Text>{getResultLanguageText(data.resultLanguage)}</Text>
        </div>
        <div className="detail-item-col">
          <Text type="secondary">Tiêu chuẩn so sánh:</Text>
          {standards.length > 0 ? (
            <div style={{ display: "flex", flexWrap: "wrap", gap: 6 }}>
              {standards.map((s, i) => (
                <Tag key={`${s.standardId || ""}_${i}`} color="blue" style={{ margin: 0 }}>
                  {s.name}
                </Tag>
              ))}
            </div>
          ) : (
            <Text>-</Text>
          )}
        </div>
        <div className="detail-item">
          <Text type="secondary">Công khai KQ qua QR:</Text>
          <Text>{yesNo(data.publicResultViaQr)}</Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Trả lại mẫu:</Text>
          <Text>{yesNo(data.returnStoredSample)}</Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Lưu mẫu:</Text>
          <Text>{getSampleStorageWithDaysText(data.sampleStorage, data.sampleStorageDays)}</Text>
        </div>
        <div className="detail-item">
          <Text type="secondary">Nhà thầu phụ:</Text>
          <Text>{data.subcontractor?.trim() || "-"}</Text>
        </div>
        {data.otherRequirements?.trim() && (
          <div className="detail-item">
            <Text type="secondary">Yêu cầu khác:</Text>
            <Text>{data.otherRequirements}</Text>
          </div>
        )}
        {legacyRows.length > 0 && (
          <div className="detail-item-col" style={{ borderTop: "1px dashed #d9d9d9", paddingTop: 8 }}>
            <Text type="secondary" style={{ fontSize: 12 }}>
              Thông tin theo mẫu phiếu cũ
            </Text>
            {legacyRows.map((r) => (
              <div className="detail-item" key={r.label}>
                <Text type="secondary">{r.label}:</Text>
                <Text>{r.value}</Text>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
};

export default CustomerRequirementsSection;
