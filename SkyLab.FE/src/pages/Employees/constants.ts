import { ROLES } from "../../constants";

export interface Department {
  id: string;
  name: string;
  code: string;
}

export const ROLE_OPTIONS = [
  { value: ROLES.ADMIN, label: "Quản trị viên", color: "#F5222D" },
  { value: ROLES.LAB_TECHNICAL_MANAGER, label: "Quản lý kỹ thuật Lab", color: "#722ED1" },
  { value: ROLES.SAMPLE_RECEIVER, label: "Giao nhận mẫu", color: "#1890FF" },
  { value: ROLES.QUALITY_MANAGER, label: "Quản lý chất lượng", color: "#52C41A" },
  { value: ROLES.LAB_TECHNICIAN, label: "Thử nghiệm viên", color: "#FA8C16" },
  { value: ROLES.ACCOUNTANT, label: "Kế toán", color: "#13C2C2" },
];

/**
 * Nhóm hiển thị trong bộ chọn nhóm quyền. Nhóm quyền tự tạo (không có trong danh sách) rơi vào "Khác".
 * Thứ tự mảng = thứ tự hiển thị.
 */
export const ROLE_GROUPS: { title: string; roles: string[] }[] = [
  {
    title: "Tiếp nhận và thử nghiệm",
    roles: [ROLES.SAMPLE_RECEIVER, ROLES.LAB_TECHNICIAN, ROLES.LAB_TECHNICAL_MANAGER],
  },
  { title: "Chất lượng", roles: [ROLES.QUALITY_MANAGER] },
  { title: "Tài chính", roles: [ROLES.ACCOUNTANT] },
  { title: "Hệ thống", roles: [ROLES.ADMIN] },
];
export const OTHER_ROLE_GROUP_TITLE = "Khác";

export const POSITION_OPTIONS = [
  "Giám đốc",
  "Phó Giám đốc",
  "Trưởng phòng",
  "Phó trưởng phòng",
  "Thử nghiệm viên",
  "Nhân viên",
];
