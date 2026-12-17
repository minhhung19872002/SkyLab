import * as yup from "yup";

// Password validation regex patterns
const hasUppercase = /[A-Z]/;
const hasLowercase = /[a-z]/;
const hasDigit = /[0-9]/;
const hasSpecialChar = /[!@#$%^&*(),.?":{}|<>]/;

export const employeeSchema = yup.object({
  username: yup
    .string()
    .required("Vui lòng nhập tên đăng nhập")
    .matches(
      /^[a-z0-9._]+$/,
      "Chỉ cho phép chữ thường, số, dấu chấm và gạch dưới"
    ),
  fullName: yup.string().trim().required("Vui lòng nhập họ tên"),
  email: yup
    .string()
    .required("Vui lòng nhập email")
    .email("Email không hợp lệ"),
  phone: yup
    .string()
    .trim()
    .optional()
    .nullable()
    .default("")
    .matches(/^(0|\+84)[0-9]{9,10}$/, {
      message: "Số điện thoại không hợp lệ",
      excludeEmptyString: true,
    }),
  // Phân công chi nhánh (phòng ban, chức vụ, nhóm quyền theo từng chi nhánh) được kiểm tra riêng
  // bằng validateAssignments() trong Employees/utils.ts vì cần danh sách phòng ban/chi nhánh từ máy chủ.
  isActive: yup.boolean().default(true),
  // Temporary account settings
  isTemporaryAccount: yup.boolean().default(false),
  accountExpirationDate: yup
    .date()
    .nullable()
    .when("isTemporaryAccount", {
      is: true,
      then: (schema) => schema.required("Vui lòng chọn ngày hết hạn"),
    }),
  // Password mode: 'auto' = auto-generate and send email, 'manual' = enter password manually
  passwordMode: yup
    .string()
    .oneOf(["auto", "manual"])
    .default("auto"),
  // Password fields (required when passwordMode = 'manual')
  password: yup
    .string()
    .optional()
    .when("passwordMode", {
      is: "manual",
      then: (schema) =>
        schema
          .required("Vui lòng nhập mật khẩu")
          .min(6, "Mật khẩu phải có ít nhất 6 ký tự")
          .test("hasUppercase", "Mật khẩu phải có ít nhất 1 chữ hoa", (value) =>
            value ? hasUppercase.test(value) : false
          )
          .test("hasLowercase", "Mật khẩu phải có ít nhất 1 chữ thường", (value) =>
            value ? hasLowercase.test(value) : false
          )
          .test("hasDigit", "Mật khẩu phải có ít nhất 1 chữ số", (value) =>
            value ? hasDigit.test(value) : false
          )
          .test("hasSpecialChar", "Mật khẩu phải có ít nhất 1 ký tự đặc biệt", (value) =>
            value ? hasSpecialChar.test(value) : false
          ),
    }),
  confirmPassword: yup
    .string()
    .optional()
    .when("passwordMode", {
      is: "manual",
      then: (schema) =>
        schema
          .required("Vui lòng xác nhận mật khẩu")
          .oneOf([yup.ref("password")], "Mật khẩu xác nhận không khớp"),
    }),
});

// Define type manually because yup.InferType doesn't work well with .when()
export interface EmployeeFormData {
  username: string;
  fullName: string;
  email: string;
  phone: string | null;
  isActive: boolean;
  isTemporaryAccount: boolean;
  accountExpirationDate?: Date | null;
  passwordMode: "auto" | "manual";
  password?: string;
  confirmPassword?: string;
  branchAssignments: BranchAssignmentFormRow[];
}

/** Giá trị ô "Chi nhánh" cho lựa chọn "Tất cả chi nhánh" (gửi lên BE là branchId = null) */
export const ALL_BRANCHES_VALUE = "__all__";

/** Một dòng phân công chi nhánh trong form */
export interface BranchAssignmentFormRow {
  /** Id chi nhánh, ALL_BRANCHES_VALUE, hoặc null khi chưa chọn */
  branchValue: string | null;
  departmentId: string | null;
  position: string | null;
  roleNames: string[];
  /** Dòng thuộc chi nhánh ngoài phạm vi người đang sửa → chỉ xem, gửi lại nguyên trạng */
  readOnly: boolean;
  /** Tên hiển thị cho dòng chỉ xem */
  branchLabel: string | null;
  departmentLabel: string | null;
  /** Nhân viên đang là giám đốc chi nhánh này → khoá chi nhánh + chức vụ, không gỡ được (đổi ở Quản lý chi nhánh) */
  isDirector: boolean;
}
