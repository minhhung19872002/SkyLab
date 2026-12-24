import {
  SampleTestingImageType,
  TestingFileAction,
  TestingFileKind,
  type TestingFileImageDto,
  type TestingFileLogDto,
  type TestingFilesDto,
} from "../../types/testing";

/** Khoá nhóm "Hình ảnh chung" (sampleId = null ở BE). */
export const COMMON_GROUP = "common";

/** Số tài liệu hiện sẵn, còn lại ẩn sau "Xem thêm". */
export const DOCS_PREVIEW_COUNT = 3;

/** Khớp TestingFileConsts ở BE. */
export const MAX_DOCUMENT_SIZE = 20 * 1024 * 1024;
export const DOCUMENT_EXTENSIONS = [".pdf", ".doc", ".docx", ".xls", ".xlsx"];
export const DOCUMENT_ACCEPT = DOCUMENT_EXTENSIONS.join(",");

export const IMAGE_SIDES: { type: SampleTestingImageType; label: string }[] = [
  { type: SampleTestingImageType.BeforeTesting, label: "Trước thử nghiệm" },
  { type: SampleTestingImageType.AfterTesting, label: "Sau thử nghiệm" },
];

export const groupKeyOf = (sampleId?: string | null): string => sampleId || COMMON_GROUP;

export const sideKeyOf = (groupKey: string, type: SampleTestingImageType): string => `${groupKey}:${type}`;

export const imageLabel = (img: Pick<TestingFileImageDto, "displayNo" | "imageType">): string =>
  `Hình ${img.displayNo}, ${img.imageType === SampleTestingImageType.BeforeTesting ? "trước" : "sau"} thử nghiệm`;

/** B / KB / "1,2 MB" kiểu vi-VN — khớp chuỗi BE ghi vào log. */
export const formatFileSize = (bytes: number): string => {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;
  return `${(bytes / 1024 / 1024).toLocaleString("vi-VN", { maximumFractionDigits: 1 })} MB`;
};

export const extensionOf = (fileName: string): string => {
  const dot = fileName.lastIndexOf(".");
  return dot >= 0 ? fileName.slice(dot).toLowerCase() : "";
};

export interface DocTypeBadge {
  text: string;
  bg: string;
  fg: string;
}

export const docTypeBadge = (fileName: string): DocTypeBadge => {
  const ext = extensionOf(fileName);
  if (ext === ".pdf") return { text: "PDF", bg: "#fff1f0", fg: "#cf1322" };
  if (ext === ".doc" || ext === ".docx") return { text: "DOC", bg: "#e6f4ff", fg: "#0958d9" };
  if (ext === ".xls" || ext === ".xlsx") return { text: "XLS", bg: "#f6ffed", fg: "#237804" };
  return { text: "FILE", bg: "#f5f5f5", fg: "#595959" };
};

/** Màu pill đếm: đủ cả hình trước và sau → xanh, thiếu → vàng. */
export const countPillColors = (before: number, after: number) =>
  before > 0 && after > 0 ? { bg: "#f6ffed", fg: "#237804" } : { bg: "#fffbe6", fg: "#ad4e00" };

export interface SampleFileCounts {
  before: number;
  after: number;
  documents: number;
}

export const countImages = (
  images: TestingFileImageDto[],
  sampleId: string | null,
  type: SampleTestingImageType,
): number => images.filter((i) => (i.sampleId || null) === sampleId && i.imageType === type).length;

export const getSampleFileCounts = (files: TestingFilesDto | null, sampleId: string): SampleFileCounts => ({
  before: files ? countImages(files.images, sampleId, SampleTestingImageType.BeforeTesting) : 0,
  after: files ? countImages(files.images, sampleId, SampleTestingImageType.AfterTesting) : 0,
  documents: files?.documents.length ?? 0,
});

export type HistoryKind = "all" | "doc" | "img";

export const HISTORY_KINDS: { key: HistoryKind; label: string }[] = [
  { key: "all", label: "Tất cả" },
  { key: "doc", label: "Tài liệu" },
  { key: "img", label: "Hình ảnh" },
];

export const filterHistory = (logs: TestingFileLogDto[], kind: HistoryKind): TestingFileLogDto[] => {
  if (kind === "doc") return logs.filter((l) => l.kind === TestingFileKind.Document);
  if (kind === "img") return logs.filter((l) => l.kind === TestingFileKind.Image);
  return logs;
};

export const historyActionPill = (action: TestingFileAction) =>
  action === TestingFileAction.Delete
    ? { text: "Đã xóa", bg: "#fff1f0", fg: "#cf1322" }
    : { text: "Tải lên", bg: "#f6ffed", fg: "#237804" };

/** Tải blob về máy với tên file gốc. */
export const downloadBlob = (blob: Blob, fileName: string): void => {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = fileName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
};
