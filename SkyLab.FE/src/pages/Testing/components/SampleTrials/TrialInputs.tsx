import React, { useEffect, useState } from "react";
import { AutoComplete, Input } from "antd";
import RichTextEditor from "../../../../components/common/RichTextEditor";

/*
 * Ô nhập lá (leaf) có buffer cục bộ: gõ không re-render cả bảng, chỉ báo lên khi blur/chọn.
 * Prop value đổi (server trả về) chỉ đồng bộ vào ô khi ô không được focus.
 */

export interface ResultOption {
  value: string;
  label: string;
}

export interface TrialResultInputProps {
  value?: string;
  options: ResultOption[];
  onCommit: (value: string) => void;
}

export const TrialResultInput = React.memo<TrialResultInputProps>(function TrialResultInput({
  value,
  options,
  onCommit,
}) {
  const [text, setText] = useState(value ?? "");
  const [focused, setFocused] = useState(false);

  useEffect(() => {
    if (!focused) setText(value ?? "");
  }, [value, focused]);

  const commit = (next: string) => {
    if (next !== (value ?? "")) onCommit(next);
  };

  return (
    <AutoComplete
      value={text}
      options={options}
      onChange={(v) => setText(v ?? "")}
      onSelect={(v: string) => {
        setText(v);
        commit(v);
      }}
      onFocus={() => setFocused(true)}
      onBlur={() => {
        setFocused(false);
        commit(text);
      }}
      placeholder="Nhập KQ"
      filterOption={(input, option) =>
        option?.value.toUpperCase().includes(input.toUpperCase()) ?? false
      }
      style={{ width: "100%" }}
      size="small"
    />
  );
});

export interface TrialNoteInputProps {
  value?: string;
  onCommit: (value: string) => void;
}

export const TrialNoteInput = React.memo<TrialNoteInputProps>(function TrialNoteInput({ value, onCommit }) {
  const [text, setText] = useState(value ?? "");
  const [focused, setFocused] = useState(false);

  useEffect(() => {
    if (!focused) setText(value ?? "");
  }, [value, focused]);

  return (
    <Input
      size="small"
      value={text}
      placeholder="Ghi chú"
      onChange={(e) => setText(e.target.value)}
      onFocus={() => setFocused(true)}
      onBlur={() => {
        setFocused(false);
        if (text !== (value ?? "")) onCommit(text);
      }}
      onPressEnter={(e) => e.currentTarget.blur()}
    />
  );
});

export interface UnitEditCellProps {
  value?: string;
  onCommit: (unit: string | null) => void;
}

/**
 * Sửa ĐVT (rich text). Baseline chốt lúc focus; blur hẳn khỏi editor mới lưu và chỉ khi đã sửa.
 * Xoá trắng vẫn gửi html ("<p></p>"), không gửi null — null làm BE fallback về ĐVT mặc định của PP.
 */
export const UnitEditCell = React.memo<UnitEditCellProps>(function UnitEditCell({ value, onCommit }) {
  const [edit, setEdit] = useState<{ baseline: string; current: string } | null>(null);
  const unitValue = value ?? "";

  return (
    <div
      onFocus={() => setEdit((prev) => prev ?? { baseline: unitValue, current: unitValue })}
      onBlur={(e) => {
        if (e.currentTarget.contains(e.relatedTarget as Node)) return;
        if (edit && edit.current !== edit.baseline) onCommit(edit.current || null);
        setEdit(null);
      }}
    >
      <RichTextEditor
        value={edit ? edit.current : unitValue}
        onChange={(html) =>
          setEdit((prev) => ({ baseline: prev?.baseline ?? unitValue, current: html }))
        }
        placeholder="-"
        size="small"
      />
    </div>
  );
});
