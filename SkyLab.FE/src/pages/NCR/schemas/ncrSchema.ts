import * as yup from "yup";
import { NCRType, NCRSeverity, NCRStatus } from "../../../services/ncrService";

export const ncrSchema = yup.object({
  // Bug #64: trim trước khi kiểm tra required → toàn khoảng trắng bị bắt
  title: yup.string().trim().required("Vui lòng nhập tiêu đề"),
  description: yup.string().trim().required("Vui lòng nhập mô tả"),
  type: yup.number().required("Vui lòng chọn loại NCR").default(NCRType.Other),
  severity: yup.number().required("Vui lòng chọn mức độ").default(NCRSeverity.Minor),
  status: yup.number().optional().default(NCRStatus.Open),
  department: yup.string().optional().nullable().default(""),
  relatedEntityCode: yup.string().optional().nullable().default(""),
  assignedToId: yup.string().optional().nullable().default(""),
  rootCause: yup.string().optional().nullable().default(""),
  // Bug #66: Resolved/Closed bắt buộc có Hành động khắc phục
  correctiveAction: yup
    .string()
    .optional()
    .nullable()
    .default("")
    .when("status", {
      is: (s: NCRStatus) =>
        s === NCRStatus.Resolved || s === NCRStatus.Closed,
      then: (schema) =>
        schema
          .required("Trạng thái Đã giải quyết / Đã đóng bắt buộc có Hành động khắc phục")
          .min(1, "Trạng thái Đã giải quyết / Đã đóng bắt buộc có Hành động khắc phục"),
    }),
  preventiveAction: yup.string().optional().nullable().default(""),
  dueDate: yup.date().required("Vui lòng chọn hạn xử lý"),
  notes: yup.string().optional().nullable().default(""),
  // Bug #66: lùi trạng thái bắt buộc có lý do
  statusChangeReason: yup.string().optional().nullable().default(""),
});

export type NCRFormData = yup.InferType<typeof ncrSchema>;
