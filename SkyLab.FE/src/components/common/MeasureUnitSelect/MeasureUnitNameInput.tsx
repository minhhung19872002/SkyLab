import React from "react";
import { useEditor, EditorContent, Extension } from "@tiptap/react";
import StarterKit from "@tiptap/starter-kit";
import Subscript from "@tiptap/extension-subscript";
import Superscript from "@tiptap/extension-superscript";
import Placeholder from "@tiptap/extension-placeholder";
import { theme } from "antd";
import { formatUnit } from "./measureUnitText";

export interface MeasureUnitNameInputProps {
  /** HTML chuẩn của ĐVT (chỉ <sup> / <sub>), vd. "m<sup>3</sup>" */
  value?: string;
  /** Trả HTML chuẩn (formatUnit) — "" khi trống */
  onChange?: (html: string) => void;
  onBlur?: () => void;
  placeholder?: string;
  disabled?: boolean;
  autoFocus?: boolean;
  status?: "error";
}

// Chỉ số trên / dưới loại trừ nhau (bật cái này tắt cái kia) → không có "<sup><sub>"
const UnitSuperscript = Superscript.extend({ excludes: "subscript" });
const UnitSubscript = Subscript.extend({ excludes: "superscript" });

// ĐVT 1 dòng: Enter không xuống dòng
const SingleLine = Extension.create({
  name: "measureUnitSingleLine",
  addKeyboardShortcuts() {
    return {
      Enter: () => true,
      "Shift-Enter": () => true,
      "Mod-Enter": () => true,
    };
  },
});

const BLOCK_CLOSE_PATTERN = /<\/(p|div|li|h[1-6]|tr|td|th)\s*>|<br\s*\/?>/gi;
const BLOCK_OPEN_PATTERN = /<\/?(p|div|li|ul|ol|h[1-6]|table|thead|tbody|tr|td|th)\b[^>]*>/gi;

/** Dán nhiều dòng → 1 dòng (xuống dòng thành khoảng trắng) */
const pasteHtmlToLine = (html: string): string =>
  html.replace(BLOCK_CLOSE_PATTERN, " ").replace(BLOCK_OPEN_PATTERN, "");

const pasteTextToLine = (text: string): string => text.replace(/[\r\n]+/g, " ");

/**
 * Ô nhập tên ĐVT có chỉ số trên / dưới (công thức hoá học: m³, H₂O, CaCO₃).
 * Chỉ cho định dạng chỉ số trên (Ctrl+.) / dưới (Ctrl+,) bằng phím tắt (không thanh công cụ, giống ô Tên phương pháp);
 * in đậm, nghiêng, danh sách… đều tắt; 1 dòng; cao bằng Input antd (controlHeight).
 */
const MeasureUnitNameInput: React.FC<MeasureUnitNameInputProps> = ({
  value,
  onChange,
  onBlur,
  placeholder,
  disabled = false,
  autoFocus = false,
  status,
}) => {
  const onChangeRef = React.useRef(onChange);
  onChangeRef.current = onChange;
  const onBlurRef = React.useRef(onBlur);
  onBlurRef.current = onBlur;

  const editor = useEditor({
    extensions: [
      StarterKit.configure({
        blockquote: false,
        bold: false,
        bulletList: false,
        code: false,
        codeBlock: false,
        dropcursor: false,
        gapcursor: false,
        hardBreak: false,
        heading: false,
        horizontalRule: false,
        italic: false,
        link: false,
        listItem: false,
        listKeymap: false,
        orderedList: false,
        strike: false,
        trailingNode: false,
        underline: false,
      }),
      UnitSuperscript,
      UnitSubscript,
      SingleLine,
      Placeholder.configure({ placeholder: placeholder ?? "" }),
    ],
    content: value || "",
    editable: !disabled,
    autofocus: autoFocus ? "end" : false,
    editorProps: {
      transformPastedHTML: pasteHtmlToLine,
      transformPastedText: pasteTextToLine,
      attributes: { role: "textbox", "aria-multiline": "false" },
    },
    onUpdate: ({ editor }) => onChangeRef.current?.(formatUnit(editor.getHTML())),
    onBlur: () => onBlurRef.current?.(),
  });

  // Giá trị ngoài đổi (reset form / mở sửa ĐVT khác) → nạp lại; so theo HTML chuẩn để không mất con trỏ khi đang gõ
  React.useEffect(() => {
    if (!editor) return;
    if (formatUnit(editor.getHTML()) !== formatUnit(value)) {
      editor.commands.setContent(value || "", { emitUpdate: false });
    }
  }, [value, editor]);

  React.useEffect(() => {
    if (editor && editor.isEditable === disabled) editor.setEditable(!disabled, false);
  }, [disabled, editor]);

  const { token } = theme.useToken();
  // Bám token antd → cùng chiều cao / bo góc / màu viền với Input, Select khác trong form
  const cssVars = {
    "--mu-height": `${token.controlHeight}px`,
    "--mu-radius": `${token.borderRadius}px`,
    "--mu-padding-x": `${token.paddingSM - token.lineWidth}px`,
    "--mu-font-size": `${token.fontSize}px`,
    "--mu-line-height": `${Math.round(token.fontSize * token.lineHeight)}px`,
    "--mu-border": token.colorBorder,
    "--mu-border-hover": token.colorPrimaryHover,
    "--mu-border-active": token.colorPrimary,
    "--mu-outline": `0 0 0 ${token.controlOutlineWidth}px ${token.controlOutline}`,
    "--mu-error": token.colorError,
    "--mu-error-hover": token.colorErrorBorderHover,
    "--mu-error-outline": `0 0 0 ${token.controlOutlineWidth}px ${token.colorErrorOutline}`,
    "--mu-bg": token.colorBgContainer,
    "--mu-bg-disabled": token.colorBgContainerDisabled,
    "--mu-text": token.colorText,
    "--mu-text-disabled": token.colorTextDisabled,
    "--mu-placeholder": token.colorTextPlaceholder,
  } as React.CSSProperties;

  return (
    <div
      className={`mu-name-input${status === "error" ? " is-error" : ""}${disabled ? " is-disabled" : ""}`}
      style={cssVars}
      // Bấm vào phần đệm quanh chữ (ô cao 44px) cũng focus vào ô nhập như Input thường
      onMouseDown={(e) => {
        if (disabled || !editor || (e.target as HTMLElement).closest(".ProseMirror")) return;
        e.preventDefault();
        editor.commands.focus("end");
      }}
    >
      <EditorContent editor={editor} className="mu-name-content" />
      <style>{`
        .mu-name-input {
          display: flex;
          align-items: center;
          width: 100%;
          min-height: var(--mu-height);
          padding: 0 var(--mu-padding-x);
          border: 1px solid var(--mu-border);
          border-radius: var(--mu-radius);
          background: var(--mu-bg);
          color: var(--mu-text);
          cursor: text;
          transition: all 0.2s;
          box-sizing: border-box;
        }
        .mu-name-input:hover { border-color: var(--mu-border-hover); }
        .mu-name-input:focus-within {
          border-color: var(--mu-border-active);
          box-shadow: var(--mu-outline);
        }
        .mu-name-input.is-error { border-color: var(--mu-error); }
        .mu-name-input.is-error:hover { border-color: var(--mu-error-hover); }
        .mu-name-input.is-error:focus-within {
          border-color: var(--mu-error);
          box-shadow: var(--mu-error-outline);
        }
        .mu-name-input.is-disabled,
        .mu-name-input.is-disabled:hover {
          border-color: var(--mu-border);
          background: var(--mu-bg-disabled);
          color: var(--mu-text-disabled);
          box-shadow: none;
          cursor: not-allowed;
        }
        /* Giống Input: luôn 1 dòng, chữ dài thì cuộn ngang theo con trỏ (không xuống dòng làm ô cao lên) */
        .mu-name-content {
          flex: 1;
          min-width: 0;
          overflow-x: auto;
          overflow-y: hidden;
          scrollbar-width: none;
        }
        .mu-name-content::-webkit-scrollbar { display: none; }
        .mu-name-content .ProseMirror {
          outline: none;
          /* chừa chỗ cho con trỏ khi cuộn tới cuối */
          padding: 4px 2px 4px 0;
          font-size: var(--mu-font-size);
          line-height: var(--mu-line-height);
          white-space: pre;
        }
        .mu-name-input.is-disabled .ProseMirror { cursor: not-allowed; }
        .mu-name-content .ProseMirror p { margin: 0; }
        /* Chỉ số trên / dưới không đẩy cao dòng → ô không nhảy chiều cao khi gõ m³ */
        .mu-name-content .ProseMirror sup,
        .mu-name-content .ProseMirror sub { line-height: 0; }
        .mu-name-content .ProseMirror p.is-editor-empty:first-child::before {
          content: attr(data-placeholder);
          color: var(--mu-placeholder);
          float: left;
          pointer-events: none;
          height: 0;
        }
      `}</style>
    </div>
  );
};

export default MeasureUnitNameInput;
