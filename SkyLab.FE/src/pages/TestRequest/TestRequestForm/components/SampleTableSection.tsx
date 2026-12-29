// @ts-nocheck
import React, { useState, useCallback, useRef, useEffect, useMemo } from "react";
import {
  Button,
  Input,
  Popconfirm,
  Typography,
  Tooltip,
  AutoComplete,
  Checkbox,
  Form,
  Tag,
} from "antd";
import {
  PlusOutlined,
  DeleteOutlined,
  CopyOutlined,
  BarcodeOutlined,
  DownloadOutlined,
  UploadOutlined,
  DatabaseOutlined,
  DownOutlined,
  RightOutlined,
  CloseOutlined,
} from "../../../../components/common/Icon";
import {
  SampleFormData,
  LaboratoryAssignment,
  IndicatorMethodKey,
  IndicatorMethodInfo,
  SampleCostInfo,
  isIndicatorDeleteLocked,
  isConfirmedRejectedIndicator,
} from "../types";
import {
  IndicatorDto,
  SpecimenTypeDto,
} from "../../../../services/masterDataService";
import SampleImageUpload from "./SampleImageUpload";
import BarcodeQRModal, { SampleCodeInfo } from "./BarcodeQRModal";
import { IndicatorName } from "../../../../components/common";
import type { CustomIndicatorName } from "../../../../utils/indicatorName";
import ImportSpecimenModal from "./ImportSpecimenModal";
import ExistingSampleSelectionModal from "./ExistingSampleSelectionModal";
import {
  importService,
  downloadBlobAsFile,
} from "../../../../services/importService";
import { formatVnd } from "./costUtils";
import FormNumericInput from "./FormNumericInput";
import { SAMPLE_EXTRA_CODE_MAX_LENGTH } from "../../../../types/testRequest";

const { Text } = Typography;

/** Số mẫu lấy: số nguyên ≥ 1, chặn trên = int.MaxValue phía BE */
const MAX_TAKEN_SAMPLE_COUNT = 2147483647;

/**
 * Các mã của mẫu, lưới 2 cột ngay sau "Số mẫu lấy":
 * [Số mẫu lấy | Mã vùng trồng] [Biển số xe | Mã đóng gói] [Số container | Số rơ-moóc]
 */
const SAMPLE_EXTRA_CODE_FIELDS: {
  field: "orchardCode" | "packingHouseCode" | "truckPlateNumber" | "trailerNumber" | "containerNumber";
  label: string;
  placeholder: string;
}[] = [
  { field: "orchardCode", label: "Mã vùng trồng / Orchard Code", placeholder: "Nhập mã vùng trồng" },
  { field: "truckPlateNumber", label: "Biển số xe / Truck plate number", placeholder: "VD: 63C-123.45" },
  { field: "packingHouseCode", label: "Mã đóng gói / Packing house Code", placeholder: "Nhập mã đóng gói" },
  { field: "containerNumber", label: "Số container / Container number", placeholder: "VD: MSKU1234567" },
  { field: "trailerNumber", label: "Số rơ-moóc / Trailer number", placeholder: "Nhập số rơ-moóc" },
];

/** Số dòng chỉ tiêu hiện sẵn trong vùng mở rộng, phần còn lại bấm "Xem thêm" */
const INDICATOR_PREVIEW_COUNT = 5;
/** Lần đầu có dữ liệu: ≤ ngần này mẫu thì mở rộng hết */
const AUTO_EXPAND_INITIAL_MAX = 3;
/** Sau đó: thêm mới ≤ ngần này mẫu cùng lúc thì tự mở rộng (nhập Excel nhiều mẫu thì giữ thu gọn) */
const AUTO_EXPAND_ADDED_MAX = 2;

// Ô nhập Số mẫu: state cục bộ khi đang gõ, chỉ commit khi blur/Enter để
// cascade các dòng sau không chạy theo từng phím. Nếu commit bị từ chối
// (khác số hợp đồng / phiếu khóa) thì revert về giá trị trong data.
const SampleCodeInput = ({
  value,
  onCommit,
  className,
}: {
  value: string;
  onCommit: (newCode: string) => boolean;
  className?: string;
}) => {
  const [draft, setDraft] = useState(value);

  useEffect(() => {
    setDraft(value);
  }, [value]);

  const commit = () => {
    const trimmed = draft.trim();
    if (trimmed === value) {
      setDraft(value);
      return;
    }
    if (!onCommit(trimmed)) {
      setDraft(value);
    }
  };

  return (
    <Input
      value={draft}
      onChange={(e) => setDraft(e.target.value)}
      onBlur={commit}
      onPressEnter={(e) => (e.target as HTMLInputElement).blur()}
      placeholder="Số mẫu"
      className={className}
    />
  );
};

interface OrganizedIndicator {
  key: IndicatorMethodKey;
  isSubIndicator: boolean;
  lab?: LaboratoryAssignment;
}

/**
 * Sắp xếp chỉ tiêu của 1 mẫu: chỉ tiêu cha rồi tới chỉ tiêu con của nó; chỉ tiêu chưa gửi
 * lên trước, chỉ tiêu đã gửi phòng xếp sau theo từng phòng.
 */
const organizeIndicators = (
  sampleKey: string,
  methodKeys: IndicatorMethodKey[],
  indicatorLaboratoryMap: Record<string, LaboratoryAssignment>,
  getIndicatorMethodInfo: SampleTableSectionProps["getIndicatorMethodInfo"],
): OrganizedIndicator[] => {
  const organize = (keys: IndicatorMethodKey[]) => {
    const infos = keys.map((key) => ({ key, ...getIndicatorMethodInfo(key) }));
    const parents = infos.filter((m) => !m.indicator?.parentIndicatorId);
    const subs = infos.filter((m) => m.indicator?.parentIndicatorId);
    const result: { key: IndicatorMethodKey; isSubIndicator: boolean }[] = [];
    const handled = new Set<string>();
    parents.forEach((parent) => {
      result.push({ key: parent.key, isSubIndicator: false });
      subs
        .filter((s) => s.indicator?.parentIndicatorId === parent.indicator?.id)
        .forEach((s) => {
          handled.add(s.key);
          result.push({ key: s.key, isSubIndicator: true });
        });
    });
    subs
      .filter((s) => !handled.has(s.key))
      .forEach((s) => result.push({ key: s.key, isSubIndicator: true }));
    return result;
  };

  const labOf = (key: IndicatorMethodKey) => indicatorLaboratoryMap[`${sampleKey}_${key}`];
  const unsent = methodKeys.filter((key) => !labOf(key));
  const byLab: Record<string, IndicatorMethodKey[]> = {};
  methodKeys
    .filter((key) => labOf(key))
    .forEach((key) => {
      const labId = labOf(key).laboratoryId || "_";
      (byLab[labId] = byLab[labId] || []).push(key);
    });

  return [
    ...organize(unsent),
    ...Object.values(byLab).flatMap((keys) =>
      organize(keys).map((item) => ({ ...item, lab: labOf(item.key) })),
    ),
  ];
};

const isSameCost = (a?: SampleCostInfo, b?: SampleCostInfo) => {
  if (a === b) return true;
  if (!a || !b || a.total !== b.total) return false;
  const aKeys = Object.keys(a.prices);
  if (aKeys.length !== Object.keys(b.prices).length) return false;
  return aKeys.every(
    (k) =>
      b.prices[k] &&
      a.prices[k].price === b.prices[k].price &&
      a.prices[k].isComboFree === b.prices[k].isComboFree,
  );
};

interface SampleRowProps {
  sample: SampleFormData;
  index: number;
  expanded: boolean;
  active: boolean;
  locked: boolean;
  sampleTypeTask: boolean;
  /** sampleCostMap tạo object mới mỗi lần đổi mẫu → so sánh theo giá trị trong comparator */
  cost?: SampleCostInfo;
  specimenTypeOptions: { value: string; label: string }[];
  sampleConditionOptions: { value: string; label: string }[];
  indicatorLaboratoryMap: Record<string, LaboratoryAssignment>;
  customIndicatorNames: Record<string, CustomIndicatorName>;
  getIndicatorMethodInfo: SampleTableSectionProps["getIndicatorMethodInfo"];
  onToggleExpand: (key: string) => void;
  onActivate: (key: string) => void;
  onOpenBarcode: (sample: SampleFormData) => void;
  updateSample: SampleTableSectionProps["updateSample"];
  commitSampleCode: SampleTableSectionProps["commitSampleCode"];
  duplicateSample: SampleTableSectionProps["duplicateSample"];
  removeSample: SampleTableSectionProps["removeSample"];
  openIndicatorModal: SampleTableSectionProps["openIndicatorModal"];
  removeIndicator: SampleTableSectionProps["removeIndicator"];
  handleSpecimenTypeSearch: SampleTableSectionProps["handleSpecimenTypeSearch"];
  handleSpecimenTypeSelect: SampleTableSectionProps["handleSpecimenTypeSelect"];
}

const areSampleRowPropsEqual = (prev: SampleRowProps, next: SampleRowProps) => {
  for (const k of Object.keys(next)) {
    if (k === "cost") continue;
    if (prev[k] !== next[k]) return false;
  }
  return isSameCost(prev.cost, next.cost);
};

/**
 * 1 mẫu = 1 hàng + vùng mở rộng (thông tin thêm + bảng chỉ tiêu).
 * React.memo + comparator riêng: gõ ở 1 mẫu chỉ render lại đúng hàng đó.
 */
const SampleRow = React.memo(function SampleRow({
  sample,
  index,
  expanded,
  active,
  locked,
  sampleTypeTask,
  cost,
  specimenTypeOptions,
  sampleConditionOptions,
  indicatorLaboratoryMap,
  customIndicatorNames,
  getIndicatorMethodInfo,
  onToggleExpand,
  onActivate,
  onOpenBarcode,
  updateSample,
  commitSampleCode,
  duplicateSample,
  removeSample,
  openIndicatorModal,
  removeIndicator,
  handleSpecimenTypeSearch,
  handleSpecimenTypeSelect,
}: SampleRowProps) {
  const [showAllIndicators, setShowAllIndicators] = useState(false);
  const methods = sample.indicatorMethods || [];
  // Chỉ đếm chỉ tiêu cha — chỉ tiêu phụ không tính để tránh đếm nhầm số chỉ tiêu
  const parentMethodCount = useMemo(
    () =>
      methods.filter((key) => !getIndicatorMethodInfo(key).indicator?.parentIndicatorId).length,
    [methods, getIndicatorMethodInfo],
  );
  const indicatorCount = methods.length
    ? parentMethodCount || methods.length
    : (sample.indicatorIds || []).length;
  const no = index + 1;

  // Chỉ tiêu từ chối TN đã được KH xác nhận không chặn xoá mẫu
  const hasSentIndicator = methods.some((methodKey) =>
    isIndicatorDeleteLocked(indicatorLaboratoryMap[`${sample.key}_${methodKey}`]),
  );

  const organized = useMemo(
    () =>
      expanded
        ? organizeIndicators(sample.key, methods, indicatorLaboratoryMap, getIndicatorMethodInfo)
        : [],
    [expanded, sample.key, methods, indicatorLaboratoryMap, getIndicatorMethodInfo],
  );
  // STT chỉ đánh cho chỉ tiêu cha; chỉ tiêu phụ để trống (null)
  const rowNumbers = useMemo(() => {
    let n = 0;
    return organized.map((o) => (o.isSubIndicator ? null : ++n));
  }, [organized]);
  const parentRowCount = rowNumbers.filter((n) => n !== null).length;
  // Xem trước tính theo chỉ tiêu cha: lấy đủ INDICATOR_PREVIEW_COUNT cha kèm toàn bộ con của chúng
  const previewEnd = rowNumbers.findIndex((n) => n === INDICATOR_PREVIEW_COUNT + 1);
  const canCollapse = previewEnd !== -1;
  const visible =
    showAllIndicators || !canCollapse ? organized : organized.slice(0, previewEnd);
  const hiddenCount = showAllIndicators ? 0 : parentRowCount - INDICATOR_PREVIEW_COUNT;

  const renderPrice = (key: IndicatorMethodKey) => {
    if (sampleTypeTask) return <span className="trf-muted">—</span>;
    const p = cost?.prices?.[key];
    if (!p) return <span className="trf-muted">—</span>;
    if (p.isComboFree) {
      return (
        <Tooltip title="Được miễn phí khi làm cùng combo">
          <span className="trf-tag tg">Miễn (combo)</span>
        </Tooltip>
      );
    }
    return formatVnd(p.price);
  };

  const renderIndicatorRow = ({ key, isSubIndicator, lab }: OrganizedIndicator, i: number) => {
    const { indicator, method } = getIndicatorMethodInfo(key);
    const custom = customIndicatorNames[`${sample.key}_${key}`];
    const childCount = isSubIndicator
      ? 0
      : organized.filter(
          (o) =>
            o.isSubIndicator &&
            indicator?.id &&
            getIndicatorMethodInfo(o.key).indicator?.parentIndicatorId === indicator.id,
        ).length;
    // Chỉ tiêu từ chối TN đã được KH xác nhận: vẫn khoá sửa nhưng cho xoá hẳn khỏi phiếu
    const deleteDisabled = locked || isIndicatorDeleteLocked(lab);
    const isConfirmedRejected = isConfirmedRejectedIndicator(lab);
    const className = [
      "trf-tr",
      "trf-prow",
      isSubIndicator ? "is-sub" : "",
      method?.isSubcontract ? "is-subcontract" : "",
    ]
      .filter(Boolean)
      .join(" ");

    return (
      <div key={key} className={className}>
        <span className="trf-muted c-idx">{rowNumbers[i] ?? ""}</span>
        <span className="c-name" style={{ minWidth: 0, paddingLeft: isSubIndicator ? 16 : 0 }}>
          <span style={{ display: "flex", alignItems: "center", gap: 6, flexWrap: "wrap" }}>
            {isSubIndicator && <span className="trf-muted">└</span>}
            {indicator ? (
              <IndicatorName
                name={custom?.name ?? indicator.name}
                formattedName={custom?.formattedName ?? indicator.formattedName}
              />
            ) : (
              <span className="trf-muted">Chỉ tiêu không còn trong danh mục</span>
            )}
            {method?.isSubcontract && <span className="trf-tag tw">HĐ phụ</span>}
            {lab && <span className="trf-tag tp">{lab.laboratoryName}</span>}
          </span>
          {method?.specimenTypeName && (
            <span className="trf-muted" style={{ display: "block" }}>
              Nền mẫu: {method.specimenTypeName}
            </span>
          )}
        </span>
        <span className="c-meth" style={{ color: "#096dd9", minWidth: 0 }}>
          {method?.testMethodName || "—"}
        </span>
        <span className="trf-num c-price">{renderPrice(key)}</span>
        <span className="c-del">
        {deleteDisabled ? (
          <Tooltip
            title={
              locked
                ? "Phiếu đang thực hiện, không thể xóa chỉ tiêu"
                : "Chỉ tiêu đã gửi tới phòng, không thể xóa"
            }
          >
            <Button type="text" size="small" icon={<CloseOutlined />} disabled />
          </Tooltip>
        ) : (
          <Popconfirm
            title={
              isConfirmedRejected
                ? "Xoá hẳn chỉ tiêu đã từ chối TN khỏi phiếu? Chỉ tiêu sẽ không còn trên phiếu thử nghiệm."
                : childCount > 0
                  ? `Xóa chỉ tiêu này và ${childCount} chỉ tiêu con?`
                  : "Xóa chỉ tiêu này?"
            }
            okText="Xóa"
            cancelText="Hủy"
            onConfirm={() => removeIndicator(sample.key, key)}
          >
            <Button type="text" size="small" danger icon={<CloseOutlined />} />
          </Popconfirm>
        )}
        </span>
      </div>
    );
  };

  return (
    <div onFocusCapture={() => onActivate(sample.key)} onClick={() => onActivate(sample.key)}>
      <div
        className={[
          "trf-tr",
          "trf-srow",
          active ? "is-active" : "",
          expanded ? "is-expanded" : "",
        ]
          .filter(Boolean)
          .join(" ")}
      >
        <Tooltip title={expanded ? "Thu gọn" : "Mở rộng"}>
          <Button
            type="text"
            className="trf-ib c-tog"
            icon={expanded ? <DownOutlined /> : <RightOutlined />}
            onClick={() => onToggleExpand(sample.key)}
          />
        </Tooltip>
        <SampleCodeInput
          value={sample.sampleCode || ""}
          onCommit={(newCode) => commitSampleCode(sample.key, newCode)}
          className="c-code"
        />
        <Input
          className="c-name"
          value={sample.sampleName}
          onChange={(e) => updateSample(sample.key, "sampleName", e.target.value)}
          placeholder="Tên mẫu"
        />
        <AutoComplete
          value={sample.specimenTypeName || ""}
          options={specimenTypeOptions}
          onSearch={handleSpecimenTypeSearch}
          onSelect={(val) => handleSpecimenTypeSelect(sample.key, val)}
          onChange={(val) => updateSample(sample.key, "specimenTypeName", val || "")}
          placeholder="Loại mẫu"
          className="c-type"
          style={{ width: "100%" }}
          filterOption={false}
          allowClear
        />
        <div className="c-cnt">
          <button
            type="button"
            className="trf-tag-btn"
            onClick={() => onToggleExpand(sample.key)}
          >
            {indicatorCount > 0 ? (
              <span className="trf-tag">{indicatorCount} chỉ tiêu</span>
            ) : (
              <span className="trf-tag tw">Chưa có chỉ tiêu</span>
            )}
          </button>
        </div>
        <div className="trf-num c-total" style={{ fontWeight: 600 }}>
          {sampleTypeTask ? (
            <Tooltip title="Mẫu nhiệm vụ không tính phí">
              <span>{formatVnd(0)}</span>
            </Tooltip>
          ) : (
            formatVnd(cost?.total ?? 0)
          )}
        </div>
        <div className="c-act">
          <Tooltip title="Nhân đôi">
            <Button
              type="text"
              className="trf-ib"
              icon={<CopyOutlined />}
              onClick={() => duplicateSample(sample.key)}
            />
          </Tooltip>
          <Tooltip title="In mã mẫu">
            <Button
              type="text"
              className="trf-ib"
              icon={<BarcodeOutlined />}
              onClick={() => onOpenBarcode(sample)}
            />
          </Tooltip>
          {hasSentIndicator ? (
            <Tooltip title="Không thể xóa mẫu có chỉ tiêu đã gửi tới phòng">
              <Button type="text" className="trf-ib" icon={<DeleteOutlined />} disabled />
            </Tooltip>
          ) : (
            <Popconfirm
              title="Xóa mẫu này?"
              onConfirm={() => removeSample(sample.key)}
              okText="Xóa"
              cancelText="Hủy"
            >
              <Button
                type="text"
                className="trf-ib trf-ib-danger"
                icon={<DeleteOutlined />}
              />
            </Popconfirm>
          )}
        </div>
      </div>

      {expanded && (
        <div className="trf-sample-expand">
          <div className="trf-sample-extra">
            <div className="trf-block-title" style={{ marginBottom: 12 }}>
              Thông tin thêm của mẫu {no}
            </div>
            <div className="trf-grid2">
              <Form.Item
                label="Số mẫu lấy"
                required
                validateStatus={
                  sample.takenSampleCount != null && sample.takenSampleCount < 1 ? "error" : undefined
                }
                help={
                  sample.takenSampleCount != null && sample.takenSampleCount < 1
                    ? "Số mẫu lấy phải lớn hơn 0"
                    : undefined
                }
              >
                <FormNumericInput
                  value={sample.takenSampleCount ?? null}
                  onChange={(val) => updateSample(sample.key, "takenSampleCount", val)}
                  decimalScale={0}
                  isAllowed={({ floatValue }) =>
                    floatValue === undefined || floatValue <= MAX_TAKEN_SAMPLE_COUNT
                  }
                  placeholder="Chỉ nhập số nguyên"
                  style={{ width: "100%" }}
                />
              </Form.Item>
              {SAMPLE_EXTRA_CODE_FIELDS.map(({ field, label, placeholder }) => (
                <Form.Item key={field} label={label}>
                  <Input
                    value={sample[field] || ""}
                    onChange={(e) => updateSample(sample.key, field, e.target.value)}
                    placeholder={placeholder}
                    maxLength={SAMPLE_EXTRA_CODE_MAX_LENGTH}
                  />
                </Form.Item>
              ))}
              <Form.Item label="Tình trạng mẫu" className="s2">
                <AutoComplete
                  value={sample.statusText || ""}
                  options={sampleConditionOptions}
                  onChange={(val) => updateSample(sample.key, "statusText", val || "")}
                  placeholder="Tình trạng mẫu"
                  style={{ width: "100%" }}
                  filterOption={(inputValue, option) =>
                    (option?.label as string)?.toLowerCase().includes(inputValue.toLowerCase())
                  }
                  allowClear
                />
              </Form.Item>
              <Form.Item label="Ghi chú" className="s2">
                <Input
                  value={sample.notes}
                  onChange={(e) => updateSample(sample.key, "notes", e.target.value)}
                  placeholder="Ghi chú cho mẫu"
                />
              </Form.Item>
              <div className="s2">
                <Tooltip title="Mẫu có chỉ tiêu ở cả Lab Vi Sinh và Lab Hóa">
                  <Checkbox
                    checked={sample.isSharedSample || false}
                    onChange={(e) => updateSample(sample.key, "isSharedSample", e.target.checked)}
                  >
                    Mẫu chung
                  </Checkbox>
                </Tooltip>
              </div>
              <div className="s2">
                <SampleImageUpload
                  title={`Hình ảnh mẫu ${no}`}
                  attachments={sample.attachments || []}
                  onChange={(attachments) => updateSample(sample.key, "attachments", attachments)}
                />
              </div>
            </div>
          </div>

          <div className="trf-sample-indicators">
            <div
              style={{
                display: "flex",
                alignItems: "center",
                justifyContent: "space-between",
                flexWrap: "wrap",
                gap: 8,
                marginBottom: 12,
              }}
            >
              <span className="trf-block-title">
                Chỉ tiêu thử nghiệm <span className="trf-req">*</span>{" "}
                <span className="trf-muted">· mẫu {no}</span>
              </span>
              <Button
                size="middle"
                icon={<PlusOutlined />}
                style={{ color: "#096dd9", borderColor: "#096dd9" }}
                onClick={() => {
                  onActivate(sample.key);
                  openIndicatorModal(sample.key);
                }}
              >
                Thêm chỉ tiêu
              </Button>
            </div>

            <div className="trf-sample-indicators-box">
              {organized.length === 0 ? (
                <div className="trf-empty-indicators">
                  {indicatorCount > 0
                    ? `${indicatorCount} chỉ tiêu (dữ liệu cũ) — nhấn “Thêm chỉ tiêu” để chọn lại phương pháp.`
                    : "Chưa có chỉ tiêu. Nhấn “Thêm chỉ tiêu” để chọn từ Dịch vụ & Bảng giá."}
                </div>
              ) : (
                <>
                  <div className="trf-th trf-prow trf-prow-head">
                    <span>#</span>
                    <span>Chỉ tiêu</span>
                    <span>Phương pháp</span>
                    <span style={{ textAlign: "right" }}>Đơn giá</span>
                    <span />
                  </div>
                  {visible.map(renderIndicatorRow)}
                  {canCollapse && (
                      <button
                        type="button"
                        className="trf-more-row"
                        onClick={() => setShowAllIndicators((v) => !v)}
                      >
                        {showAllIndicators ? "Thu gọn" : `Xem thêm ${hiddenCount} chỉ tiêu`}
                      </button>
                    )}
                  <div className="trf-tfoot trf-prow">
                    <span className="c-empty" />
                    <span className="c-label">Tổng tiền mẫu {no}</span>
                    <span className="trf-num trf-amount c-amt" style={{ fontSize: 16 }}>
                      {formatVnd(sampleTypeTask ? 0 : cost?.total ?? 0)}
                    </span>
                    <span className="c-empty" />
                  </div>
                </>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}, areSampleRowPropsEqual);

export interface SampleTableSectionProps {
  samples: SampleFormData[];
  sampleCodePrefix: string;
  isSamplesLocked: () => boolean;
  addSample: () => void;
  removeSample: (key: string) => void;
  updateSample: (key: string, field: keyof SampleFormData, value: any) => void;
  commitSampleCode: (key: string, newCode: string) => boolean;
  duplicateSample: (key: string) => void;
  openIndicatorModal: (sampleKey: string) => void;
  /** Xóa 1 chỉ tiêu khỏi mẫu (xóa chỉ tiêu cha thì xóa luôn chỉ tiêu con) */
  removeIndicator: (sampleKey: string, methodKey: IndicatorMethodKey) => void;
  /** Thành tiền + đơn giá từng chỉ tiêu theo mẫu */
  sampleCostMap: Record<string, SampleCostInfo>;
  /** Phiếu có loại hình "Mẫu nhiệm vụ" → không tính phí */
  sampleTypeTask: boolean;
  getIndicatorInfo: (indicatorId: string) => any;
  getIndicatorMethodInfo: (key: IndicatorMethodKey) => {
    indicator: IndicatorDto | undefined;
    method: IndicatorMethodInfo | undefined;
    indicatorId: string;
    testMethodId: string;
  };
  indicatorLaboratoryMap: Record<string, LaboratoryAssignment>;
  /** Tên chỉ tiêu trên phiếu (admin sửa / từ báo giá), key "sampleKey_indicatorMethodKey" */
  customIndicatorNames?: Record<string, CustomIndicatorName>;
  specimenTypes: SpecimenTypeDto[];
  specimenTypeOptions: { value: string; label: string }[];
  handleSpecimenTypeSearch: (searchText: string) => void;
  handleSpecimenTypeSelect: (sampleKey: string, value: string) => void;
  sampleConditionOptions: { value: string; label: string }[];
  // Props for import functionality
  indicators?: IndicatorDto[];
  indicatorMethodsMap?: Record<string, IndicatorMethodInfo[]>;
  onImportSamples?: (newSamples: SampleFormData[]) => void;
  // Props for existing sample selection
  onAddExistingSample?: (sample: any, indicators: any[]) => void;
}

const EMPTY_CUSTOM_NAMES: Record<string, CustomIndicatorName> = {};

const SampleTableSection: React.FC<SampleTableSectionProps> = ({
  samples,
  sampleCodePrefix,
  isSamplesLocked,
  addSample,
  removeSample,
  updateSample,
  commitSampleCode,
  duplicateSample,
  openIndicatorModal,
  removeIndicator,
  sampleCostMap,
  sampleTypeTask,
  getIndicatorMethodInfo,
  indicatorLaboratoryMap,
  customIndicatorNames = EMPTY_CUSTOM_NAMES,
  specimenTypes,
  specimenTypeOptions,
  handleSpecimenTypeSearch,
  handleSpecimenTypeSelect,
  sampleConditionOptions,
  onImportSamples,
  onAddExistingSample,
}) => {
  const locked = isSamplesLocked();

  // Active sample row highlight
  const [activeSampleKey, setActiveSampleKey] = useState<string | undefined>(undefined);

  // Mẫu đang mở rộng
  const [expandedKeys, setExpandedKeys] = useState<Set<string>>(() => new Set());
  const seenKeysRef = useRef<Set<string> | null>(null);
  useEffect(() => {
    const keys = samples.map((s) => s.key);
    if (seenKeysRef.current === null) {
      if (keys.length === 0) return; // chờ lần đầu có dữ liệu (sửa phiếu tải mẫu bất đồng bộ)
      seenKeysRef.current = new Set(keys);
      if (keys.length <= AUTO_EXPAND_INITIAL_MAX) setExpandedKeys(new Set(keys));
      return;
    }
    const seen = seenKeysRef.current;
    const added = keys.filter((k) => !seen.has(k));
    if (added.length === 0) return;
    added.forEach((k) => seen.add(k));
    if (added.length <= AUTO_EXPAND_ADDED_MAX) {
      setExpandedKeys((prev) => {
        const next = new Set(prev);
        added.forEach((k) => next.add(k));
        return next;
      });
    }
  }, [samples]);

  const toggleExpand = useCallback((key: string) => {
    setExpandedKeys((prev) => {
      const next = new Set(prev);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }, []);

  const allExpanded = samples.length > 0 && samples.every((s) => expandedKeys.has(s.key));
  const toggleExpandAll = () =>
    setExpandedKeys(allExpanded ? new Set() : new Set(samples.map((s) => s.key)));

  // Barcode/QR Modal state
  const [barcodeModalVisible, setBarcodeModalVisible] = useState(false);
  const [selectedSampleForBarcode, setSelectedSampleForBarcode] =
    useState<SampleCodeInfo | null>(null);

  // Import Modal state
  const [importModalVisible, setImportModalVisible] = useState(false);

  // Existing Sample Selection Modal state
  const [existingSampleModalVisible, setExistingSampleModalVisible] = useState(false);

  const handleDownloadTemplate = async () => {
    try {
      const blob = await importService.downloadSpecimensForTestRequestTemplate();
      downloadBlobAsFile(blob, "Template_PhieuThuNghiem.xlsx");
    } catch (error) {
      console.error("Failed to download template:", error);
    }
  };

  const handleImportConfirm = (newSamples: SampleFormData[]) => {
    if (onImportSamples) {
      onImportSamples(newSamples);
    }
  };

  const openBarcodeModal = useCallback((sample: SampleFormData) => {
    setSelectedSampleForBarcode({
      sampleCode: sample.sampleCode || "--",
      sampleName: sample.sampleName,
      samplingAddress: sample.samplingAddress,
      sampleQuantity: sample.sampleQuantity,
      storageLocation: sample.storageLocation,
      takenSampleCount: sample.takenSampleCount,
    });
    setBarcodeModalVisible(true);
  }, []);

  const closeBarcodeModal = () => {
    setBarcodeModalVisible(false);
    setSelectedSampleForBarcode(null);
  };

  return (
    <div className="form-section trf-sample-card">
      <div className="section-head">
        <span>Thông tin mẫu ({samples.length} mẫu) &amp; chỉ tiêu thử nghiệm</span>
        <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
          <Button
            className="trf-wbtn"
            icon={<DownloadOutlined />}
            onClick={handleDownloadTemplate}
            disabled={locked}
          >
            Tải template
          </Button>
          <Button
            className="trf-wbtn"
            icon={<UploadOutlined />}
            onClick={() => setImportModalVisible(true)}
            disabled={locked || !onImportSamples}
          >
            Nhập danh sách
          </Button>
          <Button
            className="trf-wbtn"
            icon={<DatabaseOutlined />}
            onClick={() => setExistingSampleModalVisible(true)}
            disabled={locked}
          >
            Thêm mẫu có sẵn
          </Button>
          <Button
            className="trf-wbtn"
            icon={<PlusOutlined />}
            onClick={addSample}
            disabled={locked}
            title={locked ? "Không thể thêm mẫu khi đang thực hiện" : ""}
          >
            Thêm mẫu
          </Button>
        </div>
      </div>

      {locked && (
        <div className="trf-lock-banner">
          <Text type="warning">
            Không thể thêm/sửa/xóa mẫu khi phiếu đang thực hiện. Chỉ có thể sửa
            các thông tin khác.
          </Text>
        </div>
      )}

      <div className="trf-sample-scroll">
        <div className="trf-sample-grid">
          <div className="trf-th trf-srow">
            <Tooltip title={allExpanded ? "Thu gọn tất cả" : "Mở rộng tất cả"}>
              <Button
                type="text"
                size="small"
                icon={allExpanded ? <DownOutlined /> : <RightOutlined />}
                onClick={toggleExpandAll}
                disabled={samples.length === 0}
              />
            </Tooltip>
            <span>
              Số mẫu <span className="trf-req">*</span>
            </span>
            <span>
              Tên mẫu <span className="trf-req">*</span>
            </span>
            <span>Loại mẫu</span>
            <span style={{ textAlign: "center" }}>
              Chỉ tiêu <span className="trf-req">*</span>
            </span>
            <span style={{ textAlign: "right" }}>Thành tiền</span>
            <span />
          </div>

          {samples.length === 0 ? (
            <div className="trf-sample-empty">
              Chưa có mẫu nào. Nhấn "Thêm mẫu" để thêm.
            </div>
          ) : (
            samples.map((sample, index) => (
              <SampleRow
                key={sample.key}
                sample={sample}
                index={index}
                expanded={expandedKeys.has(sample.key)}
                active={sample.key === activeSampleKey}
                locked={locked}
                sampleTypeTask={sampleTypeTask}
                cost={sampleCostMap?.[sample.key]}
                specimenTypeOptions={specimenTypeOptions}
                sampleConditionOptions={sampleConditionOptions}
                indicatorLaboratoryMap={indicatorLaboratoryMap}
                customIndicatorNames={customIndicatorNames}
                getIndicatorMethodInfo={getIndicatorMethodInfo}
                onToggleExpand={toggleExpand}
                onActivate={setActiveSampleKey}
                onOpenBarcode={openBarcodeModal}
                updateSample={updateSample}
                commitSampleCode={commitSampleCode}
                duplicateSample={duplicateSample}
                removeSample={removeSample}
                openIndicatorModal={openIndicatorModal}
                removeIndicator={removeIndicator}
                handleSpecimenTypeSearch={handleSpecimenTypeSearch}
                handleSpecimenTypeSelect={handleSpecimenTypeSelect}
              />
            ))
          )}
        </div>
      </div>

      <BarcodeQRModal
        visible={barcodeModalVisible}
        onClose={closeBarcodeModal}
        sampleInfo={selectedSampleForBarcode}
      />

      <ImportSpecimenModal
        open={importModalVisible}
        onCancel={() => setImportModalVisible(false)}
        onConfirm={handleImportConfirm}
        existingSamplesCount={samples.length}
        sampleCodePrefix={sampleCodePrefix}
        specimenTypes={specimenTypes}
      />

      <ExistingSampleSelectionModal
        visible={existingSampleModalVisible}
        onCancel={() => setExistingSampleModalVisible(false)}
        onOk={(sample, indicators) => {
          setExistingSampleModalVisible(false);
          if (onAddExistingSample) {
            onAddExistingSample(sample, indicators);
          }
        }}
      />
    </div>
  );
};

// memo: chặn re-render khi gõ ở các field Hợp đồng/Khách hàng (handlers đã ổn định qua ref-indirection)
export default React.memo(SampleTableSection);
