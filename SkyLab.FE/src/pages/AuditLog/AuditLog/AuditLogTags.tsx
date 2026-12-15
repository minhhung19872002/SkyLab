import React from "react";
import { Tag } from "antd";
import { getHttpMethodColor, getStatusCodeColor } from "./utils";

const pillStyle = (background: string): React.CSSProperties => ({
  backgroundColor: background,
  color: "#FFFFFF",
  border: "none",
  borderRadius: 18,
  padding: "2px 8px",
});

export interface HttpMethodTagProps {
  method?: string;
}

export const HttpMethodTag: React.FC<HttpMethodTagProps> = ({ method }) =>
  method ? <Tag style={pillStyle(getHttpMethodColor(method))}>{method}</Tag> : <>-</>;

export interface StatusCodeTagProps {
  code?: number;
}

export const StatusCodeTag: React.FC<StatusCodeTagProps> = ({ code }) =>
  code ? <Tag style={pillStyle(getStatusCodeColor(code))}>{code}</Tag> : <>-</>;
