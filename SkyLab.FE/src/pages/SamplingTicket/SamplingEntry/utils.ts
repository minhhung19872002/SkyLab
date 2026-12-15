import dayjs, { Dayjs } from "dayjs";
import { SamplingImageInput, SamplingTicketItemDto } from "../../../types/samplingTicket";

/** Các mã của mẫu (ghi ngược vào mẫu của phiếu thử nghiệm) */
export type SampleExtraCodeField =
  | "orchardCode"
  | "packingHouseCode"
  | "truckPlateNumber"
  | "trailerNumber"
  | "containerNumber";

/**
 * Cùng tên + placeholder với form phiếu yêu cầu thử nghiệm, nhưng chỉ lấy phần tiếng Việt:
 * cột nhập ở trang lấy mẫu hẹp, nhãn song ngữ bị xuống dòng làm lệch hàng ô nhập.
 */
export const SAMPLE_EXTRA_CODE_FIELDS: { field: SampleExtraCodeField; label: string; placeholder: string }[] = [
  { field: "orchardCode", label: "Mã vùng trồng", placeholder: "Nhập mã vùng trồng" },
  { field: "packingHouseCode", label: "Mã đóng gói", placeholder: "Nhập mã đóng gói" },
  { field: "truckPlateNumber", label: "Biển số xe", placeholder: "VD: 63C-123.45" },
  { field: "trailerNumber", label: "Số rơ-moóc", placeholder: "Nhập số rơ-moóc" },
  { field: "containerNumber", label: "Số container", placeholder: "VD: MSKU1234567" },
];

/** Độ dài tối đa mỗi mã (BE: TestRequestSampleConsts.ExtraCodeMaxLength) */
export const EXTRA_CODE_MAX_LENGTH = 100;
export const MAX_TAKEN_SAMPLE_COUNT = 2147483647;

/** Dữ liệu đang nhập cho 1 mẫu (hoặc dùng chung khi nhập nhiều mẫu) */
export interface SampleDraft extends Record<SampleExtraCodeField, string> {
  specimenTypeId?: string;
  quantity: string;
  condition: string;
  /** Số mẫu lấy (bắt buộc, ≥ 1) */
  takenSampleCount: number | null;
  images: SamplingImageInput[];
  /** Đã bấm xác nhận ít nhất 1 lần → hiện lỗi */
  tried: boolean;
  /** Ảnh đang tải lên */
  uploading?: boolean;
}

export interface DraftErrors {
  specimenType: boolean;
  quantity: boolean;
  condition: boolean;
  takenSampleCount: boolean;
  images: boolean;
}

export type EntryMode = "one" | "bulk";
export type PickerFilter = "all" | "todo" | "done";
/** sample: nhập từng mẫu · select: chọn mẫu để nhập nhiều · bulk: nhập chung cho mẫu đã chọn · finish: hoàn tất phiếu */
export type TouchScreen = "sample" | "select" | "bulk" | "finish";

export interface SpecimenTypeOption {
  value: string;
  label: string;
}

/** Nhập nhiều mẫu: không đổ sẵn dữ liệu, mọi trường (kể cả ô trống) ghi đè cho các mẫu đã chọn */
export const emptyDraft = (): SampleDraft => ({
  quantity: "",
  condition: "",
  takenSampleCount: null,
  orchardCode: "",
  packingHouseCode: "",
  truckPlateNumber: "",
  trailerNumber: "",
  containerNumber: "",
  images: [],
  tried: false,
});

/** Bản nháp ban đầu lấy theo dữ liệu mẫu (đã ghi sẵn từ PTN hoặc lần lấy trước) */
export const draftFromItem = (it: SamplingTicketItemDto): SampleDraft => ({
  specimenTypeId: it.specimenTypeId ?? undefined,
  quantity: it.quantity ?? "",
  condition: it.condition ?? "",
  // PTN cũ chưa có số mẫu lấy → gợi ý 1, người lấy mẫu sửa lại nếu cần
  takenSampleCount: it.takenSampleCount ?? 1,
  orchardCode: it.orchardCode ?? "",
  packingHouseCode: it.packingHouseCode ?? "",
  truckPlateNumber: it.truckPlateNumber ?? "",
  trailerNumber: it.trailerNumber ?? "",
  containerNumber: it.containerNumber ?? "",
  images: it.images.map((im) => ({ fileId: im.fileId, fileName: im.fileName, fileSize: im.fileSize })),
  tried: false,
});

/** Số mẫu lấy + các mã có giá trị của mẫu — dùng cho phần chỉ xem */
export const sampleExtraInfoEntries = (it: SamplingTicketItemDto): { key: string; label: string; value: string }[] => {
  const entries: { key: string; label: string; value: string }[] = [];
  if (it.takenSampleCount != null) {
    entries.push({ key: "takenSampleCount", label: "Số mẫu lấy", value: String(it.takenSampleCount) });
  }
  SAMPLE_EXTRA_CODE_FIELDS.forEach(({ field, label }) => {
    const value = it[field]?.trim();
    if (value) entries.push({ key: field, label, value });
  });
  return entries;
};

export const draftErrors = (d: SampleDraft): DraftErrors => ({
  specimenType: !d.specimenTypeId,
  quantity: !d.quantity.trim(),
  condition: !d.condition.trim(),
  takenSampleCount: d.takenSampleCount == null || d.takenSampleCount < 1,
  images: d.images.length === 0,
});

export const isDraftValid = (d: SampleDraft) => !Object.values(draftErrors(d)).some(Boolean);

export const filterItems = (items: SamplingTicketItemDto[], filter: PickerFilter, search: string) => {
  const q = search.trim().toLowerCase();
  return items.filter((it, idx) => {
    if (filter === "todo" && it.isTaken) return false;
    if (filter === "done" && !it.isTaken) return false;
    if (!q) return true;
    return (
      String(idx + 1) === q ||
      it.sampleCode.toLowerCase().includes(q) ||
      it.sampleName.toLowerCase().includes(q)
    );
  });
};

const range = (from: number, to: number) => Array.from({ length: Math.max(0, to - from) }, (_, i) => from + i);

/** DatePicker: không cho chọn ngày sau hôm nay (thời gian lấy mẫu không được ở tương lai) */
export const disableFutureDate = (d: Dayjs) => d.isAfter(dayjs(), "day");

/** DatePicker showTime: trong hôm nay không cho chọn giờ/phút sau hiện tại */
export const disableFutureTime = (d: Dayjs | null) => {
  const now = dayjs();
  if (!d || !d.isSame(now, "day")) return {};
  return {
    disabledHours: () => range(now.hour() + 1, 24),
    disabledMinutes: (h: number) => (h === now.hour() ? range(now.minute() + 1, 60) : []),
  };
};
