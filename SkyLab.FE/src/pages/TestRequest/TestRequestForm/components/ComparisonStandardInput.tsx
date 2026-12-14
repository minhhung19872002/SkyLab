// @ts-nocheck
import React, { useMemo, useState } from "react";
import { AutoComplete, Button, Space, Tag, Typography, message } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import type {
  ComparisonStandardOptionDto,
  TestRequestComparisonStandardDto,
} from "../../../../types/testRequest";

const { Text } = Typography;

const MAX_STANDARDS = 100;
const MAX_NAME_LENGTH = 500;

export interface ComparisonStandardInputProps {
  /** Form.Item truyền vào */
  value?: TestRequestComparisonStandardDto[];
  onChange?: (value: TestRequestComparisonStandardDto[]) => void;
  options: ComparisonStandardOptionDto[];
  disabled?: boolean;
}

const normalizeName = (s?: string) => (s || "").trim().replace(/\s+/g, " ");
const sameName = (a?: string, b?: string) =>
  normalizeName(a).toLocaleLowerCase("vi") === normalizeName(b).toLocaleLowerCase("vi");

/**
 * Tiêu chuẩn so sánh: chọn từ danh mục Standard hoặc gõ thêm tiêu chuẩn chưa có trong danh mục.
 * Lưu {standardId, name}: name là snapshot tên lúc chọn; gõ tay trùng tên danh mục → tự gắn standardId.
 */
const ComparisonStandardInput: React.FC<ComparisonStandardInputProps> = ({
  value,
  onChange,
  options,
  disabled,
}) => {
  const selected = value || [];
  const [text, setText] = useState("");

  const isDuplicate = (item: TestRequestComparisonStandardDto) =>
    selected.some(
      (s) =>
        (item.standardId && s.standardId === item.standardId) ||
        sameName(s.name, item.name),
    );

  const add = (item: TestRequestComparisonStandardDto) => {
    const name = normalizeName(item.name);
    if (!name) return;
    if (name.length > MAX_NAME_LENGTH) {
      message.warning(`Tên tiêu chuẩn tối đa ${MAX_NAME_LENGTH} ký tự`);
      return;
    }
    if (selected.length >= MAX_STANDARDS) {
      message.warning(`Tối đa ${MAX_STANDARDS} tiêu chuẩn so sánh`);
      return;
    }
    const next = { standardId: item.standardId || null, name };
    if (isDuplicate(next)) {
      message.info("Tiêu chuẩn này đã được thêm");
      setText("");
      return;
    }
    onChange?.([...selected, next]);
    setText("");
  };

  const addTyped = () => {
    const name = normalizeName(text);
    if (!name) return;
    // Gõ đúng tên trong danh mục → gắn với danh mục
    const match = options.find((o) => sameName(o.name, name));
    add(match ? { standardId: match.id, name: match.name } : { name });
  };

  const remove = (index: number) => {
    onChange?.(selected.filter((_, i) => i !== index));
  };

  const autoCompleteOptions = useMemo(() => {
    const keyword = normalizeName(text).toLocaleLowerCase("vi");
    return options
      .filter(
        (o) =>
          !selected.some(
            (s) => s.standardId === o.id || sameName(s.name, o.name),
          ),
      )
      .filter(
        (o) =>
          !keyword ||
          o.name.toLocaleLowerCase("vi").includes(keyword) ||
          (o.code || "").toLocaleLowerCase("vi").includes(keyword),
      )
      .slice(0, 50)
      .map((o) => ({
        value: o.id,
        label: (
          <span>
            {o.name}
            {o.code && o.code !== o.name && (
              <Text type="secondary" style={{ marginLeft: 6, fontSize: 12 }}>
                {o.code}
              </Text>
            )}
          </span>
        ),
        option: o,
      }));
  }, [options, selected, text]);

  return (
    <div>
      <Space.Compact style={{ width: "100%" }}>
        <AutoComplete
          style={{ width: "100%" }}
          value={text}
          options={autoCompleteOptions}
          onChange={(v) => setText(v ?? "")}
          onSelect={(_, opt) => add({ standardId: opt.option.id, name: opt.option.name })}
          placeholder="Chọn từ danh mục hoặc gõ thêm"
          disabled={disabled}
          maxLength={MAX_NAME_LENGTH}
        />
        <Button
          icon={<PlusOutlined />}
          onClick={addTyped}
          disabled={disabled || !normalizeName(text)}
        >
          Thêm
        </Button>
      </Space.Compact>
      {selected.length > 0 ? (
        <div style={{ display: "flex", flexWrap: "wrap", gap: 8, marginTop: 8 }}>
          {selected.map((s, index) => (
            <Tag
              key={`${s.standardId || "custom"}-${s.name}`}
              color={s.standardId ? "blue" : "default"}
              closable={!disabled}
              onClose={(e) => {
                e.preventDefault();
                remove(index);
              }}
              style={{ marginInlineEnd: 0, whiteSpace: "normal" }}
              title={s.standardId ? "Từ danh mục" : "Tiêu chuẩn gõ thêm"}
            >
              {s.name}
            </Tag>
          ))}
        </div>
      ) : (
        <Text type="secondary" style={{ display: "block", marginTop: 6, fontSize: 12 }}>
          Chưa có tiêu chuẩn so sánh.
        </Text>
      )}
    </div>
  );
};

export default ComparisonStandardInput;
