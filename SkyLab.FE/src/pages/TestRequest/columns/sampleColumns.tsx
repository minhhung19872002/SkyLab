import { Tag } from "antd";
import { ColumnsType } from "antd/es/table";
import { TestRequestSampleDto } from "../../../types/testRequest";
import SampleImagesButton from "../components/SampleImagesButton";
import StatusTag from "../../../components/common/StatusTag";
import IndicatorCollapsibleCell from "../components/IndicatorCollapsibleCell";

interface SampleColumnsProps {
  onViewImages: (sample: TestRequestSampleDto) => void;
  isTestRequestCancelled?: boolean;
  /** Cột "Địa chỉ lấy mẫu" đã bỏ khỏi form mới — chỉ hiện khi phiếu cũ có dữ liệu */
  showSamplingAddress?: boolean;
  /** Cột "Mã truy xuất" (vùng trồng, đóng gói, xe, rơ-moóc, container) — chỉ hiện khi phiếu có dữ liệu */
  showExtraCodes?: boolean;
}

const EXTRA_CODE_LABELS: [keyof TestRequestSampleDto, string][] = [
  ["orchardCode", "Vùng trồng"],
  ["packingHouseCode", "Đóng gói"],
  ["truckPlateNumber", "Biển số xe"],
  ["trailerNumber", "Rơ-moóc"],
  ["containerNumber", "Container"],
];

/** Phiếu có ít nhất 1 mẫu nhập mã truy xuất */
export const hasSampleExtraCodes = (samples: TestRequestSampleDto[] | undefined) =>
  (samples || []).some((s) => EXTRA_CODE_LABELS.some(([field]) => String(s[field] ?? "").trim()));

export const getSampleColumns = ({
  onViewImages,
  isTestRequestCancelled = false,
  showSamplingAddress = false,
  showExtraCodes = false,
}: SampleColumnsProps): ColumnsType<TestRequestSampleDto> => [
  {
    title: "STT",
    dataIndex: "sortOrder",
    key: "sortOrder",
    width: 50,
    align: "center" as const,
  },
  {
    title: "Số mẫu",
    dataIndex: "sampleCode",
    key: "sampleCode",
    width: 150,
    render: (value: string, record: TestRequestSampleDto) => (
      <div
        style={{
          display: "flex",
          flexWrap: "wrap",
          alignItems: "center",
          gap: 4,
        }}
      >
        <span>{value}</span>
        {record.isSharedSample && (
          <StatusTag color="purple" style={{ fontSize: 10, minWidth: 55 }}>
            Mẫu chung
          </StatusTag>
        )}
        {record.isCustomerCancelled && (
          <StatusTag color="volcano" style={{ fontSize: 10, minWidth: 50 }}>
            KH hủy
          </StatusTag>
        )}
      </div>
    ),
  },
  {
    title: "Tên mẫu",
    dataIndex: "sampleName",
    key: "sampleName",
    width: 150,
  },
  {
    title: "Loại mẫu",
    dataIndex: "specimenTypeName",
    key: "specimenTypeName",
    width: 150,
    render: (value: string) => value || "-",
  },
  {
    title: "Hình ảnh",
    key: "images",
    width: 80,
    align: "center" as const,
    render: (_: unknown, record: TestRequestSampleDto) => (
      <SampleImagesButton
        sample={record}
        onClick={() => onViewImages(record)}
      />
    ),
  },
  ...(showSamplingAddress
    ? [
        {
          title: "Địa chỉ lấy mẫu",
          dataIndex: "samplingAddress",
          key: "samplingAddress",
          width: 180,
          render: (value: string) => value || "-",
        },
      ]
    : []),
  {
    title: "Lượng mẫu",
    dataIndex: "sampleQuantity",
    key: "sampleQuantity",
    width: 80,
    render: (value: string) => value || "-",
  },
  {
    title: "Số mẫu lấy",
    dataIndex: "takenSampleCount",
    key: "takenSampleCount",
    width: 80,
    align: "center" as const,
    render: (value?: number | null) => value ?? "-",
  },
  ...(showExtraCodes
    ? [
        {
          title: "Mã truy xuất",
          key: "extraCodes",
          width: 200,
          render: (_: unknown, record: TestRequestSampleDto) => {
            const lines = EXTRA_CODE_LABELS.filter(([field]) => String(record[field] ?? "").trim());
            if (lines.length === 0) return "-";
            return (
              <div style={{ display: "flex", flexDirection: "column", gap: 2 }}>
                {lines.map(([field, label]) => (
                  <span key={field}>
                    <span style={{ color: "#8c8c8c" }}>{label}:</span> {String(record[field])}
                  </span>
                ))}
              </div>
            );
          },
        },
      ]
    : []),
  {
    title: "Tình trạng mẫu",
    dataIndex: "statusText",
    key: "statusText",
    width: 120,
    render: (value: string) => value || "-",
  },
  {
    title: "Trạng thái XL",
    dataIndex: "processingStatus",
    key: "processingStatus",
    width: 100,
    render: (value: string) => (value ? <Tag color="blue">{value}</Tag> : "-"),
  },
  {
    title: "Chỉ tiêu thử nghiệm",
    dataIndex: "indicators",
    key: "indicators",
    width: 350,
    render: (indicators: any[]) => {
      if (!indicators || indicators.length === 0) return "-";
      return <IndicatorCollapsibleCell indicators={indicators} isTestRequestCancelled={isTestRequestCancelled} />;
    },
  },
  {
    title: "Ghi chú",
    dataIndex: "notes",
    key: "notes",
    width: 120,
    ellipsis: true,
    render: (value: string) => value || "-",
  },
  {
    title: "Chi phí",
    dataIndex: "totalIndicatorCost",
    key: "totalIndicatorCost",
    width: 100,
    align: "right" as const,
    render: (value: number) =>
      value > 0 ? `${value.toLocaleString("vi-VN")}đ` : "-",
  },
];
