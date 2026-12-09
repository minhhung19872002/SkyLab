import React from "react";
import { Card, Result } from "antd";
import Icon from "../../components/common/Icon";

/** Quản trị doanh nghiệp — chưa làm, tạm hiển thị placeholder */
const EnterprisePage: React.FC = () => (
  <Card>
    <Result
      icon={<Icon name="buildings" style={{ fontSize: 48, color: "var(--primary)" }} />}
      title="Quản trị doanh nghiệp"
      subTitle="Chức năng đang phát triển."
    />
  </Card>
);

export default EnterprisePage;
