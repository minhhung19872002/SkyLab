import React from "react";
import { Avatar } from "antd";
import { getInitials } from "./utils";

export interface PersonAvatarProps {
  fullName: string | null | undefined;
  size?: number;
}

/** Avatar chữ cái đầu của họ tên */
const PersonAvatar: React.FC<PersonAvatarProps> = ({ fullName, size = 32 }) => (
  <Avatar size={size} className="branch-person-avatar" style={{ fontSize: Math.round(size * 0.4) }}>
    {getInitials(fullName)}
  </Avatar>
);

export default PersonAvatar;
