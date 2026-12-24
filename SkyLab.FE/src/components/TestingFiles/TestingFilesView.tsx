import React from "react";
import { Button, Drawer, Spin } from "antd";
import Icon from "../common/Icon";
import TestingDocumentsSection, { type TestingDocumentsSectionProps } from "./TestingDocumentsSection";
import TestingImagesSection, { type TestingImagesSectionProps } from "./TestingImagesSection";
import TestingPickBar, { type TestingPickBarProps } from "./TestingPickBar";
import TestingFileHistory, { type TestingFileHistoryProps } from "./TestingFileHistory";
import "./TestingFiles.css";

export type TestingFilesViewMode = "files" | "history";

export interface TestingFilesViewProps {
  open: boolean;
  loading: boolean;
  subtitle: string;
  mode: TestingFilesViewMode;
  canViewHistory: boolean;
  onToggleMode: () => void;
  onClose: () => void;
  documents: TestingDocumentsSectionProps;
  images: TestingImagesSectionProps;
  /** Có khi đang "Chọn nhiều" */
  pickBar?: TestingPickBarProps;
  history: TestingFileHistoryProps;
}

/** Drawer phải "Tài liệu thử nghiệm" / "Lịch sử thay đổi". */
const TestingFilesView: React.FC<TestingFilesViewProps> = ({
  open,
  loading,
  subtitle,
  mode,
  canViewHistory,
  onToggleMode,
  onClose,
  documents,
  images,
  pickBar,
  history,
}) => {
  const isHistory = mode === "history";
  return (
    <Drawer
      open={open}
      onClose={onClose}
      placement="right"
      size={620}
      closable={false}
      destroyOnHidden
      rootClassName="tf-drawer"
      aria-label="Tài liệu thử nghiệm"
    >
      <div className="tf-head">
        <div className="tf-head-text">
          <h2 className="tf-head-title">{isHistory ? "Lịch sử thay đổi" : "Tài liệu thử nghiệm"}</h2>
          <div className="tf-head-sub">{subtitle}</div>
        </div>
        {canViewHistory && (
          <Button icon={<Icon name={isHistory ? "arrow-left" : "clock-history"} />} onClick={onToggleMode}>
            {isHistory ? "Về tài liệu thử nghiệm" : "Lịch sử thay đổi"}
          </Button>
        )}
        <Button type="text" icon={<Icon name="x-lg" />} aria-label="Đóng" onClick={onClose} />
      </div>

      {isHistory ? (
        <TestingFileHistory {...history} />
      ) : (
        <Spin spinning={loading}>
          <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
            <TestingDocumentsSection {...documents} />
            <TestingImagesSection {...images} />
          </div>
        </Spin>
      )}

      {!isHistory && pickBar && <TestingPickBar {...pickBar} />}
    </Drawer>
  );
};

export default TestingFilesView;
