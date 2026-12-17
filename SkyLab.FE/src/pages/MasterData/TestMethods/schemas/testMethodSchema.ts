import * as yup from "yup";

export const testMethodSchema = yup.object({
  name: yup.string().trim().required("Vui lòng nhập tên phương pháp"),
  formattedName: yup.string().nullable(),
  unit: yup.string().nullable().default(null),
  formattedUnit: yup.string().nullable().default(null),
  isActive: yup.boolean().default(true),
});

export type TestMethodFormData = yup.InferType<typeof testMethodSchema>;
