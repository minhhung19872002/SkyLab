import type { ReactNode } from "react";
import { Tooltip } from "antd";

/**
 * Dùng chung cho thanh lọc Sổ nhận mẫu giao việc (QLCL + QLCV + QLTN) và tab "Công việc của Lab" (QLTN).
 * Bề rộng tối thiểu từng ô nằm ở SampleAssignmentLogTab.css (.sal-toolbar): đủ hiện trọn placeholder,
 * thiếu chỗ thì xuống dòng chứ không cắt chữ.
 */

/** Khớp đúng các trường BE tìm (GetSampleAssignmentLogAsync): Số HĐ, Mã mẫu, Tên mẫu, Chỉ tiêu (cả tên cha), Phương pháp */
export const SAMPLE_LOG_SEARCH_PLACEHOLDER = "Tìm theo Số HĐ, Mã mẫu, Tên mẫu, Chỉ tiêu, Phương pháp";

export const SAMPLE_LOG_DATE_PLACEHOLDER: [string, string] = ["Ngày nhận mẫu từ", "Đến ngày"];

/** "+N..." của Select nhiều lựa chọn: rê chuột xem đủ các mục đang chọn bị ẩn. */
export const renderOmittedTags = (omitted: { label?: ReactNode; value?: unknown }[]) => (
  <Tooltip
    title={omitted.map((item, index) => (
      <div key={String(item.value ?? index)}>{item.label ?? String(item.value ?? "")}</div>
    ))}
  >
    <span>+{omitted.length}...</span>
  </Tooltip>
);
