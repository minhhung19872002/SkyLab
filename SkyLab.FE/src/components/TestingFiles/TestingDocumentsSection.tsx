import React from "react";
import { Button } from "antd";
import Icon from "../common/Icon";
import AsyncSubmitButton from "../common/AsyncSubmitButton";
import type { TestingDocumentDto } from "../../types/testing";
import { formatDateTime } from "../../utils/formatters";
import UploadTrigger from "./UploadTrigger";
import { DOCUMENT_ACCEPT, DOCS_PREVIEW_COUNT, docTypeBadge, formatFileSize } from "./utils";

export interface TestingDocumentsSectionProps {
  documents: TestingDocumentDto[];
  subtitle: string;
  /** Câu hỏi xác nhận xoá (vd "Xóa tài liệu này khỏi cả 3 mẫu?") */
  deleteQuestion: string;
  canManage: boolean;
  showAll: boolean;
  /** id tài liệu đang hỏi xoá */
  askingId: string | null;
  onToggleShowAll: () => void;
  onUpload: (files: File[]) => Promise<void>;
  onOpen: (doc: TestingDocumentDto) => void;
  onAskDelete: (docId: string | null) => void;
  onDelete: (doc: TestingDocumentDto) => Promise<void>;
}

/** Phần "Tài liệu (n)" — dùng chung cho mọi mẫu của công việc. */
const TestingDocumentsSection: React.FC<TestingDocumentsSectionProps> = ({
  documents,
  subtitle,
  deleteQuestion,
  canManage,
  showAll,
  askingId,
  onToggleShowAll,
  onUpload,
  onOpen,
  onAskDelete,
  onDelete,
}) => {
  const visible = showAll ? documents : documents.slice(0, DOCS_PREVIEW_COUNT);
  const hidden = documents.length - DOCS_PREVIEW_COUNT;

  return (
    <section className="tf-section" aria-label="Tài liệu dùng chung">
      <div className="tf-section-head">
        <div className="tf-section-head-text">
          <h3 className="tf-section-title">Tài liệu ({documents.length})</h3>
          <div className="tf-section-sub">{subtitle}</div>
        </div>
        {canManage && (
          <UploadTrigger
            label="Tải file mới"
            accept={DOCUMENT_ACCEPT}
            icon={<Icon name="upload" />}
            onFiles={onUpload}
          />
        )}
      </div>

      {visible.map((doc) => {
        const badge = docTypeBadge(doc.fileName);
        return (
          <div key={doc.id}>
            <div className="tf-doc-row">
              <span className="tf-doc-badge" style={{ background: badge.bg, color: badge.fg }}>
                {badge.text}
              </span>
              <div className="tf-doc-main">
                <button type="button" className="tf-doc-name" title={doc.fileName} onClick={() => onOpen(doc)}>
                  {doc.fileName}
                </button>
                <div className="tf-doc-info">
                  {formatFileSize(doc.fileSize)} · {doc.creatorName || "—"}, {formatDateTime(doc.creationTime)}
                </div>
              </div>
              {canManage && (
                <Button
                  type="text"
                  icon={<Icon name="trash" />}
                  aria-label={`Xóa ${doc.fileName}`}
                  onClick={() => onAskDelete(doc.id)}
                />
              )}
            </div>
            {askingId === doc.id && (
              <div className="tf-confirm" role="alertdialog" aria-label="Xác nhận xóa">
                <span className="tf-confirm-text">{deleteQuestion}</span>
                <Button onClick={() => onAskDelete(null)}>Hủy</Button>
                <AsyncSubmitButton type="default" danger label="Xóa" onSubmit={() => onDelete(doc)} />
              </div>
            )}
          </div>
        );
      })}

      {documents.length === 0 && <div className="tf-muted-row">Chưa có tài liệu</div>}

      <div className="tf-doc-foot">
        <span style={{ flex: 1 }}>Nhận file PDF, Word, Excel.</span>
        {hidden > 0 && (
          <Button type="link" size="small" aria-expanded={showAll} onClick={onToggleShowAll}>
            {showAll ? "Thu gọn" : `Xem thêm ${hidden} tài liệu`}
            <Icon name={showAll ? "chevron-up" : "chevron-down"} />
          </Button>
        )}
      </div>
    </section>
  );
};

export default TestingDocumentsSection;
