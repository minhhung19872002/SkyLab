import React from "react";
import { Tag } from "antd";
import { getStatusColorConfig } from "./statusColors";

interface StatusTagProps {
  color?: string;
  children: React.ReactNode;
  icon?: React.ReactNode;
  style?: React.CSSProperties;
}

/**
 * StatusTag — huy hiệu trạng thái theo Sky Lab DS:
 * dạng pill, chữ 12px đậm, nền nhạt + chữ cùng tông, kèm ký hiệu (✓ ! ✕)
 * khi không truyền icon để trạng thái không chỉ dựa vào màu.
 */
const StatusTag: React.FC<StatusTagProps> = ({
  color = "default",
  children,
  icon,
  style,
}) => {
  const colorConfig = getStatusColorConfig(color);
  const mark = !icon && colorConfig.mark ? (
    <span aria-hidden="true" style={{ fontWeight: 700 }}>
      {colorConfig.mark}
    </span>
  ) : null;

  return (
    <Tag
      icon={icon}
      style={{
        color: colorConfig.text,
        backgroundColor: colorConfig.bg,
        border: "none",
        borderRadius: "var(--radius-pill)",
        padding: "2px 10px",
        minWidth: 70,
        textAlign: "center",
        margin: 0,
        fontSize: 12,
        lineHeight: "20px",
        fontWeight: 600,
        display: "inline-flex",
        alignItems: "center",
        justifyContent: "center",
        gap: 4,
        ...style,
      }}
    >
      {mark}
      {children}
    </Tag>
  );
};

export default StatusTag;
