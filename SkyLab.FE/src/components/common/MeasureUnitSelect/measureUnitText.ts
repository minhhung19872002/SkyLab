/**
 * Chuẩn hoá chữ Đơn vị tính (ĐVT) để so khớp với danh mục — giống BE MeasureUnitText:
 * NFC, NBSP → khoảng trắng, gộp khoảng trắng, không phân biệt hoa thường.
 * ĐVT dạng HTML (ĐVT chỉ tiêu của công việc, FormattedUnit) → bỏ thẻ + giải mã entity trước khi so.
 */

const TAG_PATTERN = /<[^>]*>/g;
const HAS_TAG_PATTERN = /<[^>]+>/;
const HAS_HTML_PATTERN = /<[^>]+>|&(#\d+|#x[0-9a-f]+|[a-z]+);/i;
const WHITESPACE_PATTERN = /\s+/g;

let entityDecoder: HTMLTextAreaElement | null = null;

const decodeEntities = (value: string): string => {
  if (!value.includes("&") || typeof document === "undefined") return value;
  // textarea chỉ giải mã entity, không chạy script / không tải tài nguyên
  entityDecoder ??= document.createElement("textarea");
  entityDecoder.innerHTML = value;
  return entityDecoder.value;
};

/** Chữ thường: NFC, NBSP → khoảng trắng, gộp khoảng trắng, cắt 2 đầu. Trống → "". */
export const cleanUnit = (value?: string | null): string =>
  value ? value.normalize("NFC").replace(/\u00A0/g, " ").replace(WHITESPACE_PATTERN, " ").trim() : "";

/** Chữ dạng HTML: bỏ thẻ, giải mã entity rồi cleanUnit */
export const cleanUnitHtml = (value?: string | null): string =>
  value ? cleanUnit(decodeEntities(value.replace(TAG_PATTERN, ""))) : "";

export const unitKey = (value?: string | null): string => cleanUnit(value).toLowerCase();

export const unitHtmlKey = (value?: string | null): string => cleanUnitHtml(value).toLowerCase();

/** ĐVT có thẻ HTML (vd. chỉ số trên/dưới) → hiển thị bằng IndicatorName */
export const hasUnitMarkup = (value?: string | null): boolean => !!value && HAS_TAG_PATTERN.test(value);

/** Chữ hiển thị của ĐVT đang lưu (chữ thường hoặc HTML); trống / "<p></p>" → "" */
export const unitDisplayText = (value?: string | null): string =>
  value && HAS_HTML_PATTERN.test(value) ? cleanUnitHtml(value) : cleanUnit(value);

/** ĐVT đang lưu có chữ hay không (HTML rỗng như "<p></p>" coi như trống) */
export const isBlankUnit = (value?: string | null): boolean => unitDisplayText(value).length === 0;

/** Cùng 1 ĐVT (không phân biệt hoa thường / khoảng trắng / thẻ HTML) */
export const isSameUnit = (a?: string | null, b?: string | null): boolean =>
  unitHtmlKey(a) === unitHtmlKey(b);

/** ĐVT trong danh mục khớp với chữ đang lưu (thử chữ thường trước rồi tới dạng HTML — giống BE FindName) */
export const findCatalogUnit = <T extends { name: string }>(units: T[], value?: string | null): T | undefined => {
  const key = unitKey(value);
  if (!key) return undefined;
  const byPlain = units.find((unit) => unitKey(unit.name) === key);
  if (byPlain) return byPlain;
  const htmlKey = unitHtmlKey(value);
  return htmlKey ? units.find((unit) => unitKey(unit.name) === htmlKey) : undefined;
};

/** Chữ để tìm kiếm: bỏ dấu tiếng Việt, chữ thường */
export const foldUnitSearch = (value?: string | null): string =>
  cleanUnit(value)
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d");
