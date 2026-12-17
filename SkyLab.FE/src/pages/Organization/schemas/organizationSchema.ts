import * as yup from "yup";

export const organizationSchema = yup.object({
  // Bug whitespace sweep: trim trước required
  name: yup
    .string()
    .trim()
    .required("Vui lòng nhập tên!")
    .max(256, "Tên không được quá 256 ký tự!"),
  provinceCode: yup.string().required("Vui lòng chọn tỉnh thành!"),
  wardCode: yup.string().required("Vui lòng chọn phường xã!"),
  address: yup
    .string()
    .trim()
    .required("Vui lòng nhập địa chỉ!")
    .max(500, "Địa chỉ không được quá 500 ký tự!"),
  // Bug #36: MST chỉ gồm chữ số, cho phép "-" giữa các nhóm số (MST chi nhánh 0101234567-001).
  taxCode: yup
    .string()
    .trim()
    .optional()
    .nullable()
    .default("")
    .max(20, "MST không được quá 20 ký tự!")
    .matches(/^[0-9]+(-[0-9]+)*$/, {
      message: "Mã số thuế không hợp lệ!",
      excludeEmptyString: true,
    }),
  contactPerson: yup
    .string()
    .trim()
    .required("Vui lòng nhập người liên hệ!")
    .max(100, "Tên không được quá 100 ký tự!"),
  phone: yup
    .string()
    .required("Vui lòng nhập số điện thoại!")
    .matches(/^(0|\+84)[0-9]{9,10}$/, "Số điện thoại không hợp lệ!"),
  // Bug #36: SĐT phụ không bắt buộc; nếu nhập thì cùng quy tắc với SĐT chính.
  secondaryPhone: yup
    .string()
    .trim()
    .optional()
    .nullable()
    .default("")
    .matches(/^(0|\+84)[0-9]{9,10}$/, {
      message: "SĐT phụ không hợp lệ!",
      excludeEmptyString: true,
    }),
  isActive: yup.boolean().default(true),
});

export type OrganizationFormData = yup.InferType<typeof organizationSchema>;
