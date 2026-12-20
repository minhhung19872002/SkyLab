import * as yup from "yup";
import { formatUnit, plainUnit } from "../../../../components/common/MeasureUnitSelect";

/** Trùng BE MeasureUnitText.MaxNameLength — tính trên chữ (không tính định dạng chỉ số trên / dưới) */
export const MEASURE_UNIT_NAME_MAX_LENGTH = 50;
/** Trùng BE MeasureUnitText.MaxFormattedNameLength — độ dài HTML chuẩn */
export const MEASURE_UNIT_FORMATTED_NAME_MAX_LENGTH = 500;

export const measureUnitSchema = yup.object({
  /** HTML có chỉ số trên / dưới (chỉ <sup> / <sub>) */
  name: yup
    .string()
    .default("")
    .test("required", "Vui lòng nhập tên đơn vị tính", (value) => plainUnit(value).length > 0)
    .test(
      "max",
      `Tên đơn vị tính không được vượt quá ${MEASURE_UNIT_NAME_MAX_LENGTH} ký tự`,
      (value) => plainUnit(value).length <= MEASURE_UNIT_NAME_MAX_LENGTH,
    )
    .test(
      "formatted-max",
      "Tên đơn vị tính có quá nhiều đoạn chỉ số trên / dưới. Vui lòng gộp bớt định dạng.",
      (value) => formatUnit(value).length <= MEASURE_UNIT_FORMATTED_NAME_MAX_LENGTH,
    ),
  isActive: yup.boolean().default(true),
});

export type MeasureUnitFormData = yup.InferType<typeof measureUnitSchema>;
