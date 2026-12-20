import React, { useCallback, useMemo } from "react";
import { Select, Space, Spin, Tag, Tooltip } from "antd";
import type { SelectProps } from "antd";
import MeasureUnitLabel from "./MeasureUnitLabel";
import { useMeasureUnitOptions } from "./measureUnitOptions";
import { catalogUnitHtml, findCatalogUnitByValue, foldUnitSearch, plainUnit, unitTextKey } from "./measureUnitText";

/** Giá trị của dòng "ĐVT đang lưu nhưng không có trong danh mục" */
const CURRENT_VALUE = "__current_unit__";

interface UnitOption {
  value: string;
  label: React.ReactNode;
  /** Chữ đã bỏ dấu để tìm kiếm */
  search: string;
  /** Tên ĐVT trong danh mục (không có ở dòng ngoài danh mục) */
  name?: string;
  /** Dòng ĐVT đang lưu không ứng với ĐVT nào trong danh mục */
  outside?: boolean;
  /** Danh mục có ĐVT cùng chữ nhưng khác định dạng chỉ số trên / dưới (vd. đang lưu "m3", danh mục "m³") */
  formatDiffers?: boolean;
}

export interface MeasureUnitSelectProps
  extends Pick<
    SelectProps,
    "size" | "status" | "disabled" | "style" | "className" | "placeholder" | "autoFocus" | "variant" | "id" | "aria-label"
  > {
  /** ĐVT đang lưu / đang hiển thị (HTML có chỉ số trên / dưới, hoặc chữ thường đã thoát HTML) */
  value?: string | null;
  /**
   * Chọn ĐVT khác trong danh mục → tên ĐVT có định dạng (HTML chỉ có <sup>/<sub>); xoá trống → null.
   * Không gọi khi chọn lại đúng ĐVT đang có (kể cả ĐVT ngoài danh mục).
   */
  onChange?: (name: string | null) => void;
  allowClear?: boolean;
}

/**
 * Ô chọn Đơn vị tính theo danh mục ĐVT của chi nhánh đang làm việc.
 * Quy tắc snapshot: ĐVT đang lưu không có / không còn trong danh mục vẫn hiển thị (gắn nhãn "Ngoài danh mục")
 * và được giữ nguyên; muốn đổi thì chỉ chọn được ĐVT đang hoạt động trong danh mục.
 * ĐVT có chỉ số trên / dưới (m³, H₂O) hiển thị đúng định dạng; tìm kiếm theo chữ (gõ "m3" ra "m³").
 * ĐVT đang lưu cùng chữ nhưng khác định dạng với danh mục (dữ liệu cũ "m3") gắn nhãn "Khác định dạng" — chọn ĐVT
 * trong danh mục để cập nhật.
 */
const MeasureUnitSelect: React.FC<MeasureUnitSelectProps> = ({
  value,
  onChange,
  allowClear = true,
  placeholder = "Chọn ĐVT",
  ...rest
}) => {
  const { units, loading, failed, refresh } = useMeasureUnitOptions();

  const currentText = plainUnit(value);
  const currentLabel = useMemo<React.ReactNode>(() => <MeasureUnitLabel value={value} />, [value]);
  const matched = useMemo(
    () => (currentText ? findCatalogUnitByValue(units, value) : undefined),
    [units, value, currentText],
  );

  const options = useMemo<UnitOption[]>(() => {
    const list: UnitOption[] = units.map((unit) => {
      const html = catalogUnitHtml(unit);
      return {
        value: unit.id,
        label: <MeasureUnitLabel value={html} />,
        search: foldUnitSearch(`${plainUnit(html)} ${unit.code}`),
        name: html,
      };
    });
    if (currentText && !matched) {
      const key = unitTextKey(value);
      list.unshift({
        value: CURRENT_VALUE,
        label: currentLabel,
        search: foldUnitSearch(currentText),
        outside: true,
        formatDiffers: units.some((unit) => unitTextKey(catalogUnitHtml(unit)) === key),
      });
    }
    return list;
  }, [units, value, currentText, currentLabel, matched]);

  const selectValue = matched?.id ?? (currentText ? CURRENT_VALUE : undefined);

  const handleChange = useCallback(
    (selected?: string | null) => {
      if (selected === undefined || selected === null) {
        if (currentText) onChange?.(null);
        return;
      }
      if (selected === CURRENT_VALUE || selected === matched?.id) return;
      const unit = units.find((item) => item.id === selected);
      if (unit) onChange?.(catalogUnitHtml(unit));
    },
    [currentText, matched, units, onChange],
  );

  return (
    <Select<string, UnitOption>
      {...rest}
      value={selectValue}
      options={options}
      onChange={handleChange}
      allowClear={allowClear}
      placeholder={placeholder}
      showSearch={{
        filterOption: (input, option) => !!option && option.search.includes(foldUnitSearch(input)),
      }}
      // Ô đang chọn luôn hiện đúng chữ ĐVT đang lưu (snapshot), không đổi theo cách viết trong danh mục
      labelRender={(props) => (props.value === selectValue && currentText ? currentLabel : props.label)}
      optionRender={(option) =>
        option.data.outside ? (
          <Tooltip
            title={
              option.data.formatDiffers
                ? "ĐVT đang lưu khác định dạng chỉ số trên / dưới với danh mục — giữ nguyên nếu không đổi, chọn ĐVT trong danh mục để cập nhật"
                : "ĐVT đang lưu, không có (hoặc đã ngừng) trong danh mục — giữ nguyên nếu không đổi"
            }
          >
            <Space size={4}>
              <span>{option.data.label}</span>
              <Tag color={option.data.formatDiffers ? "orange" : undefined} style={{ marginInlineEnd: 0 }}>
                {option.data.formatDiffers ? "Khác định dạng" : "Ngoài danh mục"}
              </Tag>
            </Space>
          </Tooltip>
        ) : (
          option.data.label
        )
      }
      onOpenChange={(open) => {
        if (open) refresh();
      }}
      notFoundContent={
        loading ? <Spin size="small" /> : failed ? "Không tải được danh mục ĐVT" : "Không có ĐVT phù hợp trong danh mục"
      }
      popupMatchSelectWidth={false}
    />
  );
};

export default React.memo(MeasureUnitSelect);
