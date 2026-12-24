import React from "react";
import { Button } from "antd";
import Icon from "../common/Icon";
import { countPillColors, type SampleFileCounts } from "./utils";
import "./TestingFiles.css";

export interface TestingFilesButtonProps {
  counts: SampleFileCounts;
  sampleCode?: string;
  onClick: () => void;
  size?: "small" | "middle";
}

/** Nút "📎 Tài liệu thử nghiệm  Trước b · Sau a · Tài liệu n" trên header mỗi mẫu. */
const TestingFilesButton: React.FC<TestingFilesButtonProps> = ({ counts, sampleCode, onClick, size = "small" }) => {
  const color = countPillColors(counts.before, counts.after);
  return (
    <Button
      size={size}
      icon={<Icon name="paperclip" />}
      aria-label={sampleCode ? `Tài liệu thử nghiệm của ${sampleCode}` : "Tài liệu thử nghiệm"}
      onClick={(e) => {
        e.stopPropagation();
        onClick();
      }}
    >
      Tài liệu thử nghiệm
      <span className="tf-count-pill" style={{ background: color.bg, color: color.fg }}>
        Trước {counts.before} · Sau {counts.after} · Tài liệu {counts.documents}
      </span>
    </Button>
  );
};

export default TestingFilesButton;
