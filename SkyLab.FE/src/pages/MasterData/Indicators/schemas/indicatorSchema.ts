import * as yup from "yup";

export const subIndicatorSchema = yup.object({
  id: yup.string().optional(),
  name: yup.string().trim().required("Vui lòng nhập tên chỉ tiêu phụ"),
  formattedName: yup.string().optional(),
});

export const indicatorSchema = yup.object({
  indicatorGroupId: yup.string().nullable().optional(), // Nhóm không bắt buộc
  laboratoryId: yup.string().required("Vui lòng chọn phòng thực hiện"),
  name: yup.string().trim().required("Vui lòng nhập tên chỉ tiêu"),
  formattedName: yup.string().optional(),
  englishName: yup
    .string()
    .nullable()
    .optional()
    .max(256, "Tên chỉ tiêu tiếng Anh không được vượt quá 256 ký tự"),
  isActive: yup.boolean().default(true),
  subIndicators: yup.array().of(subIndicatorSchema).default([]),
});

export type SubIndicatorFormData = yup.InferType<typeof subIndicatorSchema>;
export type IndicatorFormData = yup.InferType<typeof indicatorSchema>;

export const indicatorGroupSchema = yup.object({
  name: yup.string().trim().required("Vui lòng nhập tên nhóm"),
  isActive: yup.boolean().default(true),
});

export type IndicatorGroupFormData = yup.InferType<typeof indicatorGroupSchema>;
