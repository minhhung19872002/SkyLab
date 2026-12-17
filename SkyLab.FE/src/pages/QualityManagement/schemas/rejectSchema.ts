import * as yup from "yup";

export const rejectSchema = yup.object({
  // Bug #69: trim trước khi kiểm tra độ dài → toàn khoảng trắng bị bắt
  reason: yup
    .string()
    .required("Vui lòng nhập lý do từ chối")
    .trim()
    .min(10, "Lý do từ chối phải có ít nhất 10 ký tự"),
});

export type RejectFormData = yup.InferType<typeof rejectSchema>;
