import * as yup from "yup";
import dayjs from "dayjs";

export const subcontractorSchema = yup.object({
  code: yup.string().required("Vui lòng nhập mã nhà thầu phụ"),
  // Bug whitespace sweep: trim trước required → toàn khoảng trắng bị coi là trống
  name: yup.string().trim().required("Vui lòng nhập tên nhà thầu phụ"),
  contactPerson: yup.string().trim().required("Vui lòng nhập người liên hệ"),
  // Bug #33: cùng quy tắc với ô Điện thoại ở Phiếu yêu cầu.
  phone: yup
    .string()
    .trim()
    .required("Vui lòng nhập số điện thoại")
    .matches(/^(0|\+84)[0-9]{9,10}$/, "Số điện thoại không hợp lệ"),
  email: yup.string().optional().nullable().default("").email("Email không hợp lệ"),
  // Bug #33: MST chỉ gồm chữ số, cho phép "-" giữa các nhóm số (MST chi nhánh 0101234567-001).
  taxCode: yup
    .string()
    .trim()
    .optional()
    .nullable()
    .default("")
    .max(20, "Mã số thuế không được vượt quá 20 ký tự")
    .matches(/^[0-9]+(-[0-9]+)*$/, {
      message: "Mã số thuế không hợp lệ",
      excludeEmptyString: true,
    }),
  address: yup.string().optional().nullable().default(""),
  capabilities: yup.array().of(yup.string().required()).optional().default([]),
  status: yup.string().oneOf(["active", "inactive"]).default("active"),
  contractStartDate: yup.date().optional().nullable().default(null),
  // Bug #33: cùng ngày bắt đầu vẫn hợp lệ; chỉ so theo ngày, bỏ giờ.
  contractEndDate: yup
    .date()
    .optional()
    .nullable()
    .default(null)
    .test(
      "end-after-start",
      "Ngày kết thúc HĐ không được trước ngày bắt đầu HĐ",
      function (value) {
        const start = this.parent.contractStartDate;
        if (!value || !start) return true;
        return !dayjs(value).isBefore(dayjs(start), "day");
      }
    ),
  notes: yup.string().optional().nullable().default(""),
});

export type SubcontractorFormData = yup.InferType<typeof subcontractorSchema>;
