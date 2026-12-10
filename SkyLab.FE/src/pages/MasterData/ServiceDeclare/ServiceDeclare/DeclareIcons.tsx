import React from "react";

interface IconProps {
  size?: number;
  color?: string;
}

const svgProps = (size: number, color: string) => ({
  width: size,
  height: size,
  viewBox: "0 0 24 24",
  fill: "none",
  stroke: color,
  strokeWidth: 2,
  strokeLinecap: "round" as const,
  strokeLinejoin: "round" as const,
  "aria-hidden": true,
  style: { flex: "none" },
});

/** Bảng kê có dấu tích (tiêu đề phiếu) */
export const ClipboardCheckIcon: React.FC<IconProps> = ({ size = 20, color = "#fff" }) => (
  <svg {...svgProps(size, color)}>
    <path d="M9 3h6v2H9z" />
    <path d="M9 4H6a1 1 0 0 0-1 1v15a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V5a1 1 0 0 0-1-1h-3" />
    <path d="m9 13 2 2 4-4" />
  </svg>
);

/** Bình thí nghiệm = phương pháp */
export const FlaskIcon: React.FC<IconProps> = ({ size = 14, color = "currentColor" }) => (
  <svg {...svgProps(size, color)}>
    <path d="M9 3h6" />
    <path d="M10 3v6L4.5 18.5A2 2 0 0 0 6.2 21h11.6a2 2 0 0 0 1.7-2.5L14 9V3" />
  </svg>
);

/** Biểu đồ cột = chỉ tiêu */
export const BarChartIcon: React.FC<IconProps> = ({ size = 16, color = "#fff" }) => (
  <svg {...svgProps(size, color)}>
    <path d="M4 20V10" />
    <path d="M10 20V4" />
    <path d="M16 20v-7" />
    <path d="M22 20H2" />
  </svg>
);
