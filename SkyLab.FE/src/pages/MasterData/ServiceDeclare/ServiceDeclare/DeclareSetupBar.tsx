import React from "react";
import { Input, Popover, Tag } from "antd";
import type { ServiceGroupDto } from "../../../../services/serviceCatalogService";
import StepLabel, { type StepState } from "./StepLabel";
import SpecimenPickerPanel, { type SpecimenPickerPanelProps } from "./SpecimenPickerPanel";

export interface DeclareSetupBarProps {
  /** ① Tên dịch vụ */
  serviceName: string;
  onServiceNameChange: (name: string) => void;
  /** Đang chỉnh sửa dịch vụ có sẵn → hiện mã dịch vụ */
  editingServiceGroup?: ServiceGroupDto;
  /** Bấm Lưu mà tên trùng dịch vụ khác → báo lỗi tới khi sửa tên */
  duplicateServiceGroup?: ServiceGroupDto;
  selectedSpecimens: { id: string; name: string }[];
  onRemoveSpecimen: (id: string) => void;
  /** Dịch vụ cũ có dòng "Mọi nền mẫu" (không còn tạo mới) */
  legacyAllSpecimen: boolean;
  onRemoveLegacyAllSpecimen: () => void;
  pickerOpen: boolean;
  onPickerOpenChange: (open: boolean) => void;
  picker: SpecimenPickerPanelProps;
  step1: StepState;
  step2: StepState;
}

const chipStyle: React.CSSProperties = {
  margin: 0,
  maxWidth: "100%",
  height: 26,
  display: "inline-flex",
  alignItems: "center",
  fontSize: 13,
  background: "#e6f4ff",
  borderColor: "#91caff",
  color: "#0958d9",
};
const legacyChipStyle: React.CSSProperties = { ...chipStyle, background: "#f5f5f5", borderColor: "#d9d9d9", color: "#595959" };
const chipTextStyle: React.CSSProperties = { minWidth: 0, overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" };
const addChipStyle: React.CSSProperties = {
  height: 26,
  padding: "0 8px",
  border: "1px dashed #d9d9d9",
  borderRadius: 4,
  background: "#fff",
  color: "#096dd9",
  font: "inherit",
  fontSize: 13,
  cursor: "pointer",
};
const hintStyle: React.CSSProperties = { fontSize: 12, lineHeight: "18px", color: "#595959" };
const errorHintStyle: React.CSSProperties = { ...hintStyle, color: "#cf1322" };

/** Bước ① Tên dịch vụ + ② Nền mẫu */
const DeclareSetupBar: React.FC<DeclareSetupBarProps> = ({
  serviceName,
  onServiceNameChange,
  editingServiceGroup,
  duplicateServiceGroup,
  selectedSpecimens,
  onRemoveSpecimen,
  legacyAllSpecimen,
  onRemoveLegacyAllSpecimen,
  pickerOpen,
  onPickerOpenChange,
  picker,
  step1,
  step2,
}) => {
  const specimenOk = legacyAllSpecimen || selectedSpecimens.length > 0;
  const nameError = !serviceName.trim() || !!duplicateServiceGroup;
  return (
    <div
      style={{
        padding: "14px 20px",
        borderBottom: "1px solid #bae0ff",
        background: "#f5faff",
        display: "flex",
        flexWrap: "wrap",
        gap: 16,
        alignItems: "flex-start",
      }}
    >
      <div style={{ flex: "0 1 340px", minWidth: 260, display: "flex", flexDirection: "column", gap: 6 }}>
        <StepLabel index={1} state={step1} title="Tên dịch vụ" required />
        <Input
          allowClear
          size="large"
          aria-label="Tên dịch vụ"
          placeholder="Nhập tên dịch vụ…"
          title={serviceName}
          status={nameError ? "error" : undefined}
          value={serviceName}
          maxLength={256}
          onChange={(e) => onServiceNameChange(e.target.value)}
        />
        {duplicateServiceGroup ? (
          <span style={errorHintStyle} role="alert">
            Tên dịch vụ đã tồn tại · {duplicateServiceGroup.code}
          </span>
        ) : editingServiceGroup ? (
          <span style={hintStyle}>Đang chỉnh sửa dịch vụ · {editingServiceGroup.code}</span>
        ) : null}
      </div>
      <div style={{ flex: "1 1 520px", minWidth: 300, display: "flex", flexDirection: "column", gap: 6 }}>
        <StepLabel index={2} state={step2} title="Nền mẫu" required />
        <div
          style={{
            minHeight: 40,
            boxSizing: "border-box",
            border: `1px solid ${specimenOk ? "#d9d9d9" : "#ffa39e"}`,
            borderRadius: 8,
            background: "#fff",
            padding: "5px 6px",
            display: "flex",
            flexWrap: "wrap",
            alignItems: "center",
            gap: 4,
          }}
        >
          {legacyAllSpecimen && (
            <Tag
              closable
              title="Dòng cũ áp dụng cho mọi nền mẫu — chỉ sửa giá / bỏ, không thêm mới"
              style={legacyChipStyle}
              onClose={(e) => {
                e.preventDefault();
                onRemoveLegacyAllSpecimen();
              }}
            >
              <span style={chipTextStyle}>Mọi nền mẫu (dòng cũ)</span>
            </Tag>
          )}
          {selectedSpecimens.map((s) => (
            <Tag
              key={s.id}
              closable
              title={s.name}
              style={chipStyle}
              onClose={(e) => {
                e.preventDefault();
                onRemoveSpecimen(s.id);
              }}
            >
              <span style={chipTextStyle}>{s.name}</span>
            </Tag>
          ))}
          <Popover
            open={pickerOpen}
            onOpenChange={onPickerOpenChange}
            trigger="click"
            placement="bottomLeft"
            content={<SpecimenPickerPanel {...picker} />}
          >
            <button type="button" style={addChipStyle} aria-expanded={pickerOpen}>
              + Chọn nền mẫu
            </button>
          </Popover>
        </div>
      </div>
    </div>
  );
};

export default DeclareSetupBar;
