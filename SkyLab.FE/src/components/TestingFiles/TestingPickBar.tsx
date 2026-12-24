import React from "react";
import { Button } from "antd";
import AsyncSubmitButton from "../common/AsyncSubmitButton";

export interface TestingPickBarProps {
  count: number;
  /** "Chung: 1 hình · 2612-0003/01: 2 hình" */
  detail: string;
  confirming: boolean;
  onCancel: () => void;
  onAsk: () => void;
  onConfirm: () => Promise<void>;
}

/** Thanh dính đáy khi đang "Chọn nhiều" hình để xoá. */
const TestingPickBar: React.FC<TestingPickBarProps> = ({ count, detail, confirming, onCancel, onAsk, onConfirm }) => (
  <div className={`tf-pickbar${confirming ? " is-confirm" : ""}`} role="region" aria-label="Xóa nhiều hình">
    <div className="tf-pickbar-text">
      <div className="tf-pickbar-title">
        {confirming ? `Xóa ${count} hình đã chọn?` : count > 0 ? `Đã chọn ${count} hình` : "Tick các hình cần xóa"}
      </div>
      {detail && <div className="tf-pickbar-detail">{detail}</div>}
    </div>
    <Button onClick={onCancel}>Hủy</Button>
    {count > 0 && !confirming && (
      <Button danger onClick={onAsk}>
        Xóa {count} hình
      </Button>
    )}
    {confirming && <AsyncSubmitButton type="primary" danger label={`Xóa ${count} hình`} onSubmit={onConfirm} />}
  </div>
);

export default TestingPickBar;
