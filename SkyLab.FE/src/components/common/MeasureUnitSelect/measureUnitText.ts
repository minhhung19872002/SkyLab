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

/** Chữ để tìm kiếm: bỏ dấu tiếng Việt, chữ thường, chỉ số Unicode → chữ số thường (gõ "m³" ra "m3") */
export const foldUnitSearch = (value?: string | null): string =>
  Array.from(cleanUnit(value), (ch) => UNICODE_SCRIPT_CHARS.get(ch)?.ch ?? ch)
    .join("")
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d");

/* ------------------------------------------------------------------------------------------------
 * ĐVT có chỉ số trên / dưới (công thức hoá học: m³, H₂O) — giống BE MeasureUnitText.Format / Plain:
 * HTML chuẩn chỉ giữ <sup> / <sub>; thẻ khác bỏ (giữ chữ), thẻ khối → khoảng trắng; lồng nhau theo thẻ trong cùng;
 * entity giải mã; NFC; khoảng trắng gộp, cắt 2 đầu, chỉ thuộc chỉ số khi 2 bên cùng loại.
 * ---------------------------------------------------------------------------------------------- */

export type UnitScript = "sup" | "sub" | null;

/** 1 đoạn chữ cùng loại chỉ số */
export interface UnitRun {
  text: string;
  script: UnitScript;
}

const FORMAT_TOKEN_PATTERN = /<\s*(\/)?\s*([a-zA-Z][a-zA-Z0-9]*)\b[^>]*>/g;
const SPACE_TAGS = new Set(["p", "div", "br", "li", "ul", "ol", "tr", "td", "th", "table", "h1", "h2", "h3", "h4", "h5", "h6"]);
// Giống char.IsWhiteSpace của .NET (JS \s có thêm U+FEFF, thiếu U+0085)
const UNIT_SPACE_PATTERN = /[\t-\r \u0085\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000]/;

interface ScriptChar {
  ch: string;
  script: UnitScript;
}

/**
 * Ký tự chỉ số Unicode gõ / dán sẵn (m³, H₂O, cm⁻¹) → chữ thường + định dạng sup / sub — giống BE
 * UnicodeScriptChars: "m³" Unicode trùng "m<sup>3</sup>", khớp "m3" khi so bỏ định dạng.
 */
const UNICODE_SCRIPT_CHARS: ReadonlyMap<string, ScriptChar> = (() => {
  const normal = "0123456789+-=()";
  const sup = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾";
  const sub = "₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎";
  const map = new Map<string, ScriptChar>();
  for (let i = 0; i < normal.length; i++) {
    map.set(sup[i], { ch: normal[i], script: "sup" });
    map.set(sub[i], { ch: normal[i], script: "sub" });
  }
  return map;
})();

const toScriptChars = (value?: string | null): ScriptChar[] => {
  const raw: ScriptChar[] = [];
  if (!value) return raw;

  const stack: Exclude<UnitScript, null>[] = [];
  const current = (): UnitScript => (stack.length ? stack[stack.length - 1] : null);
  const addText = (text: string) => {
    if (!text) return;
    const script = current();
    // Từng code unit UTF-16 như BE (độ dài 50 ký tự tính giống nhau)
    const decoded = decodeEntities(text).normalize("NFC");
    for (let i = 0; i < decoded.length; i++) {
      const ch = decoded[i];
      const mapped = UNICODE_SCRIPT_CHARS.get(ch);
      if (mapped) {
        raw.push(mapped);
        continue;
      }
      raw.push({ ch: UNIT_SPACE_PATTERN.test(ch) ? " " : ch, script });
    }
  };

  let last = 0;
  for (const m of value.matchAll(FORMAT_TOKEN_PATTERN)) {
    const index = m.index ?? 0;
    addText(value.slice(last, index));
    last = index + m[0].length;

    const tag = m[2].toLowerCase();
    if (tag === "sup" || tag === "sub") {
      if (!m[1]) {
        stack.push(tag);
      } else {
        const idx = stack.lastIndexOf(tag);
        if (idx >= 0) stack.splice(idx, 1);
      }
    } else if (SPACE_TAGS.has(tag)) {
      raw.push({ ch: " ", script: null });
    }
  }
  addText(value.slice(last));

  const result: ScriptChar[] = [];
  for (let i = 0; i < raw.length; i++) {
    if (raw[i].ch !== " ") {
      result.push(raw[i]);
      continue;
    }
    let next = i + 1;
    while (next < raw.length && raw[next].ch === " ") next++;
    if (result.length > 0 && next < raw.length) {
      const before = result[result.length - 1].script;
      result.push({ ch: " ", script: before === raw[next].script ? before : null });
    }
    i = next - 1;
  }
  return result;
};

/** Thoát chữ thường thành HTML (chỉ & < >, giữ nguyên chữ có dấu) — giống BE ToHtml */
export const escapeUnitHtml = (text: string): string =>
  text.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");

/** Các đoạn chữ của ĐVT (HTML hoặc chữ thường đã thoát) để hiển thị */
export const unitRuns = (value?: string | null): UnitRun[] => {
  const runs: UnitRun[] = [];
  for (const c of toScriptChars(value)) {
    const lastRun = runs[runs.length - 1];
    if (lastRun && lastRun.script === c.script) lastRun.text += c.ch;
    else runs.push({ text: c.ch, script: c.script });
  }
  return runs;
};

/** HTML chuẩn của ĐVT (chỉ <sup> / <sub>) — giống BE MeasureUnitText.Format */
export const formatUnit = (value?: string | null): string =>
  unitRuns(value)
    .map((run) => {
      const text = escapeUnitHtml(run.text);
      return run.script ? `<${run.script}>${text}</${run.script}>` : text;
    })
    .join("");

/** Chữ thường của ĐVT (bỏ định dạng) — giống BE MeasureUnitText.Plain */
export const plainUnit = (value?: string | null): string =>
  toScriptChars(value)
    .map((c) => c.ch)
    .join("");

/** Khoá bỏ qua định dạng (m3 = m³) */
export const unitTextKey = (value?: string | null): string => plainUnit(value).toLowerCase();

/** Khoá tính cả định dạng (m3 ≠ m³) */
export const unitFormatKey = (value?: string | null): string => formatUnit(value).toLowerCase();

/** ĐVT có chỉ số trên / dưới */
export const hasUnitFormat = (value?: string | null): boolean => formatUnit(value).includes("<");

/** HTML của 1 ĐVT trong danh mục (formattedName; dữ liệu cũ chưa có → tên thường đã thoát) */
export const catalogUnitHtml = (unit: { name: string; formattedName?: string | null }): string =>
  unit.formattedName && plainUnit(unit.formattedName) ? unit.formattedName : escapeUnitHtml(unit.name);

/**
 * ĐVT nhập (<paramref>input</paramref>) là cùng ĐVT với <paramref>candidateHtml</paramref> — giống BE MeasureUnitCatalog.Same:
 * trùng chữ, và chữ nhập không định dạng hoặc trùng cả định dạng.
 */
export const isSameUnitValue = (input?: string | null, candidateHtml?: string | null): boolean => {
  const key = unitTextKey(input);
  if (!key || key !== unitTextKey(candidateHtml)) return false;
  return !hasUnitFormat(input) || unitFormatKey(input) === unitFormatKey(candidateHtml);
};

/**
 * ĐVT trong danh mục ứng với ĐVT đang lưu: chọn ĐVT đó thì BE giữ nguyên ĐVT đang lưu
 * (isSameUnitValue(danh mục, đang lưu)). Đang lưu "m3" cũ, danh mục "m³" → không khớp (chọn để cập nhật định dạng).
 */
export const findCatalogUnitByValue = <T extends { name: string; formattedName?: string | null }>(
  units: T[],
  value?: string | null,
): T | undefined => {
  if (!unitTextKey(value)) return undefined;
  return units.find((unit) => isSameUnitValue(catalogUnitHtml(unit), value));
};

/**
 * HTML của ĐVT đã lưu ở 1 dòng dữ liệu (Unit + FormattedUnit) — giống BE MeasureUnitValue.Stored(...).Html:
 * có bản định dạng cùng chữ với Unit → dùng bản định dạng; không có / lệch chữ (dữ liệu cũ) → chữ thường đã thoát.
 * Không có chữ nào → "".
 */
export const storedUnitHtml = (unit?: string | null, formattedUnit?: string | null): string => {
  if (!unitKey(unit)) return plainUnit(formattedUnit) ? formattedUnit! : "";
  const unitHtml = escapeUnitHtml(cleanUnit(unit));
  // So bỏ định dạng cả 2 bên → Unit "m³" (ký tự Unicode, dữ liệu cũ) cùng chữ với FormattedUnit "m<sup>3</sup>"
  return formattedUnit && unitTextKey(formattedUnit) === unitTextKey(unitHtml) ? formattedUnit : unitHtml;
};

/** Cùng ĐVT tính cả định dạng chỉ số trên / dưới (m3 ≠ m³; không phân biệt hoa thường / khoảng trắng / thẻ khác) */
export const isSameFormattedUnit = (a?: string | null, b?: string | null): boolean => unitFormatKey(a) === unitFormatKey(b);
