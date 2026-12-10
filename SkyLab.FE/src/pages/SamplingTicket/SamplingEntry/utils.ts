import dayjs, { Dayjs } from "dayjs";
import { SamplingImageInput, SamplingTicketItemDto } from "../../../types/samplingTicket";

/** Dữ liệu đang nhập cho 1 mẫu (hoặc dùng chung khi nhập nhiều mẫu) */
export interface SampleDraft {
  specimenTypeId?: string;
  quantity: string;
  condition: string;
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

export const emptyDraft = (): SampleDraft => ({ quantity: "", condition: "", images: [], tried: false });

/** Bản nháp ban đầu lấy theo dữ liệu mẫu (đã ghi sẵn từ PTN hoặc lần lấy trước) */
export const draftFromItem = (it: SamplingTicketItemDto): SampleDraft => ({
  specimenTypeId: it.specimenTypeId ?? undefined,
  quantity: it.quantity ?? "",
  condition: it.condition ?? "",
  images: it.images.map((im) => ({ fileId: im.fileId, fileName: im.fileName, fileSize: im.fileSize })),
  tried: false,
});

export const draftErrors = (d: SampleDraft): DraftErrors => ({
  specimenType: !d.specimenTypeId,
  quantity: !d.quantity.trim(),
  condition: !d.condition.trim(),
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
