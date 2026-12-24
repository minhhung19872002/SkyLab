import React from "react";
import { Spin } from "antd";
import type { TestingFileLogDto } from "../../types/testing";
import { formatDateTime } from "../../utils/formatters";
import { HISTORY_KINDS, filterHistory, historyActionPill, type HistoryKind } from "./utils";

export interface TestingFileHistoryProps {
  logs: TestingFileLogDto[];
  loading: boolean;
  kind: HistoryKind;
  onKindChange: (kind: HistoryKind) => void;
}

/** "Lịch sử thay đổi": chỉ đọc, mới nhất trước. */
const TestingFileHistory: React.FC<TestingFileHistoryProps> = ({ logs, loading, kind, onKindChange }) => {
  const shown = filterHistory(logs, kind);
  return (
    <>
      <div className="tf-chips">
        {HISTORY_KINDS.map((k) => (
          <button
            key={k.key}
            type="button"
            className={`tf-chip${kind === k.key ? " is-on" : ""}`}
            aria-pressed={kind === k.key}
            onClick={() => onKindChange(k.key)}
          >
            {k.label} <b>{filterHistory(logs, k.key).length}</b>
          </button>
        ))}
      </div>
      <Spin spinning={loading}>
        <ol className="tf-log" aria-label="Lịch sử thay đổi">
          {shown.map((log) => {
            const pill = historyActionPill(log.action);
            return (
              <li key={log.id} className="tf-log-item">
                <span className="tf-log-act" style={{ background: pill.bg, color: pill.fg }}>
                  {pill.text}
                </span>
                <div className="tf-log-main">
                  <div className="tf-log-title">{log.title}</div>
                  {log.detail && <div className="tf-log-detail">{log.detail}</div>}
                </div>
                <div className="tf-log-meta">
                  <div className="tf-log-who">{log.userName || "—"}</div>
                  <div className="tf-log-at">{formatDateTime(log.creationTime)}</div>
                </div>
              </li>
            );
          })}
          {!loading && shown.length === 0 && <li className="tf-log-empty">Chưa có thay đổi nào.</li>}
        </ol>
      </Spin>
      <div className="tf-note">Lịch sử được ghi tự động, không sửa hoặc xóa được.</div>
    </>
  );
};

export default TestingFileHistory;
