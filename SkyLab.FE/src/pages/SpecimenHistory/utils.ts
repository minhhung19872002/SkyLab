import { SpecimenStatus } from "../../types/specimenHistory";

/**
 * Bug #63: map hành động → trạng thái mặc định.
 * Chỉ dùng để tự điền Trạng thái khi người dùng chọn Hành động.
 * Người dùng vẫn có thể sửa Trạng thái sau đó.
 */
export const ACTION_STATUS_MAP: Record<string, SpecimenStatus> = {
  "Tiếp nhận mẫu": SpecimenStatus.Received,
  "Chuyển vào kho lạnh": SpecimenStatus.Storage,
  "Lấy mẫu thử nghiệm": SpecimenStatus.Testing,
  "Hoàn tất thử nghiệm": SpecimenStatus.Storage,
  "Chuyển lưu kho": SpecimenStatus.Storage,
  "Chuẩn bị hủy mẫu": SpecimenStatus.Disposal,
  "Đã hủy mẫu": SpecimenStatus.Destroyed,
  "Trả mẫu cho khách hàng": SpecimenStatus.ReturnedToCustomer,
};
