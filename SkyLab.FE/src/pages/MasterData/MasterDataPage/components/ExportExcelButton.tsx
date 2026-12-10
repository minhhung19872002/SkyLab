import React, { useState } from "react";
import { Button } from "antd";
import { DownloadOutlined } from "@ant-design/icons";

export interface ExportExcelButtonProps {
  /** Xuất file — tự báo lỗi bên trong, không re-throw */
  onExport: () => Promise<void>;
}

/** Nút "Xuất Excel" tự quản loading (xuất qua BE mất vài giây) */
const ExportExcelButton = React.memo<ExportExcelButtonProps>(function ExportExcelButton({ onExport }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      icon={<DownloadOutlined />}
      loading={loading}
      onClick={async () => {
        setLoading(true);
        try {
          await onExport();
        } finally {
          setLoading(false);
        }
      }}
    >
      Xuất Excel
    </Button>
  );
});

export default ExportExcelButton;
