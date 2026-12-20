import * as yup from "yup";

/** Trùng BE MeasureUnitText.MaxNameLength */
export const MEASURE_UNIT_NAME_MAX_LENGTH = 50;

export const measureUnitSchema = yup.object({
  name: yup.string()
    .trim()
    .required("Vui lòng nhập tên đơn vị tính")
    .max(MEASURE_UNIT_NAME_MAX_LENGTH, `Tên đơn vị tính không được vượt quá ${MEASURE_UNIT_NAME_MAX_LENGTH} ký tự`),
  isActive: yup.boolean().default(true),
});

export type MeasureUnitFormData = yup.InferType<typeof measureUnitSchema>;
